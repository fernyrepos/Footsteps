using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Footsteps
{
    [StaticConstructorOnStartup]
    public static class FootstepManager
    {
        private const float SnowDepthThreshold = 0.05f;
        private const float MovePercentEpsilon = 0.001f;
        private const float StepTriggerOffset = 0.5f;

        private static readonly ConditionalWeakTable<Pawn, PawnState> states = new ConditionalWeakTable<Pawn, PawnState>();
        private static readonly Dictionary<TerrainDef, FootstepProfileDef> autoAssignedProfiles = new Dictionary<TerrainDef, FootstepProfileDef>();
        private static readonly Func<Pawn, bool> perspectiveShiftCheck;

        static FootstepManager()
        {
            if (ModsConfig.IsActive("ferny.PerspectiveShift"))
            {
                var method = AccessTools.Method("PerspectiveShift.State:IsAvatar");
                if (method != null)
                    perspectiveShiftCheck = (Func<Pawn, bool>)Delegate.CreateDelegate(typeof(Func<Pawn, bool>), method);
                if (perspectiveShiftCheck == null)
                    Log.Error("Failed to fetch PerspectiveShift.State:IsAvatar method");
            }
            AutoAssignProfiles();
        }

        private class PawnState
        {
            public float lastMovePercent;
            public int lastFootstepIndex;
            public IntVec3 lastNextCell;
        }

        private static void AutoAssignProfiles()
        {
            var profiles = DefDatabase<FootstepProfileDef>.AllDefsListForReading;
            foreach (var terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
            {
                if (terrain.HasModExtension<FootstepExtension>()) continue;
                foreach (var profile in profiles)
                {
                    var profileCats = profile.stuffCategories;
                    if (profileCats.NullOrEmpty()) continue;

                    if (terrain.MadeFromStuff && !terrain.stuffCategories.NullOrEmpty() &&
                        terrain.stuffCategories.Any(sc => profileCats.Contains(sc)))
                    {
                        autoAssignedProfiles[terrain] = profile;
                        break;
                    }

                    if (!terrain.costList.NullOrEmpty() && terrain.costList.Any(cl =>
                        cl.thingDef.stuffProps?.categories != null &&
                        cl.thingDef.stuffProps.categories.Any(c => profileCats.Contains(c))))
                    {
                        autoAssignedProfiles[terrain] = profile;
                        break;
                    }
                }
            }
        }

        public static void TryPlayFootstep(Pawn_PathFollower pather)
        {
            var pawn = pather.pawn;
            if (!pawn.Spawned) return;

            var map = pawn.Map;
            if (map == null) return;

            var settings = FootstepsMod.settings;
            if (!IsSpeedEnabled(settings)) return;

            if (!settings.enableAnimals && pawn.RaceProps.Animal) return;
            if (settings.limitToPlayerFaction && pawn.Faction != Faction.OfPlayer) return;
            if (perspectiveShiftCheck != null && settings.limitToPlayerCharacter && !perspectiveShiftCheck(pawn)) return;

            var nextCell = pather.nextCell;
            var terrain = map.terrainGrid.TerrainAt(nextCell);
            var profile = terrain.GetModExtension<FootstepExtension>()?.footstepProfile;

            if (profile == null)
                autoAssignedProfiles.TryGetValue(terrain, out profile);

            if (map.snowGrid.GetDepth(nextCell) > SnowDepthThreshold)
                profile = DefsOf.FS_Snowy;

            if (profile == null) return;

            var state = states.GetValue(pawn, _ => new PawnState());
            var movePct = pather.MovePercentage;

            if (nextCell != state.lastNextCell)
            {
                state.lastFootstepIndex = 0;
                state.lastMovePercent = 0;
                state.lastNextCell = nextCell;
            }

            if (movePct < state.lastMovePercent - MovePercentEpsilon)
                state.lastFootstepIndex = 0;

            var rate = settings.footstepRate;
            var targetIndex = Mathf.FloorToInt(movePct * rate + StepTriggerOffset);
            if (targetIndex <= state.lastFootstepIndex)
            {
                state.lastMovePercent = movePct;
                return;
            }

            var soundToPlay = profile.soundDef;
            if (profile.creakSound != null && Rand.Chance(profile.creakChance))
                soundToPlay = profile.creakSound;

            var info = SoundInfo.InMap(new TargetInfo(pawn.Position, map));
            info.volumeFactor = settings.volume;

            for (var i = state.lastFootstepIndex + 1; i <= targetIndex; i++)
                soundToPlay.PlayOneShot(info);

            state.lastFootstepIndex = targetIndex;
            state.lastMovePercent = movePct;
        }

        private static bool IsSpeedEnabled(FootstepsSettings settings)
        {
            return Find.TickManager.CurTimeSpeed switch
            {
                TimeSpeed.Normal => settings.enableSpeed1,
                TimeSpeed.Fast => settings.enableSpeed2,
                TimeSpeed.Superfast => settings.enableSpeed3,
                _ => settings.enableSpeedMisc
            };
        }
    }
}
