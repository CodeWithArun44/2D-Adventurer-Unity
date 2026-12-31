using UnityEngine;
using UnityEngine.Tilemaps;

namespace Adventurer2D
{
    public class GroundColliders : MonoBehaviour
    {
        public static float LowestGroundY { get; private set; } = -2f;
        public static float FirstGroundTopY { get; private set; } = 1f;

        private void Awake()
        {
            if (TryGetComponent<TilemapCollider2D>(out var tmCol)) tmCol.enabled = false;
            if (TryGetComponent<CompositeCollider2D>(out var compCol)) compCol.enabled = false;

            if (!TryGetComponent<Tilemap>(out var tm)) return;
            tm.CompressBounds();
            BoundsInt bounds = tm.cellBounds;

            LowestGroundY = float.MaxValue;
            FirstGroundTopY = float.MinValue;

            var colRoot = new GameObject("SolidGroundColliders");
            colRoot.layer = 6; // Ground
            colRoot.transform.SetParent(transform, false);

            for (int y = bounds.yMin; y <= bounds.yMax; y++)
            {
                int runStart = int.MinValue;
                for (int x = bounds.xMin; x <= bounds.xMax + 1; x++)
                {
                    bool hasTile = x <= bounds.xMax && tm.GetTile(new Vector3Int(x, y, 0)) != null;
                    if (hasTile)
                    {
                        float worldY = tm.CellToWorld(new Vector3Int(x, y, 0)).y;
                        if (worldY < LowestGroundY) LowestGroundY = worldY;
                        if (x >= 0 && x <= 4 && worldY + tm.cellSize.y > FirstGroundTopY)
                            FirstGroundTopY = worldY + tm.cellSize.y;

                        if (runStart == int.MinValue) runStart = x;
                    }
                    else if (runStart != int.MinValue)
                    {
                        int runLen = x - runStart;
                        Vector3 startWorld = tm.CellToWorld(new Vector3Int(runStart, y, 0));
                        var box = colRoot.AddComponent<BoxCollider2D>();
                        box.size = new Vector2(runLen * tm.cellSize.x, tm.cellSize.y);
                        box.offset = new Vector2(startWorld.x + box.size.x * 0.5f, startWorld.y + box.size.y * 0.5f);
                        runStart = int.MinValue;
                    }
                }
            }

            if (LowestGroundY == float.MaxValue) LowestGroundY = -2f;
            if (FirstGroundTopY == float.MinValue) FirstGroundTopY = 1f;
        }
    }
}
