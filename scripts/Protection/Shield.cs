using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Protection
{
    // Keeps protected tames alive in games without the mod. A creature is damaged and killed by whichever
    // player's game is running it, so our patches do nothing when that player doesn't have the mod. All that
    // game knows about the tame is its saved data, so a protected tame is saved with a huge health value and
    // its real health next to it. GetHealth and SetHealth are patched to use the real one, so with the mod
    // nothing looks or plays any different.
    //
    // It is kept up all the time, not just when the last player with the mod leaves, since a crash or a lost
    // connection gives no chance to put it up.
    //
    // Only used when the server has the mod. A server without it would write the huge health into the world
    // file, and the tames would stay immortal after the mod is removed.
    public static class Shield
    {
        // The riding display turns health into an int, which overflows just above this.
        public const float SavedHealth = 2_000_000_000f;

        // Anything from here up is a shield, also after it took damage in a game without the mod.
        private const float Threshold = 100_000_000f;

        private static readonly int RealHealthKey = "BetterTames_Health".GetStableHashCode();

        private static readonly AccessTools.FieldRef<Character, ZNetView> NView =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

        private static readonly FieldInfo SaveCopy = AccessTools.Field(typeof(ZDOExtraData), "s_saveFloats");

        public static bool IsUp(ZDO zdo) =>
            zdo.GetFloat(ZDOVars.s_health) >= Threshold && zdo.GetFloat(RealHealthKey, out _);

        public static void Raise(ZDO zdo, float realHealth)
        {
            zdo.Set(RealHealthKey, Mathf.Max(0f, realHealth));
            zdo.Set(ZDOVars.s_health, SavedHealth);
        }

        public static void Lower(ZDO zdo)
        {
            if (IsUp(zdo)) zdo.Set(ZDOVars.s_health, zdo.GetFloat(RealHealthKey));
        }

        // The world file gets the real health, so removing the mod leaves normal animals behind. Loading the
        // world with the mod puts the shields back up (see ServerShield).
        //
        // The game's copy of the data for saving still shares its arrays with the live data, so writing into it
        // would take the shield off the living tame. Each shielded tame gets a real copy instead.
        public static void OnPrepareSave()
        {
            if (SaveCopy.GetValue(null) is not Dictionary<ZDOID, BinarySearchDictionary<int, float>> saved) return;

            var shielded = new List<ZDOID>();
            foreach (var entry in saved)
            {
                if (entry.Value.TryGetValue(ZDOVars.s_health, out var health) && health >= Threshold &&
                    entry.Value.ContainsKey(RealHealthKey))
                    shielded.Add(entry.Key);
            }

            foreach (var id in shielded)
            {
                var copy = new BinarySearchDictionary<int, float>();
                foreach (var value in saved[id]) copy.Add(value.Key, value.Value);

                // Never 0: a tame saved in the moment before it lies down would be dead in a game without the mod.
                copy[ZDOVars.s_health] = Mathf.Max(1f, copy[RealHealthKey]);
                saved[id] = copy;
            }
        }

        public static void OnGetHealth(Character character, ref float health)
        {
            if (health < Threshold) return;
            var zdo = NView(character).GetZDO();
            if (zdo != null && zdo.GetFloat(RealHealthKey, out var real)) health = real;
        }

        // The game has just written the new health over the shield, or skipped it because it hadn't changed.
        public static void OnSetHealth(Character character, float health)
        {
            if (character.IsPlayer()) return;
            var nview = NView(character);
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return;

            var zdo = nview.GetZDO();
            if (Wanted(character, zdo)) Raise(zdo, health);
            else if (IsUp(zdo)) zdo.Set(ZDOVars.s_health, Mathf.Max(0f, health));
        }

        // Called now and then by the game running the tame, and when its protection is switched.
        public static void Refresh(Character character, ZDO zdo)
        {
            if (character.IsDead()) return;

            if (!Wanted(character, zdo))
            {
                Lower(zdo);
                return;
            }

            // Also tops up a shield that was hit in a game without the mod.
            if (IsUp(zdo)) zdo.Set(ZDOVars.s_health, SavedHealth);
            else
            {
                var health = zdo.GetFloat(ZDOVars.s_health, character.GetMaxHealth());
                if (health > 0f) Raise(zdo, health);
            }
        }

        // Summons come and go with their summoner, so they are left as the game made them.
        private static bool Wanted(Character character, ZDO zdo) =>
            Plugin.SettingsAreShared && character.IsTamed() && character.TryGetComponent(out MonsterAI _) &&
            character.TryGetComponent(out Tameable tameable) && tameable.m_unsummonDistance <= 0f &&
            Protection.IsProtected(zdo);
    }
}
