using HarmonyLib;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    [HarmonyPatch]
    public static class ElementalMagic
    {
        /// <summary>
        ///     Reduces the spread of the local player's elemental magic projectiles, most noticeably the Staff of Frost.
        ///     A bow gets more accurate with skill in vanilla, a staff never does.
        /// </summary>
        /// <param name="__result">False when the attack did not start, and is thrown away.</param>
        [HarmonyPostfix]
        [HarmonyBefore("blacks7ar.BowPlugin", "Searica.Valheim.ProjectileTweaks")]
        [HarmonyPriority(Priority.VeryHigh)]
        [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
        internal static void AttackStartPostfix(Attack __instance, bool __result)
        {
            if (!__result || !ValConfig.ElementalMagicActive || !ValConfig.EnableElementalMagicSpreadReduction.Value)
            {
                return;
            }

            if (!IsLocalPlayerElementalAttack(__instance))
            {
                return;
            }

            if (Player.m_localPlayer.GetSkillLevel(Skills.SkillType.ElementalMagic) < ValConfig.ElementalMagicSpreadReductionLevel.Value)
            {
                return;
            }

            SetSpread(__instance, ComputeSpreadMultiplier());
        }

        /// <summary>
        ///     Postfix patch runs on all attacks but we only care about the local player's elemental magic weapons.
        ///     Start has already set m_weapon to the item this attack belongs to.
        /// </summary>
        private static bool IsLocalPlayerElementalAttack(Attack attack)
        {
            if (attack == null || !attack.m_character || attack.m_character != Player.m_localPlayer)
            {
                return false;
            }

            return attack.m_weapon != null && attack.m_weapon.m_shared.m_skillType == Skills.SkillType.ElementalMagic;
        }

        /// <summary>
        ///     Accuracy is the spread in degrees, so lower is better. Humanoid.StartAttack clones the weapon's attack for
        ///     every swing, so this never compounds.
        /// </summary>
        private static void SetSpread(Attack attack, float multiplier)
        {
            attack.m_projectileAccuracy *= multiplier;
            attack.m_projectileAccuracyMin *= multiplier;
        }

        private static float ComputeSpreadMultiplier()
        {
            return Mathf.Clamp01(1.0f - (ValConfig.ElementalMagicProjectileSpreadReduction.Value * SkillCaps.GetBonusSkillFactor(Player.m_localPlayer, Skills.SkillType.ElementalMagic, ValConfig.WeaponSkillBonusesPastLevel100)));
        }
    }
}
