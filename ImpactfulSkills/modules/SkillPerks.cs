using ImpactfulSkills.modules.Multiplant;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// Every perk this mod gives a skill, shared by the unlock messages (UnlockMessages), the panel beside the skills
    /// window (SkillPerksPanel) and the compendium page that lists them all (CompendiumSkillPerks).
    ///
    /// A perk only counts while the toggles its feature checks are on. Runtime toggles such as the AOE hotkey are left out.
    /// The level to compare is the boosted one (see SkillCaps), so gear or a status effect can unlock a perk early.
    ///
    /// A perk's name is localized from its Name token, and its explanation from that token with "_description" added.
    /// </summary>
    internal static class SkillPerks
    {
        internal class Perk
        {
            public string Name;
            public Func<bool> Enabled;
            public Func<float> Level;
            public string Description => Name + "_description";
            public bool Reached(float skillLevel) => Level == null || skillLevel >= Level();
            public int UnlockLevel => Level == null ? 0 : Mathf.CeilToInt(Level());
            public string UnlocksAtText => LocalizationManager.Instance.TryTranslate("$compendium_perk_unlocks_at").Replace("{0}", UnlockLevel.ToString());
        }

        internal const string LockedColor = "#8C8C8C";

        internal static string LevelText(float level) => LocalizationManager.Instance.TryTranslate("$compendium_skill_level").Replace("{0}", Mathf.FloorToInt(level).ToString());

        /// <summary>
        /// The perks a skill has with the current settings, in the order they unlock. Empty for a skill that is turned off.
        /// </summary>
        internal static List<Perk> EnabledFor(Skills.SkillType skill) {
            if (DisabledSkills.IsHidden(skill) || !BySkill.TryGetValue(skill, out List<Perk> all)) { return new List<Perk>(); }
            // Stable, so perks unlocking at the same level keep the order Build lists them in.
            return all.Where(perk => perk.Enabled()).OrderBy(perk => perk.UnlockLevel).ToList();
        }

        // Equipping and unequipping gets faster past WeaponSkillEquipRequiredLevel for an item of any skill, so this
        // covers every skill that equippable items use. Shields use Blocking and the fishing rod uses Fishing.
        private static readonly Skills.SkillType[] EquipSkills = {
            Skills.SkillType.Swords, Skills.SkillType.Knives, Skills.SkillType.Clubs, Skills.SkillType.Polearms,
            Skills.SkillType.Spears, Skills.SkillType.Axes, Skills.SkillType.Bows, Skills.SkillType.Crossbows,
            Skills.SkillType.Unarmed, Skills.SkillType.ElementalMagic, Skills.SkillType.BloodMagic,
            Skills.SkillType.Pickaxes, Skills.SkillType.Blocking, Skills.SkillType.Fishing
        };

        // WeaponSkill.cs reduces the stamina of any attack by its item's skill. Bows have their own draw perk, and
        // bows, crossbows and magic weapons spend their stamina drawing, reloading or on eitr rather than on the attack.
        private static readonly Skills.SkillType[] AttackStaminaSkills = {
            Skills.SkillType.Swords, Skills.SkillType.Knives, Skills.SkillType.Clubs, Skills.SkillType.Polearms,
            Skills.SkillType.Spears, Skills.SkillType.Axes, Skills.SkillType.Unarmed, Skills.SkillType.Pickaxes
        };

        private static Dictionary<Skills.SkillType, List<Perk>> perks;
        // Built on first use, since this mod's own skills only get their skill types once they register in Awake.
        internal static Dictionary<Skills.SkillType, List<Perk>> BySkill => perks ??= Build();

        private static Dictionary<Skills.SkillType, List<Perk>> Build() {
            Dictionary<Skills.SkillType, List<Perk>> all = new();
            void Add(Skills.SkillType skill, string name, Func<bool> enabled, Func<float> level = null) {
                if (skill == Skills.SkillType.None) { return; }
                if (!all.TryGetValue(skill, out List<Perk> list)) {
                    list = new List<Perk>();
                    all[skill] = list;
                }
                list.Add(new Perk { Name = name, Enabled = enabled, Level = level });
            }

            Add(Skills.SkillType.WoodCutting, "$perk_woodcutting_damage", () => ValConfig.EnableWoodcutting.Value);
            Add(Skills.SkillType.WoodCutting, "$perk_woodcutting_yield", () => ValConfig.EnableWoodcutting.Value);

            Add(Skills.SkillType.Pickaxes, "$perk_mining_damage", () => ValConfig.EnableMining.Value);
            Add(Skills.SkillType.Pickaxes, "$perk_mining_yield", () => ValConfig.EnableMining.Value);
            Add(Skills.SkillType.Pickaxes, "$unlock_mining_crit",
                () => ValConfig.EnableMining.Value && ValConfig.EnableMiningCritHit.Value,
                () => ValConfig.RequiredLevelForMiningCrit.Value);
            Add(Skills.SkillType.Pickaxes, "$unlock_rockbreaker",
                () => ValConfig.EnableMining.Value && ValConfig.EnableMiningRockBreaker.Value,
                () => ValConfig.RockBreakerRequiredLevel.Value);
            Add(Skills.SkillType.Pickaxes, "$unlock_aoe_mining",
                () => ValConfig.EnableMining.Value && ValConfig.EnableMiningAOE.Value,
                () => ValConfig.MiningAOELevel.Value);

            Add(Skills.SkillType.Sneak, "$perk_sneak_speed", () => ValConfig.EnableStealth.Value);
            Add(Skills.SkillType.Sneak, "$unlock_quiet_movement",
                () => ValConfig.EnableStealth.Value,
                () => ValConfig.SneakNoiseReductionLevel.Value);
            Add(Skills.SkillType.Sneak, "$unlock_backstab",
                () => ValConfig.BackstabActive,
                () => ValConfig.SneakBackstabBonusLevel.Value);

            Add(Skills.SkillType.Run, "$perk_run_speed", () => ValConfig.EnableRun.Value);

            Add(Skills.SkillType.Jump, "$unlock_jump_height",
                () => ValConfig.EnableJump.Value,
                () => ValConfig.JumpHeightRequiredLevel.Value);
            Add(Skills.SkillType.Jump, "$unlock_fall_damage",
                () => ValConfig.EnableJump.Value && ValConfig.EnableFallDamageReduction.Value,
                () => ValConfig.FallDamageReductionRequiredLevel.Value);
            Add(Skills.SkillType.Jump, "$unlock_safe_fall",
                () => ValConfig.EnableJump.Value && ValConfig.EnableFallDamageHeightBonus.Value,
                () => ValConfig.FallDamageHeightRequiredLevel.Value);

            Add(AnimalWhisper.AnimalHandling, "$perk_taming_speed", () => ValConfig.EnableAnimalWhisper.Value);
            Add(AnimalWhisper.AnimalHandling, "$perk_hand_feeding", () => AnimalTaming.HandFeedingEnabled);
            Add(AnimalWhisper.AnimalHandling, "$perk_slaughter_loot", () => ValConfig.EnableAnimalWhisper.Value);
            Add(AnimalWhisper.AnimalHandling, "$unlock_calm_taming",
                () => ValConfig.EnableAnimalWhisper.Value && ValConfig.EnableTamingCalm.Value,
                () => ValConfig.TamingCalmLevel.Value);
            Add(AnimalWhisper.AnimalHandling, "$unlock_better_bees",
                () => ValConfig.EnableBeeBonuses.Value,
                () => ValConfig.BetterBeesLevel.Value);
            Add(AnimalWhisper.AnimalHandling, "$unlock_bees_anywhere",
                () => ValConfig.EnableBeeBiomeUnrestricted.Value,
                () => ValConfig.BeeBiomeUnrestrictedLevel.Value);
            Add(AnimalWhisper.AnimalHandling, "$unlock_bonus_star",
                () => ValConfig.EnableAnimalWhisper.Value && ValConfig.EnableAnimalBonusStar.Value,
                () => ValConfig.AnimalBonusStarRequiredLevel.Value);

            Add(Skills.SkillType.Farming, "$perk_farming_luck", () => ValConfig.EnableGathering.Value);
            Add(Skills.SkillType.Farming, "$perk_scythe_reach", () => ValConfig.EnableGathering.Value);
            Add(Skills.SkillType.Farming, "$perk_planting_stamina", () => true);
            Add(Skills.SkillType.Farming, "$unlock_growth_time",
                () => ValConfig.EnableFarmingGrowthTimeDisplay.Value,
                () => ValConfig.FarmingGrowthTimeDisplayLevel.Value);
            Add(Skills.SkillType.Farming, "$unlock_aoe_harvest",
                () => ValConfig.EnableGathering.Value && ValConfig.EnableGatheringAOE.Value,
                () => ValConfig.FarmingRangeRequiredLevel.Value);
            Add(Skills.SkillType.Farming, "$unlock_multiplant",
                () => ValConfig.EnableFarmingMultiPlant.Value && !PlantGrid.UseOtherPlantGridSystem,
                () => ValConfig.FarmingMultiplantRequiredLevel.Value);
            Add(Skills.SkillType.Farming, "$unlock_plant_anywhere",
                () => ValConfig.EnableFarmingBiomeUnrestricted.Value,
                () => ValConfig.FarmingBiomeUnrestrictedLevel.Value);

            Add(Voyaging.VoyagingSkill, "$perk_sail_speed", () => ValConfig.EnableVoyager.Value);
            Add(Voyaging.VoyagingSkill, "$perk_crew_speed", () => ValConfig.EnableVoyager.Value && ValConfig.EnableFriendsRowSpeedBonus.Value);
            Add(Voyaging.VoyagingSkill, "$perk_exploration", () => ValConfig.EnableVoyager.Value);
            Add(Voyaging.VoyagingSkill, "$unlock_paddle_speed",
                () => ValConfig.EnableVoyager.Value,
                () => ValConfig.VoyagerPaddleSpeedBonusLevel.Value);
            Add(Voyaging.VoyagingSkill, "$unlock_boat_damage",
                () => ValConfig.EnableVoyager.Value && ValConfig.EnableBoatDamageReduction.Value,
                () => ValConfig.BoatDamageReductionLevel.Value);
            Add(Voyaging.VoyagingSkill, "$unlock_sail_wind",
                () => ValConfig.EnableVoyager.Value,
                () => ValConfig.VoyagerReduceCuttingStart.Value);
            Add(Voyaging.VoyagingSkill, "$unlock_impact_resist",
                () => ValConfig.EnableVoyager.Value && ValConfig.VoyagerImpactResistance.Value,
                () => ValConfig.VoyagerImpactResistanceLevel.Value);

            Add(Hauling.HaulingSkill, "$perk_carry_weight", () => ValConfig.EnableHauling.Value && ValConfig.EnableCarryWeightBonus.Value);
            Add(Hauling.HaulingSkill, "$perk_cart_weight", () => ValConfig.EnableHauling.Value && ValConfig.EnableHaulingCartMassReduction.Value);

            foreach (Skills.SkillType skill in AttackStaminaSkills) {
                Add(skill, "$perk_attack_stamina", () => ValConfig.WeaponSkillActive);
            }
            Add(Skills.SkillType.Bows, "$perk_bow_draw", () => ValConfig.WeaponSkillActive);
            Add(Skills.SkillType.Bows, "$perk_distance_xp", () => ValConfig.WeaponSkillActive && ValConfig.EnableBowDistanceXP.Value);
            Add(Skills.SkillType.Crossbows, "$perk_distance_xp", () => ValConfig.WeaponSkillActive && ValConfig.EnableCrossbowDistanceXP.Value);
            foreach (Skills.SkillType skill in EquipSkills) {
                Add(skill, "$unlock_quick_equip",
                    () => ValConfig.QuickEquipActive,
                    () => ValConfig.WeaponSkillEquipRequiredLevel.Value);
            }
            Add(Skills.SkillType.Crossbows, "$unlock_crossbow_pause",
                () => ValConfig.WeaponSkillActive && ValConfig.EnableCrossbowReloadPause.Value,
                () => ValConfig.CrossbowReloadPauseLevel.Value);
            foreach (Skills.SkillType skill in new[] { Skills.SkillType.ElementalMagic, Skills.SkillType.BloodMagic }) {
                Add(skill, "$unlock_crossbow_pause",
                    () => ValConfig.WeaponSkillActive && ValConfig.EnableMagicReloadPause.Value,
                    () => ValConfig.MagicReloadPauseLevel.Value);
            }

            Add(Skills.SkillType.Blocking, "$unlock_block_power",
                () => ValConfig.BlockingActive,
                () => ValConfig.BlockPowerRequiredLevel.Value);
            Add(Skills.SkillType.Blocking, "$unlock_block_stamina",
                () => ValConfig.BlockingActive,
                () => ValConfig.BlockStaminaGainRequiredLevel.Value);

            Add(Skills.SkillType.Swim, "$unlock_swim_speed",
                () => ValConfig.EnableSwimming.Value,
                () => ValConfig.SwimSpeedRequiredLevel.Value);
            Add(Skills.SkillType.Swim, "$unlock_swim_stamina",
                () => ValConfig.EnableSwimming.Value && ValConfig.EnableSwimStaminaCostReduction.Value,
                () => ValConfig.SwimStaminaReductionLevel.Value);
            Add(Skills.SkillType.Swim, "$unlock_swim_equipment",
                () => ValConfig.EnableSwimming.Value && ValConfig.EnableSwimEquipment.Value && !compatibility.UnderTheSea.AllowsEquipment,
                () => ValConfig.SwimEquipmentRequiredLevel.Value);
            // Ranged weapons also need the equipment level.
            Add(Skills.SkillType.Swim, "$unlock_swim_ranged",
                () => ValConfig.EnableSwimming.Value && ValConfig.EnableSwimEquipment.Value && ValConfig.EnableSwimRangedWeapons.Value && !compatibility.UnderTheSea.AllowsEquipment,
                () => Mathf.Max(ValConfig.SwimRangedWeaponsRequiredLevel.Value, ValConfig.SwimEquipmentRequiredLevel.Value));

            Add(Skills.SkillType.Crafting, "$unlock_durability_saves",
                () => ValConfig.EnableCrafting.Value && ValConfig.EnableDurabilityLossPrevention.Value,
                () => ValConfig.DurabilitySaveLevel.Value);
            Add(Skills.SkillType.Crafting, "$unlock_bonus_crafts",
                () => ValConfig.EnableCrafting.Value && ValConfig.EnableBonusItemCrafting.Value,
                () => ValConfig.CraftingBonusCraftsLevel.Value);
            Add(Skills.SkillType.Crafting, "$unlock_material_returns",
                () => ValConfig.EnableCrafting.Value && ValConfig.EnableMaterialReturns.Value,
                () => ValConfig.CraftingMaterialReturnsLevel.Value);
            Add(Skills.SkillType.Cooking, "$perk_food_decay", () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingDegradeReduction.Value);
            Add(Skills.SkillType.Cooking, "$perk_cooking_streak", () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingStreak.Value);
            Add(Skills.SkillType.Cooking, "$unlock_bonus_cooking",
                () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingBonusItems.Value,
                () => ValConfig.RequiredLevelForBonusCookingItems.Value);
            Add(Skills.SkillType.Cooking, "$unlock_food_stamina_regen",
                () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingStaminaRegen.Value,
                () => ValConfig.CookingStaminaRegenRequiredLevel.Value);

            Add(Forging.ForgingSkill, "$unlock_station_tier1",
                () => ValConfig.EnableForging.Value && ValConfig.EnableStationBonusTier1.Value,
                () => ValConfig.StationBonusTier1Level.Value);
            Add(Forging.ForgingSkill, "$unlock_station_tier2",
                () => ValConfig.EnableForging.Value && ValConfig.EnableStationBonusTier2.Value,
                () => ValConfig.StationBonusTier2Level.Value);
            Add(Forging.ForgingSkill, "$unlock_refinement",
                () => ValConfig.EnableForging.Value && ValConfig.EnableRefinementBonus.Value,
                () => ValConfig.RefinementBonusLevel.Value);
            Add(Forging.ForgingSkill, "$forging_masterwork",
                () => ValConfig.EnableForging.Value && ValConfig.EnableMasterwork.Value,
                () => ValConfig.MasterworkLevel.Value);
            Add(Forging.ForgingSkill, "$forging_lightweight",
                () => ValConfig.EnableForging.Value && ValConfig.EnableLightweight.Value,
                () => ValConfig.LightweightLevel.Value);

            Add(Skills.SkillType.BloodMagic, "$unlock_shield_reset",
                () => ValConfig.BloodMagicActive && ValConfig.EnableBloodMagicShieldReset.Value,
                () => ValConfig.BloodMagicShieldResetLevel.Value);

            Add(Skills.SkillType.ElementalMagic, "$unlock_elemental_accuracy",
                () => ValConfig.ElementalMagicActive && ValConfig.EnableElementalMagicSpreadReduction.Value,
                () => ValConfig.ElementalMagicSpreadReductionLevel.Value);

            return all;
        }
    }
}
