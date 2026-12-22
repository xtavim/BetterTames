using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Commands
{
    [HarmonyPatch]
    public static class CommandPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(Tameable), "Awake")]
        private static void Tameable_Awake_Postfix(Tameable __instance)
        {
            Commands.Apply(__instance);
            AttackOrders.Register(__instance);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
        private static void MonsterAI_UpdateTarget_Prefix(MonsterAI __instance, out GameObject? __state)
        {
            AttackOrders.BeforeUpdateTarget(__instance, out __state);
        }

        // A finalizer, so the tame has its leader back even if something goes wrong in between.
        [HarmonyFinalizer, HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
        private static void MonsterAI_UpdateTarget_Finalizer(MonsterAI __instance, GameObject? __state)
        {
            AttackOrders.AfterUpdateTarget(__instance, __state);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(BaseAI), "FindEnemy")]
        private static void BaseAI_FindEnemy_Postfix(BaseAI __instance, ref Character? __result)
        {
            var target = AttackOrders.TargetOf(__instance);
            if (target != null) __result = target;
        }
    }
}
