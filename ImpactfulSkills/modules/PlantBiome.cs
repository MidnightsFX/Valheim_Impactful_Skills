using HarmonyLib;
using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// Past FarmingBiomeUnrestrictedLevel, a farmer's plants grow in any biome. The permission is kept on the plant's ZDO,
    /// since a plant's health is worked out by whoever owns it rather than whoever planted it.
    ///
    /// The Deep North keeps its snow depth where other biomes keep tilled soil. Tilled ground there is snow too deep to
    /// plant in, and clearing the snow leaves it untilled, so a crop could never be planted. There the snow only has to be
    /// cleared, as for any building.
    /// </summary>
    public static class PlantBiome
    {
        internal const string BiomeFreeFlag = "IS_ANYBIOME_PLANT";

        /// <summary>The prefab's own limits, held for the length of one UpdateHealth call.</summary>
        public struct GrowLimits {
            internal bool Applied;
            internal Heightmap.Biome Biome;
            internal bool TolerateHeat;
            internal bool TolerateCold;
            internal bool NeedCultivatedGround;
        }

        /// <summary>
        /// UpdateHealth checks biome, heat and cold inline, so the plant's own limits are widened for the length of the call.
        /// Heat and cold too, since every crop has both tolerances off, which would still bar the Ashlands, the Mountains and
        /// the Deep North.
        /// </summary>
        [HarmonyPatch(typeof(Plant), nameof(Plant.UpdateHealth))]
        public static class PlantsGrowInAnyBiome
        {
            private static void Prefix(Plant __instance, out GrowLimits __state) {
                __state = default;
                if (!IsBiomeUnrestricted(__instance)) { return; }

                __state = new GrowLimits {
                    Applied = true,
                    Biome = __instance.m_biome,
                    TolerateHeat = __instance.m_tolerateHeat,
                    TolerateCold = __instance.m_tolerateCold,
                    NeedCultivatedGround = __instance.m_needCultivatedGround,
                };
                __instance.m_biome = Heightmap.Biome.All;
                __instance.m_tolerateHeat = true;
                __instance.m_tolerateCold = true;
                if (Heightmap.FindBiome(__instance.transform.position) == Heightmap.Biome.DeepNorth) { __instance.m_needCultivatedGround = false; }
            }

            private static void Postfix(Plant __instance, GrowLimits __state) {
                if (!__state.Applied) { return; }
                __instance.m_biome = __state.Biome;
                __instance.m_tolerateHeat = __state.TolerateHeat;
                __instance.m_tolerateCold = __state.TolerateCold;
                __instance.m_needCultivatedGround = __state.NeedCultivatedGround;
            }
        }

        /// <summary>
        /// Vanilla's own check of the spot under the cursor. No vanilla plant is limited to a biome when it is placed, but
        /// one added by another mod can be.
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost))]
        public static class PlantsPlacedInAnyBiome
        {
            private static void Prefix(Player __instance, out (Piece Ghost, Heightmap.Biome OnlyInBiome, bool CultivatedGroundOnly) __state) {
                __state = default;
                GameObject ghost = __instance.m_placementGhost;
                if (ghost == null || ghost.GetComponent<Plant>() == null || !LocalPlayerIsUnrestricted()) { return; }

                Piece piece = ghost.GetComponent<Piece>();
                __state = (piece, piece.m_onlyInBiome, piece.m_cultivatedGroundOnly);
                piece.m_onlyInBiome = Heightmap.Biome.None;
                if (Heightmap.FindBiome(ghost.transform.position) == Heightmap.Biome.DeepNorth) { piece.m_cultivatedGroundOnly = false; }
            }

            private static void Postfix((Piece Ghost, Heightmap.Biome OnlyInBiome, bool CultivatedGroundOnly) __state) {
                if (__state.Ghost == null) { return; }
                __state.Ghost.m_onlyInBiome = __state.OnlyInBiome;
                __state.Ghost.m_cultivatedGroundOnly = __state.CultivatedGroundOnly;
            }
        }

        internal static bool LocalPlayerIsUnrestricted() {
            return ValConfig.EnableFarmingBiomeUnrestricted.Value && Player.m_localPlayer != null &&
                Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Farming) >= ValConfig.FarmingBiomeUnrestrictedLevel.Value;
        }

        private static bool IsBiomeUnrestricted(Plant plant) {
            if (ValConfig.EnableFarmingBiomeUnrestricted.Value == false) { return false; }
            if (plant.m_nview == null || !plant.m_nview.IsValid()) { return false; }

            ZDO zdo = plant.m_nview.GetZDO();
            if (zdo == null) { return false; }
            if (zdo.GetBool(BiomeFreeFlag, false)) { return true; }

            if (!LocalPlayerIsUnrestricted()) { return false; }

            // Only an owner's write travels to the rest of the network. A guest still gets the relaxed
            // check for its own view of the plant, and stamps it for good the moment it owns it.
            if (plant.m_nview.IsOwner()) {
                zdo.Set(BiomeFreeFlag, true);
            }
            return true;
        }
    }
}
