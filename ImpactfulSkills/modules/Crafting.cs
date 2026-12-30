using HarmonyLib;
using ImpactfulSkills.common;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    internal class Crafting {
        public static float CheckAndReduceDurabilityCost(float item_durability_drain) {
            Player player = Player.m_localPlayer;
            if (!ValConfig.EnableCrafting.Value || !ValConfig.EnableDurabilityLossPrevention.Value || player == null) { return item_durability_drain; }
            if (player.GetSkillLevel(Skills.SkillType.Crafting) < ValConfig.DurabilitySaveLevel.Value) { return item_durability_drain; }

            float chance = ValConfig.ChanceForDurabilityLossPrevention.Value;
            if (ValConfig.ScaleDurabilitySaveBySkillLevel.Value) {
                chance *= player.GetBonusSkillFactor(Skills.SkillType.Crafting, ValConfig.CraftingBonusesPastLevel100);
            }
            return UnityEngine.Random.value < chance ? 0f : item_durability_drain;
        }

        private static bool IsCookingRecipe(Recipe recipe) => recipe.m_craftingStation.m_craftingSkill == Skills.SkillType.Cooking;

        // Whether this mod's bonus roll takes the place of the game's own. Where it does not, because it is turned off
        // or the player's level is too low, the game's small bonus still applies.
        private static bool ReplacesCraftBonus(InventoryGui instance) {
            Player player = Player.m_localPlayer;
            Recipe recipe = instance.m_craftRecipe;
            if (player == null || player.GetCurrentCraftingStation() == null || recipe.m_craftingStation == null || instance.m_craftUpgradeItem != null) { return false; }

            if (IsCookingRecipe(recipe)) {
                return ValConfig.EnableCooking.Value && ValConfig.EnableCookingBonusItems.Value && player.GetSkillLevel(Skills.SkillType.Cooking) >= ValConfig.RequiredLevelForBonusCookingItems.Value;
            }
            return ValConfig.EnableCrafting.Value && ValConfig.EnableBonusItemCrafting.Value && player.GetSkillLevel(Skills.SkillType.Crafting) >= ValConfig.CraftingBonusCraftsLevel.Value;
        }

        private static int CraftableBonus(InventoryGui instance, int base_amount_crafted)
        {
            // Every craft of a multicraft rolls on its own, as the game's bonus does.
            int crafts = instance.m_multiCrafting ? instance.m_multiCraftAmount : 1;
            int bonus = 0;
            for (int i = 0; i < crafts; i++) { bonus += GetCraftingItemBonusAmount(instance.m_craftRecipe); }

            if (bonus > 0) {
                Vector3 playerUpPos = Player.m_localPlayer.transform.position + Vector3.up;
                DamageText.instance.ShowText(DamageText.TextType.Bonus, playerUpPos, $"+{bonus}", true);
                instance.m_craftBonusEffect.Create(playerUpPos, Quaternion.identity, null, 1f, -1);
            }
            return base_amount_crafted + bonus;
        }

        /// <summary>
        /// How much of a requirement the craft just spent, and so the most a refund may be worked out from - 0 when
        /// it spent none. Mirrors Player.ConsumeResources: a regular station charges every requirement but the idol,
        /// at GetAmount for the quality being made, so an upgrade only refunds what the upgrade cost rather than what
        /// crafting the item cost. The Forge of Potential charges nothing but the idol.
        ///
        /// Idols only come back when a setting allows it. A refinement at the Forge of Potential spends one
        /// (RefundForgeOfPotentialIdols). Crafting at a regular station never spends one, so returning it there is a
        /// free idol (RefundIdolsFromCrafting), and it is never given for an upgrade.
        /// </summary>
        private static int RefundableAmount(Piece.Requirement resource, CraftingStation station, int quality, bool upgrading) {
            if (resource.m_resItem == null) { return 0; }

            bool spent = IngredientQuality.IsSpentAt(resource, station);
            if (resource.m_upgraderResource) {
                bool allowed = spent ? ValConfig.RefundForgeOfPotentialIdols.Value : upgrading == false && ValConfig.RefundIdolsFromCrafting.Value;
                if (allowed == false) { return 0; }
            } else if (spent == false) {
                return 0;
            }
            return resource.GetAmount(quality);
        }

        // Runs right after the craft spends its materials, inside DoCrafting or inside Reforged Potential's
        // replacement for it. It must not throw: that cuts the rest of DoCrafting short, and Reforged Potential
        // catches it and lets vanilla's DoCrafting craft the item a second time.
        private static void DetermineCraftingRefund(InventoryGui instance)
        {
            try {
                float skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Crafting);
                float skillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Crafting, ValConfig.CraftingBonusesPastLevel100);
                if (!ValConfig.EnableCrafting.Value || !ValConfig.EnableMaterialReturns.Value || skillLevel < ValConfig.CraftingMaterialReturnsLevel.Value) { return; }

                if (instance.m_craftRecipe.m_requireOnlyOneIngredient) {
                    Logger.LogDebug("Require any resource recipes do not get a refund.");
                    return;
                }

                // The same quality DoCrafting just charged for. The upgraded item has already replaced the old one in
                // the inventory, but m_craftUpgradeItem still holds the old one at its old quality.
                bool upgrading = instance.m_craftUpgradeItem != null;
                int quality = upgrading ? instance.m_craftUpgradeItem.m_quality + 1 : 1;
                CraftingStation station = Player.m_localPlayer.GetCurrentCraftingStation();
                Dictionary<ItemDrop, int> resourcesToReturn = new Dictionary<ItemDrop, int>();
                foreach (Piece.Requirement resource in instance.m_craftRecipe.m_resources) {
                    int spent = RefundableAmount(resource, station, quality, upgrading);
                    if (spent <= 0) { continue; }

                    float roll = UnityEngine.Random.value;
                    float chance = ValConfig.ChanceForMaterialReturn.Value * skillFactor;
                    Logger.LogDebug($"Checking refund chance for {resource.m_resItem.name} {roll} < {chance}");
                    int returnedAmount = 0;
                    if (roll <= chance) {
                        if (spent > 1) {
                            returnedAmount = Mathf.RoundToInt(spent * (ValConfig.MaxCraftingMaterialReturnPercent.Value * skillFactor));
                        } else if (roll < chance / 2.0) {
                            returnedAmount = 1;
                        }
                    }
                    if (returnedAmount <= 0) { continue; }

                    // A recipe may list the same item twice.
                    resourcesToReturn.TryGetValue(resource.m_resItem, out int alreadyReturned);
                    resourcesToReturn[resource.m_resItem] = alreadyReturned + returnedAmount;
                }
                if (resourcesToReturn.Count == 0) { return; }

                Vector3 vector3 = Player.m_localPlayer.transform.position + Vector3.up;
                DamageText.instance.ShowText(DamageText.TextType.Bonus, vector3, LocalizationManager.Instance.TryTranslate("$craft_refund"), true);
                instance.m_craftBonusEffect.Create(vector3, Quaternion.identity, null, 1f, -1);
                foreach (KeyValuePair<ItemDrop, int> keyValuePair in resourcesToReturn) {
                    bool didRefund = Player.m_localPlayer.GetInventory().AddItem(keyValuePair.Key.gameObject, keyValuePair.Value);
                    Logger.LogDebug($"Refund to add: {keyValuePair.Key.name} {keyValuePair.Value} | refunded? {didRefund}");
                }
            } catch (Exception e) {
                Logger.LogWarning($"Crafting refund failed: {e}");
            }
        }

        private static readonly MethodInfo ConsumeResourcesMethod = AccessTools.Method(typeof(Player), nameof(Player.ConsumeResources));

        /// <summary>
        /// Calls DetermineCraftingRefund right after the craft spends its materials. Shared by vanilla's DoCrafting
        /// and Reforged Potential's copy of it, which both keep the InventoryGui in argument 0.
        /// </summary>
        internal static IEnumerable<CodeInstruction> InsertCraftingRefund(IEnumerable<CodeInstruction> instructions, string target) {
            CodeMatcher codeMatcher = new CodeMatcher(instructions);
            if (codeMatcher.TryMatchStartForward($"Unable to patch Crafting Refunds in {target}.", new CodeMatch(instr => instr.Calls(ConsumeResourcesMethod)))) {
                codeMatcher.Advance(1).InsertAndAdvance(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    Transpilers.EmitDelegate(DetermineCraftingRefund));
            }
            return codeMatcher.Instructions();
        }

        // Quality transfer state. The DoCrafting prefix works out what quality the craft has earned, the
        // Inventory.AddItem prefix a few lines later applies it to the one item being created, and the DoCrafting
        // postfix disarms whatever is left over so an early return inside DoCrafting cannot leave it primed.
        private static int PendingCraftQuality = 0;
        private static string PendingCraftPrefab = null;
        private static int AppliedCraftQuality = 0;

        /// <summary>
        /// The average quality of the ingredients a craft is about to spend, rounded down and weighted by how many of each
        /// it takes. An ingredient the recipe charges none of at this level does not count: the Ashlands infusion recipes
        /// keep the base weapon in the list when upgrading. Uses the same SelectTier as ConsumeResources moments later, so
        /// the quality handed out is the quality that was spent.
        /// </summary>
        internal static int AverageIngredientTier(Recipe recipe, Inventory inventory, CraftingStation station, int baseQuality, int multiplier) {
            Piece.Requirement[] resources = recipe.m_resources;
            if (resources == null || inventory == null) { return 0; }

            int weightedTiers = 0;
            int itemsSpent = 0;
            foreach (Piece.Requirement requirement in resources) {
                if (IngredientQuality.IsSpentAt(requirement, station) == false || IngredientQuality.HasQuality(requirement) == false) { continue; }

                int required = requirement.GetAmount(baseQuality) * multiplier;
                if (required <= 0) { continue; }

                // A tier of 0 means no single tier covers the cost, which HaveRequirementItems would already have
                // blocked - outside of the no cost cheats, where counting it as 1 keeps the craft at vanilla quality.
                int tier = IngredientQuality.SelectTier(inventory, requirement.m_resItem.m_itemData, required);
                weightedTiers += Mathf.Max(1, tier) * required;
                itemsSpent += required;
            }
            if (itemsSpent <= 0) { return 0; }

            return weightedTiers / itemsSpent;
        }

        /// <summary>
        /// The quality an equipment craft has earned from its ingredients, or 0 when that is no more than vanilla's own.
        /// </summary>
        internal static int CraftedItemQuality(Recipe recipe, ItemDrop.ItemData upgradeItem, int multiplier) {
            if (ValConfig.ScaleCraftedEquipmentQuality.Value == false || Player.m_localPlayer == null) { return 0; }

            CraftingStation station = Player.m_localPlayer.GetCurrentCraftingStation();
            if (IngredientQuality.Classify(recipe, station, out int _) != IngredientQuality.CraftMode.ItemQuality) { return 0; }

            int baseQuality = upgradeItem != null ? upgradeItem.m_quality + 1 : 1;
            int earned = AverageIngredientTier(recipe, Player.m_localPlayer.GetInventory(), station, baseQuality, multiplier);
            if (earned <= baseQuality) { return 0; }

            earned = Mathf.Min(earned, recipe.m_item.m_itemData.m_shared.m_maxQuality);
            // Recipe.GetRequiredStationLevel the other way round, so nobody gets a quality their station could not craft.
            if (recipe.m_craftingStation != null || recipe.m_repairStation != null) {
                int stationAllows = (station != null ? station.GetLevel() : 0) - Mathf.Max(1, recipe.m_minStationLevel) + 1;
                earned = Mathf.Min(earned, stationAllows);
            }

            return earned > baseQuality ? earned : 0;
        }

        private static int GetCraftingItemBonusAmount(Recipe recipe) {
            bool cooking = IsCookingRecipe(recipe);
            float success_chance = cooking
                ? ValConfig.ChanceForCookingBonusItems.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Cooking, ValConfig.CookingBonusesPastLevel100)
                : ValConfig.CraftingBonusChance.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Crafting, ValConfig.CraftingBonusesPastLevel100);
            int maxItems = cooking ? ValConfig.CookingBonusItemMaxAmount.Value : ValConfig.CraftingMaxBonus.Value;

            int bonusAmount = 1;
            // Bonus amount improvements for things like Nails
            if (!cooking && recipe.m_amount > 1 && ValConfig.EnableCraftBonusAsFraction.Value) {
                bonusAmount = Mathf.RoundToInt(recipe.m_amount * ValConfig.CraftBonusFractionOfCraftNumber.Value);
            }

            int total = 0;
            for (int index = 1; index <= maxItems; ++index) {
                float roll = UnityEngine.Random.value;
                Logger.LogDebug($"Bonus crafting roll {index}: {success_chance} >= {roll}");
                if (success_chance < roll) { break; }
                total += bonusAmount;
            }
            return total;
        }

        [HarmonyPatch]
        public static class ReduceDurabilityCost
        {
            static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(Humanoid), nameof(Humanoid.BlockAttack));
                yield return AccessTools.DeclaredMethod(typeof(Attack), nameof(Attack.ProjectileAttackTriggered));
                yield return AccessTools.DeclaredMethod(typeof(Attack), nameof(Attack.DoMeleeAttack));
                yield return AccessTools.DeclaredMethod(typeof(Attack), nameof(Attack.DoNonAttack));
            }

            [HarmonyTranspiler]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward($"Unable to patch durability reduction in {original.Name}.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), nameof(ItemDrop.ItemData.SharedData.m_useDurabilityDrain)))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate(CheckAndReduceDurabilityCost));
                }
                return codeMatcher.Instructions();
            }
        }

        [HarmonyPatch(typeof(InventoryGui))]
        public static class CraftingItemBonusDropsPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(InventoryGui.DoCrafting))]
            static IEnumerable<CodeInstruction> ConstructorTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions, generator);

                // Vanilla rolls its own craft bonus:
                //     int num4 = 0;
                //     if (currentCraftingStation != null && ...) { for (...) { num4 += m_craftBonusAmount; num3 += num4; } }
                // While our own bonus applies (ReplacesCraftBonus) we jump over that whole block. Game updates renumber the
                // locals, so match on opcode families and read the locals out of vanilla instead of naming them.
                if (!codeMatcher.TryMatchStartForward("Unable to patch Crafting bonus.",
                    new CodeMatch(OpCodes.Ldc_I4_0),
                    new CodeMatch(instr => instr.IsStloc()),                        // int num4 = 0;
                    new CodeMatch(instr => instr.IsLdloc()),                        // currentCraftingStation
                    new CodeMatch(OpCodes.Ldnull),
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(UnityEngine.Object), "op_Inequality")),
                    new CodeMatch(instr => instr.opcode == OpCodes.Brfalse || instr.opcode == OpCodes.Brfalse_S))) {
                    return codeMatcher.Instructions();
                }
                int blockStart = codeMatcher.Pos;

                // Where vanilla jumps when it skips the bonus block is exactly where we want to land, so borrow
                // its own branch target instead of counting instructions to the end of the block.
                if (!(codeMatcher.InstructionAt(5).operand is Label afterVanillaBonus)) {
                    Logger.LogWarning("Unable to patch Crafting bonus. Vanilla's bonus block no longer branches to a label. Skipping this patch.");
                    return codeMatcher.Instructions();
                }

                // Vanilla's own "num3 += num4" names the local holding the crafted amount, so read the load and
                // store out of it rather than hardcoding an index the next update will shuffle again.
                if (!codeMatcher.TryMatchStartForward("Unable to patch Crafting bonus.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(InventoryGui), nameof(InventoryGui.m_craftBonusAmount))),
                    new CodeMatch(OpCodes.Add),
                    new CodeMatch(instr => instr.IsStloc()),                        // num4 +=
                    new CodeMatch(instr => instr.IsLdloc()),                        // num3
                    new CodeMatch(instr => instr.IsLdloc()),                        // num4
                    new CodeMatch(OpCodes.Add),
                    new CodeMatch(instr => instr.IsStloc()))) {                     // num3 =
                    return codeMatcher.Instructions();
                }
                CodeInstruction loadAmount = codeMatcher.InstructionAt(3).Clone();
                CodeInstruction storeAmount = codeMatcher.InstructionAt(6).Clone();

                // Insert after "num4 = 0" rather than before it: that leaves the local definitely assigned and
                // leaves any labels pointing at the head of the block on an instruction that still runs.
                codeMatcher.Start().Advance(blockStart + 2).CreateLabel(out Label vanillaBonus).Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    Transpilers.EmitDelegate(Crafting.ReplacesCraftBonus),
                    new CodeInstruction(OpCodes.Brfalse, vanillaBonus),
                    new CodeInstruction(OpCodes.Ldarg_0),
                    loadAmount,
                    Transpilers.EmitDelegate(Crafting.CraftableBonus),
                    storeAmount,
                    new CodeInstruction(OpCodes.Br, afterVanillaBonus));

                return codeMatcher.Instructions();
            }
        }

        [HarmonyPatch(typeof(InventoryGui))]
        public static class CraftingItemRefundPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch("DoCrafting")]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                return InsertCraftingRefund(instructions, "DoCrafting");
            }
        }

        /// <summary>
        /// Equipment made from ingredients that carry a quality level (fish, the base Ashlands weapons) keeps some of it.
        /// DoCrafting passes one local to both Inventory.AddItem and Player.ConsumeResources, and only the first may
        /// change, so this arms a value that the AddItem prefix below applies.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
        public static class CraftedItemQualityPatch {
            [HarmonyPrefix]
            private static void Prefix(InventoryGui __instance) {
                PendingCraftQuality = 0;
                PendingCraftPrefab = null;
                AppliedCraftQuality = 0;
                if (__instance.m_craftRecipe == null) { return; }

                // The same two values DoCrafting itself is about to use, so the tier we price is the tier it spends.
                int multiplier = __instance.m_multiCrafting ? __instance.m_multiCraftAmount : 1;
                int quality = CraftedItemQuality(__instance.m_craftRecipe, __instance.m_craftUpgradeItem, multiplier);
                if (quality <= 0) { return; }

                PendingCraftQuality = quality;
                PendingCraftPrefab = __instance.m_craftRecipe.m_item.gameObject.name;
                Logger.LogDebug($"Ingredient quality earns {PendingCraftPrefab} a quality of {quality}.");
            }

            [HarmonyPostfix]
            private static void Postfix(InventoryGui __instance) {
                if (AppliedCraftQuality > 0 && Player.m_localPlayer != null && DamageText.instance != null) {
                    Vector3 playerUpPos = Player.m_localPlayer.transform.position + Vector3.up;
                    string label = LocalizationManager.Instance.TryTranslate("$craft_quality_bonus");
                    DamageText.instance.ShowText(DamageText.TextType.Bonus, playerUpPos, label.Replace("{0}", AppliedCraftQuality.ToString()), true);
                    __instance.m_craftBonusEffect.Create(playerUpPos, Quaternion.identity, null, 1f, -1);
                }
                // Still armed means DoCrafting returned before the item was added. Either way nothing may survive
                // the call.
                PendingCraftQuality = 0;
                PendingCraftPrefab = null;
                AppliedCraftQuality = 0;
            }
        }

        /// <summary>
        /// Applies the armed quality to the single item the craft creates. Matching on the prefab name keeps this
        /// off anything else added during DoCrafting - the material refund above runs inside the same call, though
        /// that goes through the AddItem(GameObject, int) overload and could not be caught here anyway.
        /// </summary>
        [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), new Type[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i), typeof(bool), typeof(bool), typeof(bool) })]
        public static class CraftedItemQualityAddPatch {
            [HarmonyPrefix]
            private static void Prefix(string name, ref int quality) {
                if (PendingCraftQuality <= 0 || name != PendingCraftPrefab) { return; }

                // One shot: whatever else this craft adds, it adds at its own quality.
                if (quality < PendingCraftQuality) {
                    AppliedCraftQuality = PendingCraftQuality;
                    quality = PendingCraftQuality;
                }
                PendingCraftQuality = 0;
                PendingCraftPrefab = null;
            }
        }

        /// <summary>
        /// Shows the quality the selected recipe would produce. Added to the finished label, since UpdateRecipe's own quality
        /// also sets the material costs, the station level and the button's text.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe))]
        public static class CraftedItemQualityPreviewPatch {
            [HarmonyPostfix]
            private static void Postfix(InventoryGui __instance) {
                if (ValConfig.ScaleCraftedEquipmentQuality.Value == false || Player.m_localPlayer == null) { return; }

                Recipe recipe = __instance.m_selectedRecipe.Recipe;
                if (recipe == null) { return; }

                int quality = CraftedItemQuality(recipe, __instance.m_selectedRecipe.ItemData, IngredientQuality.PanelCraftMultiplier());
                if (quality <= 0) { return; }

                string label = LocalizationManager.Instance.TryTranslate("$craft_quality_bonus");
                __instance.m_recipeName.text = $"{__instance.m_recipeName.text} <color=orange>{label.Replace("{0}", quality.ToString())}</color>";
            }
        }
    }
}