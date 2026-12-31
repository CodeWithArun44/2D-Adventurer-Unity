using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Adventurer2D.Editor
{
    public static class PlantScatter
    {
        private const string SpritesPath = "Assets/2D Pixel Art Platformer Biome - American Forest/Sprites.png";

        private static readonly string[] TreeNames = { "Tree1", "Tree2", "Tree3", "Tree4" };
        private static readonly string[] BushNames = { "Tree6", "Tree7", "Tree8" };
        private static readonly string[] FlowerNames = { "TilePlant1", "TilePlant2", "TilePlant3", "TilePlant4" };

        [MenuItem("Tools/Scatter Plants")]
        public static void ScatterPlants()
        {
            var groundGo = GameObject.Find("GroundTilemap");
            if (groundGo == null || !groundGo.TryGetComponent<Tilemap>(out var groundTm))
            {
                Debug.LogError("[PlantScatter] GroundTilemap not found in the active scene.");
                return;
            }

            // Load sub-sprites by exact asset path
            var spriteMap = new Dictionary<string, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(SpritesPath))
            {
                if (obj is Sprite sp)
                {
                    spriteMap[sp.name] = sp;
                }
            }

            var trees = CollectSprites(spriteMap, TreeNames);
            var bushes = CollectSprites(spriteMap, BushNames);
            var flowers = CollectSprites(spriteMap, FlowerNames);

            if (trees.Count == 0 && bushes.Count == 0 && flowers.Count == 0)
            {
                Debug.LogError($"[PlantScatter] Could not load plant sprites from {SpritesPath}.");
                return;
            }

            // Replace existing "Plants" root object
            var existing = GameObject.Find("Plants");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            var root = new GameObject("Plants");
            var rng = new System.Random(42);

            groundTm.CompressBounds();
            BoundsInt bounds = groundTm.cellBounds;

            float nextTreeX = bounds.xMin + 1f;
            float nextSmallX = bounds.xMin + 0.5f;

            for (int x = bounds.xMin; x <= bounds.xMax; x++)
            {
                int topY = FindTopGroundY(groundTm, x, bounds.yMin, bounds.yMax);
                if (topY == int.MinValue) continue; // Pit / no ground

                float worldX = groundTm.CellToWorld(new Vector3Int(x, topY, 0)).x + groundTm.cellSize.x * 0.5f;
                float groundTopY = groundTm.CellToWorld(new Vector3Int(x, topY + 1, 0)).y;

                // Tall trees every 4-6 units, 2-3x player height (~2.4 to 3.6 units)
                if (trees.Count > 0 && worldX >= nextTreeX)
                {
                    Sprite sp = trees[rng.Next(trees.Count)];
                    float targetHeight = Mathf.Lerp(2.4f, 3.6f, (float)rng.NextDouble());
                    float scale = targetHeight / Mathf.Max(0.1f, sp.bounds.size.y);
                    PlaceSprite(root.transform, $"Tree_{x}", sp, worldX, groundTopY, scale, rng.Next(2) == 0, -5);
                    nextTreeX = worldX + Mathf.Lerp(4f, 6f, (float)rng.NextDouble());
                }

                // Bushes and flowers every 0.8-1.5 units (never backfill over pits)
                if (nextSmallX < worldX - 0.5f)
                {
                    nextSmallX = worldX;
                }
                while (nextSmallX <= worldX + 0.5f)
                {
                    Vector3Int checkCell = groundTm.WorldToCell(new Vector3(nextSmallX, groundTopY - 0.25f, 0f));
                    if (groundTm.GetTile(checkCell) != null)
                    {
                        bool placeBush = bushes.Count > 0 && (flowers.Count == 0 || rng.NextDouble() < 0.45);
                        Sprite sp = placeBush ? bushes[rng.Next(bushes.Count)] : flowers[rng.Next(flowers.Count)];
                        float baseScale = placeBush ? 0.38f : 0.9f;
                        float scale = baseScale * Mathf.Lerp(0.85f, 1.15f, (float)rng.NextDouble());
                        PlaceSprite(root.transform, placeBush ? $"Bush_{nextSmallX:F1}" : $"Flower_{nextSmallX:F1}", sp, nextSmallX, groundTopY, scale, rng.Next(2) == 0, -4);
                    }
                    nextSmallX += Mathf.Lerp(0.8f, 1.5f, (float)rng.NextDouble());
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[PlantScatter] Scattered {root.transform.childCount} plants across GroundTilemap.");
        }

        private static List<Sprite> CollectSprites(Dictionary<string, Sprite> map, string[] names)
        {
            var list = new List<Sprite>();
            foreach (var n in names)
            {
                if (map.TryGetValue(n, out var sp) && sp != null)
                {
                    list.Add(sp);
                }
            }
            return list;
        }

        private static int FindTopGroundY(Tilemap tm, int x, int minY, int maxY)
        {
            for (int y = maxY; y >= minY; y--)
            {
                if (tm.GetTile(new Vector3Int(x, y, 0)) != null)
                {
                    return y;
                }
            }
            return int.MinValue;
        }

        private static void PlaceSprite(Transform parent, string name, Sprite sp, float x, float groundTopY, float scale, bool flipX, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.flipX = flipX;
            sr.sortingOrder = sortingOrder;

            go.transform.localScale = Vector3.one * scale;
            // Align sprite bottom edge directly to groundTopY
            float bottomOffset = sp.bounds.min.y * scale;
            go.transform.position = new Vector3(x, groundTopY - bottomOffset, 0f);
        }
    }
}
