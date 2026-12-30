using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using ImpactfulSkills.patches;

namespace ImpactfulSkills.compatibility {

    /// <summary>
    /// UnderTheSea lets everyone use items in the water, with its "Use Equipment in Water" setting, by transpiling the
    /// same three swimming checks as Swimming.SwimmingEquipment. It looks for the game's exact instructions and throws
    /// when they are not there, which aborts the rest of its patches, so ours are ordered after it (HarmonyAfter).
    /// Harmony keeps that order whenever another mod's patch makes it run the transpilers again.
    ///
    /// While its setting is on, items work in the water at any swimming level. While it is off, ours decide.
    /// </summary>
    internal static class UnderTheSea {
        internal const string PluginGUID = "Searica.Valheim.UnderTheSea";

        private const string EquipmentSettingField = "UseEquipInWater";

        private static ConfigEntry<bool> use_equipment;

        /// <summary>Whether UnderTheSea lets players use any item in the water, whatever their swimming level.</summary>
        internal static bool AllowsEquipment => use_equipment != null && use_equipment.Value;

        internal static void FindSettings() {
            BaseUnityPlugin plugin = Chainloader.PluginInfos[PluginGUID].Instance;
            use_equipment = AccessTools.Field(plugin.GetType(), EquipmentSettingField)?.GetValue(plugin) as ConfigEntry<bool>;
            if (use_equipment == null) {
                Logger.LogWarning($"UnderTheSea is installed but its {EquipmentSettingField} setting was not found, so the swimming skill decides what can be used in the water. This mod may need an update to match the installed UnderTheSea version.");
            }
        }

        /// <summary>
        /// UnderTheSea removes the swimming check from the show weapons key even with its setting off. EquipItem then
        /// refuses the items ShowHandItems has already taken off the hidden list, and the key forgets them.
        /// </summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.ShowHandItems))]
        private static class KeepRefusedItemsHidden {
            private static bool Prepare() { return Modcheck.IsUnderTheSeaEnabled; }

            private static bool Prefix(Humanoid __instance) {
                bool swimming = __instance.IsPlayer() && __instance.IsSwimming() && !__instance.IsOnGround();
                return !Swimming.SwimmingEquipment.SwimmingKeepsHandItemsHidden(swimming, __instance);
            }
        }
    }
}
