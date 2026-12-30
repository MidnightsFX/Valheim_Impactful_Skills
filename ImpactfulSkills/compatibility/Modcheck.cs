using BepInEx;
using Jotunn.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpactfulSkills.compatibility {
    internal static class Modcheck {
        private static readonly string[] FarmingGridMods = {
            "advize.PlantEasily", "fr.galathil.FarmGrid", "com.orianaventure.mod.VentureFarmGrid", "xeio.MassFarming", "EardwulfDoesMods.Comfy.MassFarming"
        };

        public static bool IsZenBeehiveEnabled { get; private set; }
        public static bool IsReforgedPotentialEnabled { get; private set; }
        public static bool IsStarLevelSystemEnabled { get; private set; }
        public static bool IsSkillsReworkedEnabled { get; private set; }
        public static bool IsUnderTheSeaEnabled { get; private set; }
        internal static bool OtherFarmingGridModPresent { get; private set; }

        internal static void CheckModCompat() {
            try {
                Dictionary<string, BaseUnityPlugin> plugins = BepInExUtils.GetPlugins();
                if (plugins == null) { return; }

                IsZenBeehiveEnabled = plugins.ContainsKey(ZenBeehive.PluginGUID);
                IsReforgedPotentialEnabled = plugins.ContainsKey(ReforgedPotential.PluginGUID);
                IsStarLevelSystemEnabled = plugins.ContainsKey(StarLevelSystem.PluginGUID);
                IsSkillsReworkedEnabled = plugins.ContainsKey(SkillsReworked.PluginGUID);
                OtherFarmingGridModPresent = FarmingGridMods.Any(plugins.ContainsKey);
                IsUnderTheSeaEnabled = plugins.ContainsKey(UnderTheSea.PluginGUID);
                if (IsUnderTheSeaEnabled) { UnderTheSea.FindSettings(); }
            } catch (Exception ex) {
                Logger.LogWarning($"Unable to check mod compatibility: {ex.Message}");
            }
        }
    }
}
