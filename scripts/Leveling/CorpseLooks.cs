using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Leveling
{
    // A dead creature is swapped for a separate body, which the game makes in the normal size and without our
    // colors. The size and color it died with are saved on the body, so it looks right for other players as well.
    public static class CorpseLooks
    {
        private static readonly int SizeKey = "BetterTames_CorpseSize".GetStableHashCode();
        private static readonly int ColorKey = "BetterTames_CorpseColor".GetStableHashCode();

        private static readonly AccessTools.FieldRef<Ragdoll, ZNetView> NView =
            AccessTools.FieldRefAccess<Ragdoll, ZNetView>("m_nview");

        private static readonly ConditionalWeakTable<Ragdoll, object> Sizes = new();

        // The creature whose OnDeath is running, which is what makes the body.
        private static Character? dying;

        public static void BeginDeath(Character character) => dying = character;

        public static void EndDeath() => dying = null;

        // Runs before a new body is told whose it is. One made by another player's game knows already.
        public static void OnAwake(Ragdoll corpse)
        {
            Sizes.Add(corpse, corpse.transform.localScale);
            Dress(corpse);
        }

        public static void OnSetup(Ragdoll corpse)
        {
            var zdo = NView(corpse).GetZDO();
            if (dying == null || zdo == null || dying.IsPlayer() || dying.GetLevel() <= 1) return;
            var effects = dying.GetComponentInChildren<LevelEffects>();
            if (effects == null) return;

            // The game does change the size of a few bodies itself.
            if (Sizes.TryGetValue(corpse, out var size) && corpse.transform.localScale == (Vector3)size)
                zdo.Set(SizeKey, StarLooks.Growth(effects));

            if (StarLooks.ColorOf(effects, dying.GetLevel() - 1) is { } color)
                zdo.Set(ColorKey, new Vector3(color.r, color.g, color.b));

            Dress(corpse);
        }

        private static void Dress(Ragdoll corpse)
        {
            var zdo = NView(corpse).GetZDO();
            if (zdo == null) return;

            var growth = zdo.GetFloat(SizeKey, 1f);
            if (growth != 1f && Sizes.TryGetValue(corpse, out var size)) corpse.transform.localScale = (Vector3)size * growth;

            var color = zdo.GetVec3(ColorKey, -Vector3.one);
            if (color.x < 0f) return;
            var stars = zdo.GetInt(ZDOVars.s_level, 1) - 1;
            StarLooks.Tint(corpse.m_mainModel, corpse, $"{Utils.GetPrefabName(corpse.gameObject)}{stars}{color}", new Color(color.x, color.y, color.z));
        }
    }
}
