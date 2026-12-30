using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace ImpactfulSkills {
    /// <summary>
    /// Picks which quality of an ingredient a craft spends, for the features that pay out by it (Fishing, Crafting).
    /// Fish carry a quality level (their size), and so do the base Ashlands weapons the infusion recipes use. Vanilla
    /// checks that one quality tier covers a cost, but then removes any tier in inventory order, so a prize fish can go
    /// into a recipe that a small one would have covered. Here the lowest tier that covers the cost is spent. Mods that
    /// take over ConsumeResources (the craft from containers mods) still spend any tier.
    /// </summary>
    internal static class IngredientQuality {

        /// <summary>
        /// What a recipe earns from the quality of its ingredients, one or the other.
        /// </summary>
        internal enum CraftMode {
            None,
            /// <summary>More of the result. <see cref="patches.Fishing"/>.</summary>
            Amount,
            /// <summary>The result at a higher quality level. <see cref="patches.Crafting"/>.</summary>
            ItemQuality,
        }

        // Indexed by quality. Reused, since the crafting panel asks every frame it is open, and grown for mods that raise a
        // max quality past vanilla's 5.
        private static int[] TierCounts = new int[6];
        private static int[] SpareCounts = new int[6];

        internal static bool AnyFeatureEnabled {
            get { return ValConfig.EnableQualityIngredientScaling.Value || ValConfig.ScaleCraftedEquipmentQuality.Value; }
        }

        internal static bool HasQuality(Piece.Requirement requirement) {
            if (requirement == null || requirement.m_resItem == null) { return false; }

            return requirement.m_resItem.m_itemData.m_shared.m_maxQuality > 1;
        }

        /// <summary>
        /// Whether a requirement may earn extra output. Only fish by default, since a mod that raises m_maxQuality on
        /// ordinary materials would otherwise pull half the recipes in.
        /// </summary>
        internal static bool CarriesQuality(Piece.Requirement requirement) {
            if (HasQuality(requirement) == false) { return false; }

            ItemDrop.ItemData.SharedData shared = requirement.m_resItem.m_itemData.m_shared;
            return ValConfig.RestrictQualityScalingToFish.Value == false || shared.m_itemType == ItemDrop.ItemData.ItemType.Fish;
        }

        /// <summary>
        /// Whether a craft at this station charges a requirement, the same filter as Player.ConsumeResources: upgrader
        /// stations spend only the requirements flagged m_upgraderResource, every other station only the rest.
        /// Requirement.GetAmount prices both either way.
        /// </summary>
        internal static bool IsSpentAt(Piece.Requirement requirement, CraftingStation station) {
            if (requirement == null || requirement.m_resItem == null) { return false; }

            return station != null ? station.m_upgrader == requirement.m_upgraderResource : requirement.m_upgraderResource == false;
        }

        /// <summary>
        /// Which payout a recipe earns at this station, and for <see cref="CraftMode.Amount"/> the index of the single
        /// requirement to scale by.
        /// </summary>
        internal static CraftMode Classify(Recipe recipe, CraftingStation station, out int amountIndex) {
            amountIndex = -1;
            if (recipe == null || recipe.m_item == null) { return CraftMode.None; }
            // Vanilla already scales the "any one of these" recipes (fish -> raw fish) through
            // m_qualityResultAmountMultiplier, so those are left entirely alone.
            if (recipe.m_requireOnlyOneIngredient) { return CraftMode.None; }

            Piece.Requirement[] resources = recipe.m_resources;
            if (resources == null) { return CraftMode.None; }

            int qualityRequirements = 0;
            int scalableRequirements = 0;
            int scalableIndex = -1;
            for (int i = 0; i < resources.Length; i++) {
                if (IsSpentAt(resources[i], station) == false || HasQuality(resources[i]) == false) { continue; }
                qualityRequirements++;
                if (CarriesQuality(resources[i]) == false) { continue; }
                scalableRequirements++;
                scalableIndex = i;
            }
            if (qualityRequirements == 0) { return CraftMode.None; }

            // An upgradeable result is equipment.
            if (recipe.m_item.m_itemData.m_shared.m_maxQuality > 1) {
                return ValConfig.ScaleCraftedEquipmentQuality.Value ? CraftMode.ItemQuality : CraftMode.None;
            }

            if (ValConfig.EnableQualityIngredientScaling.Value == false) { return CraftMode.None; }
            // Two or more quality ingredients leaves no single tier to scale the amount by.
            if (qualityRequirements > 1 || scalableRequirements != 1) { return CraftMode.None; }
            if (recipe.m_item.m_itemData.m_shared.m_maxStackSize <= 1 && ValConfig.ScaleNonStackingCraftOutputs.Value == false) { return CraftMode.None; }

            amountIndex = scalableIndex;
            return CraftMode.Amount;
        }

        /// <summary>
        /// How many of the selected recipe the crafting panel is offering. The expression from InventoryGui.UpdateRecipe,
        /// since m_multiCrafting is only set once the craft is pressed.
        /// </summary>
        internal static int PanelCraftMultiplier() {
            InventoryGui gui = InventoryGui.instance;
            if (gui == null || gui.m_selectedRecipe.ItemData != null) { return 1; }

            return ZInput.GetButton("AltPlace") || ZInput.GetButton("JoyLStick") ? gui.m_multiCraftAmount : 1;
        }

        /// <summary>
        /// Whether an item can go into a recipe without the player missing it: not worn, and carrying no custom data,
        /// which is where Epic Loot keeps enchantments and this mod its masterwork and lightweight marks.
        /// </summary>
        private static bool IsSpare(ItemDrop.ItemData item) {
            return item.m_equipped == false && (item.m_customData == null || item.m_customData.Count == 0);
        }

        /// <summary>
        /// The lowest quality tier holding at least <paramref name="required"/> of the item, or 0 when none does. Tiers that
        /// cover it with spare items alone come first. Filters items exactly as Inventory.CountItems does, so this cannot
        /// disagree with the affordability check in Player.HaveRequirementItems.
        /// </summary>
        internal static int SelectTier(Inventory inventory, ItemDrop.ItemData prototype, int required) {
            if (prototype == null) { return 0; }

            return SelectTier(inventory, prototype.m_shared.m_name, prototype.m_shared.m_maxQuality, required);
        }

        internal static int SelectTier(Inventory inventory, string name, int maxQuality, int required) {
            if (inventory == null || name == null || required <= 0) { return 0; }

            if (maxQuality <= 1) { return 0; }
            if (TierCounts.Length < maxQuality + 1) {
                TierCounts = new int[maxQuality + 1];
                SpareCounts = new int[maxQuality + 1];
            }
            Array.Clear(TierCounts, 0, maxQuality + 1);
            Array.Clear(SpareCounts, 0, maxQuality + 1);

            foreach (ItemDrop.ItemData item in inventory.m_inventory) {
                if (item == null || item.m_shared.m_name != name) { continue; }
                if (item.m_worldLevel < Game.m_worldLevel) { continue; }
                if (item.m_quality < 1 || item.m_quality > maxQuality) { continue; }
                TierCounts[item.m_quality] += item.m_stack;
                if (IsSpare(item)) { SpareCounts[item.m_quality] += item.m_stack; }
            }

            for (int quality = 1; quality <= maxQuality; quality++) {
                if (SpareCounts[quality] >= required) { return quality; }
            }
            for (int quality = 1; quality <= maxQuality; quality++) {
                if (TierCounts[quality] >= required) { return quality; }
            }
            return 0;
        }

        /// <summary>
        /// Stands in for the m_inventory.RemoveItem call inside Player.ConsumeResources. Anything without a quality level, a
        /// caller that already chose a tier, or an amount no single tier covers goes to vanilla's own removal.
        /// </summary>
        internal static void RemoveItemAtLowestTier(Inventory inventory, string name, int amount, int itemQuality, bool worldLevelBased) {
            if (AnyFeatureEnabled && itemQuality < 0) {
                // The requirement itself is not on the stack here, but every stack of an item shares one SharedData,
                // so any held stack answers for its max quality.
                ItemDrop.ItemData held = inventory.GetItem(name);
                int tier = held != null ? SelectTier(inventory, name, held.m_shared.m_maxQuality, amount) : 0;
                if (tier > 0) {
                    Logger.LogDebug($"Consuming {amount} {name} from quality tier {tier}.");
                    // OrderBy copies the list, which RemoveItem changes.
                    foreach (ItemDrop.ItemData item in inventory.m_inventory
                        .Where(i => i.m_shared.m_name == name && i.m_quality == tier && (!worldLevelBased || i.m_worldLevel >= Game.m_worldLevel))
                        .OrderBy(i => IsSpare(i) ? 0 : 1)) {
                        int taken = Math.Min(item.m_stack, amount);
                        inventory.RemoveItem(item, taken);
                        amount -= taken;
                        if (amount <= 0) { break; }
                    }
                    return;
                }
            }
            inventory.RemoveItem(name, amount, itemQuality, worldLevelBased);
        }

        /// <summary>
        /// ConsumeResources takes one itemQuality for all requirements, so the removal inside its loop is redirected.
        ///
        /// Not a replacing prefix: the craft from containers mods (CraftFromContainers, AzuCraftyBoxes) already use one, and
        /// HarmonyX runs every later prefix after one returns false, so the recipe would be charged twice. Priority.Last
        /// lets mods that transpile the same call (ValheimPlus) go first, and then this steps aside.
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
        internal static class ConsumeQualityIngredientTierPatch {
            private static readonly MethodInfo InventoryRemoveItemMethod = AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveItem), new Type[] { typeof(string), typeof(int), typeof(int), typeof(bool) });
            private static readonly MethodInfo RemoveItemAtLowestTierMethod = AccessTools.Method(typeof(IngredientQuality), nameof(RemoveItemAtLowestTier));

            [HarmonyTranspiler]
            [HarmonyPriority(Priority.Last)]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                List<CodeInstruction> code = new List<CodeInstruction>(instructions);

                List<CodeInstruction> removals = code.FindAll(instruction => instruction.Calls(InventoryRemoveItemMethod));
                if (removals.Count != 1) {
                    Logger.LogWarning($"Unable to patch ingredient quality consumption. Expected 1 call to Inventory.RemoveItem in Player.ConsumeResources, found {removals.Count}, it was likely replaced by another mod. Skipping this patch, crafts will consume ingredients of any quality tier.");
                    return code;
                }

                removals[0].opcode = OpCodes.Call;
                removals[0].operand = RemoveItemAtLowestTierMethod;
                return code;
            }
        }
    }
}
