using HarmonyLib;
using Verse.AI;

namespace Footsteps
{
    [HarmonyPatch(typeof(Pawn_PathFollower), "TrySetMovePercent")]
    public static class PawnPathFollower_TrySetMovePercent_Patch
    {
        public static void Postfix(Pawn_PathFollower __instance)
        {
            if (__instance.MovingNow)
                FootstepManager.TryPlayFootstep(__instance);
        }
    }
}
