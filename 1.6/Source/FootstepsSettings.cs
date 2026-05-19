using Verse;

namespace Footsteps
{
    public class FootstepsSettings : ModSettings
    {
        public float volume = 0.35f;
        public bool enableSpeed1 = true;
        public bool enableSpeed2 = true;
        public bool enableSpeed3 = true;
        public bool enableSpeedMisc = true;
        public bool enableAnimals = true;
        public bool limitToPlayerFaction;
        public bool limitToPlayerCharacter;
        public bool enableDebugLogging;
        public bool disableInFog = true;
        public float footstepRate = 2f;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref volume, "volume", 0.35f);
            Scribe_Values.Look(ref enableSpeed1, "enableSpeed1", true);
            Scribe_Values.Look(ref enableSpeed2, "enableSpeed2", true);
            Scribe_Values.Look(ref enableSpeed3, "enableSpeed3", true);
            Scribe_Values.Look(ref enableSpeedMisc, "enableSpeedMisc", true);
            Scribe_Values.Look(ref enableAnimals, "enableAnimals", true);
            Scribe_Values.Look(ref limitToPlayerFaction, "limitToPlayerFaction");
            Scribe_Values.Look(ref limitToPlayerCharacter, "limitToPlayerCharacter");
            Scribe_Values.Look(ref enableDebugLogging, "enableDebugLogging");
            Scribe_Values.Look(ref disableInFog, "disableInFog", true);
            Scribe_Values.Look(ref footstepRate, "footstepRate", 2f);
        }
    }
}
