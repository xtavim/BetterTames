using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Portals
{
    [HarmonyPatch]
    public static class PortalPatches
    {
        // The teleport itself rather than TeleportWorld.Teleport, which mods that let you pick the destination,
        // like TargetPortal, never call. It is only reached once nothing refused the trip, such as carrying ore,
        // so the tames stay whenever the player does. Dungeon doors aren't distant teleports.
        [HarmonyPostfix, HarmonyPatch(typeof(Player), "TeleportTo")]
        private static void Player_TeleportTo_Postfix(Player __instance, Vector3 pos, bool distantTeleport, bool __result)
        {
            if (__result && distantTeleport) Portals.OnTeleport(__instance, pos);
        }
    }
}
