#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using WindyHills.Gameplay;

namespace WindyHills.EditorTools
{
    public static class TilesetPaletteSetup
    {
        private const string TilesetPath = "Assets/_Project/Art/tileset.png";
        private const string TilesFolder = "Assets/_Project/Tiles";
        private const string IndividualTilesFolder = "Assets/_Project/Tiles/PaletteTiles";
        private const string RuleTilePath = "Assets/_Project/Tiles/WindyHillsRuleTile.asset";
        private const string PalettePath = "Assets/_Project/Tiles/WindyHillsPalette.prefab";

        [MenuItem("Tools/Windy Hills/Create Tileset Palette")]
        public static void CreateTilesetPalette()
        {
            if (!AssetDatabase.IsValidFolder(TilesFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Tiles");

            if (!AssetDatabase.IsValidFolder(IndividualTilesFolder))
                AssetDatabase.CreateFolder(TilesFolder, "PaletteTiles");

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(TilesetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.rect.x)
                .ToArray();

            if (sprites.Length == 0)
            {
                Debug.LogError($"No sprites found at {TilesetPath}. Ensure Sprite Mode is Multiple and sliced.");
                return;
            }

            Tile[] createdTiles = new Tile[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                string tilePath = $"{IndividualTilesFolder}/{sprites[i].name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tilePath);
                }

                tile.sprite = sprites[i];
                tile.colliderType = Tile.ColliderType.Grid;
                EditorUtility.SetDirty(tile);
                createdTiles[i] = tile;
            }

            GameObject paletteRoot = new GameObject("WindyHillsPalette");
            Grid grid = paletteRoot.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            GameObject layerObj = new GameObject("Layer1");
            layerObj.transform.SetParent(paletteRoot.transform, false);
            Tilemap tilemap = layerObj.AddComponent<Tilemap>();
            TilemapRenderer renderer = layerObj.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = 0;

            TileBase ruleTile = AssetDatabase.LoadAssetAtPath<TileBase>(RuleTilePath);
            if (ruleTile != null)
            {
                tilemap.SetTile(new Vector3Int(0, 1, 0), ruleTile);
            }

            for (int i = 0; i < createdTiles.Length; i++)
            {
                int col = i % 8;
                int row = -(i / 8);
                tilemap.SetTile(new Vector3Int(col, row, 0), createdTiles[i]);
            }

            PrefabUtility.SaveAsPrefabAsset(paletteRoot, PalettePath);
            Object.DestroyImmediate(paletteRoot);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Windy Hills Tile Palette created at {PalettePath} with {createdTiles.Length} tiles.");
        }

        [MenuItem("Tools/Windy Hills/Rebuild Arena Tilemap")]
        public static void RebuildArenaTilemap()
        {
            ArenaTilemapPopulator populator = Object.FindFirstObjectByType<ArenaTilemapPopulator>();
            if (populator == null)
            {
                Debug.LogWarning("No ArenaTilemapPopulator found in the open scene.");
                return;
            }

            populator.RebuildTilemaps();
            EditorUtility.SetDirty(populator.gameObject);
            Debug.Log("Arena Tilemap rebuilt from WindyHillsRuleTile.");
        }
    }
}
#endif
