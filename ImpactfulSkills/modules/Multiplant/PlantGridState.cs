using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant {

    // Many of the classes in this file are roughly based on
    // https://github.com/AdvizeGH/Advize_ValheimMods/tree/main/Advize_PlantEasily
    // These are modified, but original design and implementation is credited to Advize
    // This project uses the GNU 3.0 License also and all references to this implementation must do the same

    /// <summary>
    /// Where the grid is this frame. The ghosts go at BasePosition + RowDirection * row + ColumnDirection * col, so the
    /// directions include the spacing.
    /// </summary>
    internal static class PlantGridState {
        internal static GameObject PlacementGhost;
        internal static Plant Plant;
        internal static Piece Piece;
        private static string _plantName;

        internal static Vector3 BasePosition;
        internal static Quaternion BaseRotation;
        internal static Vector3 RowDirection;
        internal static Vector3 ColumnDirection;

        // The heading of the last placement, kept so rows stay aligned from one to the next.
        private static Quaternion? _savedBaseRotation;
        private static Vector3 _savedRowDirection;
        private static Vector3 _savedColumnDirection;

        internal static void SetReferences(GameObject rootGhost, string plantName) {
            PlacementGhost = rootGhost;
            Plant = rootGhost.GetComponent<Plant>();
            Piece = rootGhost.GetComponent<Piece>();
            _plantName = plantName;
        }

        internal static void Clear() {
            PlacementGhost = null;
            Plant = null;
            Piece = null;
        }

        /// <summary>Called every frame from UpdatePlacementGhost, before PlantGhostController.Update.</summary>
        internal static void Update() {
            BasePosition = PlacementGhost.transform.position;
            BaseRotation = PlacementGhost.transform.rotation;
            RowDirection = BaseRotation * Vector3.forward;
            ColumnDirection = BaseRotation * Vector3.right;
            // Before snapping, which looks for free cells with it.
            PlantGhostController.RefreshNeighbours(BasePosition);

            // Holding AltPlace is how vanilla turns snapping off.
            bool freePlacement = ZInput.GetButton("AltPlace");
            if (!freePlacement && ValConfig.FarmingMultiPlantSnapToExisting.Value && SnapSystem.TrySnap(_plantName, PlantGrid.Spacing)) { return; }

            if (RotatedAway()) { ResetSavedOrientation(); }
            if (!freePlacement && ValConfig.FarmingMultiPlantPersistOrientation.Value && _savedBaseRotation.HasValue) {
                RowDirection = _savedRowDirection;
                ColumnDirection = _savedColumnDirection;
            }
            RowDirection *= PlantGrid.Spacing;
            ColumnDirection *= PlantGrid.Spacing;
        }

        internal static void SaveOrientation() {
            if (RowDirection.sqrMagnitude < 1e-4f || ColumnDirection.sqrMagnitude < 1e-4f) { return; }
            _savedRowDirection = RowDirection.normalized;
            _savedColumnDirection = ColumnDirection.normalized;
            _savedBaseRotation = BaseRotation;
        }

        // Half of the 22.5 degrees a ghost turns per scroll notch.
        private static bool RotatedAway() {
            return _savedBaseRotation.HasValue && Quaternion.Angle(BaseRotation, _savedBaseRotation.Value) > 11f;
        }

        internal static void ResetSavedOrientation() {
            _savedBaseRotation = null;
        }
    }
}
