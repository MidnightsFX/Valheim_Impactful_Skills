using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches {
    /// <summary>
    /// Recipes that use a whole fish make more of the result the better the fish. Vanilla only does that for raw fish.
    /// Recipes for equipment make a better item instead (see <see cref="Crafting"/>).
    /// </summary>
    public static class Fishing {
        private static readonly FieldInfo RecipeAmountField = AccessTools.Field(typeof(Recipe), nameof(Recipe.m_amount));
        private static readonly MethodInfo DisplayAmountMethod = AccessTools.Method(typeof(Fishing), nameof(DisplayAmount));
        private static readonly MethodInfo ListAmountMethod = AccessTools.Method(typeof(Fishing), nameof(ListAmount));

        /// <summary>
        /// The extra output a recipe earns from the quality of the ingredient it will spend. The same expression as vanilla's
        /// in Recipe.GetAmount, driven by the recipe's own m_qualityResultAmountMultiplier. The crafting panel multiplies by
        /// the craft count itself, so it needs one unit (craftMultiplier) priced against the whole cost (tierMultiplier).
        /// </summary>
        internal static int QualityBonus(Recipe recipe, int craftMultiplier, int tierMultiplier) {
            if (Player.m_localPlayer == null) { return 0; }

            int index;
            if (IngredientQuality.Classify(recipe, Player.m_localPlayer.GetCurrentCraftingStation(), out index) != IngredientQuality.CraftMode.Amount) { return 0; }

            Piece.Requirement requirement = recipe.m_resources[index];
            // Quality level 1: the bonus never applies to upgrades, so the requirement always costs its base amount.
            int required = requirement.GetAmount(1) * tierMultiplier;
            if (required <= 0) { return 0; }

            int tier = IngredientQuality.SelectTier(Player.m_localPlayer.GetInventory(), requirement.m_resItem.m_itemData, required);
            if (tier <= 1) { return 0; }

            return (int)Mathf.Ceil((float)((tier - 1) * recipe.m_amount) * recipe.m_qualityResultAmountMultiplier * ValConfig.QualityIngredientOutputMultiplier.Value) * craftMultiplier;
        }

        /// <summary>
        /// The output amount to show in the crafting panel. Not Recipe.GetAmount: for an "any one ingredient" recipe that
        /// searches the inventory dozens of times, every frame, and throws when the player has none of the ingredients.
        /// </summary>
        public static int DisplayAmount(Recipe recipe) {
            if (recipe == null) { return 0; }
            if (ValConfig.EnableQualityIngredientScaling.Value == false) { return recipe.m_amount; }

            // The caller multiplies this by the craft count, so hand back one unit but price the tier against all of them.
            return recipe.m_amount + QualityBonus(recipe, 1, IngredientQuality.PanelCraftMultiplier());
        }

        /// <summary>
        /// The same for the recipe list, whose rows the selected recipe's craft count does not apply to.
        /// </summary>
        public static int ListAmount(Recipe recipe) {
            if (recipe == null) { return 0; }
            if (ValConfig.EnableQualityIngredientScaling.Value == false) { return recipe.m_amount; }

            return recipe.m_amount + QualityBonus(recipe, 1, 1);
        }

        /// <summary>
        /// Turns every load of Recipe.m_amount into a call to replacement. Only with exactly two of them, since with one
        /// changed the label and the "> 1" test beside it could disagree.
        /// </summary>
        private static IEnumerable<CodeInstruction> RedirectRecipeAmount(IEnumerable<CodeInstruction> instructions, MethodInfo replacement, string target) {
            List<CodeInstruction> code = new List<CodeInstruction>(instructions);

            int matches = 0;
            foreach (CodeInstruction instruction in code) {
                if (instruction.LoadsField(RecipeAmountField)) { matches++; }
            }
            if (matches != 2) {
                Logger.LogWarning($"Unable to patch the crafting panel amount for quality ingredients. Expected 2 loads of Recipe.m_amount in {target}, found {matches}. Skipping this patch, crafted amounts will still scale but the panel will show the unscaled number.");
                return instructions;
            }

            foreach (CodeInstruction instruction in code) {
                if (instruction.LoadsField(RecipeAmountField) == false) { continue; }
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
            }
            return code;
        }

        /// <summary>
        /// Has to be GetAmount rather than DoCrafting: OnCraftPressed checks for inventory space with this same value, and
        /// without that a craft that only partly fits would skip paying for the materials. The need and singleReqItem out
        /// params are left alone, since setting singleReqItem makes DoCrafting consume that one item only.
        /// </summary>
        [HarmonyPatch(typeof(Recipe), nameof(Recipe.GetAmount))]
        internal static class RecipeQualityIngredientAmountPatch {
            [HarmonyPostfix]
            private static void Postfix(Recipe __instance, int quality, int craftMultiplier, ref int __result) {
                // quality > 1 is an upgrade, which never scales. No local player means a dedicated server, which has
                // no inventory to pick a tier out of.
                if (ValConfig.EnableQualityIngredientScaling.Value == false || quality > 1 || Player.m_localPlayer == null) { return; }

                int bonus = QualityBonus(__instance, craftMultiplier, craftMultiplier);
                if (bonus <= 0) { return; }

                Logger.LogDebug($"Quality ingredient bonus for {__instance.name}: {__result} + {bonus}");
                __result += bonus;
            }
        }

        [HarmonyPatch(typeof(InventoryGui))]
        public static class CraftingPanelQualityAmountPatch {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(InventoryGui.UpdateRecipe))]
            private static IEnumerable<CodeInstruction> UpdateRecipeTranspiler(IEnumerable<CodeInstruction> instructions) {
                return RedirectRecipeAmount(instructions, DisplayAmountMethod, nameof(InventoryGui.UpdateRecipe));
            }

            [HarmonyTranspiler]
            [HarmonyPatch(nameof(InventoryGui.AddRecipeToList))]
            private static IEnumerable<CodeInstruction> AddRecipeToListTranspiler(IEnumerable<CodeInstruction> instructions) {
                return RedirectRecipeAmount(instructions, ListAmountMethod, nameof(InventoryGui.AddRecipeToList));
            }
        }
    }
}
