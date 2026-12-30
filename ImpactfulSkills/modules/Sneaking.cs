using HarmonyLib;
using ImpactfulSkills.common;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    public static class Sneaking
    {
        [HarmonyPatch(typeof(Character))]
        public static class SneakSpeedPatch
        {
            [HarmonyTranspiler]
            [HarmonyPatch("UpdateWalking")]
            // Run before mods that replace the crouch speed field load outright, so that our
            // non-destructive insert happens while the anchor still exists and theirs still finds it.
            [HarmonyPriority(Priority.First)]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);

                // Add our bonus onto the crouch speed rather than replacing the field load, so that
                // mods which anchor on the same 'ldfld m_crouchSpeed' (SNEAKer, TalentTree's Silent
                // Stride) still find it no matter which of us transpiles first.
                if (codeMatcher.TryMatchStartForward("Unable to patch Sneak skill movement increase.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Character), "m_crouchSpeed"))
                )) {
                    codeMatcher.Advance(1)
                    .InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(SneakSpeedBonus),
                        new CodeInstruction(OpCodes.Add)
                    );
                    return codeMatcher.Instructions();
                }

                // The field load is gone, so another mod replaced it with its own speed calculation.
                // Fall back to appending our bonus after that calculation instead.
                Logger.LogDebug("Crouch speed already patched by another mod, using compatibility anchor.");
                codeMatcher.Start();
                if (codeMatcher.TryMatchStartForward("Unable to patch Sneak skill movement increase for mod compatibility.",
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Character), "IsEncumbered")),
                    new CodeMatch(OpCodes.Brfalse),
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Call)
                )) {
                    codeMatcher.Advance(4)
                    .InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        Transpilers.EmitDelegate(SneakSpeedBonus),
                        new CodeInstruction(OpCodes.Add)
                    );
                }

                return codeMatcher.Instructions();
            }

            public static float SneakSpeedBonus(Character __instance) {
                if (!ValConfig.EnableStealth.Value || __instance.IsEncumbered()) { return 0f; }
                return ValConfig.SneakSpeedFactor.Value * __instance.GetBonusSkillLevel(Skills.SkillType.Sneak, ValConfig.SneakBonusesPastLevel100);
            }
        }

        /// <summary>
        /// Quiets the noise of moving about. Attacking, mining, chopping and building make their noise through the same
        /// Character.AddNoise, so the calls are changed where the movement makes them rather than in AddNoise.
        /// </summary>
        [HarmonyPatch]
        public static class QuietMovementPatch {
            static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(Character), nameof(Character.UpdateWalking));
                yield return AccessTools.DeclaredMethod(typeof(Character), nameof(Character.UpdateSwimming));
                yield return AccessTools.DeclaredMethod(typeof(Character), nameof(Character.ForceJump));
                yield return AccessTools.DeclaredMethod(typeof(Player), nameof(Player.UpdateDodge));
            }

            [HarmonyTranspiler]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                CodeMatch addNoise = new CodeMatch(i => i.Calls(AccessTools.Method(typeof(Character), nameof(Character.AddNoise))));
                if (codeMatcher.TryMatchStartForward("Unable to patch Sneak movement noise reduction.", addNoise)) {
                    codeMatcher.Repeat(matcher => matcher
                        .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate(QuietNoise))
                        .Advance(1));
                }
                return codeMatcher.Instructions();
            }

            private static float QuietNoise(float range, Character character) {
                if (!ValConfig.EnableStealth.Value || Player.m_localPlayer == null || character != Player.m_localPlayer) { return range; }
                float skillLevel = character.GetSkillLevel(Skills.SkillType.Sneak);
                if (skillLevel < ValConfig.SneakNoiseReductionLevel.Value) { return range; }
                // Stops at silent even past level 100.
                return range * Mathf.Max(0f, 1f - ValConfig.SneakNoiseReductionFactor.Value * SkillCaps.BonusLevel(skillLevel, ValConfig.SneakBonusesPastLevel100) / 100f);
            }
        }

        [HarmonyPatch]
        public static class SneakingBackstabBonusDmg {
            static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(Attack), nameof(Attack.DoMeleeAttack));
                yield return AccessTools.DeclaredMethod(typeof(Attack), nameof(Attack.FireProjectileBurst));
            }

            [HarmonyTranspiler]
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
                CodeMatcher codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward($"Unable to patch backstab bonus in {original.Name}.",
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), nameof(ItemDrop.ItemData.SharedData.m_backstabBonus)))
                )) {
                    codeMatcher.Advance(1).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate(ModifyBackstab));
                }
                return codeMatcher.Instructions();
            }

            public static float ModifyBackstab(float backstab, Attack attack) {
                Humanoid attacker = attack.m_character;
                if (!ValConfig.BackstabActive || !attacker.IsPlayer() || attacker.GetSkillLevel(Skills.SkillType.Sneak) < ValConfig.SneakBackstabBonusLevel.Value) { return backstab; }
                return backstab * (1f + ValConfig.SneakBackstabBonusFactor.Value * attacker.GetBonusSkillFactor(Skills.SkillType.Sneak, ValConfig.SneakBonusesPastLevel100));
            }
        }
    }
}
