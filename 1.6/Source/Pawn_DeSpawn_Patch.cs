using HarmonyLib;
using Verse;

namespace Footsteps
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.DeSpawn))]
    public static class Pawn_DeSpawn_Patch
    {
        public static void Postfix(Pawn __instance)
        {
            FootstepManager.RemoveState(__instance.thingIDNumber);
        }
    }
}