using HarmonyLib;

namespace BetterTames.Scripts.Feeding
{
    [HarmonyPatch]
    public static class FeedingPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(Container), "Awake")]
        private static void Container_Awake_Postfix(Container __instance)
        {
            Feeding.Register(__instance);
        }

        // Covers food on the ground and in chests, and drops food it was already walking to.
        [HarmonyPrefix, HarmonyPatch(typeof(MonsterAI), "UpdateConsumeItem")]
        private static bool MonsterAI_UpdateConsumeItem_Prefix(MonsterAI __instance, ref bool __result)
        {
            if (!Feeding.SkipsFood(__instance)) return true;
            __result = false;
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MonsterAI), "FindClosestConsumableItem")]
        private static void MonsterAI_FindClosestConsumableItem_Postfix(MonsterAI __instance, ItemDrop __result)
        {
            if (__result == null) Feeding.TryEatFromChest(__instance);
        }
    }
}
