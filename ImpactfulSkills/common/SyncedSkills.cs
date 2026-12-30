using ImpactfulSkills.patches;
using UnityEngine;

namespace ImpactfulSkills.common
{
    /// <summary>
    /// The game never sends a player's skills to anyone else, so a remote Player reads as level 0. Loot, taming and ship physics
    /// run on whichever computer owns the object, which is often not the one whose skill should count, so each client
    /// writes the skills those need into its own player's ZDO.
    /// </summary>
    internal static class SyncedSkills
    {
        private static readonly int KeyBase = "ImpactfulSkills_SkillFactor".GetStableHashCode();

        private static int Key(Skills.SkillType skill) => KeyBase + (int)skill;

        /// <summary>A ZDO only counts as changed when a value differs, so calling this often sends nothing extra.</summary>
        public static void Publish() {
            Player player = Player.m_localPlayer;
            if (player == null || player.m_nview == null || !player.m_nview.IsValid()) { return; }

            Write(player, Skills.SkillType.WoodCutting);
            Write(player, Skills.SkillType.Pickaxes);
            Write(player, Voyaging.VoyagingSkill);
            Write(player, AnimalWhisper.AnimalHandling);
        }

        private static void Write(Player player, Skills.SkillType skill) => player.m_nview.GetZDO().Set(Key(skill), player.GetSkillFactor(skill));

        /// <summary>
        /// GetSkillFactor for any player, for the skills Publish covers. Not capped, see <see cref="SkillCaps.BonusFactor"/>.
        /// </summary>
        public static float GetSyncedSkillFactor(this Player player, Skills.SkillType skill) {
            if (player == Player.m_localPlayer) { return player.GetSkillFactor(skill); }
            return player.m_nview != null && player.m_nview.IsValid() ? player.m_nview.GetZDO().GetFloat(Key(skill)) : 0f;
        }

        /// <summary>For level requirements. Rounded back to a whole level, since 0.35f * 100 is just under 35.</summary>
        public static float GetSyncedSkillLevel(this Player player, Skills.SkillType skill) => Mathf.Round(player.GetSyncedSkillFactor(skill) * 100f);
    }
}
