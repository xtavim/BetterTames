using HarmonyLib;

namespace BetterTames.Scripts.Protection
{
    [HarmonyPatch]
    public static class ShieldPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(Character), "GetHealth")]
        private static void Character_GetHealth_Postfix(Character __instance, ref float __result)
        {
            Shield.OnGetHealth(__instance, ref __result);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Character), "SetHealth")]
        private static void Character_SetHealth_Postfix(Character __instance, float health)
        {
            Shield.OnSetHealth(__instance, health);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Game), "Start")]
        private static void Game_Start_Postfix()
        {
            ServerShield.OnWorldStart();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ZDOExtraData), "PrepareSave")]
        private static void ZDOExtraData_PrepareSave_Postfix()
        {
            Shield.OnPrepareSave();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ZDO), "Deserialize")]
        private static void ZDO_Deserialize_Postfix(ZDO __instance)
        {
            ServerShield.OnReceived(__instance);
        }
    }
}
