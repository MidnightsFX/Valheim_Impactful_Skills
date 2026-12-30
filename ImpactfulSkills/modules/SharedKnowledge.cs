using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.modules;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class SharedKnowledge
    {
        private const float HighestSkillInterval = 2f;

        // The highest skill of highest_skill_owner, looked up again every HighestSkillInterval.
        private static Player highest_skill_owner;
        private static float highest_skill_level;
        private static float highest_skill_factor;
        private static float next_highest_check;
        private static bool ignore_list_loaded;
        private static readonly HashSet<Skills.SkillType> skill_types_to_avoid_shared_xp = new HashSet<Skills.SkillType>();

        public static void UnallowedSharedXPSkillTypesChanged(object s, EventArgs e)
        {
            SetupUnallowedSharedXPSkills();
        }

        public static void SetupUnallowedSharedXPSkills()
        {
            skill_types_to_avoid_shared_xp.Clear();
            List<string> names = new List<string>();
            Util.LoadNames(ValConfig.SharedKnowledgeIgnoreList.Value, names);
            foreach (string name in names)
            {
                if (SkillRates.TryResolveSkill(name, out Skills.SkillType skill)) { skill_types_to_avoid_shared_xp.Add(skill); }
                else { Logger.LogWarning($"SharedKnowledgeIgnoreList entry '{name}' is not a skill, ignoring it. Valid are {string.Join(", ", Skills.s_allSkills)}, and the name or identifier of any skill added by another mod."); }
            }
        }

        // Runs after the skill gain rate multiplier, so the catch up bonus is an absolute amount rather than something
        // the configured rate scales up as well. A gain that has already been zeroed (a skill rate of 0) gets no bonus,
        // otherwise the bonus alone would keep raising a skill that was configured to stop.
        [HarmonyPatch(typeof(Skills), nameof(Skills.RaiseSkill))]
        public static class PatchSkillIncreaseHigherGainsForLowerSkills
        {
            [HarmonyPriority(Priority.LowerThanNormal)]
            private static void Prefix(Skills __instance, Skills.SkillType skillType, ref float factor)
            {
                Player player = Player.m_localPlayer;
                if (factor <= 0f || !ValConfig.EnableKnowledgeSharing.Value || player == null || __instance.m_player != player) { return; }

                // Not at startup, when the skills of other mods are not registered yet.
                if (!ignore_list_loaded)
                {
                    SetupUnallowedSharedXPSkills();
                    ignore_list_loaded = true;
                }
                if (skill_types_to_avoid_shared_xp.Contains(skillType)) { return; }

                if (highest_skill_owner != player || Time.time >= next_highest_check)
                {
                    highest_skill_owner = player;
                    next_highest_check = Time.time + HighestSkillInterval;
                    highest_skill_level = UpdateHighestSkillLevel(player);
                }
                if (highest_skill_level <= player.GetSkillLevel(skillType) + ValConfig.SharedKnowledgeCap.Value) { return; }

                float bonus = ValConfig.SharedKnowledgeSkillBonusRate.Value * highest_skill_level * Mathf.Clamp01(highest_skill_factor) / 100f;
                Logger.LogDebug($"Bonus skill gain from Knowledge {bonus} for {skillType}");
                factor += bonus;
            }
        }

        private static float UpdateHighestSkillLevel(Player player)
        {
            float high_skill_level = 0;
            foreach (var pskill in player.GetSkills().GetSkillList())
            {
                if (pskill == null) { continue; }
                if (pskill.m_level > high_skill_level)
                {
                    high_skill_level = pskill.m_level;
                    highest_skill_factor = player.GetSkillFactor(pskill.m_info.m_skill);
                }
            }
            return high_skill_level;
        }
    }
}
