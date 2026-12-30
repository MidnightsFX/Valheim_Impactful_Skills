using HarmonyLib;
using ImpactfulSkills.common;
using Jotunn.Managers;
using System;

namespace ImpactfulSkills.patches
{
    /// <summary>
    /// Past FarmingGrowthTimeDisplayLevel, a healthy plant's hover text says roughly how long it has left to grow. The
    /// owner only checks a plant every 10 seconds, so it grows a little after its time is up. An unhealthy plant shows
    /// nothing, since it will not grow when its time comes.
    /// </summary>
    public static class PlantGrowthTime
    {
        [HarmonyPatch(typeof(Plant), nameof(Plant.GetHoverText))]
        public static class ShowGrowthTimeOnHover
        {
            private static void Postfix(Plant __instance, ref string __result) {
                if (string.IsNullOrEmpty(__result) || !ShouldShow(__instance)) { return; }
                __result += "\n" + RemainingText(__instance.GetGrowTime() - __instance.TimeSincePlanted());
            }
        }

        private static bool ShouldShow(Plant plant) {
            if (ValConfig.EnableFarmingGrowthTimeDisplay.Value == false) { return false; }
            if (plant.GetStatus() != Plant.Status.Healthy) { return false; }
            if (plant.m_nview == null || !plant.m_nview.IsValid() || ZNet.instance == null) { return false; }

            return Player.m_localPlayer != null &&
                Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Farming) >= ValConfig.FarmingGrowthTimeDisplayLevel.Value;
        }

        /// <summary>
        /// Whole minutes, rounded up so the last stretch reads as one minute rather than none.
        /// </summary>
        private static string RemainingText(double secondsLeft) {
            if (secondsLeft <= 0) { return LocalizationManager.Instance.TryTranslate("$farming_grows_soon"); }

            int minutes = (int)Math.Ceiling(secondsLeft / 60d);
            string duration = minutes >= 60
                ? LocalizationManager.Instance.TryTranslate("$farming_time_hours").Replace("{0}", (minutes / 60).ToString()).Replace("{1}", (minutes % 60).ToString())
                : LocalizationManager.Instance.TryTranslate("$farming_time_minutes").Replace("{0}", minutes.ToString());
            return LocalizationManager.Instance.TryTranslate("$farming_grows_in").Replace("{0}", duration);
        }
    }
}
