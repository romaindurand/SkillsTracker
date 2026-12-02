using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SkillsTracker
{
    internal sealed class SkillsMenu : MonoBehaviour
    {
        private const float ToolbarHeight = 32f;
        private const float ToolbarSpace = 38f;
        private const float CheckboxGutter = 32f;

        private readonly Dictionary<GameObject, SkillCheckbox> checkboxes = new Dictionary<GameObject, SkillCheckbox>();
        private readonly TMP_Text[] labels = new TMP_Text[4];
        private Plugin plugin;
        private Player player;
        private RectTransform toolbar;
        private RectTransform scrollRect;
        private RectTransform scrollbarRect;
        private RectTransform listRoot;
        private float rowsHeight;
        private DisplayMode displayedMode;
        private bool displayedAuto;
        private bool displayedFrench;

        internal void Bind(Plugin tracker, Player localPlayer, SkillsDialog dialog, List<Skills.Skill> skills,
            List<GameObject> rows, ScrollRect scroll, Scrollbar scrollbar)
        {
            plugin = tracker;
            player = localPlayer;
            if (!toolbar)
                CreateToolbar(dialog, scroll, scrollbar);

            int count = Math.Min(skills.Count, rows.Count);
            listRoot = dialog.m_listRoot;
            rowsHeight = count * dialog.m_spacing;
            FitListHeight();
            for (int i = 0; i < count; i++)
            {
                GameObject row = rows[i];
                if (!checkboxes.TryGetValue(row, out SkillCheckbox checkbox))
                {
                    checkbox = CreateCheckbox(row);
                    checkboxes.Add(row, checkbox);
                }

                checkbox.Skill = skills[i].m_info.m_skill;
                bool pinned = plugin.IsPinned(checkbox.Skill);
                checkbox.Toggle.SetIsOnWithoutNotify(pinned);
                checkbox.Mark.SetActive(pinned);
            }

            RefreshLabels();
        }

        private void Update()
        {
            if (toolbar && plugin && (displayedMode != plugin.Mode
                || displayedAuto != plugin.Automatic || displayedFrench != Plugin.French))
                RefreshLabels();
        }

        private void CreateToolbar(SkillsDialog dialog, ScrollRect scroll, Scrollbar scrollbar)
        {
            scrollRect = (RectTransform)scroll.transform;
            toolbar = NewRect("SkillsTrackerOptions", scrollRect.parent);
            toolbar.SetSiblingIndex(scrollRect.GetSiblingIndex() + 1);
            toolbar.anchorMin = new Vector2(scrollRect.anchorMin.x, scrollRect.anchorMax.y);
            toolbar.anchorMax = scrollRect.anchorMax;
            toolbar.offsetMax = scrollRect.offsetMax - new Vector2(0f, 2f);
            toolbar.offsetMin = new Vector2(scrollRect.offsetMin.x, toolbar.offsetMax.y - ToolbarHeight);
            scrollRect.offsetMax -= new Vector2(0f, ToolbarSpace);

            // The native scrollbar can be outside the ScrollRect.
            if (scrollbar && !scrollbar.transform.IsChildOf(scrollRect))
            {
                scrollbarRect = (RectTransform)scrollbar.transform;
                scrollbarRect.offsetMax -= new Vector2(0f, ToolbarSpace);
            }

            Button nativeButton = Array.Find(dialog.GetComponentsInChildren<Button>(true), button =>
                button.image && button.image.sprite && !button.transform.IsChildOf(scrollRect)
                && button.GetComponentInChildren<TMP_Text>(true));

            AddButton(0, nativeButton, dialog.m_totalSkillText, plugin.ToggleRemaining);
            AddButton(1, nativeButton, dialog.m_totalSkillText, plugin.ToggleAbsolute);
            AddButton(2, nativeButton, dialog.m_totalSkillText, plugin.ToggleTotal);
            AddButton(3, nativeButton, dialog.m_totalSkillText, plugin.ToggleAutomatic);
        }

        private void AddButton(int index, Button nativeButton, TMP_Text nativeLabel, UnityAction click)
        {
            RectTransform rect = NewRect("SkillsTrackerOption" + index, toolbar);
            rect.anchorMin = new Vector2(index / 4f, 0f);
            rect.anchorMax = new Vector2((index + 1) / 4f, 1f);
            rect.offsetMin = new Vector2(2f, 0f);
            rect.offsetMax = new Vector2(-2f, 0f);

            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (nativeButton)
            {
                image.sprite = nativeButton.image.sprite;
                image.type = nativeButton.image.type;
                image.color = nativeButton.image.color;
                button.colors = nativeButton.colors;
                button.spriteState = nativeButton.spriteState;
                button.transition = nativeButton.transition == Selectable.Transition.Animation
                    ? Selectable.Transition.ColorTint : nativeButton.transition;
                TMP_Text buttonLabel = nativeButton.GetComponentInChildren<TMP_Text>(true);
                if (buttonLabel)
                    nativeLabel = buttonLabel;
            }
            else
            {
                image.color = new Color(0.25f, 0.20f, 0.14f, 0.95f);
            }

            RectTransform labelRect = NewRect("Label", rect);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, 1f);
            labelRect.offsetMax = new Vector2(-4f, -1f);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = nativeLabel.font;
            label.fontSharedMaterial = nativeLabel.fontSharedMaterial;
            label.fontStyle = nativeLabel.fontStyle;
            label.fontWeight = nativeLabel.fontWeight;
            label.color = nativeLabel.color;
            label.fontSize = 17f;
            label.fontSizeMax = 17f;
            label.fontSizeMin = 10f;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            labels[index] = label;

            button.onClick.AddListener(click);
            button.onClick.AddListener(RefreshLabels);
        }

        private void RefreshLabels()
        {
            displayedMode = plugin.Mode;
            displayedAuto = plugin.Automatic;
            displayedFrench = Plugin.French;

            labels[0].text = (displayedMode & DisplayMode.Remaining) != 0
                ? Translate("XP restante", "XP remaining") : Translate("XP acquise", "XP earned");
            labels[1].text = (displayedMode & DisplayMode.Absolute) != 0
                ? Translate("XP absolue", "Absolute XP") : Translate("Pourcentage", "Percentage");
            labels[2].text = (displayedMode & DisplayMode.Total) != 0
                ? Translate("Niveau 100", "Level 100") : Translate("Niveau suivant", "Next level");
            labels[3].text = displayedAuto
                ? Translate("Auto activé", "Auto on") : Translate("Auto désactivé", "Auto off");
        }

        private string Translate(string french, string english) => displayedFrench ? french : english;

        private SkillCheckbox CreateCheckbox(GameObject row)
        {
            var rowRect = (RectTransform)row.transform;
            GuiBar[] bars = row.GetComponentsInChildren<GuiBar>();
            ResizeBars(bars, -CheckboxGutter);

            RectTransform rect = NewRect("SkillsTrackerCheckbox", rowRect);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-CheckboxGutter * 0.5f, 0f);
            rect.sizeDelta = new Vector2(26f, 26f);

            Image border = rect.gameObject.AddComponent<Image>();
            border.color = new Color(0.76f, 0.63f, 0.43f);
            MakeBox("Background", rect, new Vector2(22f, 22f), new Color(0.11f, 0.08f, 0.06f));

            RectTransform mark = NewRect("Checkmark", rect);
            mark.sizeDelta = new Vector2(17f, 17f);
            var gold = new Color(1f, 0.84f, 0.49f);
            var shortStroke = MakeBox("ShortStroke", mark, new Vector2(7f, 3f), gold);
            shortStroke.rectTransform.anchoredPosition = new Vector2(-4f, -1f);
            shortStroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            var longStroke = MakeBox("LongStroke", mark, new Vector2(13f, 3f), gold);
            longStroke.rectTransform.anchoredPosition = new Vector2(2.5f, 1f);
            longStroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Toggle toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = border;
            var checkbox = new SkillCheckbox(toggle, mark.gameObject, bars);
            toggle.onValueChanged.AddListener(value =>
            {
                checkbox.Mark.SetActive(value);
                plugin.SetPinned(player, checkbox.Skill, value);
            });
            return checkbox;
        }

        private static void ResizeBars(GuiBar[] bars, float widthChange)
        {
            foreach (GuiBar bar in bars)
            {
                if (!bar)
                    continue;

                var rect = (RectTransform)bar.transform;
                rect.offsetMax += new Vector2(widthChange, 0f);
                bar.SetWidth(rect.rect.width);
            }
        }

        private static Image MakeBox(string name, RectTransform parent, Vector2 size, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private void FitListHeight()
        {
            listRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Max(scrollRect.rect.height, rowsHeight));
        }

        private void OnDestroy()
        {
            if (toolbar)
                Destroy(toolbar.gameObject);
            if (scrollRect)
            {
                scrollRect.offsetMax += new Vector2(0f, ToolbarSpace);
                if (listRoot)
                    FitListHeight();
            }
            if (scrollbarRect)
                scrollbarRect.offsetMax += new Vector2(0f, ToolbarSpace);
            foreach (SkillCheckbox checkbox in checkboxes.Values)
            {
                ResizeBars(checkbox.Bars, CheckboxGutter);
                if (checkbox.Toggle)
                    Destroy(checkbox.Toggle.gameObject);
            }
        }

        private sealed class SkillCheckbox
        {
            internal readonly Toggle Toggle;
            internal readonly GameObject Mark;
            internal readonly GuiBar[] Bars;
            internal Skills.SkillType Skill;

            internal SkillCheckbox(Toggle toggle, GameObject mark, GuiBar[] bars)
            {
                Toggle = toggle;
                Mark = mark;
                Bars = bars;
            }
        }
    }
}
