using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Feeding
{
    public static class Feeding
    {
        private static readonly AccessTools.FieldRef<MonsterAI, List<ItemDrop>> ConsumeItems =
            AccessTools.FieldRefAccess<MonsterAI, List<ItemDrop>>("m_consumeItems");

        private static readonly AccessTools.FieldRef<MonsterAI, Action<ItemDrop>> OnConsumedItem =
            AccessTools.FieldRefAccess<MonsterAI, Action<ItemDrop>>("m_onConsumedItem");

        private static readonly AccessTools.FieldRef<BaseAI, ZSyncAnimation> Animator =
            AccessTools.FieldRefAccess<BaseAI, ZSyncAnimation>("m_animator");

        private static readonly AccessTools.FieldRef<Humanoid, EffectList> ConsumeEffects =
            AccessTools.FieldRefAccess<Humanoid, EffectList>("m_consumeItemEffects");

        private static readonly Func<Container, Inventory> GetInventory =
            AccessTools.MethodDelegate<Func<Container, Inventory>>(AccessTools.Method(typeof(Container), "GetInventory"));

        private static readonly Action<Container> CheckForChanges =
            AccessTools.MethodDelegate<Action<Container>>(AccessTools.Method(typeof(Container), "CheckForChanges"));

        private static readonly Action<ZNetView> ClaimOwnership =
            AccessTools.MethodDelegate<Action<ZNetView>>(AccessTools.Method(typeof(ZNetView), "ClaimOwnership"));

        // How long after taking over a chest until it is safe to change what's inside.
        private const float SettleTime = 2f;

        private static readonly List<Container> Chests = new();
        private static readonly Dictionary<Container, float> Claimed = new();

        public static void Register(Container container)
        {
            if (!Chests.Contains(container)) Chests.Add(container);
        }

        // A follower that can't breed would only waste the food. A hurt one still eats, because hungry tames don't heal.
        public static bool SkipsFood(MonsterAI monsterAI)
        {
            return monsterAI.TryGetComponent(out Character character) && character.IsTamed() &&
                   monsterAI.TryGetComponent(out ZNetView nview) && nview.IsValid() &&
                   Breeding.Offspring.PausedByFollowing(nview.GetZDO()) &&
                   character.GetHealth() >= character.GetMaxHealth();
        }

        // Called only when vanilla went looking for food on the ground and found none. That search already
        // runs on the creature's own interval, only while it is hungry, and never mid-fight.
        public static void TryEatFromChest(MonsterAI monsterAI)
        {
            if (!CanEatFromChests(monsterAI)) return;

            var nview = monsterAI.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return;

            if (FindChest(monsterAI, true, out var chest, out var food, out var foodPrefab))
            {
                Eat(monsterAI, chest, food, foodPrefab);
                return;
            }

            // The other chests are run by other players' games. Only one game at a time may change a chest, so
            // ours takes it over first, and the animal eats once anything the other game still sent is in.
            if (!FindChest(monsterAI, false, out chest, out _, out _)) return;
            ClaimOwnership(chest.GetComponent<ZNetView>());
            Claimed[chest] = Time.time;
            monsterAI.StartCoroutine(EatOnceSettled(monsterAI));
        }

        private static IEnumerator EatOnceSettled(MonsterAI monsterAI)
        {
            yield return new WaitForSeconds(SettleTime);

            var nview = monsterAI.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || !nview.IsOwner() || !CanEatFromChests(monsterAI)) yield break;
            if (monsterAI.IsAlerted() || !monsterAI.GetComponent<Tameable>().IsHungry() ||
                Protection.Protection.IsDowned(monsterAI.GetComponent<Character>()))
                yield break;

            if (FindChest(monsterAI, true, out var chest, out var food, out var foodPrefab))
                Eat(monsterAI, chest, food, foodPrefab);
        }

        // For a creature being tamed in the game of a player without the mod, which won't feed it from a chest.
        public static bool WantsChestFood(MonsterAI monsterAI) =>
            CanEatFromChests(monsterAI) && monsterAI.GetComponent<Tameable>().IsHungry() &&
            (FindChest(monsterAI, true, out _, out _, out _) || FindChest(monsterAI, false, out _, out _, out _));

        private static bool CanEatFromChests(MonsterAI monsterAI)
        {
            if (!monsterAI.TryGetComponent(out Character character) || !monsterAI.TryGetComponent(out Tameable _)) return false;
            if (SkipsFood(monsterAI)) return false;
            return character.IsTamed() ? Plugin.tamesEatFromChests.Value : Plugin.wildEatFromChests.Value;
        }

        // Finds a chest in range with food for this animal: one our game runs, or one that is free to take over.
        private static bool FindChest(MonsterAI monsterAI, bool ours, out Container chest,
            out ItemDrop.ItemData food, out ItemDrop foodPrefab)
        {
            chest = null!;
            food = null!;
            foodPrefab = null!;

            var consumeItems = ConsumeItems(monsterAI);
            if (consumeItems == null || consumeItems.Count == 0) return false;

            var position = monsterAI.transform.position;
            var range = Plugin.chestRange.Value;

            for (var i = Chests.Count - 1; i >= 0; i--)
            {
                var candidate = Chests[i];
                if (candidate == null)
                {
                    Claimed.Remove(candidate!);
                    Chests.RemoveAt(i);
                    continue;
                }

                if (Vector3.Distance(candidate.transform.position, position) > range) continue;
                if (!IsPlayerChest(candidate, out var chestView) || chestView.IsOwner() != ours) continue;
                if (ours ? !Settled(candidate) : !CanTakeOver(candidate, chestView)) continue;

                // Another game may have just changed what's inside.
                CheckForChanges(candidate);

                var inventory = GetInventory(candidate);
                if (inventory == null || !FindFood(inventory, consumeItems, out food, out foodPrefab)) continue;

                chest = candidate;
                return true;
            }

            return false;
        }

        private static bool Settled(Container chest) =>
            !Claimed.TryGetValue(chest, out var since) || Time.time - since >= SettleTime - 0.1f;

        // Never from a player who has it open.
        private static bool CanTakeOver(Container chest, ZNetView chestView) =>
            chestView.GetZDO().GetInt(ZDOVars.s_inUse) == 0 && Protection.Protection.CanHold(chest.transform.position);

        private static void Eat(MonsterAI monsterAI, Container chest, ItemDrop.ItemData food, ItemDrop foodPrefab)
        {
            GetInventory(chest).RemoveItem(food, 1);
            Animator(monsterAI)?.SetTrigger("consume");
            if (monsterAI.TryGetComponent(out Humanoid humanoid))
                ConsumeEffects(humanoid)?.Create(monsterAI.transform.position, Quaternion.identity);
            OnConsumedItem(monsterAI)?.Invoke(foodPrefab);
        }

        // Only chests a player built: dungeon and other world loot chests have no creator.
        private static bool IsPlayerChest(Container chest, out ZNetView chestView)
        {
            chestView = chest.GetComponent<ZNetView>();
            return chestView != null && chestView.IsValid() && chestView.GetZDO().GetLong(ZDOVars.s_creator, 0L) != 0L;
        }

        private static bool FindFood(Inventory inventory, List<ItemDrop> consumeItems,
            out ItemDrop.ItemData food, out ItemDrop foodPrefab)
        {
            food = null!;
            foodPrefab = null!;

            foreach (var item in inventory.GetAllItems())
            {
                var prefab = Match(item, consumeItems);
                if (prefab == null)
                {
                    if (Plugin.chestRequireOnlyFood.Value) return false;
                    continue;
                }

                if (food == null)
                {
                    food = item;
                    foodPrefab = prefab;
                    if (!Plugin.chestRequireOnlyFood.Value) return true;
                }
            }

            return food != null;
        }

        private static ItemDrop? Match(ItemDrop.ItemData item, List<ItemDrop> consumeItems)
        {
            foreach (var consumeItem in consumeItems)
            {
                if (consumeItem.m_itemData.m_shared.m_name == item.m_shared.m_name) return consumeItem;
            }
            return null;
        }
    }
}
