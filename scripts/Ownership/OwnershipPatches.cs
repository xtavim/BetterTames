using HarmonyLib;

namespace BetterTames.Scripts.Ownership
{
    [HarmonyPatch]
    public static class OwnershipPatches
    {
        // Runs on every spawn, since each respawn is a new character.
        [HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        private static void Player_OnSpawned_Postfix(Player __instance)
        {
            Ownership.PublishSettings(__instance);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Tameable), "Tame")]
        private static void Tameable_Tame_Prefix(Tameable __instance, out bool __state)
        {
            __state = __instance.IsTamed();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Tameable), "Tame")]
        private static void Tameable_Tame_Postfix(Tameable __instance, bool __state)
        {
            if (!__state && __instance.IsTamed() && __instance.TryGetComponent(out Character character))
                Ownership.OnTamed(character);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Growup), "GrowUpdate")]
        private static void Growup_GrowUpdate_Prefix(Growup __instance)
        {
            Ownership.BeginGrowing(__instance);
        }

        // A finalizer, not a postfix, so the marker is cleared even if GrowUpdate throws.
        [HarmonyFinalizer, HarmonyPatch(typeof(Growup), "GrowUpdate")]
        private static void Growup_GrowUpdate_Finalizer()
        {
            Ownership.EndGrowing();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Character), "SetLevel")]
        private static void Character_SetLevel_Prefix(Character __instance)
        {
            Ownership.OnSetLevel(__instance);
        }
    }
}
