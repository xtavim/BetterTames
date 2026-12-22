using System.Collections;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterTames.Scripts.Leveling
{
    // The game draws 1 or 2 stars next to the health bar, and none for more. This shows one star and the number
    // instead, for every creature, so any amount of stars reads the same way.
    public static class StarIcons
    {
        private const string LabelName = "BetterTames_Stars";

        // HudData is a nested game type, so it's reached through reflection rather than named in a signature.
        private static readonly System.Type HudData = AccessTools.Inner(typeof(EnemyHud), "HudData");
        private static readonly FieldInfo Huds = AccessTools.Field(typeof(EnemyHud), "m_huds");
        private static readonly FieldInfo Gui = AccessTools.Field(HudData, "m_gui");
        private static readonly FieldInfo Name = AccessTools.Field(HudData, "m_name");
        private static readonly FieldInfo OneStar = AccessTools.Field(HudData, "m_level2");
        private static readonly FieldInfo TwoStars = AccessTools.Field(HudData, "m_level3");

        public static void Update(EnemyHud enemyHud)
        {
            if (Huds.GetValue(enemyHud) is not IDictionary huds) return;

            foreach (DictionaryEntry entry in huds)
            {
                if (entry.Key is not Character character || character == null) continue;
                if (Gui.GetValue(entry.Value) is not GameObject gui || gui == null || !gui.activeSelf) continue;

                var stars = character.GetLevel() - 1;
                if (stars < 1) continue;

                var label = gui.transform.Find(LabelName);
                if (label == null) label = AddLabel(gui.transform, entry.Value);
                if (label == null) continue;

                var number = label.GetComponentInChildren<TMP_Text>();
                var text = stars.ToString();
                if (number.text != text) number.text = text;
            }
        }

        // A copy of the game's single star with a number after it. The game skips its own icons once they are
        // unset here. Bosses have none to copy, and stay as they are.
        private static Transform? AddLabel(Transform gui, object hud)
        {
            if (OneStar.GetValue(hud) is not RectTransform oneStar || oneStar == null || oneStar.childCount == 0) return null;
            if (Name.GetValue(hud) is not TMP_Text name || name == null) return null;

            var label = Object.Instantiate(oneStar.gameObject, gui).transform;
            label.name = LabelName;
            label.gameObject.SetActive(true);

            var number = Object.Instantiate(name.gameObject, label).GetComponent<TMP_Text>();
            number.enableAutoSizing = false;
            number.fontSize = 14f;
            number.alignment = TextAlignmentOptions.Left;
            var rect = number.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(60f, 20f);
            rect.localPosition = label.GetChild(0).localPosition + new Vector3(10f, 0f, 0f);

            oneStar.gameObject.SetActive(false);
            OneStar.SetValue(hud, null);
            if (TwoStars.GetValue(hud) is RectTransform twoStars && twoStars != null) twoStars.gameObject.SetActive(false);
            TwoStars.SetValue(hud, null);
            return label;
        }
    }
}
