using HarmonyLib;
using Verse;
using UnityEngine;

namespace Footsteps
{
    public class FootstepsMod : Mod
    {
        public static FootstepsSettings settings;

        public FootstepsMod(ModContentPack pack) : base(pack)
        {
            settings = GetSettings<FootstepsSettings>();
            new Harmony("FootstepsMod").PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.Label("FS_FootstepVolume".Translate(settings.volume.ToStringPercent()));
            settings.volume = listing.Slider(settings.volume, 0f, 1f);
            listing.Gap();
            listing.CheckboxLabeled("FS_EnableFootsteps1x".Translate(), ref settings.enableSpeed1);
            listing.CheckboxLabeled("FS_EnableFootsteps2x".Translate(), ref settings.enableSpeed2);
            listing.CheckboxLabeled("FS_EnableFootsteps3x".Translate(), ref settings.enableSpeed3);
            listing.CheckboxLabeled("FS_EnableFootstepsMisc".Translate(), ref settings.enableSpeedMisc);
            listing.CheckboxLabeled("FS_EnableFootstepsAnimals".Translate(), ref settings.enableAnimals);
            listing.CheckboxLabeled("FS_LimitFootstepsPlayerFaction".Translate(), ref settings.limitToPlayerFaction);
            if (ModsConfig.IsActive("ferny.PerspectiveShift"))
                listing.CheckboxLabeled("FS_LimitFootstepsPlayerCharacter".Translate(), ref settings.limitToPlayerCharacter);
            listing.Gap();
            listing.CheckboxLabeled("FS_EnableDebugLogging".Translate(), ref settings.enableDebugLogging);
            listing.CheckboxLabeled("FS_DisableFootstepsInFog".Translate(), ref settings.disableInFog);
            listing.Gap();
            listing.Label("FS_FootstepRate".Translate(settings.footstepRate.ToString("F1")));
            settings.footstepRate = listing.Slider(settings.footstepRate, 0.5f, 5f);
            listing.End();
        }

        public override string SettingsCategory() => Content.Name;
    }
}
