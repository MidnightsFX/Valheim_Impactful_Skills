using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImpactfulSkills.common
{
    internal static class Util
    {
        /// <summary>
        /// MatchStartForward that logs a warning and returns false when nothing matches. Editing at a failed match throws,
        /// and HarmonyX answers a throwing transpiler by dropping every patch on the method, other mods' included.
        /// </summary>
        public static bool TryMatchStartForward(this CodeMatcher matcher, string failureMessage, params CodeMatch[] matches)
        {
            matcher.MatchStartForward(matches);
            return matcher.IsValid || ReportNoMatch(failureMessage);
        }

        /// <summary>
        /// <see cref="TryMatchStartForward"/>, but leaving the position on the last matched
        /// instruction instead of the first.
        /// </summary>
        public static bool TryMatchEndForward(this CodeMatcher matcher, string failureMessage, params CodeMatch[] matches)
        {
            matcher.MatchEndForward(matches);
            return matcher.IsValid || ReportNoMatch(failureMessage);
        }

        private static bool ReportNoMatch(string failureMessage) {
            Logger.LogWarning($"{failureMessage} Anchor instruction not found, it was likely consumed by another mod. Skipping this patch.");
            return false;
        }

        /// <summary>Replaces the contents of names with the entries of a comma separated setting.</summary>
        public static void LoadNames(string value, ICollection<string> names) {
            names.Clear();
            foreach (string name in value.Split(',').Select(entry => entry.Trim()).Where(entry => entry.Length > 0)) { names.Add(name); }
        }

        // An item that starts below the terrain falls through it and only comes back up metres away.
        private const float MinClearance = 0.2f;

        public static Vector3 AboveGround(Vector3 point) {
            point.y = Mathf.Max(point.y, ZoneSystem.instance.GetGroundHeight(point) + MinClearance);
            return point;
        }

        public static Vector3 DropPoint(DropOnDestroyed drops) => AboveGround(drops.transform.position) + Vector3.up * drops.m_spawnYOffset;

        /// <summary>
        /// One roll of the table exactly as the game drops it, counted per item. A bonus has to scale a whole roll:
        /// each roll picks between the table's entries, so paying out every entry gives far more than the table does.
        /// </summary>
        public static Dictionary<GameObject, int> RollDrops(DropTable table) {
            return table.GetDropList().GroupBy(item => item).ToDictionary(group => group.Key, group => group.Count());
        }

        // KeyboardShortcut.IsDown() is false while any key outside the shortcut is held, such as the one being walked with.
        public static bool JustPressed(this KeyboardShortcut shortcut) {
            return shortcut.MainKey != KeyCode.None && UnityInput.Current.GetKeyDown(shortcut.MainKey) && shortcut.Modifiers.All(UnityInput.Current.GetKey);
        }

        /// <summary>
        /// The whole items in an average amount. What is left over is the chance of one more, or decides the rounding
        /// when that is turned off.
        /// </summary>
        public static int RollAmount(float exact, bool fractionAsChance = true) {
            if (!fractionAsChance) { return Mathf.RoundToInt(exact); }
            int whole = Mathf.FloorToInt(exact);
            return Random.value < exact - whole ? whole + 1 : whole;
        }

        /// <summary>Whether the game would mark what this player breaks as cheated.</summary>
        public static bool CheatedTool(Player player) {
            return player != null && player.GetInventory().CheatedDamagingItemEquipped() && !PlayerProfile.s_bypassCheatChecks;
        }

        /// <summary>
        /// Spawns one stack of up to <paramref name="amount"/> items and returns how many it holds.
        /// </summary>
        public static int SpawnStack(GameObject prefab, int amount, Vector3 position, Quaternion rotation, bool cheated, out GameObject spawned) {
            spawned = Object.Instantiate(prefab, position, rotation);
            ItemDrop item = spawned.GetComponent<ItemDrop>();
            if (item == null) { return 1; }
            item.m_itemData.m_stack = Mathf.Clamp(amount, 1, item.m_itemData.m_shared.m_maxStackSize);
            ItemDrop.OnCreateNew(item, cheated);
            return item.m_itemData.m_stack;
        }

        public static List<ZNetPeer> ServerGetPeersInArea(Vector3 pos, float radius) {
            var result = new List<ZNetPeer>();
            if (!ZNet.instance || !ZNet.instance.IsServer())
                return result;

            float radiusSqr = radius * radius;
            foreach (ZNetPeer peer in ZNet.instance.m_peers) {
                if (!peer.IsReady() || peer.m_characterID == ZDOID.None)
                    continue;
                if (Utils.DistanceSqr(peer.m_refPos, pos) <= radiusSqr)
                    result.Add(peer);
            }
            return result;
        }
    }
}
