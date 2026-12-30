using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.compatibility;
using ImpactfulSkills.patches;
using Splatform;
using System.Collections.Generic;
using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant {

    // Many of the classes in this file are roughly based on
    // https://github.com/AdvizeGH/Advize_ValheimMods/tree/main/Advize_PlantEasily
    // These are modified, but original design and implementation is credited to Advize
    // This project uses the GNU 3.0 License also and all references to this implementation must do the same

    internal static class PlantGrid {
        internal static bool GridPlantingActive = false;
        internal static bool MultiplantDisabled = false;
        internal static float Spacing = 0;
        /// <summary>
        /// Horizontal reach of the held plant's own collider, at the largest it gets as a seedling or once grown.
        /// </summary>
        internal static float HeldExtent = 0;
        /// <summary>Centre distance two of this species need from each other. Spacing is always at least this.</summary>
        internal static float HeldRequiredDistance = 0;

        internal static bool UseOtherPlantGridSystem => ValConfig.PreferOtherPlantGrid.Value && Modcheck.OtherFarmingGridModPresent;

        /// <summary>
        /// How many plants the current Farming level allows in one placement, rounded down to the configured increment:
        /// even counts lay out as full rows.
        /// </summary>
        internal static int MaxToPlantAtOnce() {
            int maxToPlant = Mathf.RoundToInt(ValConfig.FarmingMultiplantMaxPlantedAtOnce.Value * Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.Farming, ValConfig.FarmingBonusesPastLevel100));
            int increment = Mathf.Max(1, ValConfig.FarmingMultiplantCountIncrement.Value);
            return Mathf.Max(1, maxToPlant - maxToPlant % increment);
        }

        internal static bool HoldingCultivator() {
            if (Player.m_localPlayer == null || Player.m_localPlayer.GetRightItem() == null) {
                return false;
            }
            return Player.m_localPlayer.GetRightItem().m_shared.m_name == "$item_cultivator";
        }

        internal static bool IsPlantable(GameObject go) {
            return go.GetComponent<Plant>() != null;
        }

        internal static void PlantGhostsWithCosts(Player player, GameObject primaryPlantablePrefab) {
            if (!GridPlantingActive || PlantGhostController.ExtraGhosts.Count == 0) {
                return;
            }
            int plantsPlaced = 0;
            Piece plantPiece = primaryPlantablePrefab.GetComponent<Piece>();

            // Same check Player.TryPlacePiece makes. It inspects the seed stacks about to be spent, so it has to run
            // before any seeds are removed below.
            bool cheated = (player.m_inventory.ItemCheated(plantPiece.m_resources) || player.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
            // Vanilla skips ConsumeResources for the primary on a NoBuildCost world, so the extras are free there too.
            bool freeBuild = ZoneSystem.instance.GetGlobalKey(plantPiece.FreeBuildKey());

            float staminaPerPlant = PlantingStamina.PerPlantCost(player);
            foreach (PlantGhostController.ExtraGhost ghost in PlantGhostController.ExtraGhosts) {
                if (!ghost.Valid || !ghost.Object.activeSelf) { continue; }

                // Vanilla charges for the plant that set this off after PlacePiece returns, so it is still unpaid. This
                // one is only affordable if that one, every extra already placed and this one can be paid for together.
                if (!player.HaveStamina(staminaPerPlant * (plantsPlaced + 2)) || (!player.NoCostCheat() && !CanAfford(player, plantPiece, plantsPlaced + 2))) {
                    Logger.LogDebug($"Not enough stamina or resources for extra plant {plantsPlaced + 1}");
                    break;
                }

                GameObject planted = Object.Instantiate(primaryPlantablePrefab, ghost.Object.transform.position, ghost.Object.transform.rotation);
                RecordPlacement(player, plantPiece, planted, cheated);
                plantsPlaced++;
            }

            // Charged through the same call vanilla uses for the primary, so a craft-from-storage mod (DvergerAutomation's
            // autosorter, for one) can take whatever the player is not carrying out of its chests. Removing from the
            // player's inventory directly left those plants free whenever the seeds were in storage. One call for the whole
            // batch: every call fires the inventory's change event, which rebuilds the placement ghost.
            if (plantsPlaced > 0 && !freeBuild) {
                player.ConsumeResources(plantPiece.m_resources, 0, -1, plantsPlaced);
            }

            Logger.LogDebug($"Planted {plantsPlaced} extra plants at {staminaPerPlant:F2} stamina each");
            player.UseStamina(staminaPerPlant * plantsPlaced);
            player.RaiseSkill(Skills.SkillType.Farming, plantsPlaced);
        }

        /// <summary>
        /// Whether the player can pay for <paramref name="count"/> of this plant at once. Asked through
        /// Player.HaveRequirements, the same check vanilla gates the primary on, because that is what
        /// craft-from-storage mods patch to count the chests around the player - a count of the player's own
        /// inventory cannot see them. HaveRequirements only answers for one piece, so the piece's requirements
        /// are swapped for scaled copies for the length of the call. The prefab's own Requirement objects are
        /// never touched, and the finally puts the original array back before anything else can read it.
        /// </summary>
        private static bool CanAfford(Player player, Piece plantPiece, int count) {
            Piece.Requirement[] single = plantPiece.m_resources;
            Piece.Requirement[] scaled = new Piece.Requirement[single.Length];
            for (int i = 0; i < single.Length; i++) {
                Piece.Requirement req = single[i];
                scaled[i] = new Piece.Requirement {
                    m_resItem = req.m_resItem,
                    m_amount = req.m_amount * count,
                    m_extraAmountOnlyOneIngredient = req.m_extraAmountOnlyOneIngredient,
                    m_amountPerLevel = req.m_amountPerLevel,
                    m_upgraderResource = req.m_upgraderResource,
                    m_recover = req.m_recover,
                };
            }

            plantPiece.m_resources = scaled;
            try {
                return player.HaveRequirements(plantPiece, Player.RequirementMode.CanBuild);
            } finally {
                plantPiece.m_resources = single;
            }
        }

        // The extra plants are spawned directly rather than through Player.TryPlacePiece / PlacePiece, so repeat the
        // per-placement bookkeeping those do. Without it only the primary plant reaches the build stats achievements read.
        private static void RecordPlacement(Player player, Piece plantPiece, GameObject planted, bool cheated) {
            Game.instance.IncrementPlayerStat(PlayerStatType.Builds, cheated: cheated);
            Game.instance.GetPlayerProfile().IncrementStatBuildPiecePlaced(plantPiece.m_name, cheated: cheated);

            // Creator feeds the clustered build-piece stats, and the cheated flag tags the plant the way PlacePiece would.
            planted.GetComponent<Piece>().SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
            if (cheated) {
                planted.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_cheated, true);
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.SetupPlacementGhost))]
        static class PlayerSetupPlacementGhost {
            // Vanilla turns the next ghost of some pieces at random, here and in PlacePiece. Both put the rotation back.
            static void Prefix(Player __instance, out int __state) {
                __state = __instance.m_placeRotation;
            }

            static void Postfix(Player __instance, int __state) {
                GameObject ghost = __instance.m_placementGhost;
                if (!ValConfig.EnableFarmingMultiPlant.Value || UseOtherPlantGridSystem || ghost == null || !HoldingCultivator() || !IsPlantable(ghost) ||
                    __instance.GetSkillLevel(Skills.SkillType.Farming) < ValConfig.FarmingMultiplantRequiredLevel.Value) {
                    PlantGhostController.DestroyPool();
                    PlantGridState.Clear();
                    return;
                }

                // Measured on the ZNetScene prefab: SetupPlacementGhost has already put the ghost's colliders on the
                // "ghost" layer, which the grow-space layer mask leaves out.
                string plantName = Utils.GetPrefabName(ghost);
                float growRadius = ghost.GetComponent<Plant>().m_growRadius;
                HeldExtent = PlantDefinitions.ExtentOf(plantName);
                HeldRequiredDistance = PlantDefinitions.RequiredDistance(growRadius, HeldExtent);
                Spacing = PlantDefinitions.SpacingFor(growRadius, HeldExtent);
                if (HeldExtent <= 0f) {
                    Logger.LogWarning($"No grow-space collider measured for '{plantName}' - falling back to grow radius alone for spacing.");
                }

                PlantGridState.SetReferences(ghost, plantName);
                PlantGhostController.BuildGrid(ghost);

                if (ValConfig.FarmingMultiPlantPersistOrientation.Value) { __instance.m_placeRotation = __state; }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost))]
        static class AdjustPlacementGhosts {
            static void Postfix(Player __instance) {
                if (!GridPlantingActive || UseOtherPlantGridSystem || !HoldingCultivator() || PlantGridState.PlacementGhost == null) { return; }
                // Vanilla hides its ghost while the cursor is on nothing that can be planted on, and leaves it where it was.
                if (!PlantGridState.PlacementGhost.activeSelf) {
                    PlantGhostController.HideExtraGhosts();
                    return;
                }

                PlantGhostController.RefreshLayout();
                PlantGridState.Update();
                PlantGhostController.Update(__instance);
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
        public static class PlaceMultiPlantPieces {
            private static void Prefix(Player __instance, out int __state) {
                __state = __instance.m_placeRotation;
            }

            private static void Postfix(Player __instance, Piece piece, int __state) {
                if (GridPlantingActive == false || UseOtherPlantGridSystem || IsPlantable(piece.gameObject) == false) { return; }

                if (ValConfig.FarmingMultiPlantPersistOrientation.Value) {
                    PlantGridState.SaveOrientation();
                    __instance.m_placeRotation = __state;
                }

                PlantGhostsWithCosts(__instance, piece.gameObject);
            }
        }
    }
}
