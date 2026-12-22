using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Protection
{
    // The server, or the player hosting, has the saved data of every tame in the world, also of the ones it
    // isn't running. It uses that to shield tames no game with the mod has been near: all of them when the
    // world loads, and later any that is tamed or born in the game of a player without the mod.
    public static class ServerShield
    {
        private const float Interval = 0.5f;

        // How long to hold a tame before changing it, so updates its last game had already sent are in.
        private const float HoldTime = 1f;

        private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> AllZDOs =
            AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

        private static readonly HashSet<ZDOID> Pending = new();
        private static readonly Dictionary<ZDOID, Hold> Held = new();
        private static readonly Dictionary<int, bool> PetPrefabs = new();
        private static readonly List<ZDOID> Work = new();

        private static bool scanNeeded;
        private static float lastTick;

        private struct Hold
        {
            public long LastOwner;
            public float Since;
        }

        public static void OnWorldStart()
        {
            Pending.Clear();
            Held.Clear();
            PetPrefabs.Clear();
            scanNeeded = true;
        }

        public static void Rescan() => scanNeeded = true;

        // Another player's game sent us new data for this creature.
        public static void OnReceived(ZDO zdo)
        {
            if (ZNet.instance != null && ZNet.instance.IsServer() && NeedsChange(zdo)) Pending.Add(zdo.m_uid);
        }

        public static void Tick()
        {
            if (ZNet.instance == null || ZNetScene.instance == null || !ZNet.instance.IsServer()) return;
            if (Time.time - lastTick < Interval) return;
            lastTick = Time.time;

            if (scanNeeded)
            {
                scanNeeded = false;
                foreach (var zdo in AllZDOs(ZDOMan.instance).Values)
                {
                    if (NeedsChange(zdo)) Pending.Add(zdo.m_uid);
                }
            }

            Process(Time.time);
        }

        private static void Process(float now)
        {
            if (Pending.Count == 0) return;
            Work.Clear();
            Work.AddRange(Pending);

            foreach (var id in Work)
            {
                var zdo = ZDOMan.instance.GetZDO(id);
                if (zdo == null || !NeedsChange(zdo))
                {
                    Release(zdo, id);
                    continue;
                }

                var owner = zdo.GetOwner();
                if (owner == 0L)
                {
                    Change(zdo);
                    Release(zdo, id);
                }
                else if (owner == ZDOMan.GetSessionID())
                {
                    if (Held.TryGetValue(id, out var hold) && now - hold.Since < HoldTime) continue;
                    Change(zdo);
                    Release(zdo, id);
                }
                // A player with the mod does it in their own game.
                else if (!HasMod(owner))
                {
                    // Data is only taken over from the game that owns the creature, so own it for a moment.
                    Held[id] = new Hold { LastOwner = owner, Since = now };
                    zdo.SetOwner(ZDOMan.GetSessionID());
                }
            }
        }

        private static void Change(ZDO zdo)
        {
            if (Shield.IsUp(zdo)) Shield.Lower(zdo);
            else Shield.Raise(zdo, zdo.GetFloat(ZDOVars.s_health, MaxHealth(zdo)));
        }

        private static void Release(ZDO? zdo, ZDOID id)
        {
            Pending.Remove(id);
            if (!Held.TryGetValue(id, out var hold)) return;
            Held.Remove(id);

            if (zdo != null && zdo.GetOwner() == ZDOMan.GetSessionID() && ZNet.instance.GetPeer(hold.LastOwner) != null)
                zdo.SetOwner(hold.LastOwner);
        }

        private static bool NeedsChange(ZDO zdo)
        {
            if (!zdo.GetBool(ZDOVars.s_tamed) || !IsPet(zdo.GetPrefab())) return false;
            if (zdo.GetFloat(ZDOVars.s_health, 1f) <= 0f) return false;
            return Shield.IsUp(zdo) != Protection.IsProtected(zdo);
        }

        // The same animals Shield.Wanted picks, told from the prefab since there is no creature to look at here.
        private static bool IsPet(int prefabHash)
        {
            if (PetPrefabs.TryGetValue(prefabHash, out var pet)) return pet;
            if (ZNetScene.instance == null) return false;

            var prefab = ZNetScene.instance.GetPrefab(prefabHash);
            pet = prefab != null && Protection.CanProtect(prefab.transform) &&
                  prefab.TryGetComponent(out Tameable tameable) && tameable.m_unsummonDistance <= 0f;
            PetPrefabs[prefabHash] = pet;
            return pet;
        }

        private static float MaxHealth(ZDO zdo)
        {
            if (zdo.GetFloat(ZDOVars.s_maxHealth, out var max)) return max;
            return ZNetScene.instance.GetPrefab(zdo.GetPrefab()).GetComponent<Character>().m_health;
        }

        private static bool HasMod(long peerId)
        {
            var peer = ZNet.instance.GetPeer(peerId);
            var character = peer == null ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
            return character != null && Ownership.Ownership.HasMod(character);
        }
    }
}
