using ImpactfulSkills.common;
using ImpactfulSkills.patches;
using System.Collections.Generic;
using UnityEngine;
using Status = Player.PlacementStatus;

namespace ImpactfulSkills.modules.Multiplant {

    // Many of the classes in this file are roughly based on
    // https://github.com/AdvizeGH/Advize_ValheimMods/tree/main/Advize_PlantEasily
    // These are modified, but original design and implementation is credited to Advize
    // This project uses the GNU 3.0 License also and all references to this implementation must do the same

    /// <summary>
    /// Manages the pool of extra ghosts and positions them, and Player.m_placementGhost, on the grid each frame.
    ///
    /// The block is centered on the cursor. That keeps it stable: negating either axis maps the block onto itself, so
    /// the sign the snap system picks for an axis does not matter.
    /// </summary>
    internal static class PlantGhostController {
        internal class ExtraGhost {
            internal GameObject Object;
            internal Piece Piece;
            internal bool Valid;
            /// <summary>What its highlight was last set to. Setting it rebuilds the ghost's materials, so only changes are passed on.</summary>
            internal bool? ShownValid;
        }

        internal static readonly List<ExtraGhost> ExtraGhosts = new List<ExtraGhost>();

        private static readonly int _ghostLayer = LayerMask.NameToLayer("ghost");
        private static string _lastPlantName = "";

        // Large, because the vineberry check has to see every hit to find a Vine among them.
        private static readonly Collider[] _spaceBuffer = new Collider[128];

        private struct Neighbour { internal Vector3 pos; internal float growRadius; internal float extent; }
        private static readonly List<Neighbour> _neighbours = new List<Neighbour>();
        private static readonly HashSet<Plant> _neighbourSeen = new HashSet<Plant>();
        private static readonly Collider[] _neighbourBuffer = new Collider[256];

        private struct PlantCell {
            internal Vector3 pos;
            internal float yaw;
            internal Status status;
        }

        private static readonly List<PlantCell> _cells = new List<PlantCell>();
        private static float[] _cellYaw = new float[0];

        // Independent of the AOE toggle, so switching it off and on again does not rebuild every ghost.
        private static int _maxExtraGhosts;

        /// <summary>
        /// How many cells the grid lays out. One while the AOE toggle is off, so that the single plant is not placed as
        /// if it were the corner of a block.
        /// </summary>
        internal static int LayoutCells { get; private set; } = 1;
        internal static int Columns { get; private set; } = 1;
        internal static int Rows { get; private set; } = 1;

        /// <summary>
        /// Works out the size of the grid. Once per frame: it reads the Farming level, which asks every active status
        /// effect, and the sizes above are read many times over while the grid is laid out.
        /// </summary>
        internal static void RefreshLayout() {
            int plants = PlantGrid.MaxToPlantAtOnce();
            _maxExtraGhosts = plants - 1;
            LayoutCells = PlantGrid.MultiplantDisabled ? 1 : plants;
            Columns = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(LayoutCells)), 1, ValConfig.FarmingMultiplantColumnCount.Value);
            Rows = Mathf.CeilToInt(LayoutCells / (float)Columns);
        }

        /// <summary>
        /// A cell's offset from BasePosition in cell units, as (row, col). An axis centered across an
        /// even number of cells has half-integer offsets.
        /// </summary>
        private static Vector2 CellOffset(int index) {
            // Centered on the full rows x columns extent, so a partly filled last row does not pull the block off the cursor.
            float rowMid = ValConfig.FarmingMultiPlantCenterRows.Value ? (Rows - 1) / 2f : 0f;
            float colMid = ValConfig.FarmingMultiPlantCenterColumns.Value ? (Columns - 1) / 2f : 0f;
            return new Vector2(index / Columns - rowMid, index % Columns - colMid);
        }

        /// <summary>For snapping, which puts this cell on the lattice.</summary>
        internal static Vector2 FirstCellOffset() => CellOffset(0);

        /// <summary>
        /// Vanilla makes a new root ghost after every placement. The extra ghosts are kept as long as the plant is the same.
        /// </summary>
        internal static void BuildGrid(GameObject rootGhost) {
            // The ghosts are gone after a world change.
            if (rootGhost.name != _lastPlantName || ExtraGhosts.Exists(ghost => ghost.Object == null)) { DestroyPool(); }
            _lastPlantName = rootGhost.name;
            PlantDefinitions.ForgetSpecies();
            RefreshLayout();

            while (ExtraGhosts.Count < _maxExtraGhosts) {
                ZNetView.m_forceDisableInit = true;
                GameObject clone = Object.Instantiate(rootGhost);
                ZNetView.m_forceDisableInit = false;
                clone.name = rootGhost.name;
                foreach (Transform t in clone.GetComponentsInChildren<Transform>()) {
                    t.gameObject.layer = _ghostLayer;
                }
                ExtraGhosts.Add(new ExtraGhost { Object = clone, Piece = clone.GetComponent<Piece>() });
            }
            for (int i = 0; i < ExtraGhosts.Count; i++) {
                ExtraGhosts[i].Object.SetActive(i < _maxExtraGhosts);
                ExtraGhosts[i].Object.transform.position = rootGhost.transform.position;
            }

            _cellYaw = new float[0];
            PlantGrid.GridPlantingActive = true;
        }

        internal static void DestroyPool() {
            foreach (ExtraGhost ghost in ExtraGhosts) {
                if (ghost.Object != null) { Object.Destroy(ghost.Object); }
            }
            ExtraGhosts.Clear();
            _cells.Clear();
            PlantDefinitions.ForgetSpecies();
            PlantGrid.GridPlantingActive = false;
            PlantGridState.ResetSavedOrientation();
        }

        /// <summary>Called every frame from UpdatePlacementGhost, after PlantGridState.Update.</summary>
        internal static void Update(Player player) {
            BuildCells();
            AssignGhosts(player);
        }

        private static void BuildCells() {
            _cells.Clear();
            EnsureYawCapacity(LayoutCells);

            // The ghosts are on the "ghost" layer, so the physics query in StatusAt does not see the rest of this batch.
            // Spacing already keeps vanilla plants apart; this is for a modded plant whose extent could not be measured.
            float minSqr = PlantGrid.HeldRequiredDistance * PlantGrid.HeldRequiredDistance;

            for (int i = 0; i < LayoutCells; i++) {
                Vector2 offset = CellOffset(i);
                Vector3 pos = PlantGridState.BasePosition + PlantGridState.RowDirection * offset.x + PlantGridState.ColumnDirection * offset.y;
                Heightmap.GetHeight(pos, out pos.y);

                Status status = StatusAt(pos);
                // Compared only against cells already accepted, so exactly one of a conflicting pair survives.
                for (int j = 0; status == Status.Valid && j < _cells.Count; j++) {
                    if (_cells[j].status == Status.Valid && FlatSqrDistance(_cells[j].pos, pos) < minSqr - 1e-4f) { status = Status.MoreSpace; }
                }
                _cells.Add(new PlantCell { pos = pos, yaw = _cellYaw[i], status = status });
            }

            // Vanilla places nothing at all when its own ghost is blocked, so that one takes the free cell nearest the center.
            int rootIdx = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _cells.Count; i++) {
                if (_cells[i].status != Status.Valid) { continue; }
                float sqr = (_cells[i].pos - PlantGridState.BasePosition).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; rootIdx = i; }
            }
            PlantCell root = _cells[rootIdx];
            _cells[rootIdx] = _cells[0];
            _cells[0] = root;
        }

        private static void AssignGhosts(Player player) {
            bool shownValid = player.m_placementStatus == Status.Valid;
            MoveGhost(PlantGridState.PlacementGhost, _cells[0]);
            player.m_placementStatus = RootStatus(player, _cells[0].status, out bool blocked);
            bool rootValid = player.m_placementStatus == Status.Valid;
            // Vanilla sets its own ghost's highlight every frame, from the status it had before the ghost was moved.
            if (rootValid != shownValid) { player.SetPlacementGhostValid(rootValid); }

            for (int i = 0; i < ExtraGhosts.Count; i++) {
                ExtraGhost ghost = ExtraGhosts[i];
                bool used = i + 1 < _cells.Count;
                if (ghost.Object.activeSelf != used) { ghost.Object.SetActive(used); }
                ghost.Valid = used && !blocked && _cells[i + 1].status == Status.Valid;
                if (!used) { continue; }

                MoveGhost(ghost.Object, _cells[i + 1]);
                if (ghost.ShownValid != ghost.Valid) {
                    ghost.Piece.SetInvalidPlacementHeightlight(!ghost.Valid);
                    ghost.ShownValid = ghost.Valid;
                }
            }
        }

        private static void MoveGhost(GameObject ghost, PlantCell cell) {
            ghost.transform.position = cell.pos;
            // Vanilla rewrites its ghost's rotation every frame, so this does not add up.
            ghost.transform.rotation = Quaternion.Euler(0, cell.yaw, 0) * PlantGridState.BaseRotation;
        }

        /// <summary>
        /// Vanilla judged the spot under the cursor and the root ghost has moved since, so what depends on the spot is
        /// taken from its cell instead. Everything else vanilla found, such as being in a dungeon, still stands and
        /// blocks the whole grid.
        /// </summary>
        private static Status RootStatus(Player player, Status cell, out bool blocked) {
            blocked = false;
            switch (player.m_placementStatus) {
                case Status.Valid:
                case Status.Invalid:
                case Status.MoreSpace:
                case Status.NeedCultivated:
                case Status.NoBuildZone:
                case Status.PrivateZone:
                case Status.WrongBiome:
                case Status.DeepSnow:
                case Status.BlockedbyPlayer:
                    return cell == Status.Valid && player.CheckPlacementGhostVSPlayers() ? Status.BlockedbyPlayer : cell;
                default:
                    blocked = true;
                    return player.m_placementStatus;
            }
        }

        // Random facings, so mass-planted crops do not all look the same way. Rolled again for every batch.
        private static void EnsureYawCapacity(int count) {
            int from = _cellYaw.Length;
            if (from >= count) { return; }
            System.Array.Resize(ref _cellYaw, count);
            for (int i = from; i < count; i++) {
                _cellYaw[i] = ValConfig.FarmingMultiPlantRandomRotation.Value ? Random.Range(0f, 360f) : 0f;
            }
        }

        internal static void HideExtraGhosts() {
            foreach (ExtraGhost ghost in ExtraGhosts) {
                if (ghost.Object.activeSelf) { ghost.Object.SetActive(false); }
            }
        }

        /// <summary>
        /// Collects every Plant whose grow sphere could reach a cell of this frame's grid. Physics can say whether a
        /// plant's collider reaches into our grow sphere, but not the reverse, and it only sees today's seedling rather
        /// than the larger crop it grows into.
        /// </summary>
        internal static void RefreshNeighbours(Vector3 centre) {
            _neighbours.Clear();
            _neighbourSeen.Clear();

            float spacing = Mathf.Max(PlantGrid.Spacing, 0.1f);
            float halfDiagonal = 0.5f * Mathf.Sqrt(Rows * Rows + Columns * Columns);
            // A single plant may slide to a free cell further out, a block only by the snap offset.
            float search = LayoutCells == 1 ? 3f : 1f;
            // Plus the furthest either side of a pair can reach the other.
            float reach = Mathf.Max(PlantDefinitions.MaxGrowRadius + PlantGrid.HeldExtent,
                                    PlantGridState.Plant.m_growRadius + PlantDefinitions.MaxExtent);
            float radius = spacing * (halfDiagonal + search) + reach;

            int hits = Physics.OverlapSphereNonAlloc(centre, radius, _neighbourBuffer, PlantDefinitions.plantSpaceMask);
            for (int i = 0; i < hits; i++) {
                Plant plant = _neighbourBuffer[i].GetComponentInParent<Plant>();
                if (plant == null || !_neighbourSeen.Add(plant)) { continue; }
                _neighbours.Add(new Neighbour { pos = plant.transform.position, growRadius = plant.m_growRadius, extent = PlantDefinitions.SpeciesOf(plant).Extent });
            }
        }

        /// <summary>
        /// True when a plant at pos and an existing one would crowd each other at some point in their lives. Every crop
        /// has m_destroyIfCantGrow set, so missing one here destroys a plant hours later with no warning.
        /// </summary>
        private static bool CrowdsNeighbour(Vector3 pos, Plant held) {
            foreach (Neighbour n in _neighbours) {
                float need = PlantDefinitions.RequiredDistance(held.m_growRadius, PlantGrid.HeldExtent, n.growRadius, n.extent);
                if (FlatSqrDistance(n.pos, pos) < need * need) { return true; }
            }
            return false;
        }

        internal static float FlatSqrDistance(Vector3 a, Vector3 b) {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        internal static bool IsValidPosition(Vector3 pos) => StatusAt(pos) == Status.Valid;

        /// <summary>
        /// What vanilla would say about a plant placed here. The extra plants are not placed through vanilla, so wards,
        /// no-build zones and biomes have to be checked for each of them here.
        /// </summary>
        private static Status StatusAt(Vector3 pos) {
            Plant held = PlantGridState.Plant;
            Heightmap heightmap = Heightmap.FindHeightmap(pos);
            if (heightmap == null) { return Status.Invalid; }

            if (Location.IsInsideNoBuildLocation(pos)) { return Status.NoBuildZone; }
            // CheckAccess allocates, and most of the world has no wards.
            if (PrivateArea.m_allAreas.Count > 0 && !PrivateArea.CheckAccess(pos, 0f, flash: false)) { return Status.PrivateZone; }
            Piece piece = PlantGridState.Piece;
            Heightmap.Biome biome = heightmap.GetBiome(pos);
            bool deepNorth = biome == Heightmap.Biome.DeepNorth;
            if (deepNorth && !piece.m_allowedInDeepSnow && heightmap.GetCultivationMask(pos) > Player.m_localPlayer.m_deepSnowBuildHeight) { return Status.DeepSnow; }
            if (piece.m_onlyInBiome != Heightmap.Biome.None && (biome & piece.m_onlyInBiome) == 0 && !PlantBiome.LocalPlayerIsUnrestricted()) { return Status.WrongBiome; }
            if (held.m_needCultivatedGround && !heightmap.IsCultivated(pos) && !(deepNorth && PlantBiome.LocalPlayerIsUnrestricted())) { return Status.NeedCultivated; }

            // The same test as Plant.HaveGrowSpace.
            if (Physics.OverlapSphereNonAlloc(pos, held.m_growRadius, _spaceBuffer, PlantDefinitions.plantSpaceMask) > 0) { return Status.MoreSpace; }
            if (CrowdsNeighbour(pos, held) || !HasVineSpace(pos, held)) { return Status.MoreSpace; }
            return HasAttachPiece(pos, held) ? Status.Valid : Status.Invalid;
        }

        /// <summary>Vineberries have a second, much larger grow sphere that only rejects Vines.</summary>
        private static bool HasVineSpace(Vector3 pos, Plant held) {
            if (held.m_growRadiusVines <= 0f) { return true; }

            int hits = Physics.OverlapSphereNonAlloc(pos, held.m_growRadiusVines, _spaceBuffer, PlantDefinitions.plantSpaceMask);
            for (int i = 0; i < hits; i++) {
                if (_spaceBuffer[i].GetComponentInParent<Vine>() != null) { return false; }
            }
            return true;
        }

        /// <summary>Vineberries also need a piece to climb, or they never grow.</summary>
        private static bool HasAttachPiece(Vector3 pos, Plant held) {
            return held.m_attachDistance <= 0f || held.GetClosestAttachPosRot(pos, out _, out _, out _);
        }
    }
}
