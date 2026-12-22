using System.Collections.Generic;
using UnityEngine;

namespace BetterTames.Scripts.CatchUp
{
    // While our player is on a boat, tames brought to them land in the water beside it, or behind it when both
    // sides are full. The deck has no room for many, and they would only fall off it again.
    public static class ShipSide
    {
        private const float CellSize = 2.5f;
        private const int Rows = 4;

        // Between the hull and the side of the animal.
        private const float HullGap = 1f;

        // A river bank or a dock is fine to land on, a cliff isn't.
        private const int MaxGroundAboveWater = 3;

        // A tame has to land well inside the Teleport Distance, or it would be sent again right away.
        private const float DistanceMargin = 4f;

        private struct Cell
        {
            public Vector3 Position;
            public float Ground;
            public float FromHull;
        }

        private struct Animal
        {
            public Vector3 Position;
            public float Radius;
        }

        private static readonly List<Cell> Cells = new();
        private static readonly List<Animal> Nearby = new();

        // index counts the tames sent at once, so each gets its own place.
        public static bool TryGetSpot(Player player, Character tame, int index, out Vector3 spot)
        {
            spot = Vector3.zero;

            var ship = Ship.GetLocalShip();
            if (ship == null || !ship.IsPlayerInBoat(player)) return false;

            // The sea around the Ashlands burns.
            if (!tame.m_tolerateFire && WorldGenerator.GetAshlandsOceanGradient(ship.transform.position) > 0f) return false;

            if (index == 0) FindCells(ship, player);
            if (Cells.Count == 0) return false;

            // More tames than places share them.
            var radius = tame.GetRadius();
            var cell = Cells[index % Cells.Count];
            foreach (var candidate in Cells)
            {
                if (candidate.FromHull < radius + HullGap || !IsFree(candidate.Position, radius)) continue;
                cell = candidate;
                break;
            }

            Nearby.Add(new Animal { Position = cell.Position, Radius = radius });
            spot = cell.Position;
            spot.y = Mathf.Max(cell.Ground, spot.y - tame.m_swimDepth);
            return true;
        }

        private static bool IsFree(Vector3 position, float radius)
        {
            foreach (var animal in Nearby)
            {
                if (Utils.DistanceXZ(position, animal.Position) < radius + animal.Radius) return false;
            }
            return true;
        }

        // Every place around the boat a tame can land, the best ones first: closest to the hull, from bow to stern.
        private static void FindCells(Ship ship, Player player)
        {
            Cells.Clear();
            Nearby.Clear();
            foreach (var character in Character.GetAllCharacters())
                Nearby.Add(new Animal { Position = character.transform.position, Radius = character.GetRadius() });

            // The box the game floats the boat with, so any boat has it and it is as big as the hull.
            var hull = ship.m_floatCollider;
            var center = hull.transform.position;
            var halfWidth = hull.size.x / 2f;
            var halfLength = hull.size.z / 2f;

            // Level, however much the boat is rocking.
            var forward = hull.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            var right = new Vector3(forward.z, 0f, -forward.x);

            for (var row = 1; row <= Rows; row++)
            {
                var fromHull = row * CellSize;
                for (var along = halfLength; along >= -halfLength; along -= CellSize)
                {
                    AddCell(player, center + forward * along + right * (halfWidth + fromHull), fromHull);
                    AddCell(player, center + forward * along - right * (halfWidth + fromHull), fromHull);
                }
            }

            for (var row = 1; row <= Rows; row++)
            {
                var fromHull = row * CellSize;
                for (var across = -halfWidth; across <= halfWidth; across += CellSize)
                    AddCell(player, center - forward * (halfLength + fromHull) + right * across, fromHull);
            }
        }

        private static void AddCell(Player player, Vector3 position, float fromHull)
        {
            position.y = ZoneSystem.instance.m_waterLevel;
            if (Vector3.Distance(position, player.transform.position) > Plugin.catchUpDistance.Value - DistanceMargin) return;
            if (!ZoneSystem.instance.GetSolidHeight(position, out var ground, MaxGroundAboveWater)) return;
            Cells.Add(new Cell { Position = position, Ground = ground, FromHull = fromHull });
        }
    }
}
