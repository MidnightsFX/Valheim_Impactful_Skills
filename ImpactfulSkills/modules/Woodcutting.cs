using HarmonyLib;
using ImpactfulSkills.common;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class Woodcutting
    {
        [HarmonyPatch(typeof(TreeLog), nameof(TreeLog.Damage))]
        public static class IncreaseTreeLogDamage
        {
            private static void Prefix(HitData hit)
            {
                ModifyChop(hit);
            }
        }

        [HarmonyPatch(typeof(TreeBase), nameof(TreeBase.Damage))]
        public static class IncreaseTreeBaseDamage
        {
            private static void Prefix(HitData hit) {
                ModifyChop(hit);
            }
        }

        [HarmonyPatch(typeof(Destructible), nameof(Destructible.Damage))]
        public static class DestructibleIncreaseChopDamage
        {
            private static void Prefix(Destructible __instance, HitData hit) {
                if (IsTree(__instance)) { ModifyChop(hit); }
            }
        }

        [HarmonyPatch(typeof(TreeLog), nameof(TreeLog.Destroy))]
        public static class IncreaseDropsFromTree
        {
            private static void Postfix(TreeLog __instance, HitData hitData) {
                IncreaseWoodDrops(__instance.m_dropWhenDestroyed, Util.AboveGround(__instance.transform.position), hitData);
            }
        }

        [HarmonyPatch(typeof(Destructible), nameof(Destructible.Destroy))]
        public static class IncreaseDropsFromDestructibleTree
        {
            private static void Prefix(Destructible __instance, HitData hit) {
                if (!IsTree(__instance)) { return; }
                DropOnDestroyed drops = __instance.GetComponent<DropOnDestroyed>();
                if (drops == null || drops.m_dropWhenDestroyed == null) { return; }
                IncreaseWoodDrops(drops.m_dropWhenDestroyed, Util.DropPoint(drops), hit);
            }
        }

        [HarmonyPatch(typeof(TreeBase), nameof(TreeBase.RPC_Damage))]
        public static class IncreaseDropsFromStandingTree
        {
            // Anchored on the roll for the tree's own loot, which only the hit that fells it reaches.
            [HarmonyTranspiler]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch drop increase for trees.",
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(DropTable), nameof(DropTable.GetDropList), Type.EmptyTypes))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Ldarg_2),
                        Transpilers.EmitDelegate(IncreaseTreeDrops)
                    );
                }

                return codeMatcher.Instructions();
            }
        }

        // Wild bushes that the game does not mark as trees.
        private static readonly HashSet<string> Bushes = new HashSet<string> { "Bush01", "Bush01_heath", "Bush01_deepnorth", "shrub_2", "shrub_2_heath" };

        private static bool IsTree(Destructible destructible) {
            return destructible.m_destructibleType == DestructibleType.Tree || Bushes.Contains(Utils.GetPrefabName(destructible.gameObject));
        }

        public static void ModifyChop(HitData hit) {
            if (ValConfig.EnableWoodcutting.Value && hit != null && Player.m_localPlayer != null && hit.m_attacker == Player.m_localPlayer.GetZDOID()) {
                hit.m_damage.m_chop *= 1f + ValConfig.WoodCuttingDmgMod.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.WoodCutting, ValConfig.WoodcuttingBonusesPastLevel100);
            }
        }

        public static void IncreaseTreeDrops(TreeBase tree, HitData hit) {
            IncreaseWoodDrops(tree.m_dropWhenDestroyed, Util.AboveGround(tree.transform.position) + Vector3.up * tree.m_spawnYOffset, hit);
        }

        // Runs on the computer that owns the tree, for whichever player's hit destroyed it.
        public static void IncreaseWoodDrops(DropTable drops, Vector3 position, HitData hit)
        {
            if (ValConfig.EnableWoodcutting.Value == false || hit == null || !(hit.GetAttacker() is Player player)) { return; }

            // (F - 1) so the factor is a true total multiplier: the vanilla drop still spawns, and we add
            // (F - 1) x a normal roll on top, scaled by skill. F = 1 -> no bonus (vanilla), F = 2 -> 2x at level 100.
            float skillFactor = SkillCaps.BonusFactor(player.GetSyncedSkillFactor(Skills.SkillType.WoodCutting), ValConfig.WoodcuttingBonusesPastLevel100);
            float bonus = (ValConfig.WoodCuttingLootFactor.Value - 1f) * skillFactor;
            if (bonus <= 0f) { return; }

            bool cheated = Util.CheatedTool(player);
            foreach (KeyValuePair<GameObject, int> drop in Util.RollDrops(drops)) {
                int amount = Util.RollAmount(drop.Value * bonus);
                Logger.LogDebug($"Bonus wood drop: {amount} {drop.Key.name} ({drop.Value} rolled x {bonus}).");
                for (int remaining = amount; remaining > 0;) {
                    remaining -= Util.SpawnStack(drop.Key, remaining, position, Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f), cheated, out _);
                }
            }
        }
    }
}
