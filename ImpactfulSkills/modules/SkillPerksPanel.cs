using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// A panel beside the skills window with the perks of the highlighted skill: the one last pointed at with the mouse,
    /// or selected with a gamepad. It lists what SkillPerks has enabled for that skill and the level each perk unlocks
    /// at, with the ones not reached yet greyed out. A skill without perks has no panel, and each player can turn it
    /// off with ShowSkillPerksPanel.
    /// </summary>
    internal static class SkillPerksPanel
    {
        private const float Width = 420f;
        private const float GapToFrame = 24f;
        private const float HeaderHeight = 60f;
        private const float Margin = 18f;
        private const float TextPadding = 10f;
        // As dark as the two layers behind the rows of the skills window.
        private static readonly Color InsetColor = new Color(0f, 0f, 0f, 0.79f);

        private static GameObject panel;
        private static Image icon;
        private static TextMeshProUGUI title;
        private static TextMeshProUGUI levelText;
        private static TextMeshProUGUI perksText;

        private class SkillRow : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            public Skills.Skill Skill;

            public void OnPointerEnter(PointerEventData eventData) { Show(Skill); }

            // The window also selects its first row by itself shortly after opening, which must not replace the row the
            // mouse is already on.
            public void OnSelect(BaseEventData eventData) {
                if (ZInput.IsGamepadActive()) { Show(Skill); }
            }
        }

        [HarmonyPatch(typeof(SkillsDialog), nameof(SkillsDialog.Setup))]
        private static class ShowPerksBesideSkills
        {
            private static void Postfix(SkillsDialog __instance, Player player) {
                // Auga replaces the skills window and leaves this one without rows.
                if (__instance.m_elements.Count == 0) { return; }
                // A throw here would stop the skills window from opening properly.
                try {
                    if (panel == null && !TryCreate(__instance)) { return; }
                    // The list the rows were just made from, still without the skills DisabledSkills hides.
                    List<Skills.Skill> skills = player.GetSkills().GetSkillList();
                    for (int i = 0; i < skills.Count && i < __instance.m_elements.Count; i++) {
                        GameObject element = __instance.m_elements[i];
                        if (!element.TryGetComponent(out SkillRow row)) { row = element.AddComponent<SkillRow>(); }
                        row.Skill = skills[i];
                    }
                    Show(skills.Count > 0 ? skills[0] : null);
                } catch (Exception ex) {
                    Logger.LogWarning($"Unable to show the skill perks panel: {ex.Message}");
                }
            }
        }

        private static void Show(Skills.Skill skill) {
            if (panel == null) { return; }
            if (!ValConfig.ShowSkillPerksPanel.Value) {
                panel.SetActive(false);
                return;
            }
            Player player = Player.m_localPlayer;
            List<SkillPerks.Perk> perks = skill?.m_info == null || player == null ? new List<SkillPerks.Perk>() : SkillPerks.EnabledFor(skill.m_info.m_skill);
            panel.SetActive(perks.Count > 0);
            if (perks.Count == 0) { return; }

            float level = player.GetSkillLevel(skill.m_info.m_skill);
            icon.sprite = skill.m_info.m_icon;
            title.text = LocalizationManager.Instance.TryTranslate(ConsoleSkillNames.NameToken(skill.m_info.m_skill));
            levelText.text = SkillPerks.LevelText(level);
            perksText.text = PerkLines(perks, level);

            // As tall as its text, up to the height of the skills window, past which the text shrinks to fit.
            RectTransform rect = (RectTransform)panel.transform;
            float chrome = HeaderHeight + Margin + TextPadding * 2f;
            float textWidth = Width - (Margin + TextPadding) * 2f;
            float textHeight = perksText.GetPreferredValues(perksText.text, textWidth, float.PositiveInfinity).y;
            float frameHeight = ((RectTransform)rect.parent).rect.height;
            rect.sizeDelta = new Vector2(Width, Mathf.Min(frameHeight, Mathf.Ceil(textHeight) + chrome));
        }

        private static string PerkLines(List<SkillPerks.Perk> perks, float level) {
            StringBuilder sb = new StringBuilder();
            foreach (SkillPerks.Perk perk in perks) {
                if (sb.Length > 0) { sb.Append("\n<size=50%>\n</size>"); }
                string name = LocalizationManager.Instance.TryTranslate(perk.Name);
                string description = LocalizationManager.Instance.TryTranslate(perk.Description);
                if (perk.Reached(level)) {
                    sb.Append("<color=yellow>").Append(name).Append("</color>  <size=85%><color=orange>").Append(SkillPerks.LevelText(perk.UnlockLevel)).Append("</color></size>\n").Append(description);
                } else {
                    sb.Append("<color=").Append(SkillPerks.LockedColor).Append('>').Append(name).Append("  <size=85%>(").Append(perk.UnlocksAtText).Append(")</size>\n").Append(description).Append("</color>");
                }
            }
            return sb.ToString();
        }

        private static bool TryCreate(SkillsDialog dialog) {
            Transform frame = dialog.transform.Find("SkillsFrame");
            Transform background = frame != null ? frame.Find("bkg") : null;
            Image inset = frame != null ? frame.Find("Skills")?.GetComponent<Image>() : null;
            TMP_Text frameTitle = frame != null ? frame.Find("topic")?.GetComponent<TMP_Text>() : null;
            TMP_Text rowLevel = Utils.FindChild(dialog.m_elementPrefab.transform, "leveltext")?.GetComponent<TMP_Text>();
            if (background == null || inset == null || frameTitle == null || rowLevel == null) {
                Logger.LogWarning("Skill perks panel: the skills window does not have the expected layout.");
                return false;
            }

            RectTransform root = CreateRect("ImpactfulSkills_SkillPerks", frame);
            root.anchorMin = root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(GapToFrame, 0f);
            panel = root.gameObject;
            UnityEngine.Object.Instantiate(background.gameObject, root, false).name = "bkg";

            Image iconBackground = CreateRect("icon_bkg", root).gameObject.AddComponent<Image>();
            iconBackground.color = InsetColor;
            Place(iconBackground.rectTransform, Margin, 12f, 40f);
            icon = CreateRect("icon", root).gameObject.AddComponent<Image>();
            Place(icon.rectTransform, Margin, 12f, 40f);

            title = CreateText("title", root, frameTitle, TextAlignmentOptions.Left, 18f, 28f);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Place(title.rectTransform, Margin + 50f, 12f, 220f);

            levelText = CreateText("level", root, rowLevel, TextAlignmentOptions.Right, 12f, 18f);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;
            Place(levelText.rectTransform, Width - Margin - 100f, 12f, 100f);

            RectTransform body = CreateRect("perks", root);
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(Margin, Margin);
            body.offsetMax = new Vector2(-Margin, -HeaderHeight);
            Image bodyImage = body.gameObject.AddComponent<Image>();
            bodyImage.sprite = inset.sprite;
            bodyImage.type = inset.type;
            bodyImage.color = InsetColor;

            perksText = CreateText("text", body, rowLevel, TextAlignmentOptions.TopLeft, 9f, 16f);
            perksText.rectTransform.anchorMin = Vector2.zero;
            perksText.rectTransform.anchorMax = Vector2.one;
            perksText.rectTransform.offsetMin = Vector2.one * TextPadding;
            perksText.rectTransform.offsetMax = Vector2.one * -TextPadding;
            return true;
        }

        // From the panel's top left corner, 40 tall like everything in the header.
        private static void Place(RectTransform rect, float left, float top, float width) {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, 40f);
        }

        private static RectTransform CreateRect(string name, Transform parent) {
            GameObject created = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_Text style, TextAlignmentOptions alignment, float minSize, float maxSize) {
            TextMeshProUGUI text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = style.font;
            text.fontSharedMaterial = style.fontSharedMaterial;
            text.color = style.color;
            text.alignment = alignment;
            text.enableAutoSizing = true;
            text.fontSizeMin = minSize;
            text.fontSizeMax = maxSize;
            text.raycastTarget = false;
            return text;
        }
    }
}
