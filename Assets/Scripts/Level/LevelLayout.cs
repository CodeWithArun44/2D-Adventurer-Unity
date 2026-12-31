using System.Collections.Generic;
using UnityEngine;

namespace Adventurer2D
{
    public static class LevelLayout
    {
        public struct GroundRect { public int minX, maxX, minY, maxY; public GroundRect(int x1, int x2, int y1, int y2) { minX = x1; maxX = x2; minY = y1; maxY = y2; } }
        public struct SpawnItem { public Vector3 pos; public int area; public SpawnItem(float x, float y, int a = 0) { pos = new Vector3(x, y, 0f); area = a; } }

        public static readonly GroundRect[] Grounds =
        {
            // 1. Tutorial (0..40)
            new GroundRect(-1, 20, -2, 0),
            new GroundRect(24, 40, -2, 0),

            // 2. Forest Path (40..140)
            new GroundRect(40, 58, -2, 0),
            new GroundRect(61, 74, -1, 1),
            new GroundRect(77, 92, -2, 0),
            new GroundRect(95, 110, -1, 1),
            new GroundRect(113, 126, 0, 2),
            new GroundRect(129, 140, -2, 0),

            // 3. Cliffs (140..240)
            new GroundRect(140, 156, -2, 0),
            new GroundRect(159, 166, 0, 2),
            new GroundRect(175, 190, 0, 2), // bridged by MovingPlatform 1
            new GroundRect(193, 204, 1, 3),
            new GroundRect(213, 226, 0, 2), // bridged by MovingPlatform 2
            new GroundRect(229, 240, -2, 0),

            // 4. Ruins (240..340)
            new GroundRect(240, 260, -2, 0),
            new GroundRect(263, 276, -1, 1),
            new GroundRect(279, 294, 0, 2),
            new GroundRect(297, 312, -1, 1),
            new GroundRect(315, 340, -2, 0),

            // 5. Deep Forest before Boss (340..420)
            new GroundRect(340, 358, -2, 0),
            new GroundRect(361, 375, -1, 1),
            new GroundRect(378, 394, 0, 2),
            new GroundRect(397, 420, -2, 0),

            // 6. Boss Arena: The Burnt Grove (420..450, 30 units wide, flat floor)
            new GroundRect(420, 450, -2, 0),
            new GroundRect(450, 452, 0, 14) // right stone wall
        };

        // One-way platforms inside The Burnt Grove (Left x=7, Right x=23, Crown x=15)
        public static readonly GroundRect[] BossFloatingPlatforms =
        {
            new GroundRect(425, 429, 3, 3), // Left: 5 wide, ~2.5 above floor
            new GroundRect(441, 445, 3, 3), // Right: 5 wide, ~2.5 above floor
            new GroundRect(433, 436, 6, 6)  // Crown: 4 wide, ~5 above floor
        };

        // Stone cover blocks inside the Boss Arena
        public static readonly Vector3[] BossCoverStones =
        {
            new Vector3(429f, 1.4f, 0f),
            new Vector3(443f, 1.4f, 0f),
            new Vector3(456f, 1.4f, 0f)
        };

        public static readonly SpawnItem[] Checkpoints =
        {
            new SpawnItem(42f, 1.6f, 1),
            new SpawnItem(71f, 1.6f, 1),
            new SpawnItem(100f, 2.6f, 1),
            new SpawnItem(131f, 1.6f, 2),
            new SpawnItem(161f, 3.6f, 2),
            new SpawnItem(195f, 4.6f, 2),
            new SpawnItem(224f, 3.6f, 2),
            new SpawnItem(252f, 1.6f, 3),
            new SpawnItem(282f, 3.6f, 3),
            new SpawnItem(316f, 1.6f, 3),
            new SpawnItem(342f, 1.6f, 4),
            new SpawnItem(380f, 3.6f, 4),
            new SpawnItem(418f, 1.6f, 4)
        };

        public static readonly SpawnItem[] Walkers =
        {
            // Stretch 40-70 (2)
            new SpawnItem(50f, 2f, 1),
            new SpawnItem(63f, 3f, 1),
            // Stretch 70-100 (2)
            new SpawnItem(80f, 2f, 1),
            new SpawnItem(90f, 2f, 1),
            // Stretch 100-130 (2)
            new SpawnItem(108f, 3f, 1),
            new SpawnItem(118f, 4f, 1),
            // Stretch 250-280 (2)
            new SpawnItem(260f, 2f, 3),
            new SpawnItem(271f, 3f, 3),
            // Stretch 280-310 (1)
            new SpawnItem(290f, 4f, 3),
            // Stretch 340-370 (2)
            new SpawnItem(351f, 2f, 4),
            new SpawnItem(364f, 3f, 4),
            // Stretch 370-400 (1)
            new SpawnItem(390f, 4f, 4),
            // Stretch 400-420 (1)
            new SpawnItem(408f, 2f, 4)
        };

        public static readonly SpawnItem[] Jumpers =
        {
            // Stretch 130-160 (2)
            new SpawnItem(142f, 2f, 2),
            new SpawnItem(151f, 2f, 2),
            // Stretch 160-190 (2)
            new SpawnItem(177f, 4f, 2),
            new SpawnItem(186f, 4f, 2),
            // Stretch 190-220 (2)
            new SpawnItem(203f, 5f, 2),
            new SpawnItem(215f, 4f, 2),
            // Stretch 220-250 (2)
            new SpawnItem(233f, 2f, 2),
            new SpawnItem(243f, 2f, 3),
            // Stretch 280-310 (1)
            new SpawnItem(302f, 3f, 3),
            // Stretch 310-340 (2)
            new SpawnItem(325f, 2f, 3),
            new SpawnItem(334f, 2f, 3),
            // Stretch 370-400 (1)
            new SpawnItem(372f, 3f, 4),
            // Stretch 400-420 (1)
            new SpawnItem(401f, 2f, 4)
        };

        public static readonly Vector3[] MovingPlatforms =
        {
            new Vector3(168f, 2.2f, 0f),
            new Vector3(206f, 2.8f, 0f)
        };

        public static readonly Vector3[] Spikes =
        {
            new Vector3(54f, 1.3f, 0f),
            new Vector3(88f, 1.3f, 0f),
            new Vector3(120f, 3.3f, 0f),
            new Vector3(152f, 1.3f, 0f),
            new Vector3(186f, 3.3f, 0f),
            new Vector3(218f, 3.3f, 0f),
            new Vector3(255f, 1.3f, 0f),
            new Vector3(284f, 3.3f, 0f),
            new Vector3(320f, 1.3f, 0f),
            new Vector3(348f, 1.3f, 0f),
            new Vector3(368f, 2.3f, 0f),
            new Vector3(388f, 3.3f, 0f),
            new Vector3(406f, 1.3f, 0f)
        };

        public static readonly Vector3[] HealthDrops =
        {
            new Vector3(43f, 1.8f, 0f),
            new Vector3(101f, 2.8f, 0f),
            new Vector3(162f, 3.8f, 0f),
            new Vector3(225f, 3.8f, 0f),
            new Vector3(283f, 3.8f, 0f),
            new Vector3(343f, 1.8f, 0f),
            new Vector3(419f, 1.8f, 0f)
        };

        public static List<Vector3> GetCoins()
        {
            var list = new List<Vector3>();
            // Tutorial (20)
            AddLine(list, 5f, 1.8f, 10, 1.1f);
            AddArc(list, 22f, 2.5f, 10, 0.7f, 1.5f);

            // Forest (35) — raised above traps
            AddLine(list, 44f, 2.5f, 10, 1.2f);
            AddArc(list, 59.5f, 3.0f, 6, 0.8f, 1.5f);
            AddLine(list, 64f, 3.5f, 9, 1.1f);
            AddLine(list, 80f, 2.8f, 10, 1.1f);

            // Cliffs (35) — raised above traps
            AddLine(list, 144f, 2.8f, 8, 1.2f);
            AddArc(list, 170f, 3.8f, 7, 0.8f, 1.3f);
            AddLine(list, 178f, 4.4f, 8, 1.2f);
            AddArc(list, 208f, 4.2f, 7, 0.8f, 1.3f);
            AddLine(list, 231f, 2.5f, 5, 1.2f);

            // Ruins (35) — raised above traps
            AddLine(list, 245f, 2.8f, 10, 1.2f);
            AddArc(list, 261.5f, 3.2f, 6, 0.8f, 1.3f);
            AddLine(list, 282f, 4.4f, 9, 1.2f);
            AddLine(list, 318f, 2.8f, 10, 1.2f);

            return list; // 125 coins total
        }

        private static void AddLine(List<Vector3> list, float startX, float y, int count, float spacing)
        {
            for (int i = 0; i < count; i++) list.Add(new Vector3(startX + i * spacing, y, 0f));
        }

        private static void AddArc(List<Vector3> list, float centerX, float baseY, int count, float spacing, float height)
        {
            float half = (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float norm = (i - half) / Mathf.Max(1f, half);
                float y = baseY + (1f - norm * norm) * height;
                list.Add(new Vector3(centerX + (i - half) * spacing, y, 0f));
            }
        }
    }
}
