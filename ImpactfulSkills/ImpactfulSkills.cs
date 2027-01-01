using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.compatibility;
using ImpactfulSkills.modules;
using ImpactfulSkills.patches;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using System.Reflection;
using UnityEngine;

namespace ImpactfulSkills
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [SynchronizationMode(AdminOnlyStrictness.IfOnServer)]
    [NetworkCompatibility(CompatibilityLevel.ClientMustHaveMod, VersionStrictness.Minor)]
    [BepInDependency("blacks7ar.SNEAKer", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("blacks7ar.MagicPlugin", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("dev.crystal.magical", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("advize.PlantEasily", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("fr.galathil.FarmGrid", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.orianaventure.mod.VentureFarmGrid", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("xeio.MassFarming", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("EardwulfDoesMods.Comfy.MassFarming", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(compatibility.ZenBeehive.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(compatibility.ReforgedPotential.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(compatibility.StarLevelSystem.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(compatibility.SkillsReworked.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(compatibility.UnderTheSea.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
    internal class ImpactfulSkills : BaseUnityPlugin
    {
        public const string PluginGUID = "MidnightsFX.ImpactfulSkills";
        public const string PluginName = "ImpactfulSkills";
        public const string PluginVersion = "0.31.0";

        public ValConfig cfg;
        // Set in Awake, not here: a static initialiser can run before BepInEx has registered this plugin, and Jotunn
        // then attributes the whole mod - its RPC names included - to Jotunn itself for the rest of the session.
        public static CustomLocalization Localization;
        internal static AssetBundle EmbeddedResourceBundle;
        public static ManualLogSource Log;

        public void Awake()
        {
            Localization = LocalizationManager.Instance.GetLocalization();
            Log = this.Logger;
            cfg = new ValConfig(Config);
            EmbeddedResourceBundle = AssetUtils.LoadAssetBundleFromResources("ImpactfulSkills.AssetsEmbedded.impactfulskills", typeof(ImpactfulSkills).Assembly);
            LocalizationLoader.AddLocalizations();
            Gathering.SetupGatherables();
            Mining.SetupMining();
            AnimalWhisper.SetupAnimalSkill();
            Voyaging.SetupSailingSkill();
            Hauling.SetupHaulingSkill();
            Forging.SetupForgingSkill();
            // After the skill setups above, so it maps their registered SkillTypes.
            SkillCaps.SetupSkillCapMap();
            HaulingXPTracker.Create();
            SkillRates.SetupSkillRateConfigs();
            // Skills added by other mods can only be found once every plugin has registered its own, which is one
            // frame from here since BepInEx runs all of the plugin Awakes in a single pass.
            StartCoroutine(SkillRates.DiscoverModdedSkillsDeferred());
            InvokeRepeating(nameof(PublishSkills), 1f, 1f);

            Modcheck.CheckModCompat();

            Assembly assembly = Assembly.GetExecutingAssembly();
            Harmony harmony = new(PluginGUID);
            harmony.PatchAll(assembly);
        }

        private void PublishSkills() => SyncedSkills.Publish();
    }
}