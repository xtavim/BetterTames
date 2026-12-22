using HarmonyLib;

namespace BetterTames.Scripts.Leveling
{
    [HarmonyPatch]
    public static class LevelingPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(Tameable), "Awake")]
        private static void Tameable_Awake_Postfix(Tameable __instance)
        {
            Leveling.Register(__instance);
        }

        // Before the death, because afterwards the creature's data is gone.
        [HarmonyPrefix, HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
        private static void Character_OnDeath_Prefix(Character __instance)
        {
            Leveling.OnDeath(__instance);
        }
    }
}
