using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Leveling
{
    // The game has a look for 1 and 2 stars, and leaves anything above that looking like it has none. This puts the
    // colors from the Star Colors setting on top of the game's look.
    public static class StarLooks
    {
        // Gold, red, purple, blue, green, cyan, pink, white, orange and black.
        public const string DefaultColors =
            "1:vanilla 2:vanilla 3:#F0B038 4:#FF4740 5:#9850FF 6:#3F7BFF 7:#4CD94C 8:#3FE0E0 9:#FF6EC0 10:#FFFFFF 11:#FF7A1F 12:#2A2A2A";

        // Leaves the game's look as it is.
        private const string Vanilla = "vanilla";

        private const int GameStars = 2;
        private const float GrowthPerStar = 0.1f;

        // The color is multiplied with the fur, which is mostly dark. This makes up for it.
        private const float Brightness = 1.6f;

        private static readonly AccessTools.FieldRef<LevelEffects, Character> Wearer =
            AccessTools.FieldRefAccess<LevelEffects, Character>("m_character");

        private static readonly SortedDictionary<int, Color?> Colors = new();

        // Shared by all creatures of the same kind and stars, like the game does, and what each was made from.
        private static readonly Dictionary<string, Material> Materials = new();
        private static readonly Dictionary<Material, Material> Originals = new();

        // The size of each creature before its stars change it.
        private static readonly ConditionalWeakTable<LevelEffects, object> Sizes = new();

        // Many creatures, like lox and most young ones, have no looks for stars in the game at all.
        public static void AddTo(Character character)
        {
            if (character.IsPlayer()) return;
            var effects = character.GetComponentInChildren<LevelEffects>(true);
            if (effects == null)
            {
                var visual = character.transform.Find("Visual");
                if (visual == null) return;

                effects = visual.gameObject.AddComponent<LevelEffects>();
                Wearer(effects) = character;
            }
            Sizes.Add(effects, effects.transform.localScale);
        }

        // How many times bigger its stars have made a creature.
        public static float Growth(LevelEffects effects) =>
            Sizes.TryGetValue(effects, out var size) ? effects.transform.localScale.x / ((Vector3)size).x : 1f;

        public static void LoadColors()
        {
            Colors.Clear();
            Materials.Clear();

            // Spaces separate the colors, so one next to a colon has to go first.
            var list = Regex.Replace(Plugin.starColors.Value, @"\s*:\s*", ":");
            foreach (var entry in list.Split(new[] { ' ', '\t', '\n', '\r', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryParse(entry, out var stars, out var color)) Colors[stars] = color;
                else Plugin.Logger.LogWarning($"Star Colors: can't read \"{entry}\". It should look like 3:#F0B038 or 3:vanilla");
            }

            RefreshAll();
        }

        public static void RefreshAll()
        {
            foreach (var character in Character.GetAllCharacters())
            {
                if (character.GetLevel() <= 1) continue;
                var effects = character.GetComponentInChildren<LevelEffects>();
                if (effects != null) effects.SetupLevelVisualization(character.GetLevel());
            }
        }

        private static bool TryParse(string entry, out int stars, out Color? color)
        {
            color = null;
            stars = 0;
            var parts = entry.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out stars) || stars < 1) return false;

            var value = parts[1];
            if (value.Equals(Vanilla, System.StringComparison.OrdinalIgnoreCase)) return true;

            var hex = value.TrimStart('#');
            if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb)) return false;

            color = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
            return true;
        }

        // Stars that aren't listed get the one before them, so the last one goes on forever.
        private static Color? ColorFor(int stars)
        {
            Color? color = null;
            foreach (var entry in Colors)
            {
                if (entry.Key > stars) break;
                color = entry.Value;
            }
            return color;
        }

        // The game puts its own look on first: the one for these stars, or the highest it has. It makes that from
        // what the creature is wearing, which must not be one of ours.
        public static void BeforeLook(LevelEffects effects, ref int level)
        {
            foreach (var part in Parts(effects.m_mainRender, Wearer(effects))) Untint(part);
            level = Mathf.Min(level, effects.m_levelSetups.Count + 1);
        }

        public static void AfterLook(LevelEffects effects)
        {
            var character = Wearer(effects);
            if (character == null) return;

            var stars = character.GetLevel() - 1;
            var gameLooks = effects.m_levelSetups.Count;
            if (stars < 1) return;

            var growth = Plugin.capStarSize.Value ? 0f : GrowthPerStar * Mathf.Max(0, stars - Mathf.Max(GameStars, gameLooks));
            if (gameLooks == 0)
            {
                if (Sizes.TryGetValue(effects, out var size)) effects.transform.localScale = (Vector3)size * (1f + growth);
            }
            else if (growth > 0f)
                effects.transform.localScale = Vector3.one * (effects.m_levelSetups[gameLooks - 1].m_scale + growth);

            if (ColorOf(effects, stars) is { } color)
                Tint(effects.m_mainRender, character, Utils.GetPrefabName(character.gameObject) + stars, color);
        }

        // Nothing when it has the game's own look. A few summons have more of those than the usual 2.
        public static Color? ColorOf(LevelEffects effects, int stars) =>
            stars > GameStars && stars <= effects.m_levelSetups.Count ? null : ColorFor(stars);

        // The game asks this for the corpse, and doesn't know that more stars than it has looks for get the last one.
        public static void OnGetColorChanges(LevelEffects effects, ref float hue, ref float saturation, ref float value)
        {
            var character = Wearer(effects);
            var gameLooks = effects.m_levelSetups.Count;
            if (character == null || gameLooks == 0 || character.GetLevel() - 1 <= gameLooks) return;

            var last = effects.m_levelSetups[gameLooks - 1];
            hue = last.m_hue;
            saturation = last.m_saturation;
            value = last.m_value;
        }

        public static void Tint(Renderer? main, Component wearer, string key, Color color)
        {
            var parts = Parts(main, wearer);
            var body = Body(parts);
            if (body == null) return;

            var tinted = Tinted(body, key, color);
            foreach (var part in parts) Replace(part, body, tinted);
        }

        // The game says which part to color for most creatures with looks. For the rest it's all of them.
        private static Renderer[] Parts(Renderer? main, Component? wearer)
        {
            if (main != null) return new[] { main };
            return wearer != null ? wearer.GetComponentsInChildren<SkinnedMeshRenderer>(true) : new Renderer[0];
        }

        // Without a part from the game it's what the most detailed one is made of, which leaves out saddles and eyes.
        private static Material? Body(Renderer[] parts)
        {
            var part = parts.Length <= 1
                ? parts.FirstOrDefault()
                : parts.OrderByDescending(p => p is SkinnedMeshRenderer skinned && skinned.sharedMesh != null ? skinned.sharedMesh.vertexCount : 0).First();
            return part != null ? part.sharedMaterials.FirstOrDefault() : null;
        }

        private static Material Tinted(Material body, string key, Color color)
        {
            if (Materials.TryGetValue(key, out var material)) return material;

            material = new Material(body);
            material.SetFloat("_Hue", 0f);
            material.SetFloat("_Saturation", 0f);
            material.SetFloat("_Value", 0f);
            material.SetColor("_Color", new Color(color.r * Brightness, color.g * Brightness, color.b * Brightness));
            Materials[key] = material;
            Originals[material] = body;
            return material;
        }

        private static void Replace(Renderer renderer, Material from, Material to)
        {
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
                if (materials[i] == from) materials[i] = to;
            renderer.sharedMaterials = materials;
        }

        private static void Untint(Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            var changed = false;
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !Originals.TryGetValue(materials[i], out var original)) continue;
                materials[i] = original;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = materials;
        }
    }
}
