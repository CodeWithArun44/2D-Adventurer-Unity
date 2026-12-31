using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Adventurer2D.Editor
{
    public static class LevelValidator
    {
        [MenuItem("2d-Adventurer/Validate Level")]
        public static void ValidateLevel()
        {
            int issues = 0;

            var groundTm = GameObject.Find("GroundTilemap")?.GetComponent<Tilemap>();
            if (groundTm == null)
            {
                Debug.LogError("[Validator] GroundTilemap not found in active scene!");
                return;
            }

            // 1. Check coins inside walls
            foreach (var coin in Object.FindObjectsByType<Coin>(FindObjectsSortMode.None))
            {
                Vector3Int cell = groundTm.WorldToCell(coin.transform.position);
                if (groundTm.GetTile(cell) != null)
                {
                    Debug.LogWarning($"[Validator] Coin inside ground at {coin.transform.position}");
                    issues++;
                }
            }

            // 2. Check ground enemies have ground beneath them
            foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy is EnemyFlyer || enemy is TargetDummy) continue;
                if (!Physics2D.Raycast(enemy.transform.position, Vector2.down, 4f, 1 << 6))
                {
                    Debug.LogWarning($"[Validator] Enemy {enemy.name} has no ground beneath it at {enemy.transform.position}");
                    issues++;
                }
            }

            // 3. Check missing references
            var hud = Object.FindFirstObjectByType<GameHUD>();
            if (hud == null || hud.coinsText == null || hud.healthFillRect == null || hud.bossFill == null)
            {
                Debug.LogError("[Validator] GameHUD is missing references!");
                issues++;
            }

            var bossTrig = Object.FindFirstObjectByType<BossTrigger>();
            if (bossTrig == null || bossTrig.boss == null)
            {
                Debug.LogError("[Validator] BossTrigger is missing BossController reference!");
                issues++;
            }

            Debug.Log($"[Validator] Validation complete. Issues found: {issues}");
        }
    }
}
