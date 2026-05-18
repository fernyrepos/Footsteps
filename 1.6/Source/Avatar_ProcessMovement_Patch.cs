using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Footsteps
{
    [StaticConstructorOnStartup]
    public static class Avatar_ProcessMovement_Patch
    {
        private static readonly FieldInfo physPosField;
        private static readonly FieldInfo pawnField;

        static Avatar_ProcessMovement_Patch()
        {
            if (!ModsConfig.IsActive("ferny.PerspectiveShift")) return;

            var avatarType = AccessTools.TypeByName("PerspectiveShift.Avatar");
            if (avatarType == null)
            {
                Log.Error("Footsteps: PerspectiveShift.Avatar type not found.");
                return;
            }

            var target = AccessTools.Method(avatarType, "ProcessMovement");
            if (target == null)
            {
                Log.Error("Footsteps: PerspectiveShift.Avatar.ProcessMovement method not found.");
                return;
            }

            physPosField = AccessTools.Field(avatarType, "physicsPosition");
            pawnField = AccessTools.Field(avatarType, "pawn");

            if (physPosField == null || pawnField == null)
            {
                Log.Error("Footsteps: Required fields in Avatar not found.");
                return;
            }

            new Harmony("Footsteps.AvatarBridge").Patch(target,
                prefix: new HarmonyMethod(typeof(Avatar_ProcessMovement_Patch), nameof(Prefix)),
                postfix: new HarmonyMethod(typeof(Avatar_ProcessMovement_Patch), nameof(Postfix)));
        }

        public static void Prefix(object __instance, out Vector3? __state)
        {
            __state = (Vector3?)physPosField.GetValue(__instance);
        }

        public static void Postfix(object __instance, Vector3? __state)
        {
            var currentPos = (Vector3?)physPosField.GetValue(__instance);
            if (!__state.HasValue || !currentPos.HasValue) return;

            var pawn = (Pawn)pawnField.GetValue(__instance);
            if (pawn != null)
                FootstepManager.ProcessWASD(pawn, __state.Value, currentPos.Value);
        }
    }
}
