using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Harmless
{
    [HarmonyPatch]
    public static class HarmlessPatches
    {
        // Damage runs in the game of whoever runs the tame, RPC_Damage in the game that runs what was hit. With
        // both, it is enough that one of them has the mod.
        [HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "Damage")]
        private static bool WearNTear_Damage_Prefix(WearNTear __instance, HitData hit)
        {
            return !Harmless.BlocksHit(__instance, hit);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
        private static bool WearNTear_RPC_Damage_Prefix(WearNTear __instance, HitData hit)
        {
            return !Harmless.BlocksHit(__instance, hit);
        }

        // Crops and saplings.
        [HarmonyPrefix, HarmonyPatch(typeof(Destructible), "Damage")]
        private static bool Destructible_Damage_Prefix(Destructible __instance, HitData hit)
        {
            return !Harmless.BlocksHit(__instance, hit);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Destructible), "RPC_Damage")]
        private static bool Destructible_RPC_Damage_Prefix(Destructible __instance, HitData hit)
        {
            return !Harmless.BlocksHit(__instance, hit);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ImpactEffect), "OnCollisionEnter")]
        private static bool ImpactEffect_OnCollisionEnter_Prefix(ImpactEffect __instance, Collision info)
        {
            return !Harmless.BlocksCollision(__instance, info.gameObject);
        }
    }
}
