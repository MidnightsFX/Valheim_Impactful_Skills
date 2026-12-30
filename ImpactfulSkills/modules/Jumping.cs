using HarmonyLib;
using ImpactfulSkills.common;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class Jumping
    {
        [HarmonyPatch(typeof(Character))]
        public static class JumpForcePatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Character.Jump))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);

                if (codeMatcher.TryMatchStartForward("Unable to patch jump force modification.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), nameof(Character.m_jumpForce)))
                )) {
                    codeMatcher.RemoveInstruction().InsertAndAdvance(
                        Transpilers.EmitDelegate(ModifyJumpForceBySkill)
                    );
                }

                return codeMatcher.Instructions();
            }

            private static float ModifyJumpForceBySkill(Character character) {
                if (!ValConfig.EnableJump.Value || Player.m_localPlayer == null || character != Player.m_localPlayer) {
                    return character.m_jumpForce;
                }
                if (character.GetSkillLevel(Skills.SkillType.Jump) < ValConfig.JumpHeightRequiredLevel.Value) { return character.m_jumpForce; }

                // JumpHeightFactor is the percentage of the original force at level 100.
                float bonus = ValConfig.JumpHeightFactor.Value / 100f - 1f;
                return character.m_jumpForce * (1f + bonus * character.GetBonusSkillFactor(Skills.SkillType.Jump, ValConfig.JumpBonusesPastLevel100));
            }
        }

        [HarmonyPatch(typeof(Character))]
        public static class FallDamagePatch
        {
            private const float MinFallDamageHeight = 4f;

            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Character.UpdateGroundContact))]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);
                const string heightFailure = "Unable to patch min damage height increase.";
                if (codeMatcher.TryMatchStartForward(heightFailure,
                        new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), nameof(Character.IsPlayer)))
                    )
                    && codeMatcher.Advance(2).TryMatchStartForward(heightFailure,
                        new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), nameof(Character.IsPlayer)))
                    )
                    && codeMatcher.TryMatchEndForward(heightFailure, new CodeMatch(OpCodes.Ldc_R4))
                ) {
                    codeMatcher.RemoveInstruction()
                    .InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(ModifyMinFallHeightForDamageBySkill)
                    );
                }

                codeMatcher.Start();
                if (codeMatcher.TryMatchStartForward("Unable to patch Fall damage reduction.",
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(SEMan), nameof(SEMan.ModifyFallDamage)))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldloc_2),
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(ModifyFallDamageBySkill),
                        new CodeInstruction(OpCodes.Stloc_2)
                    );
                }

                return codeMatcher.Instructions();
            }

            private static float ModifyFallDamageBySkill(float falldmg, Character chara) {
                if (ValConfig.EnableJump.Value == false || ValConfig.EnableFallDamageReduction.Value == false) {
                    return falldmg;
                }

                if (chara.GetSkillLevel(Skills.SkillType.Jump) < ValConfig.FallDamageReductionRequiredLevel.Value) { return falldmg; }

                // Stops at 100% even past level 100, so a fall never heals.
                return falldmg * (1f - Mathf.Clamp01(ValConfig.FallDamageReductionFactor.Value * chara.GetBonusSkillFactor(Skills.SkillType.Jump, ValConfig.JumpBonusesPastLevel100)));
            }

            private static float ModifyMinFallHeightForDamageBySkill(Character character) {
                // Vanilla only gets here for a player.
                if (!ValConfig.EnableJump.Value || !ValConfig.EnableFallDamageHeightBonus.Value || character.GetSkillLevel(Skills.SkillType.Jump) < ValConfig.FallDamageHeightRequiredLevel.Value) {
                    return MinFallDamageHeight;
                }
                return MinFallDamageHeight + ValConfig.FallDamageHeightBonus.Value * character.GetBonusSkillFactor(Skills.SkillType.Jump, ValConfig.JumpBonusesPastLevel100);
            }
        }
    }
}