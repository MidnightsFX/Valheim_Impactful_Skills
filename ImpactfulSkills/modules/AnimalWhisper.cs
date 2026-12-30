using HarmonyLib;
using ImpactfulSkills.common;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class AnimalWhisper
    {
        public static Skills.SkillType AnimalHandling = 0;
        public static void SetupAnimalSkill()
        {
            SkillConfig animalh = new SkillConfig();
            animalh.Name = "$skill_AnimalHandling";
            animalh.Description = "$skill_AnimalHandling_description";
            animalh.Icon = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/animalWhisper.png");
            animalh.Identifier = "midnightsfx.animalwhisper";
            animalh.IncreaseStep = 0.1f;
            AnimalHandling = SkillManager.Instance.AddSkill(animalh);
            ConsoleSkillNames.Register(animalh);
        }

        public static void GiveNearbyBreedingXP(Vector3 position) {
            if (ValConfig.EnableAnimalWhisper.Value == false || ZNet.instance == null) { return; }
            float xp = ValConfig.AnimalBreedingXP.Value;
            if (xp <= 0f) { return; }

            DataObjects.XPIncreaseRequest xp_inc = new DataObjects.XPIncreaseRequest();
            xp_inc.Location = position;
            xp_inc.Skill = AnimalHandling;
            xp_inc.Range = ValConfig.AnimalBreedingXPRange.Value;
            xp_inc.Amount = xp;
            ValConfig.SendXPForSkillInArea(xp_inc);
        }

        [HarmonyPatch(typeof(Procreation), nameof(Procreation.MakePregnant))]
        public static class AnimalPregnancyXP
        {
            private static void Postfix(Procreation __instance)
            {
                GiveNearbyBreedingXP(__instance.transform.position);
            }
        }

        [HarmonyPatch(typeof(Procreation), nameof(Procreation.Procreate))]
        public static class AnimalBirthXP
        {
            // Procreate gives birth inline: it clears the pregnancy, then spawns the offspring.
            private static void Prefix(Procreation __instance, out bool __state)
            {
                __state = __instance.IsPregnant();
            }

            private static void Postfix(Procreation __instance, bool __state)
            {
                if (__state && !__instance.IsPregnant()) {
                    GiveNearbyBreedingXP(__instance.transform.position);
                }
            }
        }

        private const string TamingXPRPC = "ISKILL_TamingXP";

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        public static class RegisterTamingXPRPC
        {
            // ZRoutedRpc is recreated with ZNet every session, and Game.Start is where vanilla registers its own.
            private static void Postfix() {
                ZRoutedRpc.instance.Register(TamingXPRPC, RPC_TamingXP);
            }
        }

        /// <summary>
        /// Vanilla only calls DecreaseRemainingTime from TamingUpdate, which runs on the creature's owner, and in
        /// multiplayer that is often not the player doing the taming. So the owner speeds taming up by the skill of
        /// the player closest to the creature, read from the level their client publishes, and asks that player's
        /// client for the XP (TamingXPRPC), since only a player's own client can raise their skill.
        /// </summary>
        [HarmonyPatch(typeof(Tameable), nameof(Tameable.DecreaseRemainingTime))]
        public static class IncreaseTamingSpeed
        {
            private static void Prefix(Tameable __instance, ref float time)
            {
                if (ValConfig.EnableAnimalWhisper.Value == false) { return; }
                Player tamer = Player.GetClosestPlayer(__instance.transform.position, AnimalBonusStar.TameRange);
                if (tamer == null) { return; }

                // (F - 1) so the factor is the total taming speed at level 100: F = 1 -> vanilla, F = 6 -> 6x.
                float player_skill_factor = SyncedBonusFactor(tamer);
                float modified_time = time * (1f + player_skill_factor * (ValConfig.AnimalTamingSpeedFactor.Value - 1f));
                Logger.LogDebug($"animal taming remaining time {time}, modified: {modified_time} by {tamer.GetPlayerName()}");
                time = modified_time;

                GrantTamingXP(tamer);
            }
        }

        private static float SyncedBonusFactor(Player player) => SkillCaps.BonusFactor(player.GetSyncedSkillFactor(AnimalHandling), ValConfig.AnimalHandlingBonusesPastLevel100);

        private static void GrantTamingXP(Player player) {
            if (player.m_nview == null || !player.m_nview.IsValid()) { return; }
            // A player's own ZDO is owned by their client. Handled in place when that is this one.
            ZRoutedRpc.instance.InvokeRoutedRPC(player.m_nview.GetZDO().GetOwner(), TamingXPRPC);
        }

        /// <summary>
        /// On the player's own client: a little XP for a taming tick or a slaughtered animal. The amount is this client's synced setting, not
        /// something the owner sends.
        /// </summary>
        private static void RPC_TamingXP(long sender) {
            if (ValConfig.EnableAnimalWhisper.Value == false || Player.m_localPlayer == null) { return; }
            Player.m_localPlayer.RaiseSkill(AnimalHandling, ValConfig.AnimalTamingSkillGainRate.Value);
        }

        /// <summary>
        /// XP for honey pulled out of a hive. Called from the vanilla extract and, when ZenBeehive has
        /// turned hives into containers, from whatever leaves its container instead. This raises the local
        /// player's skill, so it must only ever run on the harvester's own client. See HoneyHarvestedRPC.
        /// </summary>
        public static void GrantHoneyHarvestXP(int honey) {
            if (ValConfig.EnableBeeBonuses.Value == false || Player.m_localPlayer == null || honey <= 0) { return; }

            Player.m_localPlayer.RaiseSkill(AnimalHandling, honey * ValConfig.BeeHarvestXP.Value);
        }

        /// <summary>
        /// The extra honey a harvest of this size is worth at the player's current skill. Always the local
        /// player's skill: both harvest paths hand the bonus over on the client of whoever took the honey.
        /// </summary>
        public static int HoneyHarvestBonus(int honey) {
            if (ValConfig.EnableBeeBonuses.Value == false || Player.m_localPlayer == null || honey <= 0) { return 0; }
            if (Player.m_localPlayer.GetSkillLevel(AnimalHandling) < ValConfig.BetterBeesLevel.Value) { return 0; }

            return Util.RollAmount(honey * ValConfig.BeeHoneyOutputIncreaseBySkill.Value * Player.m_localPlayer.GetBonusSkillFactor(AnimalHandling, ValConfig.AnimalHandlingBonusesPastLevel100), ValConfig.AnimalHandlingFractionalDropsAsChance.Value);
        }

        /// <summary>
        /// Hives show and pay the honey bonus unless ZenBeehive is installed without the internals the
        /// bonus needs, in which case harvesting only grants XP. See ImpactfulSkills.compatibility.ZenBeehive.
        /// </summary>
        private static bool HoneyBonusActive => compatibility.ZenBeehive.HandlesExtraction == false || compatibility.ZenBeehive.BonusSupported;

        private class HiveBonus {
            public int level;
            public int bonus;
        }

        // Weak keys, so a hive that gets torn down takes its entry with it.
        private static readonly ConditionalWeakTable<Beehive, HiveBonus> hive_bonuses = new ConditionalWeakTable<Beehive, HiveBonus>();

        /// <summary>
        /// The one hive whose next GetHoneyLevel is allowed to include the bonus. Arming is single use, so
        /// a read that is not a display call cannot pick the bonus up even if something throws in between.
        /// </summary>
        internal static Beehive armed_hive;

        /// <summary>
        /// The bonus this hive is showing on top of its real honey, for the local player. Rolled once per
        /// honey level and remembered, because HoneyHarvestBonus can round a fraction up or down at random
        /// and the hover text asks for it every frame, and the harvest has to pay out what was shown.
        /// </summary>
        internal static int ShownHoneyBonus(Beehive hive, int level) {
            if (hive_bonuses.TryGetValue(hive, out HiveBonus remembered) && remembered.level == level) {
                return remembered.bonus;
            }

            int bonus = HoneyHarvestBonus(level);
            if (compatibility.ZenBeehive.HandlesExtraction) {
                bonus = Mathf.Clamp(bonus, 0, compatibility.ZenBeehive.StackRoom(hive, level));
            }
            RememberShownHoneyBonus(hive, level, bonus);
            return bonus;
        }

        internal static void RememberShownHoneyBonus(Beehive hive, int level, int bonus) {
            if (hive_bonuses.TryGetValue(hive, out HiveBonus remembered)) {
                remembered.level = level;
                remembered.bonus = bonus;
                return;
            }
            hive_bonuses.Add(hive, new HiveBonus { level = level, bonus = bonus });
        }

        /// <summary>
        /// Beehive.Extract sends RPC_Extract to whichever client owns the hive, and in multiplayer that is
        /// often not the player who pressed use - it is whoever was in the area first. Anything done there
        /// with Player.m_localPlayer lands on the owner: they got the harvest XP, and their skill decided
        /// the bonus honey. So the owner only reports how much real honey came out, back to the caller
        /// vanilla hands RPC_Extract, and the harvester's own client does the rest in HarvesterCollects.
        /// </summary>
        private const string HoneyHarvestedRPC = "ISKILL_HoneyHarvested";

        [HarmonyPatch(typeof(Beehive), nameof(Beehive.Awake))]
        public static class RegisterHoneyHarvestedRPC {
            public static void Postfix(Beehive __instance) {
                // Vanilla only registers its own RPC when the hive has a ZDO.
                if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null) { return; }
                __instance.m_nview.Register<int>(HoneyHarvestedRPC, (sender, honey) => HarvesterCollects(__instance, honey));
            }
        }

        /// <summary>
        /// The vanilla extract, on the hive owner's client. ZenBeehive transpiles the Extract() call out of
        /// Beehive.Interact, so with that mod installed this only runs on its fallback path, when the
        /// container could not be opened.
        /// </summary>
        [HarmonyPatch(typeof(Beehive), nameof(Beehive.RPC_Extract))]
        public static class BetterBeeProduction {
            public static void Prefix(Beehive __instance, long caller) {
                if (ValConfig.EnableBeeBonuses.Value == false) { return; }
                // Nothing is armed here, so this is the real honey vanilla is about to spawn.
                int honey = __instance.GetHoneyLevel();
                if (honey <= 0) { return; }

                // Handled immediately when the owner is the one harvesting, routed to them otherwise.
                __instance.m_nview.InvokeRPC(caller, HoneyHarvestedRPC, honey);
            }
        }

        /// <summary>
        /// The harvester's half of the vanilla extract. The owner has already spawned the real honey, so
        /// only the bonus is dropped here, stacked above it the same way vanilla stacks its own.
        /// </summary>
        private static void HarvesterCollects(Beehive hive, int honey) {
            if (ValConfig.EnableBeeBonuses.Value == false || Player.m_localPlayer == null || hive == null) { return; }
            // Whoever sent this, a hive never holds more than its max.
            honey = Mathf.Clamp(honey, 0, hive.m_maxHoney);
            if (honey <= 0) { return; }

            int bonus = 0;
            if (HoneyBonusActive) {
                bonus = ShownHoneyBonus(hive, honey);
                // Forget the roll, so the next time the hive fills up to this level it rolls again.
                hive_bonuses.Remove(hive);
            }

            if (bonus > 0 && hive.m_honeyItem != null && hive.m_spawnPoint != null) {
                for (int i = 0; i < bonus; i++) {
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.5f;
                    Vector3 position = hive.m_spawnPoint.position + new Vector3(offset.x, 0.25f * (honey + i), offset.y);
                    ItemDrop drop = UnityEngine.Object.Instantiate(hive.m_honeyItem, position, Quaternion.identity);
                    drop.SetStack(Game.instance.ScaleDrops(hive.m_honeyItem.m_itemData, 1));
                }
                // Beehive.Interact counted the real honey on this client already, only the bonus is missing.
                Game.instance.IncrementPlayerStat(PlayerStatType.BeesHarvested, bonus);
            }

            GrantHoneyHarvestXP(honey + bonus);
        }

        /// <summary>
        /// Puts the bonus in the hover text. Only the displayed read is inflated: the hive's own reads have
        /// to see its real honey, IncreseLevel writes what it reads back into the ZDO, and on the owner's
        /// client an inflated read would be the owner's skill rather than the harvester's.
        /// </summary>
        [HarmonyPatch(typeof(Beehive), nameof(Beehive.GetHoverText))]
        public static class HiveHoverShowsBonus {
            private static bool Prepare() { return HoneyBonusActive; }

            private static void Prefix(Beehive __instance) { armed_hive = __instance; }

            private static void Postfix() { armed_hive = null; }
        }

        /// <summary>
        /// Adds the bonus to the one read that was armed for display, either the hover text above or
        /// ZenBeehive's container load.
        /// </summary>
        [HarmonyPatch(typeof(Beehive), nameof(Beehive.GetHoneyLevel))]
        public static class BeeHivesMoreProductionBySkill {
            public static void Postfix(Beehive __instance, ref int __result) {
                if (armed_hive == null || __instance != armed_hive) { return; }

                armed_hive = null;
                if (__result <= 0) { return; }
                __result += ShownHoneyBonus(__instance, __result);
            }
        }

        [HarmonyPatch(typeof(Beehive), nameof(Beehive.CheckBiome))]
        public static class BehivesInAnyBiome {
            public static bool Prefix(Beehive __instance, ref bool __result) {
                if (Player.m_localPlayer == null || ValConfig.EnableBeeBiomeUnrestricted.Value == false) { return true; }

                if (__instance.m_nview.GetZDO() != null && __instance.m_nview.GetZDO().GetBool("IS_BHIVE", false)) {
                    __result = true;
                    return false;
                }
                if (__instance.m_nview.GetZDO() != null && Player.m_localPlayer.GetSkillLevel(AnimalHandling) >= ValConfig.BeeBiomeUnrestrictedLevel.Value) {
                    __instance.m_nview.GetZDO().Set("IS_BHIVE", true);
                    __result = true;
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// Whose skill a dying tamed animal counts for: whoever killed it, or the closest player when something else did.
        /// Null when it is not tamed or they are out of range. Death runs on the animal's owner, often another player.
        /// </summary>
        private static Player SlaughteredBy(Character animal) {
            if (!ValConfig.EnableAnimalWhisper.Value || animal == null || !animal.IsTamed()) { return null; }
            Vector3 position = animal.transform.position;
            Player player = animal.m_lastHit?.GetAttacker() as Player ?? Player.GetClosestPlayer(position, ValConfig.AnimalHandlingLootRange.Value);
            return player != null && Vector3.Distance(player.transform.position, position) <= ValConfig.AnimalHandlingLootRange.Value ? player : null;
        }

        /// <summary>
        /// Scales the loot of a tamed creature by the animal handling skill. Works on the finished drop list, so stars, the
        /// world's resource rate and other loot mods all count, and both ways a creature drops loot (through its ragdoll,
        /// or straight away) go through here.
        /// </summary>
        [HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.GenerateDropList))]
        public static class ScaleTamedAnimalLoot
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(CharacterDrop __instance, List<KeyValuePair<GameObject, int>> __result)
            {
                if (__result == null || __result.Count == 0) { return; }
                Player player = SlaughteredBy(__instance.GetComponent<Character>());
                if (player == null) { return; }

                // (F - 1) since vanilla's own amount stays in the list, so F is the total at level 100.
                float bonus_factor = (ValConfig.TamedAnimalLootIncreaseFactor.Value - 1f) * SyncedBonusFactor(player);
                if (bonus_factor <= 0f) { return; }

                for (int i = 0; i < __result.Count; i++) {
                    KeyValuePair<GameObject, int> entry = __result[i];
                    if (entry.Key == null || entry.Value <= 0) { continue; }

                    int bonus = Util.RollAmount(entry.Value * bonus_factor, ValConfig.AnimalHandlingFractionalDropsAsChance.Value);
                    if (bonus <= 0) { continue; }

                    // Vanilla caps each entry at 100 items, stay within that, but never reduce an
                    // amount another mod deliberately set above it.
                    int total = Mathf.Min(entry.Value + bonus, Mathf.Max(100, entry.Value));
                    Logger.LogDebug($"AnimalWhisper loot scaling {entry.Key.name}: {entry.Value} -> {total}");
                    __result[i] = new KeyValuePair<GameObject, int>(entry.Key, total);
                }
            }
        }

        [HarmonyPatch(typeof(Tameable), nameof(Tameable.OnDeath))]
        public static class TamedAnimalSlaughterXP
        {
            private static void Postfix(Tameable __instance)
            {
                Player player = SlaughteredBy(__instance.m_character);
                if (player != null) { GrantTamingXP(player); }
            }
        }
    }
}
