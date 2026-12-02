using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SkillsTracker
{
    internal sealed class SkillHud : MonoBehaviour
    {
        private const DisplayMode WideProgress = DisplayMode.Absolute | DisplayMode.Total;
        private readonly List<StatusIcon> icons = new List<StatusIcon>();

        internal void Render(Hud hud, Dictionary<Skills.SkillType, Skills.Skill> skills, Tracking tracking,
            DisplayMode mode, int nativeCount, double now)
        {
            int visible = 0;
            int perRow = Mathf.Max(1, hud.m_effectsPerRow);
            float spacing = hud.m_statusEffectSpacing;
            int columns = (mode & WideProgress) == WideProgress && perRow > 1 ? 2 : 1;
            int slot = nativeCount;
            string language = null;

            foreach (var pair in skills)
            {
                if (!tracking.IsVisible((int)pair.Key, now))
                    continue;

                if (visible == 0)
                    language = Localization.instance.GetSelectedLanguage();
                if (visible == icons.Count)
                    icons.Add(new StatusIcon(hud));
                else if (!icons[visible].Rect)
                    icons[visible] = new StatusIcon(hud);

                int column = slot % perRow;
                if (column + columns > perRow)
                {
                    slot += perRow - column;
                    column = 0;
                }

                icons[visible].Render(pair.Key, pair.Value, mode, new Vector2(
                    -4f - (column + (columns - 1) * 0.5f) * spacing, -(slot / perRow) * spacing),
                    columns * spacing, language);
                slot += columns;
                visible++;
            }

            for (int i = visible; i < icons.Count; i++)
            {
                if (icons[i].Rect && icons[i].Rect.gameObject.activeSelf)
                    icons[i].Rect.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (StatusIcon icon in icons)
            {
                if (icon.Rect)
                    Destroy(icon.Rect.gameObject);
            }
        }

        private sealed class StatusIcon
        {
            internal RectTransform Rect { get; }

            private readonly Image icon;
            private readonly TMP_Text name;
            private readonly TMP_Text progress;
            private Skills.SkillType type;
            private string language;
            private float level = -1f;
            private float accumulator;
            private DisplayMode mode;
            private float spacing;

            internal StatusIcon(Hud hud)
            {
                Rect = Instantiate(hud.m_statusEffectTemplate, hud.m_statusEffectListRoot);
                Rect.name = "SkillsTrackerStatus";
                icon = Rect.Find("Icon").GetComponent<Image>();
                name = Rect.Find("Name").GetComponent<TMP_Text>();
                progress = Rect.Find("TimeText").GetComponent<TMP_Text>();
                Rect.Find("Cooldown").gameObject.SetActive(false);
                Rect.Find("TimeBar").gameObject.SetActive(false);

                foreach (Animator animator in Rect.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                foreach (Graphic graphic in Rect.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;

                SetTextSizing(name);
                SetTextSizing(progress);
                name.gameObject.SetActive(true);
                progress.gameObject.SetActive(true);
            }

            private static void SetTextSizing(TMP_Text label)
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.fontSizeMin = 8f;
                label.enableAutoSizing = true;
            }

            internal void Render(Skills.SkillType skillType, Skills.Skill skill, DisplayMode display,
                Vector2 position, float slotWidth, string currentLanguage)
            {
                if (Rect.anchoredPosition != position)
                    Rect.anchoredPosition = position;

                if (spacing != slotWidth)
                {
                    spacing = slotWidth;
                    name.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, spacing - 4f);
                    progress.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, spacing - 4f);
                }

                if (icon.sprite != skill.m_info.m_icon)
                    icon.sprite = skill.m_info.m_icon;
                if (icon.enabled != (bool)icon.sprite)
                    icon.enabled = icon.sprite;

                bool languageChanged = currentLanguage != language;
                int skillLevel = (int)skill.m_level;
                if (languageChanged || type != skillType || (int)level != skillLevel)
                {
                    language = currentLanguage;
                    type = skillType;
                    string key = "skill_" + skillType.ToString().ToLowerInvariant();
                    string localized = Localization.instance.Localize("$" + key);
                    string skillName = localized == "[" + key + "]" ? skillType.ToString() : localized;
                    name.text = $"{skillName} ({skillLevel})";
                }

                if (languageChanged || mode != display || level != skill.m_level || accumulator != skill.m_accumulator)
                {
                    mode = display;
                    level = skill.m_level;
                    accumulator = skill.m_accumulator;
                    bool total = (mode & DisplayMode.Total) != 0;
                    CultureInfo culture = language == "French" ? CultureInfo.GetCultureInfo("fr-FR") : CultureInfo.CurrentCulture;
                    progress.text = Progress.Calculate(level, accumulator, total).Format(mode, culture);
                }

                if (!Rect.gameObject.activeSelf)
                    Rect.gameObject.SetActive(true);
            }
        }
    }
}
