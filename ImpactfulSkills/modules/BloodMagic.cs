using HarmonyLib;
using ImpactfulSkills.common;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ImpactfulSkills.patches
{
    public static class BloodMagic
    {
        private static float shield_damage = 0f;

        [HarmonyPatch(typeof(SE_Shield), nameof(SE_Shield.OnDamaged))]
        public static class BloodMagicShieldXPPatch
        {
            private static void Prefix(HitData hit, SE_Shield __instance)
            {
                if (!ValConfig.BloodMagicActive || Player.m_localPlayer == null) { return; }
                Character shielded = __instance.m_character;
                if (shielded.m_faction != Character.Faction.Players && shielded.m_faction != Character.Faction.PlayerSpawned && !shielded.m_tamed) { return; }

                shield_damage += hit.GetTotalDamage();
                if (shield_damage > ValConfig.BloodMagicXPForShieldDamageRatio.Value) {
                    float xp = shield_damage / ValConfig.BloodMagicXPForShieldDamageRatio.Value;
                    shield_damage = 0;
                    Logger.LogDebug("BloodMagic adding XP from shield damage: " + xp);
                    Player.m_localPlayer.RaiseSkill(Skills.SkillType.BloodMagic, xp);
                }
            }
        }

        /// <summary>
        /// Shield of Protection is a status effect and when reapplying it to a creature that still has it, the damage taken by the shield is not reset,
        /// only the timer before the status effect expires is. SE_Shield does not override ResetTime, so this hooks the call to it in
        /// Character.RPC_Damage instead, which is where a hit refreshes a status effect the character already has.
        /// </summary>
        [HarmonyPatch(typeof(Character))]
        public static class ShieldOfProtectionResetDamageOnRefresh
        {
            [HarmonyTranspiler]
            [HarmonyPatch(nameof(Character.RPC_Damage))]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codeMatcher = new CodeMatcher(instructions);
                if (codeMatcher.TryMatchStartForward("Unable to patch blood magic shield reset in RPC_Damage.",
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(StatusEffect), nameof(StatusEffect.ResetTime)))))
                {
                    codeMatcher.InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_2),
                        Transpilers.EmitDelegate(ResetShieldHealth)
                    );
                }
                return codeMatcher.Instructions();
            }

            /// <summary>
            /// Hands the status effect back, for vanilla's own ResetTime call. The caster's level comes from the hit, since
            /// RPC_Damage runs on whichever machine owns the shielded character, which is often not the caster's.
            /// </summary>
            private static StatusEffect ResetShieldHealth(StatusEffect statusEffect, HitData hit)
            {
                if (ValConfig.BloodMagicActive && ValConfig.EnableBloodMagicShieldReset.Value && hit.m_skillLevel >= ValConfig.BloodMagicShieldResetLevel.Value
                    && statusEffect.m_name == "$se_shield" && statusEffect is SE_Shield shield) {
                    shield.m_damage = 0f;
                }
                return statusEffect;
            }
        }
    }
}
