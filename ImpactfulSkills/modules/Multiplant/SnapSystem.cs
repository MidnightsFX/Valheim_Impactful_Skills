using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant {

    // Many of the classes in this file are roughly based on
    // https://github.com/AdvizeGH/Advize_ValheimMods/tree/main/Advize_PlantEasily
    // These are modified, but original design and implementation is credited to Advize
    // This project uses the GNU 3.0 License also and all references to this implementation must do the same
    ///
    /// The Grid-style snap below started out from
    // https://github.com/blaxxun-boop/Farming/blob/master/Farming/MassPlant.cs
    /// which itself derives from https://github.com/Xeio/MassFarming (MIT).

    /// <summary>
    /// Aligns the grid with a plant near the placement ghost, by setting PlantGridState's position and directions.
    ///
    /// Distances here are horizontal only. Plants on a slope sit at different heights, and counting that would make
    /// snapping engage at different ranges on a hill than on flat ground.
    /// </summary>
    internal static class SnapSystem {
        // How far out the 1x1 layout may look for a free cell, in cells.
        private const int FreeCellSearch = 2;

        private static readonly Collider[] _scanBuffer = new Collider[512];

        internal static bool TrySnap(string plantName, float spacing) {
            return ValConfig.FarmingSnapStyle.Value == "Legacy" ? TryLegacySnap(plantName, spacing) : TryGridSnap(plantName, spacing);
        }

        /// <summary>Snaps to whichever side of the nearest plant is free and closest to the cursor.</summary>
        private static bool TryLegacySnap(string plantName, float spacing) {
            Vector3 cursor = PlantGridState.BasePosition;
            Plant nearest = FindNearestPlant(cursor, ValConfig.PlantingSnapDistance.Value, plantName);
            if (nearest == null) { return false; }

            Vector3 target = nearest.transform.position;
            Vector3 dir = Flatten(cursor - target);
            if (dir.sqrMagnitude < 0.001f) {
                dir = Vector3.forward;
            } else {
                float angle = Vector3.SignedAngle(Vector3.forward, dir, Vector3.up);
                dir = Quaternion.Euler(0, Mathf.Round(angle / 90f) * 90f, 0) * Vector3.forward;
            }
            Vector3 euler = PlantGridState.BaseRotation.eulerAngles;
            euler.y = Mathf.Round(euler.y / 90f) * 90f;
            Vector3 row = Quaternion.Euler(euler) * dir * spacing;
            Vector3 col = Vector3.Cross(Vector3.up, row);
            PlantGridState.RowDirection = row;
            PlantGridState.ColumnDirection = col;

            bool found = false;
            float bestSqr = float.MaxValue;
            foreach (Vector3 pos in new[] { target + row, target - row, target + col, target - col }) {
                float sqr = PlantGhostController.FlatSqrDistance(pos, cursor);
                if (sqr >= bestSqr || !PlantGhostController.IsValidPosition(pos)) { continue; }
                bestSqr = sqr;
                PlantGridState.BasePosition = pos;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// Puts the grid on the lattice the nearest plant's patch was laid out on. The heading stays the player's own,
        /// and the block stays within half a cell of the cursor.
        /// </summary>
        private static bool TryGridSnap(string plantName, float heldSpacing) {
            if (heldSpacing <= 0.001f) { return false; }

            Vector3 cursor = PlantGridState.BasePosition;
            Plant anchor = FindNearestPlant(cursor, ScanRadius(heldSpacing), plantName);
            if (anchor == null) { return false; }

            Vector3 axisRow = Flatten(PlantGridState.RowDirection);
            if (axisRow.sqrMagnitude < 1e-6f) { axisRow = Vector3.forward; }
            axisRow.Normalize();
            Vector3 axisCol = Vector3.Cross(Vector3.up, axisRow);

            // The spacing of the anchor's patch is the step, so it has to keep our own cells apart, and also keep them
            // clear of the anchor's species, which may need more room than its patch leaves between its own plants. When
            // it does not, there is no snap: the ghosts do not see one another, so nothing else would warn about it.
            float anchorExtent = PlantDefinitions.SpeciesOf(anchor).Extent;
            float step = PlantDefinitions.SpacingFor(anchor.m_growRadius, anchorExtent);
            float needed = Mathf.Max(heldSpacing, PlantDefinitions.SpacingSafetyMargin + PlantDefinitions.RequiredDistance(
                PlantGridState.Plant.m_growRadius, PlantGrid.HeldExtent, anchor.m_growRadius, anchorExtent));
            if (step < needed - 0.001f) { return false; }

            PlantGridState.RowDirection = axisRow * step;
            PlantGridState.ColumnDirection = axisCol * step;

            // A cell is put on the lattice rather than the grid's center, which lies half a cell off it when an axis is
            // centered across an even number of cells. All cells are whole steps apart, so the rest follow.
            Vector2 refOffset = PlantGhostController.FirstCellOffset();
            Vector3 refToBase = (axisRow * refOffset.x + axisCol * refOffset.y) * step;

            Vector3 anchorPos = anchor.transform.position;
            Vector3 delta = Flatten(cursor + refToBase - anchorPos);
            int row = Mathf.RoundToInt(Vector3.Dot(delta, axisRow) / step);
            int col = Mathf.RoundToInt(Vector3.Dot(delta, axisCol) / step);

            // A block never moves: the cells of it that do not fit are skipped, which is how part of a batch gets planted.
            if (PlantGhostController.LayoutCells == 1) {
                FindFreeCell(anchorPos, axisRow * step, axisCol * step, cursor, ref row, ref col);
            }

            Vector3 snapped = anchorPos + (axisRow * row + axisCol * col) * step - refToBase;
            snapped.y = cursor.y;
            PlantGridState.BasePosition = snapped;
            return true;
        }

        /// <summary>
        /// The nearest cell a single plant can go in, or the one it was given when nothing in range is free, so that the
        /// ghost shows red rather than jumping.
        /// </summary>
        private static void FindFreeCell(Vector3 anchorPos, Vector3 rowStep, Vector3 colStep, Vector3 cursor, ref int row, ref int col) {
            Vector3 CellPos(int r, int c) {
                Vector3 p = anchorPos + rowStep * r + colStep * c;
                Heightmap.GetHeight(p, out p.y);
                return p;
            }

            if (PlantGhostController.IsValidPosition(CellPos(row, col))) { return; }

            int bestRow = row, bestCol = col;
            float bestSqr = float.MaxValue;
            for (int r = row - FreeCellSearch; r <= row + FreeCellSearch; r++) {
                for (int c = col - FreeCellSearch; c <= col + FreeCellSearch; c++) {
                    Vector3 pos = CellPos(r, c);
                    float sqr = PlantGhostController.FlatSqrDistance(pos, cursor);
                    if (sqr >= bestSqr || !PlantGhostController.IsValidPosition(pos)) { continue; }
                    bestSqr = sqr;
                    bestRow = r;
                    bestCol = c;
                }
            }
            row = bestRow;
            col = bestCol;
        }

        // In cells, so a large plant is not stuck with a search area smaller than one of its own.
        private static float ScanRadius(float spacing) {
            float halfExtent = Mathf.Max(PlantGhostController.Rows, PlantGhostController.Columns) * 0.5f;
            float search = PlantGhostController.LayoutCells == 1 ? FreeCellSearch : 1f;
            return spacing * (halfExtent + search) + Mathf.Max(0f, ValConfig.PlantingSnapDistance.Value);
        }

        private static Vector3 Flatten(Vector3 v) {
            v.y = 0f;
            return v;
        }

        private static Plant FindNearestPlant(Vector3 origin, float radius, string plantName) {
            Plant nearest = null;
            float nearestSqr = radius * radius;
            int hits = Physics.OverlapSphereNonAlloc(origin, radius, _scanBuffer, PlantDefinitions.plantSpaceMask);
            for (int i = 0; i < hits; i++) {
                Plant plant = _scanBuffer[i].GetComponent<Plant>();
                if (plant == null) { continue; }
                float sqr = PlantGhostController.FlatSqrDistance(plant.transform.position, origin);
                if (sqr > nearestSqr || (nearest != null && Mathf.Approximately(sqr, nearestSqr) && !ComesFirst(plant, nearest))) { continue; }
                if (!ValConfig.EnableSnappingToOtherPlants.Value && PlantDefinitions.SpeciesOf(plant).Name != plantName) { continue; }
                nearest = plant;
                nearestSqr = sqr;
            }
            return nearest;
        }

        // Physics returns hits in no particular order, and a grid that switched between two equally near plants would jitter.
        private static bool ComesFirst(Plant plant, Plant other) {
            Vector3 a = plant.transform.position, b = other.transform.position;
            return a.x != b.x ? a.x < b.x : a.z < b.z;
        }
    }
}
