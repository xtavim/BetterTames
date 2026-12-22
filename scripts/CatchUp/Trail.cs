using System.Collections.Generic;
using UnityEngine;

namespace BetterTames.Scripts.CatchUp
{
    // The last steps our player took. A tame that is brought to them lands on one of these: it is ground that can
    // be stood on and reached, also in a dungeon, on a slope or on a bridge, and the player has just left it.
    public static class Trail
    {
        private const float StepLength = 1f;
        private const int MaxSteps = 40;

        // More than this between two steps isn't walking but a teleport or a long fall.
        private const float MaxGap = 15f;

        // Steps closer than this are no better than landing right next to the player.
        private const float MinDistance = 2f;

        private const float MinSpeed = 1f;

        // Oldest first.
        private static readonly List<Vector3> Steps = new();

        public static void Clear() => Steps.Clear();

        public static void Record(Player player)
        {
            // A ship moves away from under its trail, which leaves it over open water.
            if (player.IsTeleporting() || player.IsAttachedToShip() || player.GetStandingOnShip() != null)
            {
                Steps.Clear();
                return;
            }

            var position = player.transform.position;
            if (Steps.Count > 0)
            {
                var moved = Vector3.Distance(Steps[Steps.Count - 1], position);
                if (moved > MaxGap) Steps.Clear();
                else if (moved < StepLength) return;
            }

            // Not in mid-air.
            if (!player.IsOnGround() && !player.IsSwimming() && !player.IsRiding()) return;

            if (Steps.Count == MaxSteps) Steps.RemoveAt(0);
            Steps.Add(position);
        }

        // The latest step at least this far from the player, or the furthest there is.
        public static bool TryGetSpot(Player player, float distance, out Vector3 spot)
        {
            spot = Vector3.zero;
            var position = player.transform.position;
            var velocity = player.GetVelocity();
            velocity.y = 0f;
            var moving = velocity.magnitude > MinSpeed;

            var furthest = 0f;
            for (var i = Steps.Count - 1; i >= 0; i--)
            {
                var offset = Steps[i] - position;

                // After turning around, the old steps are ahead.
                if (moving && Vector3.Dot(offset, velocity) > 0f) continue;

                if (offset.magnitude <= furthest) continue;
                furthest = offset.magnitude;
                spot = Steps[i];
                if (furthest >= distance) break;
            }

            return furthest >= MinDistance;
        }
    }
}
