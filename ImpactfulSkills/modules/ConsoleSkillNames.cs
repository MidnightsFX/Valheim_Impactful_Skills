using HarmonyLib;
using Jotunn.Configs;
using System;
using System.Collections.Generic;
using System.Text;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// Lets raiseskill and resetskill reach this mod's skills when their name has a space in it, like Animal Handling. The
    /// console splits on spaces and has no quoting, so an underscore stands in for one, the convention of blaxxun's
    /// SkillManager. Case, spaces and underscores are ignored, and the name can be the localized one or the token's.
    /// SkillsReworked's attribute skill lists accept the same names (compatibility/SkillsReworked.cs).
    /// </summary>
    internal static class ConsoleSkillNames
    {
        private const string TokenPrefix = "$skill_";

        private static readonly List<SkillConfig> skills = new List<SkillConfig>();

        internal static void Register(SkillConfig skill) { skills.Add(skill); }

        internal static SkillConfig Find(string name) {
            if (string.IsNullOrEmpty(name) || Localization.instance == null) { return null; }

            string typed = Squash(name);
            if (typed.Length == 0) { return null; }
            foreach (SkillConfig skill in skills) {
                if (SameName(typed, Localization.instance.Localize(skill.Name)) || SameName(typed, TokenName(skill))) { return skill; }
            }
            return null;
        }

        // Ordinal rather than culture aware, so a Turkish system locale cannot stop "hauling" from matching "Hauling".
        private static bool SameName(string squashed, string candidate) {
            return string.Equals(squashed, Squash(candidate), StringComparison.OrdinalIgnoreCase);
        }

        // "$skill_AnimalHandling" -> "AnimalHandling"
        private static string TokenName(SkillConfig skill) {
            return skill.Name.StartsWith(TokenPrefix, StringComparison.OrdinalIgnoreCase) ? skill.Name.Substring(TokenPrefix.Length) : skill.Name;
        }

        /// <summary>
        /// The token a skill's name is localized from. Vanilla's skills panel builds it from the skill type, which only
        /// works for vanilla skills, since the ones added here have a hash for a type.
        /// </summary>
        internal static string NameToken(Skills.SkillType skillType) {
            foreach (SkillConfig skill in skills) {
                if (skill.UID == skillType) { return skill.Name; }
            }
            return TokenPrefix + skillType.ToString().ToLower();
        }

        private static string Squash(string name) {
            StringBuilder sb = new StringBuilder(name.Length);
            foreach (char c in name) {
                if (c == ' ' || c == '_') { continue; }
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Swaps a name we recognise for the skill's identifier, which Jotunn matches exactly, so Jotunn still does the
        /// raising and resetting. First, so the name has been swapped by the time Jotunn's own prefix compares it.
        /// </summary>
        [HarmonyPatch(typeof(Skills))]
        private static class ResolveConsoleSkillName
        {
            [HarmonyPatch(nameof(Skills.CheatRaiseSkill))]
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void RaiseSkill(ref string name) {
                SkillConfig skill = Find(name);
                if (skill != null) { name = skill.Identifier; }
            }

            [HarmonyPatch(nameof(Skills.CheatResetSkill))]
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void ResetSkill(ref string name) {
                SkillConfig skill = Find(name);
                if (skill != null) { name = skill.Identifier; }
            }
        }

        /// <summary>
        /// Jotunn offers custom skills to tab completion by their localized name, and one with a space in it cannot run. The
        /// command keeps the list it hands out, so changing that works whichever of the two runs first.
        /// </summary>
        [HarmonyPatch(typeof(Terminal.ConsoleCommand), nameof(Terminal.ConsoleCommand.GetTabOptions))]
        private static class OfferUnderscoredSkillNames
        {
            private static void Postfix(Terminal.ConsoleCommand __instance, List<string> __result) {
                if (__result == null || (__instance.Command != "raiseskill" && __instance.Command != "resetskill")) { return; }

                for (int i = 0; i < __result.Count; i++) {
                    string option = __result[i];
                    if (option == null || option.IndexOf(' ') < 0 || Find(option) == null) { continue; }
                    __result[i] = option.Replace(' ', '_');
                }
            }
        }
    }
}
