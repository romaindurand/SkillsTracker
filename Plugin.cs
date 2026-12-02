using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SkillsTracker
{
    [BepInPlugin(Guid, "SkillsTracker", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.skillstracker";
        private const string Version = "1.0.0";
        private const string PinsKey = Guid + ".pins";

        private static Plugin instance;
        private static readonly AccessTools.FieldRef<Skills, Dictionary<Skills.SkillType, Skills.Skill>> SkillData =
            AccessTools.FieldRefAccess<Skills, Dictionary<Skills.SkillType, Skills.Skill>>("m_skillData");

        private readonly Tracking tracking = new Tracking();
        private Harmony harmony;
        private Player character;
        private SkillHud hud;
        private SkillsMenu menu;
        private ConfigEntry<bool> remaining;
        private ConfigEntry<bool> absolute;
        private ConfigEntry<bool> total;
        private ConfigEntry<bool> automatic;

        internal static bool French => Localization.instance.GetSelectedLanguage() == "French";
        internal DisplayMode Mode => (remaining.Value ? DisplayMode.Remaining : DisplayMode.Current)
            | (absolute.Value ? DisplayMode.Absolute : DisplayMode.Current)
            | (total.Value ? DisplayMode.Total : DisplayMode.Current);
        internal bool Automatic => automatic.Value;
        internal bool IsPinned(Skills.SkillType skill) => tracking.IsPinned((int)skill);

        private void Awake()
        {
            remaining = Config.Bind("Display", "Remaining", false, "Show XP remaining instead of XP earned.");
            absolute = Config.Bind("Display", "Absolute", false, "Show XP values instead of percentages.");
            total = Config.Bind("Display", "TotalToLevel100", false, "Show cumulative progress to level 100.");
            automatic = Config.Bind("Tracking", "Automatic", false, "Show unpinned skills for five seconds after they gain XP.");
            automatic.SettingChanged += (_, __) =>
            {
                if (!automatic.Value)
                    tracking.ClearTemporary();
            };

            instance = this;
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"SkillsTracker {Info.Metadata.Version} loaded ({Info.Metadata.GUID}).");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            instance = null;
            if (hud)
                Destroy(hud);
            if (menu)
                Destroy(menu);
        }

        private void SelectCharacter(Player player)
        {
            if (ReferenceEquals(character, player))
                return;

            character = player;
            string saved = null;
            if (player)
                player.m_customData.TryGetValue(PinsKey, out saved);
            tracking.LoadPins(saved);
        }

        internal void SetPinned(Player player, Skills.SkillType skill, bool pinned)
        {
            if (!player || player != Player.m_localPlayer)
                return;

            SelectCharacter(player);
            tracking.SetPinned((int)skill, pinned);
            character.m_customData[PinsKey] = tracking.SavePins();
        }

        internal void ToggleRemaining() => remaining.Value = !remaining.Value;
        internal void ToggleAbsolute() => absolute.Value = !absolute.Value;
        internal void ToggleTotal() => total.Value = !total.Value;
        internal void ToggleAutomatic() => automatic.Value = !automatic.Value;

        [HarmonyPatch(typeof(Skills.Skill), nameof(Skills.Skill.Raise))]
        private static class WatchExperience
        {
            private static void Prefix(Skills.Skill __instance, out float __state) =>
                __state = __instance.m_accumulator;

            private static void Postfix(Skills.Skill __instance, float __state, bool __result)
            {
                Plugin plugin = instance;
                Player player = Player.m_localPlayer;
                if (!plugin || !plugin.Automatic || !player || (!__result && __instance.m_accumulator <= __state))
                    return;

                Skills.SkillType type = __instance.m_info.m_skill;
                if (!SkillData(player.GetSkills()).TryGetValue(type, out Skills.Skill localSkill)
                    || !ReferenceEquals(localSkill, __instance))
                    return;

                plugin.SelectCharacter(player);
                plugin.tracking.RecordGain((int)type, Time.unscaledTimeAsDouble);
            }
        }

        [HarmonyPatch(typeof(SkillsDialog), nameof(SkillsDialog.Setup))]
        private static class SetupMenu
        {
            private static void Postfix(SkillsDialog __instance, Player __0, List<GameObject> ___m_elements,
                UnityEngine.UI.ScrollRect ___skillListScrollRect, UnityEngine.UI.Scrollbar ___scrollbar)
            {
                Plugin plugin = instance;
                if (!plugin || !__0 || __0 != Player.m_localPlayer)
                    return;

                plugin.SelectCharacter(__0);
                if (!__instance.TryGetComponent(out SkillsMenu view))
                    view = __instance.gameObject.AddComponent<SkillsMenu>();

                plugin.menu = view;
                view.Bind(plugin, __0, __instance, __0.GetSkills().GetSkillList(), ___m_elements,
                    ___skillListScrollRect, ___scrollbar);
            }
        }

        [HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
        private static class UpdateHud
        {
            private static void Postfix(Hud __instance, List<RectTransform> ___m_statusEffects)
            {
                Plugin plugin = instance;
                Player player = Player.m_localPlayer;
                if (!plugin || !player || !__instance.m_statusEffectTemplate || !__instance.m_statusEffectListRoot)
                    return;

                plugin.SelectCharacter(player);
                if (!__instance.TryGetComponent(out SkillHud view))
                    view = __instance.gameObject.AddComponent<SkillHud>();

                plugin.hud = view;
                view.Render(__instance, SkillData(player.GetSkills()), plugin.tracking, plugin.Mode,
                    ___m_statusEffects.Count, Time.unscaledTimeAsDouble);
            }
        }
    }
}
