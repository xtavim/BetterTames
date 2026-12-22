using UnityEngine;

namespace BetterTames.Scripts.Portals
{
    public static class Portals
    {
        // How close to a portal a player has to be for their teleport to count as going through it.
        private const float PortalReach = 5f;

        // The player is still standing at the portal here, the game only moves them once the screen is dark.
        public static void OnTeleport(Player player, Vector3 exit)
        {
            if (!Plugin.portalTeleport.Value || player != Player.m_localPlayer) return;

            var position = player.transform.position;
            if (!IsAtPortal(position)) return;

            var range = Plugin.massCommandRange.Value;
            foreach (var character in CatchUp.CatchUp.FollowersOf(player.GetPlayerName()))
            {
                if (Vector3.Distance(character.transform.position, position) > range) continue;

                CatchUp.CatchUp.MoveTo(character, exit);
            }
        }

        private static bool IsAtPortal(Vector3 position)
        {
            foreach (var portal in Object.FindObjectsByType<TeleportWorld>(FindObjectsSortMode.None))
                if (Vector3.Distance(portal.transform.position, position) <= PortalReach) return true;

            return false;
        }
    }
}
