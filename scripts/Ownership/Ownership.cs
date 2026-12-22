using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Ownership
{
    // Who a tame belongs to, and the settings that player wants for it. Both are saved on the tame, so every
    // game with the mod treats it the same way, also while its owner is away. This is the player who owns the
    // animal, not the game's own "owner", which is whichever player's game is running it right now.
    public static class Ownership
    {
        private static readonly AccessTools.FieldRef<Character, ZNetView> NView =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

        // On players: set by every game running the mod, so other players' games can tell.
        private static readonly int HasModKey = "BetterTames_Installed".GetStableHashCode();

        // On tames.
        private static readonly int OwnerKey = "BetterTames_Owner".GetStableHashCode();
        private static readonly int OwnerNameKey = "BetterTames_OwnerName".GetStableHashCode();

        // On players it's their current setting, on tames a copy of their owner's. 0 = not known.
        private static readonly int ProtectKey = "BetterTames_ProtectSetting".GetStableHashCode();
        private static readonly int RecoveryKey = "BetterTames_RecoverySetting".GetStableHashCode();

        // The baby growing up right now. The adult only exists as a local inside that method, but its one
        // SetLevel call happens while this is set.
        private static Character? growing;

        public static void PublishSettings(Player player)
        {
            var nview = NView(player);
            if (player != Player.m_localPlayer || nview == null || !nview.IsValid()) return;

            var zdo = nview.GetZDO();
            zdo.Set(HasModKey, true);
            zdo.Set(ProtectKey, Plugin.protectAllTames.Value ? 1 : -1);
            zdo.Set(RecoveryKey, Plugin.recoveryTime.Value);
        }

        public static bool HasMod(Player player)
        {
            var nview = NView(player);
            return nview != null && nview.IsValid() && HasMod(nview.GetZDO());
        }

        public static bool HasMod(ZDO player) => player.GetBool(HasModKey);

        // The server's settings win when it has the mod. Without it every player has their own, and the
        // tame's owner decides.
        public static bool ProtectedByDefault(ZDO tame)
        {
            var setting = Plugin.SettingsAreShared ? 0 : tame.GetInt(ProtectKey);
            return setting == 0 ? Plugin.protectAllTames.Value : setting > 0;
        }

        public static int RecoverySeconds(ZDO tame)
        {
            var setting = Plugin.SettingsAreShared ? 0 : tame.GetInt(RecoveryKey);
            return setting > 0 ? setting : Plugin.recoveryTime.Value;
        }

        // The host, a singleplayer's other characters and server admins can manage every tame.
        public static bool CanManage(ZDO tame, Player player)
        {
            if (Plugin.SettingsAreShared && Plugin.IsAdmin) return true;

            var owner = tame.GetLong(OwnerKey);
            return owner == 0L || owner == player.GetPlayerID();
        }

        public static string OwnerName(ZDO tame) => tame.GetString(OwnerNameKey).RemoveRichTextTags();

        // Called now and then by the game running the tame.
        public static void Refresh(ZDO tame)
        {
            var owner = tame.GetLong(OwnerKey);
            var follows = tame.GetString(ZDOVars.s_follow);
            if (owner == 0L && follows.Length == 0) return;

            foreach (var player in Player.GetAllPlayers())
            {
                if (!HasMod(player)) continue;
                if (owner == 0L ? player.GetPlayerName() != follows : player.GetPlayerID() != owner) continue;

                SetOwner(tame, player);
                return;
            }
        }

        public static void OnTamed(Character character)
        {
            var nview = NView(character);
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return;

            Player? closest = null;
            var closestDistance = float.MaxValue;
            foreach (var player in Player.GetAllPlayers())
            {
                var distance = Vector3.Distance(player.transform.position, character.transform.position);
                if (distance >= closestDistance || !HasMod(player)) continue;
                closest = player;
                closestDistance = distance;
            }

            if (closest != null) SetOwner(nview.GetZDO(), closest);
        }

        private static void SetOwner(ZDO tame, Player player)
        {
            var id = player.GetPlayerID();
            if (id == 0L) return;

            var settings = NView(player).GetZDO();
            tame.Set(OwnerKey, id);
            tame.Set(OwnerNameKey, player.GetPlayerName());
            tame.Set(ProtectKey, settings.GetInt(ProtectKey));
            tame.Set(RecoveryKey, settings.GetInt(RecoveryKey));
        }

        // A newborn belongs to its parent's owner.
        public static void Inherit(Character from, Character to)
        {
            var fromView = NView(from);
            var toView = NView(to);
            if (fromView == null || !fromView.IsValid() || toView == null || !toView.IsValid()) return;
            CopyOwner(fromView.GetZDO(), toView.GetZDO());
        }

        public static void CopyOwner(ZDO from, ZDO to)
        {
            if (from.GetLong(OwnerKey) == 0L) return;
            to.Set(OwnerKey, from.GetLong(OwnerKey));
            to.Set(OwnerNameKey, from.GetString(OwnerNameKey));
            to.Set(ProtectKey, from.GetInt(ProtectKey));
            to.Set(RecoveryKey, from.GetInt(RecoveryKey));
        }

        public static void BeginGrowing(Growup growup) => growing = growup.GetComponent<Character>();

        public static void EndGrowing() => growing = null;

        // Growing up replaces the animal with a new one, so its owner and its own protection switch move over.
        public static void OnSetLevel(Character character)
        {
            if (growing == null || character == growing) return;
            var baby = growing;
            growing = null;

            Inherit(baby, character);
            Protection.Protection.CopySwitch(baby, character);
        }
    }
}
