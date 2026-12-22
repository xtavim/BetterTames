using System;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BetterTames.Scripts.Leveling
{
    public static class Leveling
    {
        // A level is one more than the stars. Loot doubles with each one.
        private const int LootLevelCap = 3;

        // What the game gives a creature with 2 stars. Every star adds half of the normal damage.
        private const float DamageCap = 2f;

        // Doubling any further overflows. The game never drops more than 100 of an item anyway.
        private const int HighestLootLevel = 20;

        public static int MaxLevel => Mathf.Max(1, Plugin.maxStars.Value) + 1;

        private const string KillRpc = "BetterTames_Kill";

        private static readonly AccessTools.FieldRef<Character, ZNetView> NView =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

        private static readonly AccessTools.FieldRef<Character, int> Level =
            AccessTools.FieldRefAccess<Character, int>("m_level");

        private static readonly AccessTools.FieldRef<Character, HitData> LastHit =
            AccessTools.FieldRefAccess<Character, HitData>("m_lastHit");

        private static readonly Func<Character, float> GetMaxHealth =
            AccessTools.MethodDelegate<Func<Character, float>>(AccessTools.Method(typeof(Character), "GetMaxHealth"));

        private static readonly Action<Character, float> SetHealth =
            AccessTools.MethodDelegate<Action<Character, float>>(AccessTools.Method(typeof(Character), "SetHealth"));

        // Runs just before a creature dies, in every game that has it loaded. Only the one running it counts the kill.
        public static void OnDeath(Character victim)
        {
            if (!Plugin.starUpOnKill.Value) return;

            var victimView = NView(victim);
            if (victimView == null || !victimView.IsValid() || !victimView.IsOwner()) return;

            var killer = LastHit(victim)?.GetAttacker();
            if (killer == null || killer.IsPlayer() || !killer.IsTamed()) return;

            var nview = NView(killer);
            if (nview == null || !nview.IsValid()) return;

            // The tame can be run by another player's game, and only that one can give it a star.
            if (nview.IsOwner()) RollForStar(killer, victim.GetLevel());
            else if (!Protection.Protection.OwnerLacksMod(nview.GetZDO().GetOwner())) nview.InvokeRPC(KillRpc, victim.GetLevel());
        }

        public static void Register(Tameable tameable)
        {
            var nview = tameable.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || !tameable.TryGetComponent(out Character character)) return;
            nview.Register<int>(KillRpc, (_, victimLevel) => RollForStar(character, victimLevel));
        }

        private static void RollForStar(Character killer, int victimLevel)
        {
            var nview = NView(killer);
            if (!Plugin.starUpOnKill.Value || !nview.IsValid() || !nview.IsOwner() || !killer.IsTamed()) return;

            SyncLevel(killer, nview.GetZDO());
            var level = killer.GetLevel();
            if (level >= MaxLevel) return;

            var chance = Plugin.starUpBaseChance.Value + Mathf.Max(0, victimLevel - level) * Plugin.starUpBonusPerStar.Value;
            if (Random.Range(0f, 100f) >= chance) return;

            killer.SetLevel(level + 1);
            if (Plugin.healOnStarUp.Value) SetHealth(killer, GetMaxHealth(killer));
        }

        public static int LootLevel(Character character)
        {
            var level = character.GetLevel();
            return character.IsTamed() ? Mathf.Min(level, Plugin.capStarLoot.Value ? LootLevelCap : HighestLootLevel) : level;
        }

        public static float DamageFactor(Character character, float factor) =>
            Plugin.capStarDamage.Value && character.IsTamed() ? Mathf.Min(factor, DamageCap) : factor;

        // The game reads a creature's level once, when it loads. Without this a star gained in one player's game
        // doesn't show in the others, and is lost if one of those runs the tame when it gains its next one.
        public static void SyncLevel(Character character, ZDO zdo)
        {
            var level = zdo.GetInt(ZDOVars.s_level, 1);
            if (level == character.GetLevel()) return;

            Level(character) = level;
            character.m_onLevelSet?.Invoke(level);
        }

        // A kill in the game of a player without the mod tells us nothing, so the enemy our tame is fighting is
        // run by our game too.
        public static void ClaimTarget(Character tame, MonsterAI monsterAI)
        {
            if (!Plugin.starUpOnKill.Value || tame.GetLevel() >= MaxLevel) return;

            var target = monsterAI.GetTargetCreature();
            if (target == null || target.IsPlayer() || target.IsTamed()) return;
            Protection.Protection.ClaimFromUnmodded(target);
        }
    }
}
