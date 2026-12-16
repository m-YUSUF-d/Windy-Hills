using UnityEngine;
using UnityEngine.Tilemaps;

namespace WindyHills.Gameplay
{
    [ExecuteAlways]
    public class ArenaTilemapPopulator : MonoBehaviour
    {
        private const int CurrentLayoutVersion = 5;

        [Header("Tile Asset")]
        [SerializeField] private TileBase groundTile;

        [Header("Tilemaps")]
        [SerializeField] private Tilemap groundTilemap;
        [SerializeField] private Tilemap platformsTilemap;
        [SerializeField] private Tilemap trainingPlatformTilemap;
        [SerializeField] private Tilemap backgroundTilemap;

        [Header("Arena Bounds (Grid Coordinates)")]
        [SerializeField] private int leftWallX = -11;
        [SerializeField] private int rightWallX = 11;
        [SerializeField] private int floorY = -6;
        [SerializeField] private int ceilingY = 6;
        [SerializeField] private int borderThickness = 2;

        [Header("Training Platform (Grid Coordinates)")]
        [SerializeField] private int platformMinX = -4;
        [SerializeField] private int platformMaxX = -3;
        [SerializeField] private int platformY = -2;

        [SerializeField, HideInInspector] private int appliedLayoutVersion;

        private void OnEnable()
        {
            PopulateIfNeeded();
        }

        public void PopulateIfNeeded()
        {
            if (groundTile == null)
                return;

            bool needsRebuild = appliedLayoutVersion < CurrentLayoutVersion;

            if (needsRebuild)
            {
                RebuildTilemaps();
                return;
            }

            if (groundTilemap != null && groundTilemap.GetUsedTilesCount() == 0)
            {
                PopulateGroundAndArchitecture();
            }

            if (platformsTilemap != null && platformsTilemap.GetUsedTilesCount() == 0)
            {
                PopulatePlatforms();
            }

            if (trainingPlatformTilemap != null && trainingPlatformTilemap.GetUsedTilesCount() == 0)
            {
                PopulateTrainingPlatform();
            }

            if (backgroundTilemap != null && backgroundTilemap.GetUsedTilesCount() == 0)
            {
                PopulateBackground();
            }
        }

        [ContextMenu("Rebuild Arena Tilemap")]
        public void RebuildTilemaps()
        {
            if (groundTile == null)
                return;

            if (groundTilemap != null)
            {
                groundTilemap.ClearAllTiles();
                PopulateGroundAndArchitecture();
            }

            if (platformsTilemap != null)
            {
                platformsTilemap.ClearAllTiles();
                PopulatePlatforms();
            }

            if (trainingPlatformTilemap != null)
            {
                trainingPlatformTilemap.ClearAllTiles();
                PopulateTrainingPlatform();
            }

            if (backgroundTilemap != null)
            {
                backgroundTilemap.ClearAllTiles();
                PopulateBackground();
            }

            appliedLayoutVersion = CurrentLayoutVersion;
        }

        private void PopulateGroundAndArchitecture()
        {
            int outerLeft = leftWallX - (borderThickness - 1);
            int outerRight = rightWallX + (borderThickness - 1);
            int outerBottom = floorY - (borderThickness - 1);
            int outerTop = ceilingY + (borderThickness - 1);

            // Solid multi-tile floor and ceiling so edges and corners tile seamlessly
            FillRect(groundTilemap, outerLeft, outerRight, outerBottom, floorY);
            FillRect(groundTilemap, outerLeft, outerRight, ceilingY, outerTop);

            // Solid multi-tile left and right walls
            FillRect(groundTilemap, outerLeft, leftWallX, outerBottom, outerTop);
            FillRect(groundTilemap, rightWallX, outerRight, outerBottom, outerTop);

            // Compact upper corner stone arches (high out of jump paths)
            FillRect(groundTilemap, leftWallX + 1, leftWallX + 1, ceilingY - 1, ceilingY - 1);
            FillRect(groundTilemap, rightWallX - 1, rightWallX - 1, ceilingY - 1, ceilingY - 1);

            // Lower corner single-tile steps (connect seamlessly into walls & floor with inner moss corners)
            FillRect(groundTilemap, leftWallX + 1, leftWallX + 1, floorY + 1, floorY + 1);
            FillRect(groundTilemap, rightWallX - 1, rightWallX - 1, floorY + 1, floorY + 1);

            groundTilemap.RefreshAllTiles();
        }

        private void PopulatePlatforms()
        {
            // One-way floating platforms (pass through from below, land solidly on top)
            FillRect(platformsTilemap, -8, -6, -3, -3);
            FillRect(platformsTilemap, 5, 7, -3, -3);
            FillRect(platformsTilemap, -1, 2, 0, 0);

            platformsTilemap.RefreshAllTiles();
        }

        private void PopulateTrainingPlatform()
        {
            FillRect(trainingPlatformTilemap, platformMinX, platformMaxX, platformY, platformY);
            trainingPlatformTilemap.RefreshAllTiles();
        }

        private void PopulateBackground()
        {
            // Three stone pillars stretching cleanly from floor into ceiling
            int[] pillarXs = { -6, 0, 6 };
            foreach (int px in pillarXs)
            {
                FillRect(backgroundTilemap, px, px, floorY, ceilingY);
            }

            // Low ruined stone battlements along the back of the arena
            FillRect(backgroundTilemap, leftWallX + 1, rightWallX - 1, floorY, floorY + 1);
            for (int x = leftWallX + 1; x <= rightWallX - 1; x++)
            {
                if (Mathf.Abs(x) % 3 != 1)
                {
                    backgroundTilemap.SetTile(new Vector3Int(x, floorY + 2, 0), groundTile);
                }
            }

            backgroundTilemap.RefreshAllTiles();
        }

        private void FillRect(Tilemap tilemap, int minX, int maxX, int minY, int maxY)
        {
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), groundTile);
                }
            }
        }
    }
}
