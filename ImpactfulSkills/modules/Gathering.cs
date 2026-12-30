using HarmonyLib;
using ImpactfulSkills.common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class Gathering
    {
        // Default is in here for pickables whose colliders are only on it, such as the lingonberry bush; the other
        // berry bushes have one on Default_small. Default also holds plenty that is no pickable at all, so the sweep
        // sorts what it finds into pickables before it counts or picks any.
        private static readonly int pickableMask = LayerMask.GetMask("Default", "piece_nonsolid", "item", "Default_small");
        static readonly HashSet<string> UnallowedPickables = new HashSet<string>() { };
        static readonly HashSet<string> AllowedPickables = new HashSet<string>() { };
        // IsAllowedPickable's answer per pickable prefab, keyed by the ZDO prefab hash. Cleared whenever an item list
        // or the crop index changes.
        private static readonly Dictionary<int, bool> allowedByPrefab = new Dictionary<int, bool>();
        // Everything a Plant grows into, and the items those grown crops drop. Built from ZNetScene the first time a
        // pickable is checked, so plants other mods register late are in it.
        private static readonly HashSet<int> grownPrefabs = new HashSet<int>();
        private static readonly HashSet<string> cropItems = new HashSet<string>();
        private static ZNetScene indexedScene;
        private static readonly HashSet<String> DefaultUnallowedPickables = new HashSet<string>() {
            "SurtlingCore",
            "Flint", 
            "Wood",
            "Branch",
            "Stone",
            "Amber",
            "AmberPearl",
            "Coins",
            "Ruby",
            "CryptRemains",
            "Obsidian",
            "Crystal",
            "Pot_Shard",
            "DragonEgg",
            "DvergrMineTreasure",
            "SulfurRock",
            "VoltureEgg",
            "Swordpiece",
            "MoltenCore",
            "Hairstrands",
            "Tar",
            "BlackCore",
            "GoblinTotem",
            "Tankard_dvergr",
            "Lantern",
            "AncientCoin",
            "AncientGemstoneGreen",
            "AncientGemstoneOrange",
            "AncientGemstoneBlack",
            "AncientGemstonePurple",
            "GemstoneRed",
            "GemstoneGreen",
            "GemstoneBlue",
            "DyrnwynBladeFragment",
            "DyrnwynHiltFragment",
            "DyrnwynTipFragment",
            "FishingRod",
            "FrostCore",
            "RoyalJelly"
        };
        private static List<float> luck_levels = new List<float> { };
        private static bool enabled_aoe_gathering = true;
        private static float aoe_gathering_activated_at = 0;

        public static string GetDefaultUnallowedPickablesString(){
            return string.Join(",", DefaultUnallowedPickables);
        }

        // An empty list means no luck drops at all. Invalid entries are skipped on their own rather than throwing the
        // whole list away, since falling back to a default list would hand out drops the config asked not to.
        private static List<float> ParseLuckLevels(string value)
        {
            List<float> levels = new List<float> { };
            foreach (var item in value.Split(',')) {
                string entry = item.Trim();
                if (entry.Length == 0) { continue; }
                if (float.TryParse(entry, NumberStyles.Float, CultureInfo.InvariantCulture, out float level)) {
                    levels.Add(level);
                } else {
                    Logger.LogWarning($"GatheringLuckLevels entry '{entry}' is not a number, ignoring it.");
                }
            }
            return levels;
        }

        private static void LoadItemLists() {
            Util.LoadNames(ValConfig.GatheringDisallowedItems.Value, UnallowedPickables);
            Util.LoadNames(ValConfig.GatheringAllowedItems.Value, AllowedPickables);
            allowedByPrefab.Clear();
        }

        public static void SetupGatherables() {
            luck_levels = ParseLuckLevels(ValConfig.GatheringLuckLevels.Value);
            LoadItemLists();
            ValConfig.GatheringLuckLevels.SettingChanged += (_, _) => luck_levels = ParseLuckLevels(ValConfig.GatheringLuckLevels.Value);
            ValConfig.GatheringDisallowedItems.SettingChanged += (_, _) => LoadItemLists();
            ValConfig.GatheringAllowedItems.SettingChanged += (_, _) => LoadItemLists();
        }

        // Pickables that train Farming count, the same ones vanilla gives its own bonus yield. Many modded plants, and
        // vanilla's vineberries, train no skill at all, so those count when they look like a plant: grown from a
        // sapling, dropping what a grown crop drops, or dropping food. That keeps stones and treasure out, which also
        // train nothing. Pickables that train some other skill belong to it and are left alone. The item lists win
        // over all of this, the disallowed one first.
        // The answer is kept per prefab: reading the item's name allocates a string, and an AOE sweep checks every
        // pickable in range.
        public static bool IsAllowedPickable(Pickable pickable)
        {
            EnsureCropIndex();
            ZDO zdo = pickable.m_nview != null ? pickable.m_nview.GetZDO() : null;
            if (zdo == null) {
                return DecideAllowed(pickable, Utils.GetPrefabName(pickable.gameObject).GetStableHashCode());
            }
            int prefab = zdo.GetPrefab();
            if (!allowedByPrefab.TryGetValue(prefab, out bool allowed)) {
                allowed = DecideAllowed(pickable, prefab);
                allowedByPrefab[prefab] = allowed;
            }
            return allowed;
        }

        private static bool DecideAllowed(Pickable pickable, int prefab)
        {
            string item = pickable.m_itemPrefab.name;
            if (UnallowedPickables.Contains(item)) { return false; }
            if (AllowedPickables.Contains(item)) { return true; }
            switch (pickable.m_pickRaiseSkill) {
                case Skills.SkillType.Farming:
                    return true;
                case Skills.SkillType.None:
                    return grownPrefabs.Contains(prefab) || cropItems.Contains(item) || IsFood(pickable.m_itemPrefab);
                default:
                    return false;
            }
        }

        private static bool IsFood(GameObject itemPrefab)
        {
            ItemDrop.ItemData.SharedData shared = itemPrefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
            return shared != null && (shared.m_food > 0f || shared.m_foodStamina > 0f || shared.m_foodEitr > 0f);
        }

        // Rebuilt for each ZNetScene, so a world loaded later sees any prefabs added since.
        private static void EnsureCropIndex()
        {
            ZNetScene scene = ZNetScene.instance;
            if (scene == null || ReferenceEquals(scene, indexedScene)) { return; }
            indexedScene = scene;
            grownPrefabs.Clear();
            cropItems.Clear();
            allowedByPrefab.Clear();
            foreach (GameObject obj in scene.m_prefabs) {
                Plant plant = obj != null ? obj.GetComponent<Plant>() : null;
                if (plant == null || plant.m_grownPrefabs == null) { continue; }
                foreach (GameObject grown in plant.m_grownPrefabs) {
                    if (grown == null) { continue; }
                    grownPrefabs.Add(grown.name.GetStableHashCode());
                    Pickable crop = grown.GetComponent<Pickable>();
                    if (crop != null && crop.m_itemPrefab != null) { cropItems.Add(crop.m_itemPrefab.name); }
                }
            }
            Logger.LogDebug($"Gathering crop index: {grownPrefabs.Count} grown plant prefabs, {cropItems.Count} crop items.");
        }

        [HarmonyPatch(typeof(Pickable))]
        public static class DisableVanillaGatheringLuck
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Pickable.Interact))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions , ILGenerator generator)
            {
                var codeMatcher = new CodeMatcher(instructions, generator);
                if (!codeMatcher.TryMatchStartForward("Unable remove vanilla pickable luckydrop.",
                        new CodeMatch(OpCodes.Ldc_I4_0),
                        new CodeMatch(OpCodes.Stloc_0), // int bonus_num = 0;
                        new CodeMatch(OpCodes.Ldarg_0),
                        new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pickable), nameof(Pickable.m_picked)))
                    )) {
                    return codeMatcher.Instructions();
                }
                int blockStart = codeMatcher.Pos;

                // DetermineExtraDrops stands in for vanilla's whole picked/skill/bonus block - the harvest stats, the
                // bonus text, the effect and the skill XP included - so we branch past all of it and land where vanilla
                // lands when its own bonus roll fails.
                if (!codeMatcher.TryMatchStartForward("Unable remove vanilla pickable luckydrop.",
                        new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pickable), nameof(Pickable.m_maxLevelBonusChance))),
                        new CodeMatch(OpCodes.Mul),
                        new CodeMatch(instr => instr.opcode == OpCodes.Bge_Un || instr.opcode == OpCodes.Bge_Un_S)
                    )) {
                    return codeMatcher.Instructions();
                }
                if (!(codeMatcher.InstructionAt(2).operand is Label afterVanillaBonus)) {
                    Logger.LogWarning("Unable remove vanilla pickable luckydrop. Vanilla's bonus roll no longer branches to a label. Skipping this patch.");
                    return codeMatcher.Instructions();
                }

                // With gathering disabled, fall through into vanilla's block untouched so picking behaves exactly as
                // it does without the mod: vanilla's own bonus roll, stats and skill XP. The same goes for pickables
                // that train a skill other than Farming.
                codeMatcher.Start().Advance(blockStart + 2).CreateLabel(out Label vanillaBlock);
                codeMatcher.Insert(
                    new CodeInstruction(OpCodes.Ldarg_0),
                    Transpilers.EmitDelegate(UseGatheringLuck),
                    new CodeInstruction(OpCodes.Brfalse, vanillaBlock),
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Ldarg_1),
                    Transpilers.EmitDelegate(DetermineExtraDrops),
                    new CodeInstruction(OpCodes.Stloc_0),
                    new CodeInstruction(OpCodes.Br, afterVanillaBonus));

                return codeMatcher.Instructions();
            }

            // A pickable that trains another skill, say from a mod that adds one, keeps that skill's XP and vanilla's
            // bonus roll for it, unless GatheringAllowedItems hands it to Farming.
            static bool UseGatheringLuck(Pickable pickable) {
                if (!ValConfig.EnableGathering.Value) { return false; }
                Skills.SkillType skill = pickable.m_pickRaiseSkill;
                if (skill == Skills.SkillType.None || skill == Skills.SkillType.Farming) { return true; }
                return pickable.m_itemPrefab != null && IsAllowedPickable(pickable);
            }

            static int DetermineExtraDrops(Pickable __instance, Humanoid character)
            {
                if (Player.m_localPlayer == null || __instance.m_picked == true || __instance.m_itemPrefab == null) { return 0; }
                if (!IsAllowedPickable(__instance)) {
                    Logger.LogDebug("Pickable is not an allowed gathering item.");
                    RecordHarvest(__instance, character, 0);
                    return 0;
                }
                float roll = UnityEngine.Random.Range(0f, 50f) + 0.5f * Player.m_localPlayer.GetBonusSkillLevel(Skills.SkillType.Farming, ValConfig.FarmingBonusesPastLevel100);
                int extra_drops = luck_levels.TakeWhile(level => roll > level).Count();
                Logger.LogDebug($"Gathering luck roll {roll}: {extra_drops} extra drops");
                if (extra_drops > 0) {
                    Vector3 spawnPoint = __instance.transform.position + Vector3.up * __instance.m_spawnOffset;
                    DamageText.instance.ShowText(DamageText.TextType.Bonus, spawnPoint, $"+{extra_drops}", player: true);
                    __instance.m_bonusEffect.Create(spawnPoint, Quaternion.identity);
                }

                RecordHarvest(__instance, character, extra_drops);

                Player.m_localPlayer.RaiseSkill(Skills.SkillType.Farming, 1 + extra_drops);
                return extra_drops;
            }

            // Vanilla's harvest stats sit inside the block the transpiler skips, so they are recorded here instead.
            // Luck drops count as extra harvests, so they progress harvesting achievements along with the pick itself.
            static void RecordHarvest(Pickable pickable, Humanoid character, int extraDrops)
            {
                // Vanilla's guard: only a player's first pick of this pickable counts, not repeat interacts.
                if (!(character is Player) || pickable.m_pickedLocal) { return; }

                int harvested = 1 + extraDrops;
                if (pickable.m_harvestStat != PlayerStatType.None) {
                    Game.instance.IncrementPlayerStat(pickable.m_harvestStat, harvested);
                }
                Game.instance.GetPlayerProfile().IncrementStatPickable(pickable.m_itemPrefab.name, harvested);
            }
        }

        [HarmonyPatch(typeof(Attack))]
        public static class HarvestRangeIncreasesScythe
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Attack.DoMeleeAttack))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to increase vanilla harvest max range.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Attack), nameof(Attack.m_harvestRadiusMaxLevel)))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(
                        Transpilers.EmitDelegate(IncreaseHarvestWeaponRange));
                }

                return codeMatcher.Instructions();
            }
        }

        [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
        public static class GatheringLuckPatch
        {

            private static void Postfix(Pickable __instance, Humanoid character)
            {
                if (!ValConfig.EnableGathering.Value || !ValConfig.EnableGatheringAOE.Value || !ValConfig.AOEFeaturesEnabled) { return; }
                Player player = Player.m_localPlayer;
                if (player == null || character != player || __instance == null || __instance.m_itemPrefab == null || !IsAllowedPickable(__instance)) { return; }
                if (player.GetSkillLevel(Skills.SkillType.Farming) < ValConfig.FarmingRangeRequiredLevel.Value) { return; }

                // A sweep that was cut short, by a logout say, never turns this back on.
                if (!enabled_aoe_gathering && aoe_gathering_activated_at + ValConfig.PlantingAOEHarvestResetSafety.Value >= Time.realtimeSinceStartup) { return; }

                float range = ValConfig.GatheringRangeFactor.Value * player.GetBonusSkillFactor(Skills.SkillType.Farming, ValConfig.FarmingBonusesPastLevel100);
                Collider[] targets = Physics.OverlapSphere(__instance.transform.position, range, pickableMask);
                List<Pickable> nearby = AllowedPickablesAmong(targets, __instance);
                Logger.LogDebug($"AOE Picking {nearby.Count} pickables from {targets.Length} colliders in harvest range {range}.");
                aoe_gathering_activated_at = Time.realtimeSinceStartup;
                enabled_aoe_gathering = false;
                if (nearby.Count <= 5) {
                    foreach (Pickable pickable_item in nearby) { PickNearby(pickable_item); }
                    enabled_aoe_gathering = true;
                } else {
                    player.StartCoroutine(PickAOE(nearby));
                }
            }

            // Each allowed pickable the colliders belong to, once, leaving out `origin`. A pickable can have several
            // colliders, and most colliders on the Default layer belong to no pickable.
            // `origin` is the pickable whose Interact triggered the sweep. Vanilla already sent its pick, so it is
            // skipped here: when another peer owns it that pick is still in flight and m_picked is still false, and
            // claiming ownership to pick it again would drop its items on both clients.
            static List<Pickable> AllowedPickablesAmong(Collider[] colliders, Pickable origin) {
                List<Pickable> found = new List<Pickable>();
                HashSet<Pickable> seen = new HashSet<Pickable>();
                foreach (Collider obj_collider in colliders) {
                    Pickable pickable_item = obj_collider.GetComponent<Pickable>() ?? obj_collider.GetComponentInParent<Pickable>();
                    if (pickable_item == null || pickable_item == origin || !seen.Add(pickable_item)) { continue; }
                    if (pickable_item.m_itemPrefab != null && IsAllowedPickable(pickable_item)) { found.Add(pickable_item); }
                }
                return found;
            }

            static void PickNearby(Pickable pickable_item) {
                // ClaimOwnership dereferences the ZDO without checking it; vanilla Interact checks IsValid first.
                if (pickable_item == null || !pickable_item.m_nview.IsValid() || !pickable_item.CanBePicked()) { return; }
                pickable_item.m_nview.ClaimOwnership();
                pickable_item.Interact(Player.m_localPlayer, false, false);
            }

            // Coroutine to handle the AOE gathering of large sets of pickables. A pickable can be gone by the time
            // its turn comes, which PickNearby checks.
            static IEnumerator PickAOE(List<Pickable> pickables) {
                int iterations = 0;
                foreach (Pickable pickable_item in pickables) {
                    iterations++;
                    if (iterations % 10 == 0) {
                        yield return new WaitForSeconds(0.1f);
                    }
                    PickNearby(pickable_item);
                }
                enabled_aoe_gathering = true;
            }
        }

        // Raises the radius vanilla lerps to at Farming 100, so the bonus scales in with the skill. It is a multiple of the
        // by-hand AOE range so the scythe keeps its lead over picking by hand when that range is changed.
        private static float IncreaseHarvestWeaponRange(float max_harvest_range) {
            if (ValConfig.EnableGathering.Value) {
                return ValConfig.GatheringRangeFactor.Value * ValConfig.ScytheHarvestRangeMultiplier.Value + max_harvest_range;
            }
            return max_harvest_range;
        }
    }
}
