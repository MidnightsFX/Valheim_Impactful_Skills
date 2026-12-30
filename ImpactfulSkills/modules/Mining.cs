using HarmonyLib;
using ImpactfulSkills.common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using UnityEngine;

namespace ImpactfulSkills.patches {
    public static class Mining {
        private static readonly int rockmask = LayerMask.GetMask("static_solid", "Default_small", "Default");
        private static readonly HashSet<string> skipIncreaseDrops = new HashSet<string>();

        // When the sweep in progress started, or null. A sweep also stops counting as one after the safety timeout: it
        // runs on the player, and is cut off without cleaning up when the player object is destroyed.
        private static float? sweepStartedAt;
        // The leviathan that sweep is hitting, and whether it has had its one dive roll. See LeviathanDiveRollGate.
        private static Leviathan sweepLeviathan;
        private static bool leviathanRolled;

        private static bool SweepRunning => sweepStartedAt.HasValue && Time.realtimeSinceStartup < sweepStartedAt.Value + ValConfig.RockbreakerSafetyResetTimeout.Value;

        // MineRock.AllDestroyed cannot be used for this: LeviathanNeverRemovedByMining makes it answer false.
        private static bool AllAreasDestroyed(MineRock rock) {
            for (int i = 0; i < rock.m_hitAreas.Length; i++) {
                if (rock.m_nview.GetZDO().GetFloat("Health" + i, rock.GetHealth()) > 0f) { return false; }
            }
            return true;
        }

        private static void LoadSkippedDrops(object sender = null, EventArgs e = null) => Util.LoadNames(ValConfig.SkipNonRockDropPrefabs.Value, skipIncreaseDrops);

        public static void SetupMining() {
            LoadSkippedDrops();
            ValConfig.SkipNonRockDropPrefabs.SettingChanged += LoadSkippedDrops;
        }

        /// <summary>
        /// Raises the damage of the local player's swing, and rolls for a sweep that also hits other pieces of the rock.
        /// </summary>
        private static void ModifyPickaxeDmg(HitData hit, ZNetView rock, string damageRpc, IEnumerable<Collider> pieces) {
            if (!ValConfig.EnableMining.Value || hit == null || Player.m_localPlayer == null || hit.m_attacker != Player.m_localPlayer.GetZDOID()) { return; }
            float level = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Pickaxes);
            float bonusFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Pickaxes, ValConfig.MiningBonusesPastLevel100);
            hit.m_damage.m_pickaxe *= 1f + ValConfig.MiningDmgMod.Value * bonusFactor;
            if (ValConfig.EnableMiningCritHit.Value && level >= ValConfig.RequiredLevelForMiningCrit.Value && UnityEngine.Random.value <= ValConfig.ChanceForMiningCritHit.Value) {
                Logger.LogDebug("Mining Critical hit activated");
                hit.m_damage.m_pickaxe *= ValConfig.CriticalHitDmgMult.Value;
            }
            if (hit.m_damage.m_pickaxe <= 0f || !ValConfig.AOEFeaturesEnabled || SweepRunning) { return; }
            if (rock == null || !rock.IsValid() || pieces == null) { return; }

            Leviathan leviathan = ValConfig.ProtectLeviathansWhenMined.Value ? rock.GetComponentInParent<Leviathan>() : null;
            // Dive rolls are made by the leviathan's owner, so they can only be held back while that is this player.
            if (leviathan != null && !rock.IsOwner()) { return; }

            if (ValConfig.EnableMiningRockBreaker.Value && level >= ValConfig.RockBreakerRequiredLevel.Value && UnityEngine.Random.value <= bonusFactor * ValConfig.RockBreakerMaxChance.Value) {
                Logger.LogDebug("Rock breaker activated");
                HitData breaker = hit.Clone();
                breaker.m_damage.m_pickaxe = ValConfig.RockBreakerDamage.Value;
                StartSweep(rock, damageRpc, pieces.ToArray(), null, breaker, leviathan);
                return;
            }

            if (!ValConfig.EnableMiningAOE.Value || level < ValConfig.MiningAOELevel.Value) { return; }
            float chance = ValConfig.ChanceForAOEOnHit.Value + (ValConfig.ChanceForAOEOnHitScalesWithSkill.Value ? bonusFactor : 0f);
            if (UnityEngine.Random.value >= chance) { return; }
            Logger.LogDebug("AOE mining activated");
            HashSet<Collider> inRange = new HashSet<Collider>(Physics.OverlapSphere(hit.m_point, ValConfig.MiningAOERange.Value * bonusFactor, rockmask));
            StartSweep(rock, damageRpc, pieces.ToArray(), inRange, hit.Clone(), leviathan);
        }

        private static void StartSweep(ZNetView rock, string damageRpc, Collider[] pieces, HashSet<Collider> inRange, HitData swing, Leviathan leviathan) {
            sweepStartedAt = Time.realtimeSinceStartup;
            sweepLeviathan = leviathan;
            leviathanRolled = false;
            Player.m_localPlayer.StartCoroutine(MineAoeDamage(rock, damageRpc, pieces, inRange, swing));
        }

        /// <summary>
        /// Hits every piece, or those in range, with a copy of the swing. The hits go straight to the RPC of the rock's
        /// owner, because the rock's Damage method would apply the skill bonuses to them a second time.
        /// </summary>
        private static IEnumerator MineAoeDamage(ZNetView rock, string damageRpc, Collider[] pieces, HashSet<Collider> inRange, HitData swing) {
            try {
                // The swing itself has not landed yet.
                yield return new WaitForFixedUpdate();
                int hits = 0;
                for (int i = 0; i < pieces.Length; i++) {
                    Collider piece = pieces[i];
                    // Broken pieces are switched off.
                    if (piece == null || !piece.gameObject.activeInHierarchy || (inRange != null && !inRange.Contains(piece))) { continue; }
                    if (hits > 0 && hits % ValConfig.MinehitsPerInterval.Value == 0) { yield return new WaitForFixedUpdate(); }
                    // Breaking the last piece removes the rock.
                    if (rock == null || !rock.IsValid()) { break; }
                    if (piece == null || !piece.gameObject.activeInHierarchy) { continue; }

                    HitData hit = swing.Clone();
                    hit.m_point = piece.bounds.center;
                    rock.InvokeRPC(damageRpc, hit, i);
                    hits++;
                }
            } finally {
                sweepStartedAt = null;
                sweepLeviathan = null;
            }
        }

        public static void IncreaseDestructibleMineDrops(Destructible dmine, HitData hit) {
            if (dmine.m_spawnWhenDestroyed != null) { return; }
            DropOnDestroyed component = dmine.GetComponent<DropOnDestroyed>();
            if (component == null || component.m_dropWhenDestroyed == null) { return; }
            IncreaseMiningDrops(component.m_dropWhenDestroyed, Util.DropPoint(component), hit);
        }

        /// <summary>
        /// Drops the bonus loot for a rock. Runs on the computer that owns the rock, and only there, for the player who
        /// broke it. A piece that collapses, or that a creature breaks, counts for the closest player.
        /// </summary>
        public static void IncreaseMiningDrops(DropTable drops, Vector3 position, HitData hit) {
            float range = ValConfig.DistanceMiningDropMultiplierChecks.Value;
            Player attacker = hit.GetAttacker() as Player;
            Player miner = attacker != null ? attacker : Player.GetClosestPlayer(position, range);
            if (miner == null || Vector3.Distance(miner.transform.position, position) > range) {
                Logger.LogDebug("No player close enough to the rock to get increased loot.");
                return;
            }

            float skillFactor = SkillCaps.BonusFactor(miner.GetSyncedSkillFactor(Skills.SkillType.Pickaxes), ValConfig.MiningBonusesPastLevel100);
            // (F - 1) so the factor is a true total multiplier: the vanilla drop still spawns, and we add
            // (F - 1) x a normal roll on top, scaled by skill. F = 1 -> no bonus (vanilla), F = 2 -> 2x at level 100.
            float bonus = (ValConfig.MiningLootFactor.Value - 1f) * skillFactor;
            if (bonus <= 0f) { return; }

            if (ValConfig.SkillLevelBonusEnabledForMiningDropChance.Value) {
                drops = drops.Clone();
                drops.m_dropChance = Mathf.Min(1f, drops.m_dropChance * (1f + skillFactor));
            }

            Dictionary<GameObject, int> bonusDrops = new Dictionary<GameObject, int>();
            foreach (KeyValuePair<GameObject, int> drop in Util.RollDrops(drops)) {
                if (ValConfig.SkipNonRockDropIncreases.Value && skipIncreaseDrops.Contains(drop.Key.name)) { continue; }
                int amount = Util.RollAmount(drop.Value * bonus, ValConfig.FractionalDropsAsChance.Value);
                Logger.LogDebug($"Bonus mining drop: {amount} {drop.Key.name} ({drop.Value} rolled x {bonus}).");
                if (amount > 0) { bonusDrops.Add(drop.Key, amount); }
            }
            if (bonusDrops.Count == 0) { return; }
            ZNetScene.instance.StartCoroutine(DropItemsAsync(bonusDrops, position, Util.CheatedTool(attacker)));
        }

        private static IEnumerator DropItemsAsync(Dictionary<GameObject, int> drops, Vector3 position, bool cheated) {
            int spawns = 0;
            foreach (KeyValuePair<GameObject, int> drop in drops) {
                for (int remaining = drop.Value; remaining > 0;) {
                    if (spawns > 0 && spawns % 10 == 0) { yield return new WaitForSeconds(0.1f); }
                    remaining -= Util.SpawnStack(drop.Key, remaining, position, Quaternion.identity, cheated, out GameObject spawned);
                    spawns++;
                    if (spawned.TryGetComponent(out Rigidbody body)) {
                        Vector3 direction = UnityEngine.Random.insideUnitSphere;
                        direction.y = Mathf.Abs(direction.y);
                        body.AddForce(direction * 5f, ForceMode.VelocityChange);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(MineRock), nameof(MineRock.Damage))]
        public static class MinerockDmgPatch {
            public static void Prefix(HitData hit, MineRock __instance) {
                ModifyPickaxeDmg(hit, __instance.m_nview, "Hit", __instance.m_hitAreas);
            }
        }

        [HarmonyPatch(typeof(MineRock), nameof(MineRock.RPC_Hit))]
        public static class MinerockDropsPatch {
            [HarmonyTranspiler]
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                var codeMatcher = new CodeMatcher(instructions);
                const string failure = "Unable to patch Minerock Drop increase.";
                if (codeMatcher.TryMatchEndForward(failure,
                        new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(MineRock), nameof(MineRock.m_destroyedEffect)))
                    ) && codeMatcher.TryMatchEndForward(failure,
                        new CodeMatch(OpCodes.Pop)
                    )) {
                    codeMatcher.InsertAndAdvance(
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Ldarg_2),
                        new CodeInstruction(OpCodes.Ldarg_3),
                        Transpilers.EmitDelegate(ApplyIncreasedMiningDrops)
                    );
                }

                return codeMatcher.Instructions();
            }

            private static void ApplyIncreasedMiningDrops(MineRock __instance, HitData hit, int hitAreaIndex) {
                if (!ValConfig.EnableMining.Value) { return; }
                // Where vanilla drops the rock's own loot.
                Vector3 point = hit.m_point - hit.m_dir * 0.2f;
                if (point.y - ZoneSystem.instance.GetGroundHeight(point) < 1f) {
                    point = AboveStandingPieces(Util.AboveGround(point), __instance.GetHitArea(hitAreaIndex));
                }
                IncreaseMiningDrops(__instance.m_dropItems, point, hit);
            }

            // The pieces still standing overlap the broken one at the ground. Physics pushes an item that starts inside
            // them back out, and sometimes that is down through the terrain.
            private static Vector3 AboveStandingPieces(Vector3 point, Collider broken) {
                for (float up = 0f; up <= 2f; up += 0.25f) {
                    Vector3 raised = point + Vector3.up * up;
                    if (Array.TrueForAll(Physics.OverlapSphere(raised, 0.2f, rockmask), c => c == broken)) { return raised; }
                }
                return point;
            }
        }

        // Vanilla deletes the whole leviathan on the spot when its last ore node breaks, with the player standing on it.
        // It is made to dive instead, by the patch after this one.
        [HarmonyPatch(typeof(MineRock), nameof(MineRock.AllDestroyed))]
        public static class LeviathanNeverRemovedByMining {
            public static bool Prefix(MineRock __instance, ref bool __result) {
                if (!ValConfig.ProtectLeviathansWhenMined.Value || __instance.GetComponent<Leviathan>() == null) { return true; }
                __result = false;
                return false;
            }
        }

        // Not done in the prefix above, because AllDestroyed is never asked when m_removeWhenDestroyed is off.
        [HarmonyPatch(typeof(MineRock), nameof(MineRock.RPC_Hit))]
        public static class LeviathanSinksWhenMinedOut {
            public static void Postfix(MineRock __instance) {
                if (!ValConfig.ProtectLeviathansWhenMined.Value) { return; }
                Leviathan leviathan = __instance.GetComponent<Leviathan>();
                if (leviathan == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) { return; }
                if (leviathan.m_left || leviathan.IsInvoking("Leave") || !AllAreasDestroyed(__instance)) { return; }
                Logger.LogDebug($"Leviathan mined out, sinking in {leviathan.m_leaveDelay}s.");
                leviathan.Invoke("Leave", leviathan.m_leaveDelay);
            }
        }

        // A leviathan rolls to dive on every hit. A sweep hits every node at once, so it would almost always dive and
        // drop the player into the water or lava: only the first roll, the swing's own, goes through.
        [HarmonyPatch(typeof(Leviathan), nameof(Leviathan.OnHit))]
        public static class LeviathanDiveRollGate {
            public static bool Prefix(Leviathan __instance) {
                if (sweepLeviathan != __instance || !SweepRunning) { return true; }
                bool first = !leviathanRolled;
                leviathanRolled = true;
                return first;
            }
        }

        [HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Damage))]
        public static class Minerock5DmgPatch {
            public static void Prefix(HitData hit, MineRock5 __instance) {
                ModifyPickaxeDmg(hit, __instance.m_nview, "RPC_Damage", __instance.m_hitAreas?.Select(area => area.m_collider));
            }
        }

        // DamageArea runs once per hit. RPC_SetAreaHealth, which it sends out, runs for every player in range.
        [HarmonyPatch(typeof(MineRock5), nameof(MineRock5.DamageArea))]
        public static class Minerock5DestroyPatch {
            public static void Postfix(MineRock5 __instance, int hitAreaIndex, HitData hit, bool __result) {
                if (!__result || !ValConfig.EnableMining.Value) { return; }
                // Drop bonus loot at the fractured piece, not the whole deposit's pivot. The mesh is the only source
                // for that here: UpdateMesh has already deactivated the piece's collider, which empties its bounds,
                // and m_bound is not filled in until the owner's first support check.
                MeshFilter piece = __instance.GetHitArea(hitAreaIndex)?.m_meshFilter;
                Vector3 piecePos = piece != null ? piece.transform.TransformPoint(piece.sharedMesh.bounds.center) : __instance.transform.position;
                IncreaseMiningDrops(__instance.m_dropItems, Util.AboveGround(piecePos), hit);
            }
        }

        [HarmonyPatch(typeof(Destructible), nameof(Destructible.Destroy))]
        public static class IncreaseDropsFromDestructibleRock {
            public static void Prefix(Destructible __instance, HitData hit) {
                if (!ValConfig.EnableMining.Value || hit == null || hit.m_damage.m_pickaxe <= 0f || !IsRock(__instance) || !(hit.GetAttacker() is Player)) { return; }
                IncreaseDestructibleMineDrops(__instance, hit);
            }

            // Pots, barrels and loot piles share the Default type with small rocks. What sets a rock apart is that a
            // pickaxe is the right tool for it: nothing works better, and it is weak to one or something else works worse.
            private static bool IsRock(Destructible destructible) {
                if (destructible.m_destructibleType != DestructibleType.Default) { return false; }
                float pickaxe = Effectiveness(destructible.m_damages.m_pickaxe);
                float chop = Effectiveness(destructible.m_damages.m_chop);
                float slash = Effectiveness(destructible.m_damages.m_slash);
                return pickaxe >= chop && pickaxe >= slash && (pickaxe > 1f || pickaxe > chop || pickaxe > slash);
            }

            private static float Effectiveness(HitData.DamageModifier modifier) {
                switch (modifier) {
                    case HitData.DamageModifier.Immune:
                    case HitData.DamageModifier.Ignore: return 0f;
                    case HitData.DamageModifier.VeryResistant: return 0.25f;
                    case HitData.DamageModifier.Resistant: return 0.5f;
                    case HitData.DamageModifier.SlightlyResistant: return 0.75f;
                    case HitData.DamageModifier.SlightlyWeak: return 1.25f;
                    case HitData.DamageModifier.Weak: return 1.5f;
                    case HitData.DamageModifier.VeryWeak: return 2f;
                    default: return 1f;
                }
            }
        }
    }
}
