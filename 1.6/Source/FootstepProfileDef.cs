using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Footsteps
{
    public class FootstepProfileDef : Def
    {
        public SoundDef soundDef;
        public SoundDef creakSound;
        public List<StuffCategoryDef> stuffCategories;
        public List<ThingDef> materials;
        public float creakChance;
    }
}
