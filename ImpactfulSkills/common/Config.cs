using BepInEx;
using BepInEx.Configuration;
using ImpactfulSkills.common;
using ImpactfulSkills.modules;
using ImpactfulSkills.patches;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Jotunn.Extensions;
using static ImpactfulSkills.common.DataObjects;

namespace ImpactfulSkills
{
    internal class ValConfig
    {
        private const bool UseNumberedSections = false;

        public static ConfigFile cfg;
        public static ConfigEntry<bool> EnableDebugMode;

        // Folder under BepInEx/config that holds this mods on-disk data (currently just the Localizations folder).
        public const string cfgFolder = "ImpactfulSkills";

        // Runtime-only (non-persisted) shared toggle for the AOE harvesting, AOE mining and AOE planting features.
        public static bool AOEFeaturesEnabled = true;
        // Local (per-player, NOT server-synced) hotkey that toggles AOEFeaturesEnabled.
        public static ConfigEntry<KeyboardShortcut> AOEToggleHotkey;
        // Unlock messages show only while both the server allows them and the player wants them.
        public static ConfigEntry<bool> EnableUnlockMessages;
        public static ConfigEntry<bool> ShowUnlockMessages;

        public static ConfigEntry<bool> EnableWoodcutting;
        public static ConfigEntry<float> WoodCuttingDmgMod;
        public static ConfigEntry<float> WoodCuttingLootFactor;
        public static ConfigEntry<bool> WoodcuttingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableMining;
        public static ConfigEntry<float> MiningDmgMod;
        public static ConfigEntry<float> MiningLootFactor;
        public static ConfigEntry<float> MiningAOERange;
        public static ConfigEntry<float> MiningAOELevel;
        public static ConfigEntry<bool> EnableMiningAOE;
        public static ConfigEntry<bool> EnableMiningRockBreaker;
        public static ConfigEntry<bool> ProtectLeviathansWhenMined;
        public static ConfigEntry<float> RockBreakerMaxChance;
        public static ConfigEntry<int> RockBreakerRequiredLevel;
        public static ConfigEntry<float> RockBreakerDamage;
        public static ConfigEntry<int> MinehitsPerInterval;
        public static ConfigEntry<float> ChanceForAOEOnHit;
        public static ConfigEntry<bool> SkillLevelBonusEnabledForMiningDropChance;
        public static ConfigEntry<bool> ChanceForAOEOnHitScalesWithSkill;
        public static ConfigEntry<bool> EnableMiningCritHit;
        public static ConfigEntry<int> RequiredLevelForMiningCrit;
        public static ConfigEntry<float> ChanceForMiningCritHit;
        public static ConfigEntry<float> CriticalHitDmgMult;
        public static ConfigEntry<bool> SkipNonRockDropIncreases;
        public static ConfigEntry<bool> ReducedChanceDropsForLowAmountDrops;
        public static ConfigEntry<float> DistanceMiningDropMultiplierChecks;
        public static ConfigEntry<float> RockbreakerSafetyResetTimeout;
        public static ConfigEntry<string> SkipNonRockDropPrefabs;
        public static ConfigEntry<bool> FractionalDropsAsChance;
        public static ConfigEntry<bool> MiningBonusesPastLevel100;

        public static ConfigEntry<bool> EnableStealth;
        public static ConfigEntry<float> SneakSpeedFactor;
        public static ConfigEntry<float> SneakNoiseReductionLevel;
        public static ConfigEntry<float> SneakNoiseReductionFactor;
        public static ConfigEntry<bool> EnableSneakBonusDamage;
        public static ConfigEntry<int> SneakBackstabBonusLevel;
        public static ConfigEntry<float> SneakBackstabBonusFactor;
        public static ConfigEntry<bool> SneakBonusesPastLevel100;

        public static ConfigEntry<bool> EnableRun;
        public static ConfigEntry<float> RunSpeedFactor;
        public static ConfigEntry<bool> RunBonusesPastLevel100;

        public static ConfigEntry<bool> EnableJump;
        public static ConfigEntry<float> JumpHeightFactor;
        public static ConfigEntry<float> JumpHeightRequiredLevel;
        public static ConfigEntry<bool> EnableFallDamageReduction;
        public static ConfigEntry<float> FallDamageReductionFactor;
        public static ConfigEntry<float> FallDamageReductionRequiredLevel;
        public static ConfigEntry<float> FallDamageHeightBonus;
        public static ConfigEntry<float> FallDamageHeightRequiredLevel;
        public static ConfigEntry<bool> EnableFallDamageHeightBonus;
        public static ConfigEntry<bool> JumpBonusesPastLevel100;

        public static ConfigEntry<bool> EnableAnimalWhisper;
        public static ConfigEntry<float> AnimalTamingSpeedFactor;
        public static ConfigEntry<float> TamedAnimalLootIncreaseFactor;
        public static ConfigEntry<float> AnimalHandlingLootRange;
        public static ConfigEntry<bool> AnimalHandlingFractionalDropsAsChance;
        public static ConfigEntry<int> BetterBeesLevel;
        public static ConfigEntry<bool> EnableBeeBonuses;
        public static ConfigEntry<int> BeeBiomeUnrestrictedLevel;
        public static ConfigEntry<bool> EnableBeeBiomeUnrestricted;
        public static ConfigEntry<float> BeeHoneyOutputIncreaseBySkill;
        public static ConfigEntry<float> BeeHarvestXP;
        public static ConfigEntry<float> AnimalBreedingXP;
        public static ConfigEntry<float> AnimalBreedingXPRange;
        public static ConfigEntry<bool> EnableAnimalBonusStar;
        public static ConfigEntry<int> AnimalBonusStarRequiredLevel;
        public static ConfigEntry<float> AnimalBonusStarChance;
        public static ConfigEntry<bool> EnableTamingProgressDisplay;
        public static ConfigEntry<float> TamingProgressDisplayRange;
        public static ConfigEntry<bool> EnableTamingCalm;
        public static ConfigEntry<int> TamingCalmLevel;
        public static ConfigEntry<float> TamingCalmAttackedCooldown;
        public static ConfigEntry<bool> EnableTamingHandFeeding;
        public static ConfigEntry<float> TamingHandFeedCooldown;
        public static ConfigEntry<float> TamingHandFeedMinPercent;
        public static ConfigEntry<float> TamingHandFeedMaxPercent;
        public static ConfigEntry<float> TamingHandFeedXP;
        public static ConfigEntry<bool> AnimalHandlingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableGathering;
        public static ConfigEntry<bool> EnableGatheringAOE;
        public static ConfigEntry<float> GatheringRangeFactor;
        public static ConfigEntry<float> ScytheHarvestRangeMultiplier;
        public static ConfigEntry<int>  FarmingRangeRequiredLevel;
        public static ConfigEntry<string> GatheringLuckLevels;
        public static ConfigEntry<string> GatheringDisallowedItems;
        public static ConfigEntry<string> GatheringAllowedItems;
        public static ConfigEntry<bool> EnableFarmingBiomeUnrestricted;
        public static ConfigEntry<int> FarmingBiomeUnrestrictedLevel;
        public static ConfigEntry<bool> EnableFarmingGrowthTimeDisplay;
        public static ConfigEntry<int> FarmingGrowthTimeDisplayLevel;
        public static ConfigEntry<bool> EnableFarmingMultiPlant;
        public static ConfigEntry<int> FarmingMultiplantRequiredLevel;
        public static ConfigEntry<int> FarmingMultiplantMaxPlantedAtOnce;
        public static ConfigEntry<int> FarmingMultiplantColumnCount;
        public static ConfigEntry<int> FarmingMultiplantCountIncrement;
        public static ConfigEntry<bool> FarmingMultiPlantSnapToExisting;
        public static ConfigEntry<float> FarmingMultiPlantBufferSpace;
        public static ConfigEntry<float> PlantingCostStaminaReduction;
        public static ConfigEntry<float> PlantingSnapDistance;
        public static ConfigEntry<float> PlantingAOEHarvestResetSafety;
        public static ConfigEntry<bool> PreferOtherPlantGrid;
        public static ConfigEntry<string> FarmingSnapStyle;
        public static ConfigEntry<bool> FarmingSnapPreferCardinal;
        public static ConfigEntry<bool> EnableSnappingToOtherPlants;
        public static ConfigEntry<float> FarmingMultiPlantDistanceBufferModifier;
        public static ConfigEntry<bool> FarmingMultiPlantPersistOrientation;
        public static ConfigEntry<bool> FarmingMultiPlantRandomRotation;
        public static ConfigEntry<bool> FarmingMultiPlantCenterRows;
        public static ConfigEntry<bool> FarmingMultiPlantCenterColumns;
        public static ConfigEntry<bool> FarmingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableVoyager;
        public static ConfigEntry<int> VoyagerSkillXPCheckFrequency;
        public static ConfigEntry<float> VoyagerReduceCuttingStart;
        public static ConfigEntry<float> VoyagerCuttingMinAngle;
        public static ConfigEntry<float> VoyagerSailingSpeedFactor;
        public static ConfigEntry<float> VoyagerIncreaseExplorationRadius;
        public static ConfigEntry<float> VoyagerPaddleSpeedBonus;
        public static ConfigEntry<float> VoyagerPaddleSpeedBonusLevel;
        public static ConfigEntry<bool> EnableBoatDamageReduction;
        public static ConfigEntry<int> BoatDamageReductionLevel;
        public static ConfigEntry<float> VoyagerDamageReductionAmount;
        public static ConfigEntry<bool> VoyagerImpactResistance;
        public static ConfigEntry<int> VoyagerImpactResistanceLevel;
        public static ConfigEntry<bool> EnableFriendsRowSpeedBonus;
        public static ConfigEntry<float> MaxFriendsRowSpeedBonus;
        public static ConfigEntry<bool> VoyagerBonusesPastLevel100;

        public static ConfigEntry<bool> EnableWeaponSkill;
        public static ConfigEntry<float> WeaponSkillStaminaReduction;
        public static ConfigEntry<float> WeaponSkillBowDrawStaminaCostReduction;
        public static ConfigEntry<float> WeaponSkillParryBonus;
        public static ConfigEntry<float> WeaponSkillEquipSpeedFactor;
        public static ConfigEntry<int> WeaponSkillEquipRequiredLevel;
        public static ConfigEntry<bool> EnableCrossbowReloadPause;
        public static ConfigEntry<int> CrossbowReloadPauseLevel;
        public static ConfigEntry<bool> EnableMagicReloadPause;
        public static ConfigEntry<int> MagicReloadPauseLevel;
        public static ConfigEntry<bool> EnableCrossbowDistanceXP;
        public static ConfigEntry<float> CrossbowDistanceXPMaxBonus;
        public static ConfigEntry<float> CrossbowDistanceXPMaxDistance;
        public static ConfigEntry<bool> EnableBowDistanceXP;
        public static ConfigEntry<float> BowDistanceXPMaxBonus;
        public static ConfigEntry<float> BowDistanceXPMinDistance;
        public static ConfigEntry<float> BowDistanceXPMaxDistance;
        public static ConfigEntry<float> BowDistanceXPCurve;
        public static ConfigEntry<bool> WeaponSkillBonusesPastLevel100;

        public static ConfigEntry<bool> EnableCooking;
        public static ConfigEntry<bool> EnableCookingDegradeReduction;
        public static ConfigEntry<bool> EnableCookingBonusItems;
        public static ConfigEntry<float> ChanceForCookingBonusItems;
        public static ConfigEntry<int> RequiredLevelForBonusCookingItems;
        public static ConfigEntry<int> CookingBonusItemMaxAmount;
        public static ConfigEntry<float> CookingBurnReduction;
        public static ConfigEntry<bool> EnableCookingStreak;
        public static ConfigEntry<float> CookingStreakBonusPerFood;
        public static ConfigEntry<float> CookingStreakMaxBonus;
        public static ConfigEntry<float> CookingStreakTimeout;
        public static ConfigEntry<bool> CookingStreakShowText;
        public static ConfigEntry<bool> EnableCookingEatXP;
        public static ConfigEntry<float> CookingEatXPPerFoodStat;
        public static ConfigEntry<bool> EnableCookingStaminaRegen;
        public static ConfigEntry<int> CookingStaminaRegenRequiredLevel;
        public static ConfigEntry<float> CookingStaminaRegenFactor;
        public static ConfigEntry<bool> CookingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableHauling;
        public static ConfigEntry<bool> EnableCarryWeightBonus;
        public static ConfigEntry<float> HaulingMaxWeightBonus;
        public static ConfigEntry<bool> EnableHaulingCartMassReduction;
        public static ConfigEntry<float> HaulingCartMassReduction;
        public static ConfigEntry<float> HaulingXPRate;
        public static ConfigEntry<int> HaulingXPCheckInterval;
        public static ConfigEntry<float> HaulingXPMinDistance;
        public static ConfigEntry<bool> EnableHaulingCarryWeightXP;
        public static ConfigEntry<float> HaulingCarryWeightXPMinWeight;
        public static ConfigEntry<float> HaulingCarryWeightXPRate;
        public static ConfigEntry<float> HaulingMaxLoadRatio;
        public static ConfigEntry<bool> HaulingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableBloodMagic;
        public static ConfigEntry<float> BloodMagicXPForShieldDamageRatio;
        public static ConfigEntry<float> BloodMagicXP;
        public static ConfigEntry<bool> EnableBloodMagicShieldReset;
        public static ConfigEntry<int> BloodMagicShieldResetLevel;

        public static ConfigEntry<bool> EnableElementalMagic;
        public static ConfigEntry<bool> EnableElementalMagicSpreadReduction;
        public static ConfigEntry<int> ElementalMagicSpreadReductionLevel;
        public static ConfigEntry<float> ElementalMagicProjectileSpreadReduction;

        public static ConfigEntry<bool> EnableKnowledgeSharing;
        public static ConfigEntry<float> AnimalTamingSkillGainRate;
        public static ConfigEntry<float> VoyagerSkillGainRate;
        public static ConfigEntry<float> SharedKnowledgeSkillBonusRate;
        public static ConfigEntry<float> SharedKnowledgeCap;
        public static ConfigEntry<string> SharedKnowledgeIgnoreList;
        public static ConfigEntry<string> AdditionalSkillNames;

        public static ConfigEntry<bool> EnableCrafting;
        public static ConfigEntry<bool> EnableDurabilitySaves;
        public static ConfigEntry<bool> ScaleDurabilitySaveBySkillLevel;
        public static ConfigEntry<bool> EnableDurabilityLossPrevention;
        public static ConfigEntry<int> DurabilitySaveLevel;
        public static ConfigEntry<float> ChanceForDurabilityLossPrevention;
        public static ConfigEntry<int> CraftingMaxBonus;
        public static ConfigEntry<float> CraftingBonusChance;
        public static ConfigEntry<bool> EnableBonusItemCrafting;
        public static ConfigEntry<bool> EnableCraftBonusAsFraction;
        public static ConfigEntry<float> CraftBonusFractionOfCraftNumber;
        public static ConfigEntry<int> CraftingBonusCraftsLevel;
        public static ConfigEntry<bool> EnableMaterialReturns;
        public static ConfigEntry<int> CraftingMaterialReturnsLevel;
        public static ConfigEntry<float> MaxCraftingMaterialReturnPercent;
        public static ConfigEntry<float> ChanceForMaterialReturn;
        public static ConfigEntry<bool> RefundIdolsFromCrafting;
        public static ConfigEntry<bool> RefundForgeOfPotentialIdols;
        public static ConfigEntry<bool> ScaleCraftedEquipmentQuality;
        public static ConfigEntry<bool> CraftingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableForging;
        public static ConfigEntry<bool> EnableStationBonusTier1;
        public static ConfigEntry<int> StationBonusTier1Level;
        public static ConfigEntry<string> StationBonusTier1Stations;
        public static ConfigEntry<int> StationBonusTier1Amount;
        public static ConfigEntry<bool> EnableStationBonusTier2;
        public static ConfigEntry<int> StationBonusTier2Level;
        public static ConfigEntry<string> StationBonusTier2Stations;
        public static ConfigEntry<int> StationBonusTier2Amount;
        public static ConfigEntry<bool> EnableRefinementBonus;
        public static ConfigEntry<int> RefinementBonusLevel;
        public static ConfigEntry<float> RefineSuccessChanceBonus;
        public static ConfigEntry<float> RefineBreakChanceReduction;
        public static ConfigEntry<float> RefineBreakRefundBonus;
        public static ConfigEntry<bool> EnableRefinementDecay;
        public static ConfigEntry<int> RefineDecayStartLevel;
        public static ConfigEntry<float> RefineDecayRate;
        public static ConfigEntry<bool> CapRefinedBreakRefund;
        public static ConfigEntry<bool> RollRefinementsWhenAttempted;
        public static ConfigEntry<bool> EnableMasterwork;
        public static ConfigEntry<int> MasterworkLevel;
        public static ConfigEntry<float> MasterworkStatBonus;
        public static ConfigEntry<bool> EnableLightweight;
        public static ConfigEntry<int> LightweightLevel;
        public static ConfigEntry<float> LightweightWeightReduction;
        public static ConfigEntry<float> LightweightMovementPenaltyReduction;
        public static ConfigEntry<float> LightweightNoPenaltyStatBonus;
        public static ConfigEntry<string> ForgingStationXPWeights;
        public static ConfigEntry<float> ForgingStationCraftXP;
        public static ConfigEntry<float> ForgingEquipmentCraftXP;
        public static ConfigEntry<float> ForgingUpgradeXP;
        public static ConfigEntry<float> ForgingRefineAttemptXP;
        public static ConfigEntry<float> ForgingRefineSuccessXPMultiplier;
        public static ConfigEntry<string> ForgingNoXPItems;
        public static ConfigEntry<string> ForgingMetalIngredients;
        public static ConfigEntry<float> ForgingNonMetalXPMultiplier;
        public static ConfigEntry<bool> ForgingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableSwimming;
        public static ConfigEntry<int> SwimSpeedRequiredLevel;
        public static ConfigEntry<float> SwimmingSpeedFactor;
        public static ConfigEntry<bool> EnableSwimStaminaCostReduction;
        public static ConfigEntry<int> SwimStaminaReductionLevel;
        public static ConfigEntry<float> SwimStaminaCostReductionFactor;
        public static ConfigEntry<bool> EnableSwimEquipment;
        public static ConfigEntry<int> SwimEquipmentRequiredLevel;
        public static ConfigEntry<bool> EnableSwimRangedWeapons;
        public static ConfigEntry<int> SwimRangedWeaponsRequiredLevel;
        public static ConfigEntry<bool> SwimmingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableBlocking;
        public static ConfigEntry<int> BlockPowerRequiredLevel;
        public static ConfigEntry<float> BlockPowerFactor;
        public static ConfigEntry<int> BlockStaminaGainRequiredLevel;
        public static ConfigEntry<float> BlockStaminaGainFactor;
        public static ConfigEntry<bool> EnableParryStaminaGain;
        public static ConfigEntry<bool> BlockingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableQualityIngredientScaling;
        public static ConfigEntry<float> QualityIngredientOutputMultiplier;
        public static ConfigEntry<bool> RestrictQualityScalingToFish;
        public static ConfigEntry<bool> ScaleNonStackingCraftOutputs;
        public static ConfigEntry<bool> FishingBonusesPastLevel100;

        public static ConfigEntry<bool> EnableDodge;
        public static ConfigEntry<bool> DodgeBonusesPastLevel100;

        public static ConfigEntry<bool> EnableRide;
        public static ConfigEntry<bool> RideBonusesPastLevel100;


        public static ConfigEntry<bool> EnableExtraStamina;
        public static ConfigEntry<float> ExtraStaminaPerSkill;
        public static ConfigEntry<StatGains.BonusStaminaSkills> EnableExtraStaminaSkills;

        public static ConfigEntry<bool> EnableExtraEitr;
        public static ConfigEntry<float> ExtraEitrPerSkill;
        public static ConfigEntry<StatGains.BonusEitrSkills> EnableExtraEitrSkills;

        // Custom ZRPCs for network state
        internal static CustomRPC SkillIncreaseXP;


        public ValConfig(ConfigFile cf)
        {
            // ensure all the config values are created
            cfg = cf;
            // Each Bind would otherwise rewrite the whole file, so bind everything and write it once.
            BeginBatchBind();
            CreateConfigValues(cf);
            EndBatchBind(true);
            Logger.setDebugLogging(EnableDebugMode.Value);
            SetupMainFileWatcher();

            SkillIncreaseXP = NetworkManager.Instance.AddRPC("ISKILL_XP_GRANT", OnServerReceiveXPRequest, OnClientReceiveXPGrant);
        }

        private void CreateConfigValues(ConfigFile Config)
        {
            // Debugmode
            EnableDebugMode = Config.BindConfigInOrder(
                "Client config", "EnableDebugMode", false, "Enables Debug logging.", synced: false, configAttributes: new ConfigurationManagerAttributes { IsAdvanced = true }, sectionOrder: UseNumberedSections
            );
            EnableDebugMode.SettingChanged += Logger.enableDebugLogging;
            AOEToggleHotkey = BindClientConfig("Client config", "AOEToggleHotkey",
                new KeyboardShortcut(UnityEngine.KeyCode.N),
                "Hotkey to toggle AOE harvesting, AOE mining and AOE planting on/off. In the crafting window it instead toggles whether what you craft is made lightweight, once your forging is high enough.");
            ShowUnlockMessages = BindClientConfig("Client config", "ShowUnlockMessages", true, "Shows a message in the middle of the screen when one of your skill level-ups unlocks one of this mod's features, if the server allows it with EnableUnlockMessages.");
           
            EnableUnlockMessages = BindServerConfig("Notifications", "EnableUnlockMessages", true, "Shows each player a message in the middle of the screen when a skill level-up unlocks one of this mod's features. Turning this off hides them for everyone; each player can also turn them off for themselves with ShowUnlockMessages.");

            // Animal Handling
            EnableAnimalWhisper = BindServerConfig("AnimalHandling", "EnableAnimalWhisper", true, "Enable animal handling skill changes. While disabled the skill is hidden from the skills panel, and players keep their level for when it is enabled again.");
            AnimalTamingSpeedFactor = BindServerConfig("AnimalHandling", "AnimalTamingSpeedFactor", 6f, "How much your animal handling skill speeds up taming. This is the taming speed at level 100: 1 is vanilla (no bonus), 6 is 6x, so a creature that takes 30 minutes to tame takes 5. In multiplayer the skill of the player closest to the creature counts.", false, 1f, 10f);
            TamedAnimalLootIncreaseFactor = BindServerConfig("AnimalHandling", "TamedAnimalLootIncreaseFactor", 3f, "How much the animal handling skill improves your loot from tamed creatures. This multiplies the loot the creature would actually have dropped, so it includes its star level, the world resource rate and anything other loot mods change. 1 is vanilla (no bonus), 3 is 3x the loot at level 100", false, 1f, 10f);
            AnimalHandlingLootRange = BindServerConfig("AnimalHandling", "AnimalHandlingLootRange", 20f, "How close you must be to a tamed creature when it dies to gain the slaughter XP and the bonus loot.", false, 1f, 100f);
            AnimalHandlingFractionalDropsAsChance = BindServerConfig("AnimalHandling", "AnimalHandlingFractionalDropsAsChance", true, "When enabled, a bonus that works out to less than one item becomes a chance at one item. When disabled it is rounded to the nearest whole item, so small drops give nothing at low skill.");
            EnableBeeBonuses = BindServerConfig("AnimalHandling", "EnableBeeBonuses", true, "Enables Animal Handling bonuses related to Bees.");
            BetterBeesLevel = BindServerConfig("AnimalHandling", "BetterBeesLevel", 15, "The level at which Bee productivity traits kick in", false, 0, 100);
            BeeHoneyOutputIncreaseBySkill = BindServerConfig("AnimalHandling", "BeeHoneyOutputIncreaseBySkill", 1f, "At level 100 skill, and 1.0 this results in a 100% increase in honey gathered.");
            EnableBeeBiomeUnrestricted = BindServerConfig("AnimalHandling", "EnableBeeBiomeUnrestricted", true, "At the specified level, beeshives built by you can produce honey in any biome.");
            BeeBiomeUnrestrictedLevel = BindServerConfig("AnimalHandling", "BeeBiomeUnrestrictedLevel", 25, "At this level, if enabled, beehives built by you can produce honey in any biome.", false, 0, 100);
            BeeHarvestXP = BindServerConfig("AnimalHandling", "BeeHarvestXP", 2f, "The amount of xp for Animal handling provided by harvesting a single honey from a beehive", false, 0f, 20f);
            AnimalBreedingXP = BindServerConfig("AnimalHandling", "AnimalBreedingXP", 5f, "AnimalHandling XP granted to each nearby player when a tamed animal becomes pregnant or gives birth.", false, 0f, 50f);
            AnimalBreedingXPRange = BindServerConfig("AnimalHandling", "AnimalBreedingXPRange", 30f, "How close a player must be to a breeding animal to gain the breeding XP, and to give its offspring a chance at a bonus star.", false, 1f, 100f);
            EnableAnimalBonusStar = BindServerConfig("AnimalHandling", "EnableAnimalBonusStar", true, "At high Animal Handling, a creature you tame or breed has a chance to gain an extra star. The player closest to the creature rolls with their own skill. Creatures never go past 2 stars this way unless Star Level System is installed.");
            AnimalBonusStarRequiredLevel = BindServerConfig("AnimalHandling", "AnimalBonusStarRequiredLevel", 75, "The Animal Handling level needed before tamed and bred creatures can gain a bonus star.", false, 0, 100);
            AnimalBonusStarChance = BindServerConfig("AnimalHandling", "AnimalBonusStarChance", 0.25f, "The chance a creature you tame or breed gains a bonus star, at Animal Handling 100. Scales with your skill, so at level 75 it is three quarters of this.", false, 0f, 1f);
            // Client sided config, so a player who already gets taming progress from another mod can turn this off on any server
            EnableTamingProgressDisplay = BindClientConfig("AnimalHandling", "EnableTamingProgressDisplay", true, "Shows the taming progress of the creature you are taming above your stamina bar, so you can follow it from a distance. Shows the creature you are looking at, or else the closest one being tamed. This is a per player setting.");
            TamingProgressDisplayRange = BindClientConfig("AnimalHandling", "TamingProgressDisplayRange", 40f, "How far away, in meters, a creature being tamed can be and still have its taming progress shown. This is a per player setting.", false, 5f, 100f);
            EnableTamingCalm = BindServerConfig("AnimalHandling", "EnableTamingCalm", true, "Once you reach TamingCalmLevel, a creature being tamed is not frightened by you as long as it has food nearby or is still fed, and has not been attacked recently.");
            TamingCalmLevel = BindServerConfig("AnimalHandling", "TamingCalmLevel", 15, "The Animal Handling level at which creatures being tamed stay calm around you.", false, 0, 100);
            TamingCalmAttackedCooldown = BindServerConfig("AnimalHandling", "TamingCalmAttackedCooldown", 60f, "How many seconds after being attacked a creature being tamed ignores TamingCalmLevel and reacts to players normally. Near misses from arrows and other projectiles count as attacks.", false, 0f, 600f);
            EnableTamingHandFeeding = BindServerConfig("AnimalHandling", "EnableTamingHandFeeding", true, "Using a food a creature eats on it from your hotbar, while looking at it, feeds it by hand. This feeds it and adds to its taming progress. A frightened creature refuses the food.");
            TamingHandFeedCooldown = BindServerConfig("AnimalHandling", "TamingHandFeedCooldown", 30f, "How many seconds a creature must wait after being hand fed, by anyone, before it can be hand fed again. This does not change with skill level.", false, 5f, 300f);
            TamingHandFeedMinPercent = BindServerConfig("AnimalHandling", "TamingHandFeedMinPercent", 2f, "The taming progress, in percent of the full taming time, that a hand feeding gives at Animal Handling 0.", false, 0f, 50f);
            TamingHandFeedMaxPercent = BindServerConfig("AnimalHandling", "TamingHandFeedMaxPercent", 25f, "The taming progress, in percent of the full taming time, that a hand feeding gives at Animal Handling 100. It grows evenly from TamingHandFeedMinPercent as your skill rises.", false, 0f, 50f);
            TamingHandFeedXP = BindServerConfig("AnimalHandling", "TamingHandFeedXP", 3f, "The Animal Handling XP gained for each hand feeding.", false, 0f, 50f);
            AnimalHandlingBonusesPastLevel100 = BindServerConfig("AnimalHandling", "AnimalHandlingBonusesPastLevel100", false, PastLevel100Description("Animal Handling"));


            // Blocking
            EnableBlocking = BindServerConfig("Blocking", "EnableBlocking", true, "Enable blocking skill changes.");
            BlockPowerRequiredLevel = BindServerConfig("Blocking", "BlockPowerRequiredLevel", 25, "The level that BlockPowerFactor start being applied based on your skill", true, 0, 100);
            BlockPowerFactor = BindServerConfig("Blocking", "BlockPowerFactor", .75f, "The factor that blocking power increases after reaching the BlockRequiredLevel. Vanilla is .5f", true, 0.5f, 2f);
            BlockStaminaGainRequiredLevel = BindServerConfig("Blocking", "BlockStaminaGainRequiredLevel", 40, "The level that BlockStaminaGainFactor starts being applied base on your skill", true, 0, 100);
            BlockStaminaGainFactor = BindServerConfig("Blocking", "BlockStaminaGainFactor", .5f, "How much of the stamina each block cost is given back, at blocking level 100. This is scaled by your blocking level. 0.5 gives back half of what a block cost at level 100, 2 gives back twice what it cost.", true, .5f, 2f);
            EnableParryStaminaGain = BindServerConfig("Blocking", "EnableParryStaminaGain", false, "Enable stamina gain on parry. Value based off BlockStaminaGainFactor");
            BlockingBonusesPastLevel100 = BindServerConfig("Blocking", "BlockingBonusesPastLevel100", false, PastLevel100Description("Blocking"));


            // Blood Magic
            EnableBloodMagic = BindServerConfig("BloodMagic", "EnableBloodMagic", true, "Enable blood magic skill changes.");
            BloodMagicXPForShieldDamageRatio = BindServerConfig("BloodMagic", "BloodMagicXPForShieldDamageRatio", 50f, "How much XP is gained for shield damage. 50 is once every 50 damage.", false, 1f, 200f);
            BloodMagicXP = BindServerConfig("BloodMagic", "BloodMagicXP", 1f, "How much XP is gained, used by other blood magic skill settings.", false, 0.1f, 10f);
            EnableBloodMagicShieldReset = BindServerConfig("BloodMagic", "EnableBloodMagicShieldReset", true, "Whether applying a new shield to someone who already has a shield will reset the total damage that the shield can absorb. In vanilla, refreshing a shield only extends the duration and does not reset total damage that it can absorb.");
            BloodMagicShieldResetLevel = BindServerConfig("BloodMagic", "BloodMagicShieldResetLevel", 50, "The minimum blood magic skill level required to be able to reset shield health when reapplying a shield. Has no effect if blood magic skill changes are not enabled or BloodMagicShieldReset is not enabled.", false, 1, 100);

            // Elemental Magic
            EnableElementalMagic = BindServerConfig("ElementalMagic", "EnableElementalMagic", true, "Enable elemental magic skill changes.");
            EnableElementalMagicSpreadReduction = BindServerConfig("ElementalMagic", nameof(EnableElementalMagicSpreadReduction), true, "Enable reducing the spread of projectiles fired from weapons that use the elemental magic skill as your skill level increases.");
            ElementalMagicSpreadReductionLevel = BindServerConfig("ElementalMagic", nameof(ElementalMagicSpreadReductionLevel), 25, "The elemental magic skill level at which projectile spread reduction starts being applied. Below this level elemental magic weapons have their normal spread.", false, 0, 100);
            ElementalMagicProjectileSpreadReduction = BindServerConfig("ElementalMagic", nameof(ElementalMagicProjectileSpreadReduction), 0.5f, "How much the spread of projectiles is reduced based on your elemental magic skill level at level 100. 0.5 will make level 100 elemental magic weapons have 50% less spread. Vanilla is 0.0.", false, 0.0f, 1f);
            
            
            // Cooking
            EnableCooking = BindServerConfig("Cooking", "EnableCooking", true, "Enable cooking skill changes.");
            EnableCookingDegradeReduction = BindServerConfig("Cooking", "EnableCookingDegradeReduction", true, "When enabled, cooking contributes to preventing food from degrading over time.");
            EnableCookingBonusItems = BindServerConfig("Cooking", "EnableCookingBonusItems", true, "Enables or disables getting bonuse food items.");
            RequiredLevelForBonusCookingItems = BindServerConfig("Cooking", "RequiredLevelForBonusCookingItems", 10, "Minimum level to start crafting bonus food items.", false, 0, 100);
            ChanceForCookingBonusItems = BindServerConfig("Cooking", "ChanceForCookingBonusItems", 0.4f, "The chance to craft bonus food items at level 100. 0.4 is a 40% chance.", valmax: 1f);
            CookingBonusItemMaxAmount = BindServerConfig("Cooking", "CookingBonusItemMaxAmount", 3, "The maximum number of cooked items you can recieve as a bonus, each item is an additional chance roll", true, 0, 10);
            CookingBurnReduction = BindServerConfig("Cooking", "CookingBurnReduction", 0.5f, "How much offset is applied to diminishing returns for food, scaled by the players cooking skill. At 1 and cooking 100 food never degrades.", valmin: 0.1f, valmax: 1f);
            EnableCookingStreak = BindServerConfig("Cooking", "EnableCookingStreak", true, "Enables the cooking streak. Cooking several foods in a row grants bonus cooking XP that ramps up with each food cooked. Crafting at the cauldron and taking cooked food off a cooking station or oven both count.");
            CookingStreakBonusPerFood = BindServerConfig("Cooking", "CookingStreakBonusPerFood", 0.1f, "How much bonus cooking XP each consecutive food adds to the next one cooked. 0.1 is 10% more XP per food in the streak.", false, 0f, 1f);
            CookingStreakMaxBonus = BindServerConfig("Cooking", "CookingStreakMaxBonus", 1f, "The largest bonus a cooking streak can reach. 1 is double XP.", false, 0f, 10f);
            CookingStreakTimeout = BindServerConfig("Cooking", "CookingStreakTimeout", 120f, "How many seconds you can go without cooking before the streak ends. Crafting other things or placing raw food on a station does not end it. 0 means the streak never ends.", false, 0f, 600f);
            CookingStreakShowText = BindClientConfig("Cooking", "CookingStreakShowText", true, "Shows a popup with the current cooking streak bonus as it climbs. This is a per player setting.");
            EnableCookingEatXP = BindServerConfig("Cooking", "EnableCookingEatXP", true, "Grants cooking XP when you eat food, scaled by the total health, stamina and eitr the food provides.");
            CookingEatXPPerFoodStat = BindServerConfig("Cooking", "CookingEatXPPerFoodStat", 0.01f, "Cooking XP gained per point of food stats (health + stamina + eitr) when eating. At 0.01 a 40 health 30 stamina food gives 0.7 XP, about the same as taking one item off a cooking station.", valmax: 1f);
            EnableCookingStaminaRegen = BindServerConfig("Cooking", "EnableCookingStaminaRegen", true, "Food that regenerates health also regenerates stamina once your cooking reaches CookingStaminaRegenRequiredLevel. This adds to your normal stamina regen, so it pauses and is boosted by the same things.");
            CookingStaminaRegenRequiredLevel = BindServerConfig("Cooking", "CookingStaminaRegenRequiredLevel", 25, "The cooking level at which food starts regenerating stamina.", false, 0, 100);
            CookingStaminaRegenFactor = BindServerConfig("Cooking", "CookingStaminaRegenFactor", 0.25f, "How much stamina per second the food you have eaten regenerates, as a share of its healing, at cooking level 100. Scales with your cooking level. 0.25 is a quarter, so food that heals 4 health every 10 seconds also regenerates 1 stamina every second.", false, 0f, 2f);
            CookingBonusesPastLevel100 = BindServerConfig("Cooking", "CookingBonusesPastLevel100", false, PastLevel100Description("Cooking"));


            // Crafting
            EnableCrafting = BindServerConfig("Crafting", "EnableCrafting", true, "Enable crafting skill changes.");
            EnableDurabilityLossPrevention = BindServerConfig("Crafting", "EnableDurabilityLossPrevention", true, "Enables durability reduction prevention that can scale with player skill.");
            EnableDurabilitySaves = BindServerConfig("Crafting", "EnableDurabilitySaves", true, "Enables reducing how often you use durability for your items.");
            DurabilitySaveLevel = BindServerConfig("Crafting", "DurabilitySaveLevel", 25, "Level requirement to enable durability saves.", false, 0, 150);
            ChanceForDurabilityLossPrevention = BindServerConfig("Crafting", "ChanceForDurabilityLossPrevention", 0.25f, "Chance that you will not use durability on use.", valmax: 1f);
            ScaleDurabilitySaveBySkillLevel = BindServerConfig("Crafting", "ScaleDurabilitySaveBySkillLevel", true, "Reduces MaxChanceForDurabilityPreserveOnUse based on level, at lvl 50 crafting MaxChanceForDurabilityPreserveOnUse is 50% of its value.");
            EnableBonusItemCrafting = BindServerConfig("Crafting", "EnableBonusItemCrafting", true, "Enables crafting bonus items.");
            CraftingBonusCraftsLevel = BindServerConfig("Crafting", "CraftingBonusCraftsLevel", 50, "The level at which you can start getting bonus crafts.", false, 0, 100);
            CraftingMaxBonus = BindServerConfig("Crafting", "CraftingMaxBonus", 3, "The maximum number of additional bonus crafts you can get from crafting an item", false, 0, 150);
            CraftingBonusChance = BindServerConfig("Crafting", "CraftingBonusChance", 0.3f, "The chance to get a bonus craft when crafting an item. 0.5 is a 50% chance to get a bonus craft at level 100. Bonus crafting success can stack up to the CraftingMaxBonus times.", false, 0, 1f);
            EnableCraftBonusAsFraction = BindServerConfig("Crafting", "EnableCraftBonusAsFraction", true, "Enable crafting bonus as a fraction of the number crafted (for recipes where the result is more than 1). If disabled, the bonus is always 1 item.");
            CraftBonusFractionOfCraftNumber = BindServerConfig("Crafting", "CraftBonusFractionOfCraftNumber", 0.25f, "If the number of items crafted by the recipe is greater than 1, a percentage of the number crafted is used for the bonus. This determines that percentage. Eg: craft 20 arrows (1 craft) a .25 value would give you 5 arrows for 1 bonus craft.");
            EnableMaterialReturns = BindServerConfig("Crafting", "EnableMaterialReturns", true, "Enable material returns from crafting.");
            CraftingMaterialReturnsLevel = BindServerConfig("Crafting", "CraftingMaterialReturnsLevel", 75, "The level at which material returns start being applied based on your skill", false, 0, 100);
            MaxCraftingMaterialReturnPercent = BindServerConfig("Crafting", "MaxCraftingMaterialReturnPercent", 0.3f, "The maximum percentage of materials that can be returned from crafting. 0.5 is 50% at level 100.", valmax: 1f);
            ChanceForMaterialReturn = BindServerConfig("Crafting", "ChanceForMaterialReturn", 0.15f, "The chance to return materials when crafting an item. 0.25 is a 25% chance to return materials at level 100.", valmax: 1f);
            RefundIdolsFromCrafting = BindServerConfig("Crafting", "RefundIdolsFromCrafting", false, "Material returns from crafting a new item can also hand back the Forge of Potential idol its recipe lists. Crafting at a regular station never uses the idol up, so this hands out idols that were not spent. Upgrades never return the idol, they only return materials the upgrade cost.");
            RefundForgeOfPotentialIdols = BindServerConfig("Crafting", "RefundForgeOfPotentialIdols", false, "Refining an item at the Forge of Potential can trigger a material return, which only ever hands back the idol the refinement used. While disabled the Forge of Potential never triggers material returns.");
            ScaleCraftedEquipmentQuality = BindServerConfig("Crafting", "ScaleCraftedEquipmentQuality", true, "Recipes that consume an item carrying a quality level and produce equipment now craft that equipment at a higher quality instead of producing more of it. The quality granted is the average quality of the ingredients spent, rounded down, and is still capped by what your crafting station could normally build. The fishing hat made from twelve good fish comes out upgraded, and infusing an Ashlands weapon carries its star level over instead of resetting it to one. Crafting always spends the lowest quality ingredient that covers the recipe, so this never eats your best one when a worse one would do.");
            CraftingBonusesPastLevel100 = BindServerConfig("Crafting", "CraftingBonusesPastLevel100", false, PastLevel100Description("Crafting", "Can make crafting refunds hand back more materials than a craft costs."));


            // Dodge
            EnableDodge = BindServerConfig("Dodge", nameof(EnableDodge), true, "Enable dodge skill changes.");
            DodgeBonusesPastLevel100 = BindServerConfig("Dodge", nameof(DodgeBonusesPastLevel100), false, PastLevel100Description("Dodge"));


            // Fishing
            EnableQualityIngredientScaling = BindServerConfig("Fishing", "EnableQualityIngredientScaling", true, "Recipes that take a whole fish now produce more when a higher quality fish is used, and always spend the lowest quality fish that can cover the recipe. Vanilla only pays out for fish quality when turning a fish into raw fish, and will otherwise happily consume your best catch for the same result a quality 1 fish gives.");
            QualityIngredientOutputMultiplier = BindServerConfig("Fishing", "QualityIngredientOutputMultiplier", 1f, "How strongly fish quality increases the crafted amount. 1 is one extra result per quality level above 1, so a quality 5 anglerfish makes 5 fish wraps instead of 1. Multiplies the recipes own quality result multiplier, so recipes tuned by other mods keep their own scaling.", false, 0f, 10f);
            RestrictQualityScalingToFish = BindServerConfig("Fishing", "RestrictQualityScalingToFish", true, "Only let fish earn extra output. This gates the bonus amount only - always spending the lowest quality ingredient that covers a recipe, and carrying ingredient quality into crafted equipment (ScaleCraftedEquipmentQuality), apply to everything regardless. Turning this off matters for the Ashlands weapons, which also carry a quality level, and for mods that give quality levels to other materials - in which case those recipes would start producing more as well.");
            ScaleNonStackingCraftOutputs = BindServerConfig("Fishing", "ScaleNonStackingCraftOutputs", true, "Also scale recipes whose result does not stack, such as the fish based mead bases. Vanilla skips its own bonus craft rolls for these. Crafting more than will fit is safe - the craft is refused with an inventory full message rather than losing items.");
            FishingBonusesPastLevel100 = BindServerConfig("Fishing", nameof(FishingBonusesPastLevel100), false, PastLevel100Description("Fishing"));


            //  Forging
            EnableForging = BindServerConfig("Forging", "EnableForging", true, "Enables the forging skill. While disabled the skill is hidden from the skills panel, and players keep their level for when it is enabled again.");
            EnableStationBonusTier1 = BindServerConfig("Forging", "EnableStationBonusTier1", true, "Enables the first crafting station level bonus.");
            StationBonusTier1Level = BindServerConfig("Forging", "StationBonusTier1Level", 25, "The forging level at which the first station bonus applies.", false, 0, 100);
            StationBonusTier1Stations = BindServerConfig("Forging", "StationBonusTier1Stations", "$piece_workbench,$piece_forge", "Comma separated list of crafting station names (eg: $piece_workbench) that get the first station bonus.");
            StationBonusTier1Amount = BindServerConfig("Forging", "StationBonusTier1Amount", 1, "How many levels the first station bonus adds to its stations.", false, 0, 10);
            EnableStationBonusTier2 = BindServerConfig("Forging", "EnableStationBonusTier2", true, "Enables the second crafting station level bonus.");
            StationBonusTier2Level = BindServerConfig("Forging", "StationBonusTier2Level", 50, "The forging level at which the second station bonus applies.", false, 0, 100);
            StationBonusTier2Stations = BindServerConfig("Forging", "StationBonusTier2Stations", "$piece_blackforge,$piece_magetable", "Comma separated list of crafting station names (eg: $piece_blackforge) that get the second station bonus. A station listed in both tiers gets both bonuses.");
            StationBonusTier2Amount = BindServerConfig("Forging", "StationBonusTier2Amount", 1, "How many levels the second station bonus adds to its stations.", false, 0, 10);
            EnableRefinementBonus = BindServerConfig("Forging", "EnableRefinementBonus", true, "Enables forging improving your odds at the Forge of Potential. The bonuses scale with your forging level, the full value applies at level 100.");
            RefinementBonusLevel = BindServerConfig("Forging", "RefinementBonusLevel", 0, "The forging level at which Forge of Potential bonuses start applying.", false, 0, 100);
            RefineSuccessChanceBonus = BindServerConfig("Forging", "RefineSuccessChanceBonus", 0.2f, "Added to the chance that a refinement succeeds, at forging level 100. Vanilla idols have a 0.65 chance, so 0.2 makes it 0.85.", false, 0f, 1f);
            RefineBreakChanceReduction = BindServerConfig("Forging", "RefineBreakChanceReduction", 1f, "How much of the chance that a failed refinement destroys the item is removed, at forging level 100. 1 means failures never destroy the item at level 100, they lower its level instead.", false, 0f, 1f);
            RefineBreakRefundBonus = BindServerConfig("Forging", "RefineBreakRefundBonus", 0.35f, "Added to the share of ingredients returned when a refinement destroys the item, at forging level 100. Vanilla idols return 0.35, so 0.35 makes it 0.7.", false, 0f, 1f);
            EnableRefinementDecay = BindServerConfig("Forging", "EnableRefinementDecay", true, "Refinements past RefineDecayStartLevel get harder with every level: a lower chance to succeed, fewer materials back when the item breaks, and forging's protection against breaking fades. Keeps items from being refined to absurd levels.");
            RefineDecayStartLevel = BindServerConfig("Forging", "RefineDecayStartLevel", 10, "Refining an item up to this level has the normal odds, every level beyond it is penalized by RefineDecayRate.", false, 1, 200);
            RefineDecayRate = BindServerConfig("Forging", "RefineDecayRate", 0.05f, "How much of the refinement odds is lost for each level past RefineDecayStartLevel, compounding. 0.05 leaves 95% one level past, 77% five levels past and 60% ten levels past. Applies to the success chance, the materials returned on a break and forging's protection against breaking.", false, 0f, 1f);
            CapRefinedBreakRefund = BindServerConfig("Forging", "CapRefinedBreakRefund", true, "An item refined past its max level that breaks at the Forge of Potential returns only the materials of the levels up to that max. While disabled it returns the game's own amount, which grows with every level the item has.");
            RollRefinementsWhenAttempted = BindServerConfig("Forging", "RollRefinementsWhenAttempted", true, "The Forge of Potential decides each refinement with a fresh roll at the moment you attempt it. While disabled the game's own rolls are used, which are decided ahead of time for each character, item and level. Applies even while forging is disabled.");
            EnableMasterwork = BindServerConfig("Forging", "EnableMasterwork", true, "Enables masterwork equipment. Weapons, armor and shields crafted or upgraded by a skilled smith are improved.");
            MasterworkLevel = BindServerConfig("Forging", "MasterworkLevel", 75, "The forging level required to craft masterwork equipment.", false, 0, 100);
            MasterworkStatBonus = BindServerConfig("Forging", "MasterworkStatBonus", 0.1f, "How much masterwork improves damage (weapons), armor (armor) and block power (shields). 0.1 is 10%.", false, 0f, 2f);
            EnableLightweight = BindServerConfig("Forging", "EnableLightweight", true, "Enables lightweight equipment. Weapons, armor and shields crafted or upgraded by a skilled smith weigh less and slow you down less.");
            LightweightLevel = BindServerConfig("Forging", "LightweightLevel", 90, "The forging level required to craft lightweight equipment.", false, 0, 100);
            LightweightWeightReduction = BindServerConfig("Forging", "LightweightWeightReduction", 0.9f, "How much lightweight equipment reduces the item's weight. 0.9 makes it weigh 10% of normal.", false, 0f, 1f);
            LightweightMovementPenaltyReduction = BindServerConfig("Forging", "LightweightMovementPenaltyReduction", 0.5f, "How much lightweight equipment reduces the item's movement speed penalty while equipped. 0.5 halves it.", false, 0f, 1f);
            LightweightNoPenaltyStatBonus = BindServerConfig("Forging", "LightweightNoPenaltyStatBonus", 0.05f, "Lightweight equipment that has no movement speed penalty gets this much more damage, armor or block power instead. 0.05 is 5%.", false, 0f, 2f);
            ForgingStationXPWeights = BindServerConfig("Forging", "ForgingStationXPWeights", "$piece_workbench:1,$piece_forge:1.5,$piece_blackforge:2,$piece_magetable:2", "Comma separated list of crafting station names and XP multipliers (name:multiplier). Anything crafted at these stations gives forging XP, and equipment crafted or upgraded at them gives XP scaled by the multiplier. Equipment from other stations uses a multiplier of 1.");
            ForgingStationCraftXP = BindServerConfig("Forging", "ForgingStationCraftXP", 0.5f, "Forging XP for crafting anything at a station in ForgingStationXPWeights.", false, 0f, 20f);
            ForgingEquipmentCraftXP = BindServerConfig("Forging", "ForgingEquipmentCraftXP", 1f, "Forging XP for crafting a weapon, armor piece or shield. Scaled by the station multiplier and the recipe's minimum station level.", false, 0f, 20f);
            ForgingUpgradeXP = BindServerConfig("Forging", "ForgingUpgradeXP", 1f, "Forging XP for upgrading a weapon, armor piece or shield. Scaled by the station multiplier and the new quality level.", false, 0f, 20f);
            ForgingRefineAttemptXP = BindServerConfig("Forging", "ForgingRefineAttemptXP", 2f, "Forging XP for each refinement attempt at the Forge of Potential. Scaled by the quality level being attempted.", false, 0f, 20f);
            ForgingRefineSuccessXPMultiplier = BindServerConfig("Forging", "ForgingRefineSuccessXPMultiplier", 2f, "Multiplies the refinement XP when the attempt succeeds.", false, 1f, 10f);
            ForgingNoXPItems = BindServerConfig("Forging", "ForgingNoXPItems", "SwordWood,THSwordWood,AxeWood,BattleaxeWood,MaceWood,SledgeWood,SpearWood,AtgeirWood,KnifeWood,Club,AxeStone,AxeFlint,KnifeFlint,SpearFlint,Bow,PickaxeAntler,Hammer,Hoe,Torch,ShieldWood,ShieldWoodTower,ArmorRagsChest,ArmorRagsLegs,ArmorLeatherChest,ArmorLeatherLegs,HelmetLeather,CapeDeerHide,ArrowWood,ArrowFlint,ArrowFire", "Comma separated list of item prefab names that give no forging XP when crafted, upgraded or refined. End an entry with * to match every prefab starting with it.");
            ForgingMetalIngredients = BindServerConfig("Forging", "ForgingMetalIngredients", "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,BronzeNails,Iron,IronOre,IronScrap,IronNails,Chain,Silver,SilverOre,BlackMetal,BlackMetalScrap,MechanicalSpring,Flametal,FlametalOre,FlametalNew,FlametalOreNew,Gold,GoldOre,AxeHead1,AxeHead2,Mold*", "Comma separated list of ingredient prefab names that count as metal. Items whose recipe uses none of them give ForgingNonMetalXPMultiplier of the usual forging XP. End an entry with * to match every prefab starting with it.");
            ForgingNonMetalXPMultiplier = BindServerConfig("Forging", "ForgingNonMetalXPMultiplier", 0.5f, "Multiplies the forging XP for items made without metal (see ForgingMetalIngredients).", false, 0f, 1f);
            ForgingBonusesPastLevel100 = BindServerConfig("Forging", "ForgingBonusesPastLevel100", false, PastLevel100Description("Forging", "Can keep forging's protection against breaking ahead of the refinement decay for many levels."));


            // Gathering/Farming
            EnableGathering = BindServerConfig("Farming", "EnableGathering", true, "Enable gathering skill changes.");
            EnableGatheringAOE = BindServerConfig("Farming", "EnableGatheringAOE", true, "Enable AOE gathering skill changes.");
            GatheringRangeFactor = BindServerConfig("Farming", "GatheringRangeFactor", 5f, "AOE gathering range you have at level 100.", false, 3f, 25f);
            ScytheHarvestRangeMultiplier = BindServerConfig("Farming", "ScytheHarvestRangeMultiplier", 3f, "How much farther the scythe reaches than AOE gathering by hand. The scythe's harvest radius at level 100 grows by GatheringRangeFactor times this, scaling up with your skill. 3 gives the scythe 17.5m of reach at level 100 with the default GatheringRangeFactor of 5, against 5m by hand. 0 leaves the scythe at its vanilla reach.", false, 0f, 10f);
            FarmingRangeRequiredLevel = BindServerConfig("Farming", "GatheringRangeRequiredLevel", 25, "The level that AOE gathering requires to activate.", false, 0, 100);
            GatheringLuckLevels = BindServerConfig("Farming", "GatheringLuckLevels", "50,70,90", "Higher values have a lower chance of dropping. Each comma seperated number entry (0-100) is a chance at an additional drop. Leave empty for no extra drops.");
            GatheringDisallowedItems = BindServerConfig("Farming", "GatheringDisallowedItems", Gathering.GetDefaultUnallowedPickablesString(), "Explicit list of items which can be picked, but do not get a luck roll for multiple loot and will not be auto-picked. Add things to this if they are getting luck rolls and should not be.");
            GatheringAllowedItems = BindServerConfig("Farming", "GatheringAllowedItems", "", "Comma separated list of items which always get a luck roll for multiple loot and can be auto-picked, for modded plants that are not detected on their own. Plants grown from a sapling, wild pickables that drop the same item, and pickables that drop food are detected automatically. GatheringDisallowedItems wins if an item is on both lists.");
            EnableFarmingBiomeUnrestricted = BindServerConfig("Farming", "EnableFarmingBiomeUnrestricted", true, "At the specified level, plants you have tended can grow in any biome.");
            FarmingBiomeUnrestrictedLevel = BindServerConfig("Farming", "FarmingBiomeUnrestrictedLevel", 50, "At this level, if enabled, plants you have tended ignore the biome they were planted in, along with the heat of the Ashlands and the cold of the Mountains and Deep North. They still need cultivated ground, sunlight and room to grow.", false, 0, 100);
            // Client sided config, so a player who already gets grow times from another mod can turn this off on any server
            EnableFarmingGrowthTimeDisplay = BindClientConfig("Farming", "EnableFarmingGrowthTimeDisplay", true, "Shows roughly how long a healthy plant has left to grow when you look at it, once you reach FarmingGrowthTimeDisplayLevel. Turn this off if another mod already shows grow times.");
            FarmingGrowthTimeDisplayLevel = BindServerConfig("Farming", "FarmingGrowthTimeDisplayLevel", 12, "The Farming level at which plants start showing roughly how long they have left to grow.", false, 0, 100);
            EnableFarmingMultiPlant = BindServerConfig("Farming", "EnableFarmingMultiPlant", true, "Enables farming multi-planting");
            FarmingMultiplantRequiredLevel = BindServerConfig("Farming", "FarmingMultiplantRequiredLevel", 25, "The level that Multiplant is enabled.", false, 0, 100);
            FarmingMultiplantMaxPlantedAtOnce = BindServerConfig("Farming", "FarmingMultiplantMaxPlantedAtOnce", 12, "The total number of plants that can be planted at once at maximum gathering.");
            FarmingMultiplantCountIncrement = BindServerConfig("Farming", "FarmingMultiplantCountIncrement", 2, "The step size the planting grid grows in as Farming rises. With the default of 2 the grid goes 1 -> 2 -> 4 -> 6 -> 8..., so the count stays even and lays out in tidy rows instead of leaving a ragged one. Set to 1 to grow one plant at a time.", false, 1, 12);
            FarmingMultiplantColumnCount = BindServerConfig("Farming", "FarmingMultiplantColumnCount", 4, "Maximum number of columns in the planting grid. The grid will form the closest square shape possible without exceeding this limit.", true, 1, 12);
            FarmingMultiPlantSnapToExisting = BindServerConfig("Farming", "FarmingMultiPlantSnapToExisting", true, "Automatically align new grid to nearby existing plants");
            // Client sided config
            FarmingMultiPlantDistanceBufferModifier = BindClientConfig("Farming", "FarmingMultiPlantDistanceBufferModifier", 1.1f, "The increased distance that is applied to all plants requirements to ensure that they do not become unhealthy. A per-plant minimum derived from its grow radius and its collider, as a seedling and once grown, is always enforced on top, so lowering this cannot crowd a crop to death.");
            // Client sided config
            FarmingMultiPlantBufferSpace = BindClientConfig("Farming", "FarmingMultiPlantBufferSpace", 0.2f, "Additional space for all multiplanted plants to ensure they are healthy. A per-plant minimum is always enforced on top, so some plants (barley, flax, the seed crops, fir and pine) stay further apart than this setting alone would suggest.", true, 0, 5f);
            PlantingCostStaminaReduction = BindServerConfig("Farming", "PlantingCostStaminaReduction", 1f, "At max level, the percentage reduction in stamina cost when planting or cultivating. Applies to every plant in a multiplanted grid as well as single plants. At 1 planting is free at Farming 100 and full price at Farming 0. 0.5 is what the game gives on its own, so that is the floor.", true, 0.5f, 1f);
            // Client sided config
            PlantingSnapDistance = BindClientConfig("Farming", "PlantingSnapDistance", 1f, "Extra margin (in meters) added beyond the planting grid's own extent when looking for nearby plants to snap to. The base search area already scales with the grid size and the plant's grow radius.", true, 0, 10f);
            PlantingAOEHarvestResetSafety = BindServerConfig("Farming", "PlantingAOEHarvestResetSafety", 10f, "The number of seconds after an AOE harvest that harvesting will be re-enabled, even if it failed to reset.");
            // Client sided config
            FarmingSnapStyle = BindClientConfig("Farming", "FarmingSnapStyle", "Grid", "'Grid' detects the existing grid pattern and aligns to it; 'Legacy' snaps to the nearest plant position only.", new AcceptableValueList<string>("Grid", "Legacy"), true);
            FarmingSnapPreferCardinal = BindServerConfig("Farming", "FarmingSnapPreferCardinal", true, "Legacy snap style only: prefer axis-aligned (N/S/E/W) snap candidates over diagonal ones. Grid style is always lattice-aligned and ignores this.", advanced: true);
            // Client sided config
            EnableSnappingToOtherPlants = BindClientConfig("Farming", "EnableSnappingToOtherPlants", true, "When enabled, allows plant grid snapping to plants which are not the same kind as the currently planting one");
            FarmingMultiPlantPersistOrientation = BindServerConfig("Farming", "FarmingMultiPlantPersistOrientation", true, "After planting, keep the same grid orientation for the next planting instead of resetting to the direction you're facing. Rotate (scroll) to change it.");
            // Client sided config
            FarmingMultiPlantRandomRotation = BindClientConfig("Farming", "FarmingMultiPlantRandomRotation", true, "Give each multiplanted crop its own random facing, the way vanilla planting does. Disable to have every crop in the grid face the same direction.");
            // Client sided config
            FarmingMultiPlantCenterRows = BindClientConfig("Farming", "FarmingMultiPlantCenterRows", true, "Center the planting grid on your cursor along the row (forward) axis. Disable to grow the grid forward from your cursor instead.");
            // Client sided config
            FarmingMultiPlantCenterColumns = BindClientConfig("Farming", "FarmingMultiPlantCenterColumns", true, "Center the planting grid on your cursor along the column (sideways) axis. Disable to grow the grid sideways from your cursor instead.");
            FarmingBonusesPastLevel100 = BindServerConfig("Farming", "FarmingBonusesPastLevel100", false, PastLevel100Description("Farming", "Can make multiplant grids larger than FarmingMultiplantMaxPlantedAtOnce."));


            // Hauling
            EnableHauling = BindServerConfig("Hauling", "EnableHauling", true, "Enables the hauling skill. While disabled the skill is hidden from the skills panel, and players keep their level for when it is enabled again.");
            EnableCarryWeightBonus = BindServerConfig("Hauling", "EnableCarryWeightBonus", true, "Enables the carry weight bonus from the hauling skill.");
            HaulingMaxWeightBonus = BindServerConfig("Hauling", "HaulingMaxWeightBonus", 50f, "The maximum carry weight bonus from the hauling skill (the value you get at skill level 100).", false, 0f, 300f);
            EnableHaulingCartMassReduction = BindServerConfig("Hauling", "EnableHaulingCartMassReduction", true, "Enables mass reduction for the cart (this makes the cart easier to move when heavily loaded).");
            HaulingCartMassReduction = BindServerConfig("Hauling", "HaulingCartMassReduction", 0.8f, "The maximum reduction that a carts weight will recieve based on your hauling skill.", false, 0.01f, 1);
            HaulingXPRate = BindServerConfig("Hauling", "HaulingXPRate", 0.2f, "The amount of XP that is gained each time with Hauling", false, 0.01f, 10f);
            HaulingXPCheckInterval = BindServerConfig("Hauling", "HaulingXPCheckInterval", 3, "How many seconds between checks for hauling XP while moving goods, both by cart and by carrying them.", false, 1, 60);
            HaulingXPCheckInterval.SettingChanged += HaulingXPTracker.OnIntervalChanged;
            HaulingXPMinDistance = BindServerConfig("Hauling", "HaulingXPMinDistance", 1f, "How far you must travel within the check interval to gain hauling XP. Set to 0 to gain hauling XP without moving.", false, 0f, 50f);
            EnableHaulingCarryWeightXP = BindServerConfig("Hauling", "EnableHaulingCarryWeightXP", true, "Enables gaining hauling XP while moving around with a heavily loaded inventory.");
            HaulingCarryWeightXPMinWeight = BindServerConfig("Hauling", "HaulingCarryWeightXPMinWeight", 275f, "The minimum total inventory weight you must be carrying to gain hauling XP from your load.", false, 0f, 2000f);
            HaulingCarryWeightXPRate = BindServerConfig("Hauling", "HaulingCarryWeightXPRate", 3f, "The amount of XP that is gained each interval while heavily loaded. This is scaled by how loaded you are.", false, 0.01f, 10f);
            HaulingMaxLoadRatio = BindServerConfig("Hauling", "HaulingMaxLoadRatio", 1.5f, "The maximum load ratio that hauling XP will scale with. Being over your carry weight grants bonus XP, this caps how much.", true, 1f, 5f);
            HaulingBonusesPastLevel100 = BindServerConfig("Hauling", "HaulingBonusesPastLevel100", false, PastLevel100Description("Hauling"));


            // Jump
            EnableJump = BindServerConfig("Jump", "EnableJump", true, "Enable jump skill changes.");
            JumpHeightFactor = BindServerConfig("Jump", "JumpHeightFactor", 125f, "Percentage of original jump height at skill level 100. 100 = no change, 50 = half height, 200 = double height.", false, 50f, 300f);
            JumpHeightRequiredLevel = BindServerConfig("Jump", "JumpHeightRequiredLevel", 10f, "Minimum jump skill level required to gain jump height bonuses.", false, 0f, 100f);
            EnableFallDamageReduction = BindServerConfig("Jump", "EnableFallDamageReduction", true, "Enable fall damage reduction based on jump skill.");
            FallDamageReductionFactor = BindServerConfig("Jump", "FallDamageReductionFactor", 0.5f, "How much fall damage is reduced at skill level 100. 0.5 means 50% reduction at max level.", false, 0f, 1f);
            FallDamageReductionRequiredLevel = BindServerConfig("Jump", "FallDamageReductionRequiredLevel", 15f, "Minimum jump skill level required to gain fall damage reduction.", false, 0f, 100f);
            EnableFallDamageHeightBonus = BindServerConfig("Jump", "EnableFallDamageHeightBonus", true, "Enables Jump skill impacting the distance you can fall without recieving any fall damage.");
            FallDamageHeightRequiredLevel = BindServerConfig("Jump", "FallDamageHeightRequiredLevel", 25f, "The required level to start getting an increase to the height at which you will not recieve any fall damage.", false, 0, 100f);
            FallDamageHeightBonus = BindServerConfig("Jump", "FallDamageHeightBonus", 3f, "Bonus to max fall height before taking damage at skill level 100 (meters). Scales with skill level (default is 4, and this is added to that).", false, 0f, 50f);
            JumpBonusesPastLevel100 = BindServerConfig("Jump", "JumpBonusesPastLevel100", false, PastLevel100Description("Jump"));


            // Mining
            EnableMining = BindServerConfig("Mining", "EnableMining", true, "Enable mining skill changes.");
            MiningDmgMod = BindServerConfig("Mining", "MiningDmgMod", 1.2f, "How much your skill levels impact mining damage.");
            EnableMiningCritHit = BindServerConfig("Mining", "EnableMiningCritHit", true, "Enables mining critial hit strikes, must hit the required level for it to be active.");
            RequiredLevelForMiningCrit = BindServerConfig("Mining", "RequiredLevelForMiningCrit", 25, "Level the player must be for critical mining hits to activate", false, 0, 100);
            ChanceForMiningCritHit = BindServerConfig("Mining", "ChanceForMiningCritHit", 0.1f, "Chance for a critical hit when mining", valmax: 1f);
            CriticalHitDmgMult = BindServerConfig("Mining", "CriticalHitDmgMult", 3f, "Multipler for damage from a critical hit", valmin: 1f, valmax: 20f);
            MiningLootFactor = BindServerConfig("Mining", "MiningLootFactor", 2f, "How much the mining skill provides additional loot. 1 is vanilla (no bonus), 2 is 2x the loot at level 100.", false, 1f, 10f);
            EnableMiningAOE = BindServerConfig("Mining", "EnableMiningAOE", true, "Enable AOE mining skill changes.");
            ChanceForAOEOnHit = BindServerConfig("Mining", "ChanceForAOEOnHit", 0.3f, "Once AOE Mining is enabled, this is the chance for it to activate on any hit", valmax: 1f);
            ChanceForAOEOnHitScalesWithSkill = BindServerConfig("Mining", "ChanceForAOEOnHitScalesWithSkill", true, "Increases your chance for an AOE strike based on player skill");
            MiningAOERange = BindServerConfig("Mining", "MiningAOERange", 2f, "How far away the mining AOE is applied. How far away an AOE hit is applied.", valmin: 0.5f, valmax: 10f);
            MiningAOELevel = BindServerConfig("Mining", "MiningAOELevel", 50f, "The level that AOE mining requires to activate. What skill level Mining AOE is enabled at.", valmax: 100f);
            EnableMiningRockBreaker = BindServerConfig("Mining", "EnableMiningRockBreaker", true, "Enable mining whole veins, by a (small) chance.");
            ProtectLeviathansWhenMined = BindServerConfig("Mining", "ProtectLeviathansWhenMined", true, "Keeps mined Leviathans (and LeviathanLava) from vanishing out from under you. Mining out the last ore node normally deletes the whole creature instantly, dropping you into the ocean or lava; with this enabled it starts its dive and sinks away instead. Rock breaker and AOE mining also stop rolling the dive reaction once per node.");
            RockBreakerMaxChance = BindServerConfig("Mining", "RockBreakerMaxChance", 0.05f, "The maximum chance to break a whole vein. 0.05 is 5% chance to break a whole vein at level 100. This is checked on each hit.", valmax: 1f);
            RockBreakerRequiredLevel = BindServerConfig("Mining", "RockBreakerRequiredLevel", 75, "The level that vein breaking requires to activate. What skill level whole rocks breaking is enabled at.", false, 0, 100);
            RockBreakerDamage = BindServerConfig("Mining", "RockBreakerDamage", 300f, "Veinbreakers damage, small damage numbers will mean triggering this will not destroy a whole vein, but massively weaken it. Large numbers will ensure the whole vein is destroyed.", valmax: 10000f);
            MinehitsPerInterval = BindServerConfig("Mining", "MinehitsPerInterval", 2, "The number of pieces per interval to break when mining large rocks.", true, 1, 100);
            SkillLevelBonusEnabledForMiningDropChance = BindServerConfig("Mining", "SkillLevelBonusEnabledForMiningDropChance", false, "Pickaxes skill level provides a bonus to drop chance for drops that are not gaurenteed (This can significantly increase muddy scrap-pile drops).");
            SkipNonRockDropIncreases = BindServerConfig("Mining", "SkipNonRockDropIncreases", true, "When enabled, only ores/rocks will get the increased drops, this primarily impacts muddy scrap piles in vanilla.");
            SkipNonRockDropPrefabs = BindServerConfig("Mining", "SkipNonRockDropPrefabs", "LeatherScraps,WitheredBone", "List of prefabs which will not recieve increased mining drops. Should be comma seperated without spaces.");
            ReducedChanceDropsForLowAmountDrops = BindServerConfig("Mining", "ReducedChanceDropsForLowAmountDrops", false, "When Enabled, drops that have an amount increase below 1 will only have a chance to happen instead of being rounded up to 1, and always happening.");
            FractionalDropsAsChance = BindServerConfig("Mining", "FractionalDropsAsChance", true, "When enabled, drops that are less than 1 become a chance to drop one. When disabled drops below 1 will never result in drops.");
            DistanceMiningDropMultiplierChecks = BindServerConfig("Mining", "DistanceMiningDropMultiplierChecks", 20f, "How far away the loot multiplier will check when rocks are destroyed. Increasing this significantly can cause a performance impact.", true, 10, 100);
            RockbreakerSafetyResetTimeout = BindServerConfig("Mining", "RockbreakerSafetyResetTimeout", 30f, "How long to wait before re-enabling rock breaker after its last activation.", true, 10f, 120f);
            MiningBonusesPastLevel100 = BindServerConfig("Mining", "MiningBonusesPastLevel100", false, PastLevel100Description("Pickaxes"));


            // Ride
            EnableRide = BindServerConfig("Ride", nameof(EnableRide), true, "Enable ride skill changes.");
            RideBonusesPastLevel100 = BindServerConfig("Ride", nameof(RideBonusesPastLevel100), false, PastLevel100Description("Ride"));


            // Run
            EnableRun = BindServerConfig("Run", "EnableRun", true, "Enable run skill changes.");
            RunSpeedFactor = BindServerConfig("Run", "RunSpeedFactor", 0.005f, "How much the run speed is increased based on your run level. Amount applied per level, 0.005 will make level 100 run give 50% faster running.", false, 0.001f, 0.06f);
            RunBonusesPastLevel100 = BindServerConfig("Run", "RunBonusesPastLevel100", false, PastLevel100Description("Run"));


            // Stealth
            EnableStealth = BindServerConfig("Sneak", "EnableStealth", true, "Enable sneak skill changes.");
            SneakSpeedFactor = BindServerConfig("Sneak", "SneakSpeedFactor", 0.03f, "How much sneak speed is increased based on your sneak level. Amount applied per level, 0.03 will make level 100 sneak give normal walkspeed while sneaking.", false, 0.001f, 0.06f);
            SneakNoiseReductionLevel = BindServerConfig("Sneak", "SneakNoiseReductionLevel", 50f, "The level at which noise reduction starts being applied based on your skill", false, 0f, 100f);
            SneakNoiseReductionFactor = BindServerConfig("Sneak", "SneakNoiseReductionFactor", 0.5f, "How much noise is reduced based on your sneak level. Amount applied per level, 0.5 will make level 100 sneak give 50% less noise.", false, 0.1f, 1f);
            EnableSneakBonusDamage = BindServerConfig("Sneak", "EnableSneakBonusDamage", true, "Enable sneak bonus damage changes.");
            SneakBackstabBonusLevel = BindServerConfig("Sneak", "SneakBackstabBonusLevel", 25, "The level at which backstab damage starts being applied based on your skill", false, 0, 100);
            SneakBackstabBonusFactor = BindServerConfig("Sneak", "SneakBackstabBonusFactor", 2f, "How much backstab damage is increased based on your sneak level. 1 is a 100% bonus backstab damage at skill level 100.", valmin: 0.1f, valmax: 10f);
            SneakBonusesPastLevel100 = BindServerConfig("Sneak", "SneakBonusesPastLevel100", false, PastLevel100Description("Sneak"));


            // Swimming
            EnableSwimming = BindServerConfig("Swimming", "EnableSwimming", true, "Enable swimming skill changes.");
            EnableSwimStaminaCostReduction = BindServerConfig("Swimming", "EnableSwimStaminaCostReduction", true, "Enables swim stamina cost reduction, at the level specified by SwimStaminaReductionLevel.");
            SwimSpeedRequiredLevel = BindServerConfig("Swimming", "SwimSpeedRequiredLevel", 25, "The level that swimming speed increases start being applied based on your skill", false, 0, 100);
            SwimmingSpeedFactor = BindServerConfig("Swimming", "SwimmingSpeedFactor", 3.0f, "How much swimming speed is increased based on your swimming level. This is modified by your characters swimming level. At skill level 100 the full value is in effect.", false, 0.1f, 10f);
            SwimStaminaReductionLevel = BindServerConfig("Swimming", "SwimStaminaReductionLevel", 50, "The level that swim stamina cost reductions start being applied based on your skill", false, 0, 100);
            SwimStaminaCostReductionFactor = BindServerConfig("Swimming", "SwimStaminaCostReductionFactor", 0.5f, "How much swim stamina cost is reduced based on your swimming level. This is modified by your characters swimming level. At skill level 100 the full value is in effect.", false, 0.1f, 1f);
            EnableSwimEquipment = BindServerConfig("Swimming", "EnableSwimEquipment", true, "Lets you keep weapons, tools, shields and torches in your hands and use them while swimming, once your swimming reaches SwimEquipmentRequiredLevel. Ranged weapons and attacks also need EnableSwimRangedWeapons.");
            SwimEquipmentRequiredLevel = BindServerConfig("Swimming", "SwimEquipmentRequiredLevel", 10, "The swimming level at which you can hold and use weapons and tools while swimming.", false, 0, 100);
            EnableSwimRangedWeapons = BindServerConfig("Swimming", "EnableSwimRangedWeapons", true, "Lets you also use ranged weapons and ranged attacks while swimming, once your swimming reaches SwimRangedWeaponsRequiredLevel: bows, crossbows, magic staffs, bombs, thrown spears and casting a fishing rod. Off keeps them out of the water at any level.");
            SwimRangedWeaponsRequiredLevel = BindServerConfig("Swimming", "SwimRangedWeaponsRequiredLevel", 75, "The swimming level at which ranged weapons and ranged attacks can be used while swimming. Needs EnableSwimEquipment, and SwimEquipmentRequiredLevel reached, as well.", false, 0, 100);
            SwimmingBonusesPastLevel100 = BindServerConfig("Swimming", "SwimmingBonusesPastLevel100", false, PastLevel100Description("Swim"));


            // Voyager
            EnableVoyager = BindServerConfig("Voyager", "EnableVoyager", true, "Enable voyager skill changes. While disabled the skill is hidden from the skills panel, and players keep their level for when it is enabled again.");
            VoyagerSkillXPCheckFrequency = BindServerConfig("Voyager", "VoyagerSkillXPCheckFrequency", 5, "How often Voyager skill can be increased while sailing. Rate varies based on your game physics engine speed.", false, 5, 200);
            VoyagerReduceCuttingStart = BindServerConfig("Voyager", "VoyagerReduceCuttingStart", 50f, "The level where your sails start catching wind closer to head-on, and the sailing penalty for other wind angles starts to shrink. Both improve gradually up to level 100.", false, 0f, 100f);
            VoyagerCuttingMinAngle = BindServerConfig("Voyager", "VoyagerCuttingMinAngle", 15f, "How close to head-on (in degrees off the bow) the wind can be while your sails still catch all of it, at level 100 Voyager. Vanilla is about 41. The ship HUD's wind ring shades in the angles you have won back.", false, 0f, 41f);
            VoyagerSailingSpeedFactor = BindServerConfig("Voyager", "VoyagerSailingSpeedFactor", 1.5f, "How much faster you sail at voyager level 100, scaling up with your level. 1.5 is 150% faster at level 100, 1 is double speed, 0.05 is only 5% faster, and 0 removes the bonus.", false, 0f, 20f);
            VoyagerIncreaseExplorationRadius = BindServerConfig("Voyager", "VoyagerIncreaseExplorationRadius", 3f, "How much the exploration radius is increased based on your voyager level. Amount applied per level, 1 will make level 100 voyager give 100% more exploration radius.", false, 0f, 20f);
            VoyagerPaddleSpeedBonus = BindServerConfig("Voyager", "VoyagerPaddleSpeedBonus", 2f, "How much the paddle speed is increased based on your voyager level. 1 is a 100% bonus at level 100", false, 0.01f, 5f);
            VoyagerPaddleSpeedBonusLevel = BindServerConfig("Voyager", "VoyagerPaddleSpeedBonusLevel", 25f, "The level that the player starts to get a bonus to paddle speed.", false, 0f, 100f);
            EnableFriendsRowSpeedBonus = BindServerConfig("Voyager", "EnableFriendsRowSpeedBonus", true, "Whether or not friends attached to the ship will provide a 'rowing' speed bonus.");
            MaxFriendsRowSpeedBonus = BindServerConfig("Voyager", "MaxFriendsRowSpeedBonus", 0.25f, "The maximum speed bonus percent that each player can contribute. Players contribution is based on their own Voyager skill level.", false, 0, 2f);
            EnableBoatDamageReduction = BindServerConfig("Voyager", "EnableBoatDamageReduction", true, "Enable to reduce damage to your boat as Voyager skill level increases.");
            VoyagerDamageReductionAmount = BindServerConfig("Voyager", "VoyagerDamageReductionAmount", 0.9f, "The maximum percentage of damage reduction, at level 100 skill. Scaled to skill. 1 is 100% damage reduction at player skill level 100.", false, 0, 1f);
            BoatDamageReductionLevel = BindServerConfig("Voyager", "BoatDamageReductionLevel", 35, "The level at which you start to recieve a damage reduction from damage taken while on the boat");
            VoyagerImpactResistance = BindServerConfig("Voyager", "VoyagerImpactResistance", true, "Whether or not impact resistance is enabled.");
            VoyagerImpactResistanceLevel = BindServerConfig("Voyager", "VoyagerImpactResistanceLevel", 75, "The level at which impact resistance is enabled. This prevents the ship you are aboard from taking damage when it bumps into something.");
            VoyagerBonusesPastLevel100 = BindServerConfig("Voyager", "VoyagerBonusesPastLevel100", false, PastLevel100Description("Voyager"));


            // Woodcutting
            EnableWoodcutting = BindServerConfig("Woodcutting", "EnableWoodcutting", true, "Enable woodcutting skill changes.");
            WoodCuttingDmgMod = BindServerConfig("Woodcutting", "WoodCuttingDmgMod", 1.2f, "How much skill levels impact your chop damage.");
            WoodCuttingLootFactor = BindServerConfig("Woodcutting", "WoodCuttingLootFactor", 3f, "How much the woodcutting skill provides additional loot. 1 is vanilla (no bonus), 2 is 2x the loot at level 100.", false, 1f, 10f);
            WoodcuttingBonusesPastLevel100 = BindServerConfig("Woodcutting", "WoodcuttingBonusesPastLevel100", false, PastLevel100Description("Woodcutting"));

            
            // Weapon Skills
            EnableWeaponSkill = BindServerConfig("WeaponSkills", "EnableWeaponSkill", true, "Enable weapon skill changes.");
            WeaponSkillStaminaReduction = BindServerConfig("WeaponSkills", "WeaponSkillStaminaReduction", 0.5f, "How much stamina is reduced based on your weapon skill level at level 100. 0.5 will make level 100 weapon skill give 50% less stamina cost.", false, 0f, 1f);
            WeaponSkillParryBonus = BindServerConfig("WeaponSkills", "WeaponSkillParryBonus", 1f, "How much extra XP you get for parrying an attack", false, 0f, 10f);
            WeaponSkillBowDrawStaminaCostReduction = BindServerConfig("WeaponSkills", "WeaponSkillBowDrawStaminaCostReduction", 0.5f, "How much the stamina drained while holding a bow drawn is reduced, at skill level 100. 0.5 will make level 100 bows drain 50% less stamina while drawn. Vanilla is .33, so lower values leave the game's own reduction in place.", false, 0f, 1f);
            WeaponSkillEquipRequiredLevel = BindServerConfig("WeaponSkills", "WeaponSkillEquipRequiredLevel", 45, "The level that equip speed bonuses start being applied based on your skill", true, 0, 100);
            WeaponSkillEquipSpeedFactor = BindServerConfig("WeaponSkills", "WeaponSkillEquipSpeedFactor", 2f, "How much faster your equipment is equipped based on your weapon skill.", true, 0f, 20f);
            EnableCrossbowReloadPause = BindServerConfig("WeaponSkills", "EnableCrossbowReloadPause", true, "Sprinting, jumping and dodging pause your crossbow reload instead of restarting it, once your crossbow skill reaches CrossbowReloadPauseLevel.");
            CrossbowReloadPauseLevel = BindServerConfig("WeaponSkills", "CrossbowReloadPauseLevel", 50, "The crossbow skill level at which sprinting, jumping and dodging pause your reload instead of restarting it.", false, 0, 100);
            EnableMagicReloadPause = BindServerConfig("WeaponSkills", "EnableMagicReloadPause", true, "Sprinting, jumping and dodging pause the reload of an elemental or blood magic weapon instead of restarting it, once the weapon's magic skill reaches MagicReloadPauseLevel.");
            MagicReloadPauseLevel = BindServerConfig("WeaponSkills", "MagicReloadPauseLevel", 50, "The elemental or blood magic skill level (whichever the weapon uses) at which sprinting, jumping and dodging pause its reload instead of restarting it.", false, 0, 100);
            EnableCrossbowDistanceXP = BindServerConfig("WeaponSkills", "EnableCrossbowDistanceXP", true, "Crossbow hits grant bonus XP based on how far away the target is.");
            CrossbowDistanceXPMaxBonus = BindServerConfig("WeaponSkills", "CrossbowDistanceXPMaxBonus", 5f, "The bonus crossbow XP for a hit at CrossbowDistanceXPMaxDistance or further, growing evenly from nothing at point blank. 5 is a 500% bonus (6x the XP).", false, 0f, 20f);
            CrossbowDistanceXPMaxDistance = BindServerConfig("WeaponSkills", "CrossbowDistanceXPMaxDistance", 150f, "The distance in meters from you to the hit at which the full CrossbowDistanceXPMaxBonus is reached.", false, 10f, 500f);
            EnableBowDistanceXP = BindServerConfig("WeaponSkills", "EnableBowDistanceXP", true, "Bow hits grant bonus XP based on how far the arrow travelled. Close shots gain little or nothing, long shots gain much more.");
            BowDistanceXPMaxBonus = BindServerConfig("WeaponSkills", "BowDistanceXPMaxBonus", 8f, "The bonus bow XP for a hit at BowDistanceXPMaxDistance or further. 8 is an 800% bonus (9x the XP).", false, 0f, 20f);
            BowDistanceXPMinDistance = BindServerConfig("WeaponSkills", "BowDistanceXPMinDistance", 15f, "Bow hits closer than this many meters gain no bonus XP. The bonus starts growing from here.", false, 0f, 100f);
            BowDistanceXPMaxDistance = BindServerConfig("WeaponSkills", "BowDistanceXPMaxDistance", 100f, "The distance in meters at which the full BowDistanceXPMaxBonus is reached. Should be further than BowDistanceXPMinDistance.", false, 10f, 500f);
            BowDistanceXPCurve = BindServerConfig("WeaponSkills", "BowDistanceXPCurve", 2f, "How sharply the bow bonus grows between the min and max distance. 1 grows evenly like crossbows, 2 keeps most of the bonus for the longest shots (halfway gives a quarter of it), higher is sharper still.", false, 1f, 5f);
            WeaponSkillBonusesPastLevel100 = BindServerConfig("WeaponSkills", "WeaponSkillBonusesPastLevel100", false, PastLevel100Description("weapon skill"));

            
            // Knowledge Sharing
            EnableKnowledgeSharing = BindServerConfig("SkillRates", "EnableKnowledgeSharing", true, "Enable shared knowledge, this allows you to gain faster experiance in low skills if you already have other high skills (eg switching primary weapon skill).");
            AnimalTamingSkillGainRate = BindServerConfig("SkillRates", "AnimalTamingSkillGainRate", 1f, "How fast the skill is gained.", false, 0f, 50f);
            VoyagerSkillGainRate = BindServerConfig("SkillRates", "VoyagerSkillGainRate", 4f, "How fast the skill is gained.", false, 0f, 50f);
            SharedKnowledgeSkillBonusRate = BindServerConfig("SkillRates", "SharedKnowledgeSkillBonusRate", 1.5f, "How strong at maximum the xp bonus from shared knowledge will be when catching up skills lower than your highest.", false, 0f, 10f);
            SharedKnowledgeCap = BindServerConfig("SkillRates", "SharedKnowledgeCap", 5f, "The number of levels below your maximum skill that shared knowledge stops providing a bonus at. Eg: max skill 90, at 5 any skills 85+ will not recieve an xp bonus.", true, 0f, 50f);
            SharedKnowledgeIgnoreList = BindServerConfig("SkillRates", "SharedKnowledgeIgnoreList", "", "Comma separated list of skills to ignore when calculating shared knowledge. This is useful for skills that have vastly different XP curves or that you simply do not want an accelerated growth rate in. Invalid skill names will be ignored.");
            SharedKnowledgeIgnoreList.SettingChanged += SharedKnowledge.UnallowedSharedXPSkillTypesChanged;
            AdditionalSkillNames = BindServerConfig("SkillRates", "AdditionalSkillNames", "", "Comma separated list of extra skill names to create gain rate entries for. Skills added by other mods are detected automatically, so this is only needed when one is missed. Use the skill name (SkillManager) or the skill identifier (Jotunn) exactly as the other mod defines it. New entries appear after the next game start.");
            AdditionalSkillNames.SettingChanged += SkillRates.AdditionalSkillNamesChanged;

            // Extra Stamina
            EnableExtraStamina = BindServerConfig("Extra Stamina", nameof(EnableExtraStamina), false, "Enable gaining extra base stamina as your non-combat physical skills level up.");
            ExtraStaminaPerSkill = BindServerConfig("Extra Stamina", nameof(ExtraStaminaPerSkill), 10f, "The amount of extra base stamina provided by each skill when it is at level 100, the bonus scales linearly up to level 100.", valmin: 0f, valmax: 100f);
            EnableExtraStaminaSkills = BindServerConfig("Extra Stamina", nameof(EnableExtraStaminaSkills), StatGains.AllStaminaSkills, "Which skills provide extra base stamina as they increase. A skill turned off by its own Enable setting gives none.");

            // Extra Eitr
            EnableExtraEitr = BindServerConfig("Extra Eitr", nameof(EnableExtraEitr), false, "Enable gaining extra base eitr as your magic skills level up.");
            ExtraEitrPerSkill = BindServerConfig("Extra Eitr", nameof(ExtraEitrPerSkill), 40f, "The amount of extra base eitr provided by each skill when it is at level 100, the bonus scales linearly up to level 100.", valmin: 0f, valmax: 100f);
            EnableExtraEitrSkills = BindServerConfig("Extra Eitr", nameof(EnableExtraEitrSkills), StatGains.AllEitrSkills, "Which skills provide extra base eitr as they increase. A skill turned off by its own Enable setting gives none.");


            // Mod Compatibility
            PreferOtherPlantGrid = BindServerConfig("Mod Compatibility", "PreferOtherPlantGrid", true, "When enabled, and an other planting grid mod is enabled (), Impactful skills planting grid will be disabled.");
        }

        /// <summary>
        /// Description for a skill's *BonusesPastLevel100 setting (see SkillCaps).
        /// </summary>
        private static string PastLevel100Description(string skill, string warning = null) {
            string description = $"Lets {skill} bonuses keep growing past their level 100 values when gear, food or other mods boost the skill beyond 100. " +
                "Off stops every bonus at its level 100 value, however far the skill is boosted. Level requirements always use the boosted level.";
            return warning == null ? description : $"{description} {warning}";
        }

        internal static void SetupMainFileWatcher() {
            // Setup a file watcher to detect changes to the config file
            FileSystemWatcher watcher = new FileSystemWatcher();
            watcher.NotifyFilter = NotifyFilters.LastWrite;
            watcher.Path = Path.GetDirectoryName(cfg.ConfigFilePath);
            // Ignore changes to other files
            watcher.Filter = "MidnightsFX.ImpactfulSkills.cfg";
            watcher.Changed += OnConfigFileChanged;
            watcher.SynchronizingObject = ThreadingHelper.SynchronizingObject;
            watcher.EnableRaisingEvents = true;
        }

        /// <summary>
        /// Binding entries one at a time writes (and re-reads) the whole config file per entry, which the file watcher
        /// then picks up. Wrap a batch of Bind calls in Begin/EndBatchBind so the file is written once at the end.
        /// </summary>
        internal static void BeginBatchBind() {
            cfg.SaveOnConfigSet = false;
        }

        internal static void EndBatchBind(bool save) {
            cfg.SaveOnConfigSet = true;
            if (save) { cfg.Save(); }
        }

        private static void OnConfigFileChanged(object sender, FileSystemEventArgs e) {
            // We only want the config changes being allowed if this is a server (ie in game in a hosted world or dedicated ideally)
            // ZNet doesn't exist until a world is loaded, and binds during startup will trigger this watcher.
            if (ZNet.instance == null || ZNet.instance.IsServer() == false) {
                return;
            }
            // Handle the config file change event
            Logger.LogInfo("Configuration file has been changed, reloading settings.");
            cfg.Reload();
        }

        // handle XP Znet increases even if this is on an integrated server
        internal static void SendXPForSkillInArea(XPIncreaseRequest xp_increase) {
            if (ZNet.instance == null) { return; }
            Logger.LogDebug($"Requesting {xp_increase.Skill} xp increase {xp_increase.Amount}");
            ZPackage zpack = xp_increase.ToPackage();

            if (ZNet.instance.IsServer()) {
                // Only the server can see where the other players are, so it does the fan out itself.
                SendXPRequestToInRangePlayers(xp_increase, zpack);
                // m_peers only holds remote connections, so an integrated hosts own player is never part
                // of that fan out and has to be granted here.
                GrantLocalPlayerXP(xp_increase);
            } else {
                // A client has no view of the other peers, so it asks the server to do the fan out. That
                // fan out comes back to us as well, which is why we do not also grant locally here.
                ZNetPeer server_peer = ZNet.instance.GetServerPeer();
                if (server_peer != null) {
                    SkillIncreaseXP.SendPackage(server_peer.m_uid, zpack);
                }
            }
        }

        private static void GrantLocalPlayerXP(XPIncreaseRequest xpdetails) {
            if (Player.m_localPlayer == null) { return; }
            if (Vector3.Distance(Player.m_localPlayer.transform.position, xpdetails.Location) <= xpdetails.Range) {
                Player.m_localPlayer.RaiseSkill(xpdetails.Skill, xpdetails.Amount);
            }
        }

        internal static IEnumerator OnServerReceiveXPRequest(long sender, ZPackage pkg) {
            if (pkg != null) {
                XPIncreaseRequest xpdetails = XPIncreaseRequest.FromPackage(pkg);
                // Re-serialize rather than forwarding the received package, so what goes out to the other
                // players is the servers own clamped copy of the request.
                SendXPRequestToInRangePlayers(xpdetails, xpdetails.ToPackage());
            }
            yield break;
        }

        private static void SendXPRequestToInRangePlayers(XPIncreaseRequest xpdetails, ZPackage pkg) {
            List<ZNetPeer> zpeers = Util.ServerGetPeersInArea(xpdetails.Location, xpdetails.Range);
            foreach (ZNetPeer peer in zpeers) {
                SkillIncreaseXP.SendPackage(peer.m_uid, pkg);
            }
        }

        internal static IEnumerator OnClientReceiveXPGrant(long sender, ZPackage pkg) {
            if (pkg != null && Player.m_localPlayer != null) {
                XPIncreaseRequest xpdetails = XPIncreaseRequest.FromPackage(pkg);
                Player.m_localPlayer.RaiseSkill(xpdetails.Skill, xpdetails.Amount);
            }
            yield break;
        }

        /// <summary>
        /// Helper to bind a local (per-player) keybind config. Unlike BindServerConfig, this is NOT
        /// admin-only / server-synced, so each player can set their own hotkey while on a server.
        /// Mirrors the non-synced EnableDebugMode pattern (IsAdminOnly = false).
        /// </summary>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<KeyboardShortcut> BindClientConfig(string category, string key, KeyboardShortcut value, string description, bool advanced = false)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: false, configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        ///  Helper to bind configs for bool types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="acceptableValues"></param>>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<bool> BindClientConfig(string category, string key, bool value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: false, acceptableValues: acceptableValues,
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for float types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <param name="valmin"></param>
        /// <param name="valmax"></param>
        /// <returns></returns>
        public static ConfigEntry<float> BindClientConfig(string category, string key, float value, string description, bool advanced = false, float valmin = 0, float valmax = 150) {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: false, acceptableValues: new AcceptableValueRange<float>(valmin, valmax),
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for strings
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<string> BindClientConfig(string category, string key, string value, string description, AcceptableValueList<string> acceptableValues = null, bool advanced = false) {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: false, acceptableValues: acceptableValues,
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs that should not be synced for all types of Enum
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="acceptableValues"></param>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<T> BindClientConfig<T>(
            string category, string key, T value, string description, 
            AcceptableValueBase acceptableValues = null, bool advanced = false
        ) where T: Enum
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: false, acceptableValues: acceptableValues,
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for float types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <param name="valmin"></param>
        /// <param name="valmax"></param>
        /// <returns></returns>
        public static ConfigEntry<float[]> BindServerConfig(string category, string key, float[] value, string description, bool advanced = false, float valmin = 0, float valmax = 150)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: true, acceptableValues: new AcceptableValueRange<float>(valmin, valmax),
                configAttributes: new ConfigurationManagerAttributes {IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }


        /// <summary>
        /// Helper to bind configs that should be synced for all other types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="acceptableValues"></param>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<T> BindServerConfig<T>(
            string category, string key, T value, string description, 
            AcceptableValueBase acceptableValues = null, bool advanced = false
        ) where T: Enum
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: true, acceptableValues: acceptableValues,
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }


        /// <summary>
        ///  Helper to bind configs for bool types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="acceptableValues"></param>>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<bool> BindServerConfig(string category, string key, bool value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false)
        {
            return cfg.BindConfigInOrder(category, key, value, description, synced: true,
                acceptableValues: acceptableValues, configAttributes:new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for int types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <param name="valmin"></param>
        /// <param name="valmax"></param>
        /// <returns></returns>
        public static ConfigEntry<int> BindServerConfig(string category, string key, int value, string description, bool advanced = false, int valmin = 0, int valmax = 150)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: true, acceptableValues: new AcceptableValueRange<int>(valmin, valmax), 
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for float types
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <param name="valmin"></param>
        /// <param name="valmax"></param>
        /// <returns></returns>
        public static ConfigEntry<float> BindServerConfig(string category, string key, float value, string description, bool advanced = false, float valmin = 0, float valmax = 150)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: true, acceptableValues: new AcceptableValueRange<float>(valmin, valmax),
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }

        /// <summary>
        /// Helper to bind configs for strings
        /// </summary>
        /// <param name="config_file"></param>
        /// <param name="category"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="description"></param>
        /// <param name="advanced"></param>
        /// <returns></returns>
        public static ConfigEntry<string> BindServerConfig(string category, string key, string value, string description, AcceptableValueList<string> acceptableValues = null, bool advanced = false)
        {
            return cfg.BindConfigInOrder(
                category, key, value, description, synced: true, acceptableValues: acceptableValues,
                configAttributes: new ConfigurationManagerAttributes { IsAdvanced = advanced },
                sectionOrder: UseNumberedSections
            );
        }
    }
}
