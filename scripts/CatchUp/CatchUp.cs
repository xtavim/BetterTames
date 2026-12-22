using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.CatchUp
{
    public static class CatchUp
    {
        private static readonly AccessTools.FieldRef<Tameable, ZNetView> TameView =
            AccessTools.FieldRefAccess<Tameable, ZNetView>("m_nview");

        private static readonly AccessTools.FieldRef<Character, Rigidbody> CharacterBody =
            AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");

        private static readonly Func<Player, bool> TakeInput =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));

        private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> AllZDOs =
            AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

        private static readonly AccessTools.FieldRef<BaseAI, Pathfinding.AgentType> PathAgent =
            AccessTools.FieldRefAccess<BaseAI, Pathfinding.AgentType>("m_pathAgentType");

        private static readonly Action<ZNetView> ClaimOwnership =
            AccessTools.MethodDelegate<Action<ZNetView>>(AccessTools.Method(typeof(ZNetView), "ClaimOwnership"));

        private static readonly AccessTools.FieldRef<Game, bool> RespawnAfterDeath =
            AccessTools.FieldRefAccess<Game, bool>("m_respawnAfterDeath");

        private static readonly Func<ZDOMan, Vector3, long, bool> IsInPeerActiveArea =
            AccessTools.MethodDelegate<Func<ZDOMan, Vector3, long, bool>>(AccessTools.Method(typeof(ZDOMan), "IsInPeerActiveArea"));

        private const string RecallRpc = "BetterTames_Recall";
        private const float CheckInterval = 2f;

        // How far from the player a tame lands, on top of its own size. The most stays well under the shortest
        // Teleport Distance, or it would be sent again right away.
        private const float SpotDistance = 5f;
        private const float SpotSpacing = 1.5f;
        private const float MaxSpotDistance = 14f;

        private static float lastCheck;

        public static void Tick()
        {
            var localPlayer = Player.m_localPlayer;
            if (localPlayer == null) return;

            Trail.Record(localPlayer);
            if (TakeInput(localPlayer) && Plugin.teleportFollowersKey.Value.IsDown())
                TeleportFollowers(localPlayer);

            // The setting is only about teleporting on its own, the key always works.
            if (!Plugin.catchUpTeleport.Value || Time.time - lastCheck < CheckInterval) return;
            lastCheck = Time.time;

            // Only our own followers: another player's tames are swept by their own game, so two
            // clients never move the same creature.
            var moved = 0;
            foreach (var character in FollowersOf(localPlayer.GetPlayerName()))
            {
                var distance = Vector3.Distance(character.transform.position, localPlayer.transform.position);
                if (distance > Plugin.catchUpDistance.Value && !Commands.AttackOrders.IsBusy(character, distance) &&
                    CanReach(character, localPlayer))
                    MoveTo(character, localPlayer, moved++);
            }
        }

        public static void OnRespawn(Player player)
        {
            if (!Plugin.catchUpTeleport.Value) return;
            var name = player.GetPlayerName();
            if (name.Length == 0) return;

            // Those steps lead to where the player died.
            Trail.Clear();

            // Following tames whose zone unloaded (you can respawn far from where you died) have no
            // live Character to move, so they are reached directly through their ZDO instead. Anything
            // still loaded is moved through its Character below, which is the smoother of the two paths.
            var handled = new HashSet<ZDOID>();
            foreach (var character in FollowersOf(name))
            {
                MoveTo(character, player, 0);
                var nview = TameView(character.GetComponent<Tameable>());
                handled.Add(nview.GetZDO().m_uid);
            }

            foreach (var zdo in AllZDOs(ZDOMan.instance).Values)
            {
                if (handled.Contains(zdo.m_uid)) continue;
                if (!zdo.IsOwner() || !zdo.GetBool(ZDOVars.s_tamed)) continue;
                if (zdo.GetString(ZDOVars.s_follow) != name) continue;

                zdo.SetPosition(player.transform.position + RandomOffset());
            }

            // Followers no game is running, like ones left behind before the world was last loaded, are only up to
            // date on the server. Not on login, or every one of them would turn up each time the player joins.
            if (RespawnAfterDeath(Game.instance))
                ZRoutedRpc.instance.InvokeRoutedRPC(RecallRpc, name, player.transform.position);
        }

        public static void OnWorldStart() => ZRoutedRpc.instance.Register<string, Vector3>(RecallRpc, Recall);

        // Runs on the server, or in the game of the player hosting.
        private static void Recall(long sender, string name, Vector3 position)
        {
            if (!ZNet.instance.IsServer() || name.Length == 0) return;

            foreach (var zdo in AllZDOs(ZDOMan.instance).Values)
            {
                if (!zdo.GetBool(ZDOVars.s_tamed) || zdo.GetString(ZDOVars.s_follow) != name) continue;

                // The sender moved their own already, and one near another player is still being run by them.
                var owner = zdo.GetOwner();
                if (owner == sender || (owner != 0L && IsInPeerActiveArea(ZDOMan.instance, zdo.GetPosition(), owner))) continue;

                // Only a move by the owner is sent on to the other players.
                zdo.SetOwner(ZDOMan.GetSessionID());
                zdo.SetPosition(position + RandomOffset());
                zdo.SetOwner(sender);
            }
        }

        private static void TeleportFollowers(Player player)
        {
            var count = 0;
            foreach (var character in FollowersOf(player.GetPlayerName()))
            {
                if (!CanReach(character, player)) continue;
                MoveTo(character, player, count);
                count++;
            }

            var text = count == 0
                ? "No tames following you nearby"
                : $"{count} {(count == 1 ? "tame" : "tames")} teleported to you";
            player.Message(MessageHud.MessageType.Center, text);
        }

        // The game gives a blank name for a player whose character is being removed, as happens after dying. A tame
        // that follows nobody has a blank leader too, so without the check every one of them would count.
        public static IEnumerable<Character> FollowersOf(string playerName)
        {
            if (playerName.Length == 0) yield break;

            foreach (var character in Character.GetAllCharacters())
            {
                if (!character.IsTamed() || !character.TryGetComponent(out Tameable tameable)) continue;

                var nview = TameView(tameable);
                if (nview == null || !nview.IsValid()) continue;
                if (nview.GetZDO().GetString(ZDOVars.s_follow) != playerName) continue;

                yield return character;
            }
        }

        // Dungeon interiors sit 5000m above their entrance, so the distance check is what carries a
        // following tame through the door. Big tames are kept on their own side when that's turned off.
        private static bool CanReach(Character character, Player player)
        {
            if (Plugin.bigTamesEnterDungeons.Value) return true;
            if (!IsBig(character)) return true;
            return Character.InInterior(character.transform.position) == Character.InInterior(player.transform.position);
        }

        private static bool IsBig(Character character)
        {
            var ai = character.GetBaseAI();
            if (ai == null) return false;

            switch (PathAgent(ai))
            {
                case Pathfinding.AgentType.Humanoid:
                case Pathfinding.AgentType.HumanoidNoSwim:
                case Pathfinding.AgentType.HumanoidAvoidWater:
                    return false;
                default:
                    return true;
            }
        }

        // Lands the tame on the way the player came, clear of them and further back the bigger it is. Several at
        // once are spread out along it. With nowhere to pick from, like just after a portal, it lands next to them.
        // Around a boat it lands in the water.
        private static void MoveTo(Character character, Player player, int index)
        {
            if (ShipSide.TryGetSpot(player, character, index, out var water))
            {
                Place(character, water);
                return;
            }

            var distance = Mathf.Min(SpotDistance + character.GetRadius() + index * SpotSpacing, MaxSpotDistance);
            if (Trail.TryGetSpot(player, distance, out var spot)) Place(character, spot + RandomOffset(0.5f));
            else MoveTo(character, player.transform.position);
        }

        public static void MoveTo(Character character, Vector3 target) => Place(character, target + RandomOffset());

        private static void Place(Character character, Vector3 position)
        {
            Commands.AttackOrders.End(character);

            // A tame near another player can still be run by them, and only its owner's move sticks.
            var nview = character.GetComponent<ZNetView>();
            if (nview != null && nview.IsValid())
            {
                ClaimOwnership(nview);

                // The game puts a creature it has just started running back at its saved position, so that has to
                // move too. After a portal it is also all that's left once the tame's area unloads.
                nview.GetZDO().SetPosition(position);
            }

            character.transform.position = position;
            var body = CharacterBody(character);
            if (body != null) body.position = position;
        }

        private static Vector3 RandomOffset(float radius = 2f)
        {
            var offset = UnityEngine.Random.insideUnitCircle * radius;
            return new Vector3(offset.x, 0f, offset.y);
        }
    }
}
