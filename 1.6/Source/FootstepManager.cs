using System;
using System.Collections.Generic;
using System.Linq;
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

        private static readonly Dictionary<int, PawnState> states = new Dictionary<int, PawnState>();
        private static readonly Dictionary<TerrainDef, FootstepProfileDef> resolvedProfiles = new Dictionary<TerrainDef, FootstepProfileDef>();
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
            public float wasdDistance;
        }

        private static void AutoAssignProfiles()
        {
            var profiles = DefDatabase<FootstepProfileDef>.AllDefsListForReading;
            foreach (var terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
            {
                var ext = terrain.GetModExtension<FootstepExtension>();
                if (ext != null)
                {
                    resolvedProfiles[terrain] = ext.footstepProfile;
                    continue;
                }

                foreach (var profile in profiles)
                {
                    if (terrain.IsWater && profile == DefsOf.FS_Water)
                    {
                        resolvedProfiles[terrain] = profile;
                        break;
                    }

                    var profileCats = profile.stuffCategories;
                    if (!profileCats.NullOrEmpty())
                    {
                        if (terrain.MadeFromStuff && !terrain.stuffCategories.NullOrEmpty() &&
                            terrain.stuffCategories.Any(sc => profileCats.Contains(sc)))
                        {
                            resolvedProfiles[terrain] = profile;
                            break;
                        }

                        if (!terrain.costList.NullOrEmpty() && terrain.costList.Any(cl =>
                            cl.thingDef.stuffProps != null &&
                            !cl.thingDef.stuffProps.categories.NullOrEmpty() &&
                            cl.thingDef.stuffProps.categories.Any(c => c != null && profileCats.Contains(c))))
                        {
                            resolvedProfiles[terrain] = profile;
                            break;
                        }

                        if (terrain.categoryType == TerrainDef.TerrainCategoryType.Stone && profileCats.Contains(StuffCategoryDefOf.Stony))
                        {
                            resolvedProfiles[terrain] = profile;
                            break;
                        }
                    }

                    var profileMats = profile.materials;
                    if (!profileMats.NullOrEmpty() && !terrain.costList.NullOrEmpty() &&
                        terrain.costList.Any(cl => profileMats.Contains(cl.thingDef)))
                    {
                        resolvedProfiles[terrain] = profile;
                        break;
                    }
                }
            }
        }

        public static void TryPlayFootstep(Pawn_PathFollower pather)
        {
            var pawn = pather.pawn;
            var map = pawn.Map;
            if (map == null) return;
            if (pawn.Flying) return;
            var settings = FootstepsMod.settings;
            if (!IsSpeedEnabled(settings)) return;

            if (!settings.enableAnimals && pawn.RaceProps.Animal) return;
            if (settings.limitToPlayerFaction && pawn.Faction != Faction.OfPlayer) return;
            if (settings.disableInFog && map.fogGrid.IsFogged(pawn.Position)) return;
            if (perspectiveShiftCheck != null && settings.limitToPlayerCharacter && !perspectiveShiftCheck(pawn)) return;

            var nextCell = pather.nextCell;

            var id = pawn.thingIDNumber;
            if (!states.TryGetValue(id, out var state))
                states[id] = state = new PawnState();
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

            for (var i = state.lastFootstepIndex + 1; i <= targetIndex; i++)
                PlayFootstepAt(pawn, nextCell);

            state.lastFootstepIndex = targetIndex;
            state.lastMovePercent = movePct;
        }

        public static void ProcessWASD(Pawn pawn, Vector3 oldPos, Vector3 newPos)
        {
            var settings = FootstepsMod.settings;
            if (!IsSpeedEnabled(settings) || (settings.limitToPlayerFaction && pawn.Faction != Faction.OfPlayer)) return;
            if (perspectiveShiftCheck != null && settings.limitToPlayerCharacter && !perspectiveShiftCheck(pawn)) return;

            var id = pawn.thingIDNumber;
            if (!states.TryGetValue(id, out var state))
                states[id] = state = new PawnState();
            state.wasdDistance += (newPos - oldPos).magnitude;

            var stepDist = 1f / Mathf.Max(settings.footstepRate, 0.1f);
            if (state.wasdDistance >= stepDist)
            {
                state.wasdDistance %= stepDist;
                PlayFootstepAt(pawn, pawn.Position);
            }
        }

        private static void PlayFootstepAt(Pawn pawn, IntVec3 cell)
        {
            var map = pawn.Map;
            var settings = FootstepsMod.settings;
            var terrain = map.terrainGrid.TerrainAt(cell);
            resolvedProfiles.TryGetValue(terrain, out var profile);

            if (map.snowGrid.GetDepth(cell) > SnowDepthThreshold)
                profile = DefsOf.FS_Snowy;

            var usedFallback = false;
            if (profile == null)
            {
                profile = DefsOf.FS_Stoney;
                usedFallback = true;
            }

            var sound = (profile.creakSound != null && Rand.Chance(profile.creakChance)) ? profile.creakSound : profile.soundDef;
            var info = SoundInfo.InMap(new TargetInfo(cell, map));
            info.volumeFactor = settings.volume;
            sound.PlayOneShot(info);

            if (settings.enableDebugLogging && Find.Selector.IsSelected(pawn))
            {
                if (usedFallback)
                    Log.Error($"[Footsteps] No footstep profile assigned for terrain: {terrain.defName} - using FS_Stoney fallback");
                else
                    Log.Message($"[Footsteps] {pawn.LabelShort} walked on {terrain.defName}: {profile.defName} -> {sound.defName}");
            }
        }

        public static void RemoveState(int id) => states.Remove(id);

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