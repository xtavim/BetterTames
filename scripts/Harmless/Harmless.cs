using UnityEngine;

namespace BetterTames.Scripts.Harmless
{
    // Keeps tames from damaging what players built: buildings, vehicles and crops. They never go for those on
    // purpose, but their attacks hurt whatever is in the way, and a boat hurts itself on a tame it moves into.
    public static class Harmless
    {
        public static bool BlocksHit(Component target, HitData hit)
        {
            if (Plugin.tamesDamageBuildings.Value || !IsPlayerBuilt(target)) return false;

            var attacker = hit.GetAttacker();
            return attacker != null && attacker.IsTamed();
        }

        // The other things that take damage from collisions are falling trees and rocks, which aren't a WearNTear.
        public static bool BlocksCollision(ImpactEffect vehicle, GameObject other)
        {
            if (Plugin.tamesDamageBuildings.Value || other == null) return false;
            if (!other.TryGetComponent(out Character character) || !character.IsTamed()) return false;
            return vehicle.TryGetComponent(out WearNTear _);
        }

        // Ruins, dungeons and enemy camps are made of the same pieces, but nobody is saved as their creator.
        private static bool IsPlayerBuilt(Component target)
        {
            return target.TryGetComponent(out ZNetView nview) && nview.IsValid() &&
                   nview.GetZDO().GetLong(ZDOVars.s_creator, 0L) != 0L;
        }
    }
}
