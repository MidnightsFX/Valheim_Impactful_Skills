using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class Swimming
    {
        [HarmonyPatch(typeof(Character))]
        public static class SwimmingSpeedPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch("UpdateSwimming")]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch Swim skill movement increase.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof (Character), "m_swimSpeed"))
                )) {
                    codeMatcher.RemoveInstruction()
                    .InsertAndAdvance(
                        Transpilers.EmitDelegate(ModifySwimSpeedbySkill)
                    );
                }
                return codeMatcher.Instructions();
            }

            public static float ModifySwimSpeedbySkill(Character __instance) {
                // Creatures swim through here too.
                if (!ValConfig.EnableSwimming.Value || __instance is not Player || __instance.GetSkillLevel(Skills.SkillType.Swim) < ValConfig.SwimSpeedRequiredLevel.Value) { return __instance.m_swimSpeed; }
                return __instance.m_swimSpeed + 1f + ValConfig.SwimmingSpeedFactor.Value * __instance.GetBonusSkillFactor(Skills.SkillType.Swim, ValConfig.SwimmingBonusesPastLevel100);
            }
        }

        [HarmonyPatch(typeof(Player))]
        public static class SwimmingReduceStaminaCostPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch("OnSwimming")]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch Swim Stamina cost reduction.",
                    new CodeMatch(OpCodes.Mul),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), nameof(Character.UseStamina)))
                )) {
                    codeMatcher.Advance(1)
                    .InsertAndAdvance(
                        Transpilers.EmitDelegate(ModifySwimCost)
                    );
                }
                return codeMatcher.Instructions();
            }

            public static float ModifySwimCost(float swimCost) {
                if (!ValConfig.EnableSwimming.Value || !ValConfig.EnableSwimStaminaCostReduction.Value || Player.m_localPlayer == null) { return swimCost; }
                if (Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Swim) < ValConfig.SwimStaminaReductionLevel.Value) { return swimCost; }
                // Stops at 100% even past level 100, so swimming never pays stamina back.
                return swimCost * (1f - Mathf.Clamp01(ValConfig.SwimStaminaCostReductionFactor.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Swim, ValConfig.SwimmingBonusesPastLevel100)));
            }
        }

        // Vanilla keeps a swimming player's hands empty in three places, each behind IsSwimming() && !IsOnGround():
        // Humanoid.UpdateEquipment hides what is held, Humanoid.EquipItem refuses any item, and Player.Update ignores
        // the show weapons key. Each patch passes the IsSwimming() result through a check of what is, or is going
        // into, the player's hands, so standing in shallow water works as before.
        [HarmonyPatch]
        public static class SwimmingEquipment
        {
            private static readonly MethodInfo IsSwimmingMethod = AccessTools.Method(typeof(Character), nameof(Character.IsSwimming));

            [HarmonyTranspiler]
            [HarmonyAfter(UnderTheSea.PluginGUID)]
            [HarmonyPatch(typeof(Humanoid), "UpdateEquipment")]
            public static IEnumerable<CodeInstruction> KeepHandItems(IEnumerable<CodeInstruction> instructions) {
                return PassSwimCheckThrough(instructions, "Unable to patch keeping equipment while swimming.",
                    new CodeInstruction(OpCodes.Ldarg_0),
                    Transpilers.EmitDelegate(SwimmingHidesHandItems));
            }

            [HarmonyTranspiler]
            [HarmonyAfter(UnderTheSea.PluginGUID)]
            [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
            public static IEnumerable<CodeInstruction> AllowEquip(IEnumerable<CodeInstruction> instructions) {
                return PassSwimCheckThrough(instructions, "Unable to patch equipping while swimming.",
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Ldarg_1),
                    Transpilers.EmitDelegate(SwimmingBlocksEquip));
            }

            [HarmonyTranspiler]
            [HarmonyAfter(UnderTheSea.PluginGUID)]
            [HarmonyPatch(typeof(Player), "Update")]
            public static IEnumerable<CodeInstruction> AllowShowHandItems(IEnumerable<CodeInstruction> instructions) {
                // UnderTheSea takes this check out, and its compatibility patch on ShowHandItems stands in for it.
                if (Modcheck.IsUnderTheSeaEnabled && !instructions.Any(i => i.Calls(IsSwimmingMethod))) { return instructions; }
                return PassSwimCheckThrough(instructions, "Unable to patch showing equipment while swimming.",
                    new CodeInstruction(OpCodes.Ldarg_0),
                    Transpilers.EmitDelegate(SwimmingKeepsHandItemsHidden));
            }

            // A thrown spear is a ranged attack from a weapon that is otherwise allowed in the water.
            [HarmonyPrefix]
            [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
            public static bool BlockRangedAttacks(Humanoid __instance, bool secondaryAttack, ref bool __result) {
                if (!ValConfig.EnableSwimming.Value || !ValConfig.EnableSwimEquipment.Value || UnderTheSea.AllowsEquipment) { return true; }
                if (!__instance.IsPlayer() || !__instance.IsSwimming() || __instance.IsOnGround()) { return true; }
                ItemDrop.ItemData weapon = __instance.GetCurrentWeapon();
                if (weapon == null) { return true; }
                Attack attack = secondaryAttack ? weapon.m_shared.m_secondaryAttack : weapon.m_shared.m_attack;
                if (!IsRangedAttack(attack) || RangedUnlocked(__instance)) { return true; }
                __result = false;
                return false;
            }

            private static IEnumerable<CodeInstruction> PassSwimCheckThrough(IEnumerable<CodeInstruction> instructions, string failureMessage, params CodeInstruction[] check) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward(failureMessage, new CodeMatch(OpCodes.Call, IsSwimmingMethod))) {
                    codeMatcher.Advance(1).InsertAndAdvance(check);
                }
                return codeMatcher.Instructions();
            }

            public static bool SwimmingHidesHandItems(bool swimming, Humanoid humanoid) {
                return swimming && !CanHoldInWater(humanoid, humanoid.m_rightItem, humanoid.m_leftItem);
            }

            // Showing hidden items equips them again, and ShowHandItems forgets an item that EquipItem then refuses.
            public static bool SwimmingKeepsHandItemsHidden(bool swimming, Humanoid humanoid) {
                return swimming && !CanHoldInWater(humanoid, humanoid.m_hiddenRightItem, humanoid.m_hiddenLeftItem);
            }

            public static bool SwimmingBlocksEquip(bool swimming, Humanoid humanoid, ItemDrop.ItemData item) {
                return swimming && !CanHoldInWater(humanoid, item, null);
            }

            private static bool CanHoldInWater(Humanoid humanoid, ItemDrop.ItemData item, ItemDrop.ItemData otherItem) {
                if (UnderTheSea.AllowsEquipment) { return true; }
                if (!EquipmentUnlocked(humanoid)) { return false; }
                if (!IsRangedWeapon(item) && !IsRangedWeapon(otherItem)) { return true; }
                return RangedUnlocked(humanoid);
            }

            private static bool EquipmentUnlocked(Humanoid humanoid) {
                if (!ValConfig.EnableSwimming.Value || !ValConfig.EnableSwimEquipment.Value || humanoid is not Player) { return false; }
                return humanoid.GetSkillLevel(Skills.SkillType.Swim) >= ValConfig.SwimEquipmentRequiredLevel.Value;
            }

            private static bool RangedUnlocked(Humanoid humanoid) {
                if (!ValConfig.EnableSwimRangedWeapons.Value || !EquipmentUnlocked(humanoid)) { return false; }
                return humanoid.GetSkillLevel(Skills.SkillType.Swim) >= ValConfig.SwimRangedWeaponsRequiredLevel.Value;
            }

            private static bool IsRangedWeapon(ItemDrop.ItemData item) {
                return item != null && IsRangedAttack(item.m_shared.m_attack);
            }

            private static bool IsRangedAttack(Attack attack) {
                return attack != null && (attack.m_attackType == Attack.AttackType.Projectile || attack.m_attackType == Attack.AttackType.TriggerProjectile);
            }
        }
    }
}
