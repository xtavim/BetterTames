using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Commands
{
    // Sends the tames that follow a player after the creature they are looking at. A tame on its own looks for the
    // nearest enemy every 2 seconds and drops one that is far from its leader, so an order has to hold its target
    // until it is over: when the target is dead, the tame gives up on reaching it, or it is told something else.
    public static class AttackOrders
    {
        private const string AttackRpc = "BetterTames_Attack";

        // How far from its leader a tame goes. Creatures can be looked at from up to 50m.
        private const float Leash = 60f;

        private static readonly AccessTools.FieldRef<Character, ZNetView> NView =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

        private static readonly AccessTools.FieldRef<MonsterAI, Character?> Target =
            AccessTools.FieldRefAccess<MonsterAI, Character?>("m_targetCreature");

        private static readonly AccessTools.FieldRef<MonsterAI, StaticTarget?> StaticTarget =
            AccessTools.FieldRefAccess<MonsterAI, StaticTarget?>("m_targetStatic");

        private static readonly AccessTools.FieldRef<MonsterAI, Vector3> LastKnownPosition =
            AccessTools.FieldRefAccess<MonsterAI, Vector3>("m_lastKnownTargetPos");

        private static readonly AccessTools.FieldRef<MonsterAI, bool> BeenThere =
            AccessTools.FieldRefAccess<MonsterAI, bool>("m_beenAtLastPos");

        private static readonly AccessTools.FieldRef<MonsterAI, float> SinceSensed =
            AccessTools.FieldRefAccess<MonsterAI, float>("m_timeSinceSensedTargetCreature");

        private static readonly AccessTools.FieldRef<MonsterAI, float> SinceAttacking =
            AccessTools.FieldRefAccess<MonsterAI, float>("m_timeSinceAttacking");

        private static readonly Dictionary<Character, Character> Orders = new();

        public static void Register(Tameable tameable)
        {
            var nview = tameable.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || !tameable.TryGetComponent(out Character character)) return;
            nview.Register<ZDOID>(AttackRpc, (_, id) =>
            {
                var target = ZNetScene.instance.FindInstance(id);
                Follow(character, target != null ? target.GetComponent<Character>() : null);
            });
        }

        // Looking at nothing calls them back.
        public static void Send(Player player)
        {
            var target = player.GetHoverCreature();
            if (target != null && (target.IsPlayer() || target.IsTamed() || target.IsDead() || target.GetFaction() == Character.Faction.Players))
            {
                player.Message(MessageHud.MessageType.Center, $"Tames don't attack {target.GetHoverName()}");
                return;
            }

            var count = 0;
            foreach (var character in CatchUp.CatchUp.FollowersOf(player.GetPlayerName()).ToList())
            {
                if (!character.TryGetComponent(out MonsterAI _) || Protection.Protection.IsDowned(character)) continue;
                if (character.TryGetComponent(out Tameable tameable) && tameable.HaveRider()) continue;
                if (target != null ? Vector3.Distance(character.transform.position, player.transform.position) > Plugin.massCommandRange.Value
                    : !Orders.ContainsKey(character)) continue;

                // Known here too when another player's game runs the tame, so ours doesn't teleport it back to us.
                Remember(character, target);
                NView(character).InvokeRPC(AttackRpc, target != null ? target.GetZDOID() : ZDOID.None);
                count++;
            }

            var tames = $"{count} {(count == 1 ? "tame" : "tames")}";
            player.Message(MessageHud.MessageType.Center,
                target == null ? count == 0 ? "Look at a creature to attack" : $"{tames} called back"
                : count == 0 ? "No tames following you nearby" : $"{tames} attacking {target.GetHoverName()}");
        }

        // Runs in the game that runs the tame.
        private static void Follow(Character character, Character? target)
        {
            if (!NView(character).IsOwner() || !character.IsTamed() || !character.TryGetComponent(out MonsterAI ai)) return;

            Remember(character, target);
            Target(ai) = target;
            StaticTarget(ai) = null;
            SinceSensed(ai) = 0f;
            SinceAttacking(ai) = 0f;
            if (target == null) return;

            LastKnownPosition(ai) = target.transform.position;
            BeenThere(ai) = false;
            ai.Alert();
        }

        private static void Remember(Character character, Character? target)
        {
            foreach (var gone in Orders.Where(order => order.Key == null || order.Value == null).Select(order => order.Key).ToList())
                Orders.Remove(gone);

            if (target == null) Orders.Remove(character);
            else Orders[character] = target;
        }

        public static void End(Character character) => Orders.Remove(character);

        public static bool Has(Character tame, Character target) =>
            Orders.Count > 0 && Orders.TryGetValue(tame, out var ordered) && ordered == target;

        // Busy tames are not teleported to their leader, unless they are left far behind.
        public static bool IsBusy(Character character, float distance) =>
            distance <= Leash && Orders.TryGetValue(character, out var target) && target != null && !target.IsDead();

        public static Character? TargetOf(BaseAI ai) =>
            Orders.Count > 0 && ai.TryGetComponent(out Character character) && Orders.TryGetValue(character, out var target) ? target : null;

        // The game drops a target that is far from the leader, so there is none while it goes over the target.
        public static void BeforeUpdateTarget(MonsterAI ai, out GameObject? leader)
        {
            leader = null;
            if (Orders.Count == 0 || !ai.TryGetComponent(out Character character) || !Orders.TryGetValue(character, out var target)) return;

            var following = ai.GetFollowTarget();
            if (target == null || target.IsDead() || target.IsTamed() || following == null || Protection.Protection.IsDowned(character) ||
                Vector3.Distance(following.transform.position, ai.transform.position) > Leash)
            {
                End(character);
                return;
            }

            leader = following;
            ai.SetFollowTarget(null);
        }

        public static void AfterUpdateTarget(MonsterAI ai, GameObject? leader)
        {
            if (leader == null) return;
            ai.SetFollowTarget(leader);

            // Dead, or out of reach for so long that the tame gave up.
            if (Target(ai) == null && ai.TryGetComponent(out Character character)) End(character);
        }
    }
}
