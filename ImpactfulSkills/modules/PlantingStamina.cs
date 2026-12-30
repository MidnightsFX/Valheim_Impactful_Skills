using HarmonyLib;
using ImpactfulSkills.common;
using System;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// Vanilla takes up to half off a planting's stamina cost with Farming (GetBuildStamina). PlantingCostStaminaReduction
    /// stands in for that half. Multiplant charges its extra plants through the same method.
    /// </summary>
    public static class PlantingStamina
    {
        /// <summary>The reduction the game applies on its own, and the one our factor replaces.</summary>
        private const float VanillaReduction = 0.5f;

        private static readonly Func<Player, float> BuildStaminaOf = BindBuildStamina();

        private static Func<Player, float> BindBuildStamina() {
            try {
                return AccessTools.MethodDelegate<Func<Player, float>>(AccessTools.Method(typeof(Player), "GetBuildStamina"));
            }
            catch (Exception ex) {
                Logger.LogWarning($"Unable to bind Player.GetBuildStamina, planting stamina costs will be estimated instead: {ex.Message}");
                return null;
            }
        }

        /// <summary>Is the player holding a tool whose pieces are governed by Farming (the cultivator)?</summary>
        internal static bool PlacementIsFarming(Player player) {
            if (player == null) { return false; }
            PieceTable buildTool = player.GetBuildTool();
            return buildTool != null && buildTool.m_skill == Skills.SkillType.Farming;
        }

        /// <summary>
        /// Never below vanilla's own, so that a low setting cannot make planting dearer than without the mod.
        /// </summary>
        private static float Reduction() {
            return Mathf.Clamp(ValConfig.PlantingCostStaminaReduction.Value, VanillaReduction, 1f);
        }

        /// <summary>
        /// What a single plant costs right now, through the game's own method so that every modifier and other mod's patch
        /// counts. The fallback repeats GetBuildStamina's arithmetic without other mods' changes.
        /// </summary>
        internal static float PerPlantCost(Player player) {
            if (player == null) { return 0f; }
            if (BuildStaminaOf != null) {
                return Mathf.Max(0f, BuildStaminaOf(player));
            }

            ItemDrop.ItemData tool = player.GetRightItem();
            if (tool == null) { return 0f; }
            float fullCost = tool.m_shared.m_attack.m_attackStamina * (1f + player.GetEquipmentHomeItemModifier());
            player.GetSEMan().ModifyHomeItemStaminaUsage(fullCost, ref fullCost);
            float skillFactor = player.GetSkillFactor(Skills.SkillType.Farming);
            return WithFarmingReduction(fullCost, fullCost * (1f - VanillaReduction * skillFactor), skillFactor, Reduction());
        }

        /// <summary>
        /// Our reduction in place of vanilla's, stopping at its level 100 value unless FarmingBonusesPastLevel100 is
        /// on - but never dearer than what vanilla charged, which a skill boosted past 100 can take below our capped
        /// price (see SkillCaps).
        /// </summary>
        private static float WithFarmingReduction(float fullCost, float vanillaCost, float skillFactor, float reduction) {
            return Mathf.Max(0f, Mathf.Min(vanillaCost, fullCost * (1f - reduction * SkillCaps.BonusFactor(skillFactor, ValConfig.FarmingBonusesPastLevel100))));
        }

        [HarmonyPatch(typeof(Player), "GetBuildStamina")]
        public static class FarmingReducesPlantingCost
        {
            private static void Postfix(Player __instance, ref float __result) {
                if (__result <= 0f || !PlacementIsFarming(__instance)) { return; }

                float reduction = Reduction();
                if (reduction <= VanillaReduction) { return; }

                float skillFactor = __instance.GetSkillFactor(Skills.SkillType.Farming);
                // __result already has vanilla's half-reduction baked in; undo it before applying ours so
                // the two do not stack. The undo needs the factor vanilla used, which other mods can push
                // past 1 (see SkillCaps). From 2 up vanilla's own cost is already zero or less and the
                // guard above returns, so the divisor can never reach zero or flip the sign.
                float fullCost = __result / (1f - VanillaReduction * skillFactor);
                __result = WithFarmingReduction(fullCost, __result, skillFactor, reduction);
            }
        }
    }
}
