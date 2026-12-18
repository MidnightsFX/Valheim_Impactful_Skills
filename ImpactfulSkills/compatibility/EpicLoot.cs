namespace ImpactfulSkills.compatibility {

    /// <summary>
    /// Two of Epic Loot's patches take forging's work away when they run after ours. Up to 0.16.1 its last tooltip
    /// postfix cuts everything from vanilla's set lines onwards out of an unenchanted set item's tooltip, to put its
    /// own set section there. And when an item is upgraded, its AddItem postfix replaces the new item's custom data
    /// with a copy of the old item's, which drops a mark the upgrade has just earned. The forging patches that write
    /// those lines and marks are ordered after Epic Loot's (HarmonyAfter), whichever mod loads first.
    /// </summary>
    internal static class EpicLoot {
        internal const string PluginGUID = "randyknapp.mods.epicloot";
    }
}
