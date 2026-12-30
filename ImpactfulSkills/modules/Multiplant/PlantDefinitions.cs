using HarmonyLib;
using ImpactfulSkills.common;
using System.Collections.Generic;
using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant {

    // Many of the classes in this file are roughly based on
    // https://github.com/AdvizeGH/Advize_ValheimMods/tree/main/Advize_PlantEasily
    // These are modified, but original design and implementation is credited to Advize
    // This project uses the GNU 3.0 License also and all references to this implementation must do the same

    internal static class PlantDefinitions {
        // By prefab name, how far a plant's own colliders reach sideways from its pivot. For a seedling that covers what it
        // grows into as well, see GrownExtent.
        private static readonly Dictionary<string, float> Extents = new Dictionary<string, float>();

        /// <summary>
        /// The layers a plant needs clear around it, the same as Plant.HaveGrowSpace. Plant.m_spaceMask stays 0 until some
        /// plant has run its own check, and an overlap against 0 finds nothing.
        /// </summary>
        internal static readonly int plantSpaceMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

        /// <summary>
        /// Slack on top of the geometric minimum, for float error in heightmap positions and PhysX's undefined behaviour at
        /// exact tangency.
        /// </summary>
        internal const float SpacingSafetyMargin = 0.05f;

        /// <summary>Largest m_growRadius of any known plant (vanilla: Oak, 3.0). Bounds the neighbour scan.</summary>
        internal static float MaxGrowRadius { get; private set; }

        /// <summary>Largest lifecycle Extent of any known plant (vanilla: the big fir, grown). Bounds the neighbour scan.</summary>
        internal static float MaxExtent { get; private set; }

        internal static void BuildPlantRequirements() {
            Extents.Clear();
            MaxGrowRadius = 0f;
            MaxExtent = 0f;
            if (ZNetScene.instance == null || ZNetScene.instance.m_prefabs == null) {
                Logger.LogWarning("ZNetScene not ready for plant definitions");
                return;
            }

            foreach (GameObject obj in ZNetScene.instance.m_prefabs) {
                Plant plant = obj.GetComponent<Plant>();
                if (plant == null || Extents.ContainsKey(obj.name)) {
                    continue;
                }
                float seedlingExtent = HorizontalExtent(obj);
                float grownExtent = GrownExtent(plant);
                float extent = Mathf.Max(seedlingExtent, grownExtent);
                Extents.Add(obj.name, extent);
                if (plant.m_growRadius > MaxGrowRadius) { MaxGrowRadius = plant.m_growRadius; }
                if (extent > MaxExtent) { MaxExtent = extent; }

                foreach (GameObject grownPlant in plant.m_grownPrefabs) {
                    if (!Extents.ContainsKey(grownPlant.name)) {
                        Extents.Add(grownPlant.name, HorizontalExtent(grownPlant));
                    }
                }
                Logger.LogDebug($"Added plant cache entry: {obj.name} growRadius={plant.m_growRadius:F2} " +
                                $"extent={extent:F2} (seedling={seedlingExtent:F2} grown={grownExtent:F2}) " +
                                $"required={RequiredDistance(plant.m_growRadius, extent):F2} " +
                                $"spacing={SpacingFor(plant.m_growRadius, extent):F2}");
            }
            Logger.LogInfo($"Loaded {Extents.Count} plantable definitions");
        }

        /// <summary>
        /// How far a prefab's own collision reaches from its pivot, horizontally, at any yaw. Plant.HaveGrowSpace overlaps a
        /// sphere of m_growRadius, which finds any collider whose surface is inside it, so a neighbour blocks at
        /// growRadius + its extent.
        ///
        /// Collider.bounds is meaningless on a prefab that was never instantiated, so each shape is worked out from its
        /// fields. Needs the ZNetScene prefab: every part of the placement ghost is on the "ghost" layer, which
        /// plantSpaceMask leaves out.
        /// </summary>
        internal static float HorizontalExtent(GameObject prefab, bool includeMeshColliders = true) {
            if (prefab == null) { return 0f; }

            float extent = 0f;
            Vector3 pivot = prefab.transform.position;
            foreach (Collider collider in prefab.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger) { continue; }
                if (!includeMeshColliders && collider is MeshCollider) { continue; }
                if ((plantSpaceMask & (1 << collider.gameObject.layer)) == 0) { continue; }
                if (!ShapeExtent(collider, out Vector3 localCenter, out float halfWidth)) { continue; }

                // Plants are placed at a random yaw, so a collider offset from the pivot sweeps a
                // circle around it. Take the worst case: the offset's horizontal length plus the
                // shape's own width.
                Vector3 offset = collider.transform.TransformPoint(localCenter) - pivot;
                float reach = new Vector2(offset.x, offset.z).magnitude + halfWidth;
                if (reach > extent) { extent = reach; }
            }
            return extent;
        }

        /// <summary>
        /// Widest reach of anything this plant grows into, at the largest scale Plant.Grow can roll. A patch matures one
        /// crop at a time, and each one left makes its last grow-space check against the grown crops beside it, which are
        /// often wider than their seedlings.
        ///
        /// Left out are plants that attach to a wall (vineberries), which grow at the attach point rather than the pivot,
        /// and mesh colliders: on grown trees the mesh includes the crown, while a neighbour's grow sphere only reaches
        /// the trunk.
        /// </summary>
        internal static float GrownExtent(Plant plant) {
            if (plant == null || plant.m_grownPrefabs == null || plant.m_attachDistance > 0f) { return 0f; }

            // Grow overwrites the grown prefab's root scale with a roll in [m_minScale, m_maxScale].
            // Every offset and size below the root scales with it, so the reach does too.
            float maxScale = Mathf.Max(plant.m_minScale, plant.m_maxScale);
            float extent = 0f;
            foreach (GameObject grown in plant.m_grownPrefabs) {
                if (grown == null) { continue; }
                float rootScale = grown.transform.localScale.x;
                float scale = rootScale > 0f ? maxScale / rootScale : maxScale;
                extent = Mathf.Max(extent, HorizontalExtent(grown, includeMeshColliders: false) * scale);
            }
            return extent;
        }

        /// <summary>
        /// Local centre and worst-case horizontal half width of one collider, scaled the way PhysX
        /// scales it. False for a shape that cannot be worked out.
        /// </summary>
        private static bool ShapeExtent(Collider collider, out Vector3 localCenter, out float halfWidth) {
            Vector3 scale = collider.transform.lossyScale;
            float sx = Mathf.Abs(scale.x), sy = Mathf.Abs(scale.y), sz = Mathf.Abs(scale.z);

            if (collider is SphereCollider sphere) {
                localCenter = sphere.center;
                halfWidth = sphere.radius * Mathf.Max(sx, Mathf.Max(sy, sz));
                return true;
            }

            if (collider is CapsuleCollider capsule) {
                localCenter = capsule.center;
                // PhysX scales a capsule's radius by the larger of the two axes ACROSS it, and its
                // height by the axis ALONG it. direction: 0 = X, 1 = Y, 2 = Z.
                float acrossA = capsule.direction == 0 ? sy : sx;
                float acrossB = capsule.direction == 2 ? sy : sz;
                float radius = capsule.radius * Mathf.Max(acrossA, acrossB);
                float alongScale = capsule.direction == 0 ? sx : (capsule.direction == 1 ? sy : sz);
                // A Y-aligned capsule (every vanilla crop) is exactly as wide as its radius. One
                // lying along X or Z reaches half its length horizontally instead.
                halfWidth = capsule.direction == 1
                    ? radius
                    : Mathf.Max(capsule.height * alongScale * 0.5f, radius);
                return true;
            }

            if (collider is BoxCollider box) {
                localCenter = box.center;
                float hx = box.size.x * sx * 0.5f;
                float hz = box.size.z * sz * 0.5f;
                halfWidth = Mathf.Sqrt(hx * hx + hz * hz);   // circumradius, so it holds at any yaw
                return true;
            }

            if (collider is MeshCollider mesh && mesh.sharedMesh != null) {
                // Mesh.bounds is the ASSET's own local AABB and is valid without instantiation,
                // unlike Collider.bounds.
                Bounds b = mesh.sharedMesh.bounds;
                localCenter = b.center;
                float mx = b.extents.x * sx;
                float mz = b.extents.z * sz;
                halfWidth = Mathf.Sqrt(mx * mx + mz * mz);
                return true;
            }

            localCenter = Vector3.zero;
            halfWidth = 0f;
            return false;
        }

        /// <summary>Cached horizontal extent for a prefab name, measured lazily for anything the cache missed.</summary>
        internal static float ExtentOf(string prefabName) {
            if (Extents.TryGetValue(prefabName, out float known)) { return known; }
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefabName) : null;
            if (prefab == null) { return 0f; }
            // A modded plant registered after our ZNetScene.Awake pass. Measure once and keep it.
            float extent = Mathf.Max(HorizontalExtent(prefab), GrownExtent(prefab.GetComponent<Plant>()));
            Extents[prefabName] = extent;
            if (extent > MaxExtent) { MaxExtent = extent; }
            return extent;
        }

        // Reading an object's name allocates, and these are asked for every plant nearby on every frame. Cleared whenever
        // the ghost is rebuilt, which happens after every placement and keeps it small.
        private static readonly Dictionary<Plant, (string Name, float Extent)> _species = new Dictionary<Plant, (string Name, float Extent)>();

        internal static void ForgetSpecies() => _species.Clear();

        internal static (string Name, float Extent) SpeciesOf(Plant plant) {
            if (!_species.TryGetValue(plant, out (string Name, float Extent) species)) {
                string name = Utils.GetPrefabName(plant.gameObject);
                species = (name, ExtentOf(name));
                _species[plant] = species;
            }
            return species;
        }

        /// <summary>
        /// Centre-to-centre distance at which a plant of grow radius <paramref name="growRadius"/>
        /// stops seeing a neighbour whose collision reaches <paramref name="neighbourExtent"/> from
        /// its pivot. This is exactly what Plant.HaveGrowSpace's OverlapSphere measures.
        /// </summary>
        internal static float RequiredDistance(float growRadius, float neighbourExtent) {
            return growRadius + neighbourExtent;
        }

        /// <summary>
        /// The minimum between two species. Blocking is asymmetric: A can be clear of B while B still finds A in its way and
        /// is destroyed for it, so take the larger.
        /// </summary>
        internal static float RequiredDistance(float growRadiusA, float extentA, float growRadiusB, float extentB) {
            return Mathf.Max(growRadiusA + extentB, growRadiusB + extentA);
        }

        /// <summary>
        /// Grid pitch for one species. The configured buffers are a preference, and the second term a floor they cannot go
        /// below, since the game destroys crops planted any closer when they mature.
        /// </summary>
        internal static float SpacingFor(float growRadius, float extent) {
            float preferred = growRadius * ValConfig.FarmingMultiPlantDistanceBufferModifier.Value
                              + ValConfig.FarmingMultiPlantBufferSpace.Value;
            return Mathf.Max(preferred, RequiredDistance(growRadius, extent) + SpacingSafetyMargin);
        }

        [HarmonyPriority(Priority.VeryLow)]
        [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
        public static class Patch_ZNetScene_Awake {
            private static void Postfix() {
                BuildPlantRequirements();
            }
        }
    }
}
