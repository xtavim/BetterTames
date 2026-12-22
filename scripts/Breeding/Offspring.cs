using UnityEngine;

namespace BetterTames.Scripts.Breeding
{
    public static class Offspring
    {
        // The parent whose Procreate is running. The newborn only exists as a local inside that method, but
        // its one SetLevel call happens while this is set, which is how the newborn is reached.
        private static Character? birthingParent;

        // For Breed While Following. A tame's saved leader is synced to everyone, unlike its AI's follow target,
        // so its owner, its partners' owners and the hover text all agree on it.
        public static bool PausedByFollowing(ZDO zdo) =>
            !Plugin.breedWhileFollowing.Value && zdo.GetString(ZDOVars.s_follow).Length > 0;

        public static bool PausedByFollowing(Procreation procreation) =>
            procreation.TryGetComponent(out ZNetView nview) && nview.IsValid() && PausedByFollowing(nview.GetZDO());

        public static void BeginProcreate(Procreation procreation)
        {
            birthingParent = procreation.GetComponent<Character>();
        }

        public static void EndProcreate()
        {
            birthingParent = null;
        }

        public static void AdjustNewbornLevel(Character character, ref int level)
        {
            if (birthingParent == null || character == birthingParent) return;
            Ownership.Ownership.Inherit(birthingParent, character);
            birthingParent = null;

            level = RollForStar(level);
        }

        // An egg keeps its level as its quality, and what hatches from it gets that level.
        public static void LayEgg(ItemDrop egg, int level) => egg.SetQuality(RollForStar(level));

        private static int RollForStar(int level) =>
            level < Leveling.Leveling.MaxLevel && Random.Range(0f, 100f) < Plugin.offspringStarChance.Value ? level + 1 : level;
    }
}
