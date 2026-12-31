using System.Collections.Generic;
using UnityEngine;

namespace Adventurer2D
{
    public class CloudSky : MonoBehaviour
    {
        public int cloudCount = 8;
        public float minSpeed = 0.12f;
        public float maxSpeed = 0.32f;
        public int sortingOrder = -1000;

        private class CloudItem
        {
            public Transform transform;
            public Vector2 localOffset;
            public float speed;
            public float halfWidth;
        }

        private readonly List<CloudItem> _clouds = new List<CloudItem>();
        private Camera _cam;
        private Transform _cloudRoot;
        private readonly List<Sprite> _cloudSprites = new List<Sprite>();

        private void Start()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(110f / 255f, 198f / 255f, 255f / 255f, 1f); // #6EC6FF

            // Build 3 soft cloud sprite variations
            for (int i = 0; i < 3; i++)
            {
                _cloudSprites.Add(CreateCloudSprite(128, 64, 100 + i * 37));
            }

            _cloudRoot = new GameObject("CloudSkyRoot").transform;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * Mathf.Max(1.6f, _cam.aspect);

            var rng = new System.Random(123);
            for (int i = 0; i < cloudCount; i++)
            {
                var go = new GameObject($"Cloud_{i}");
                go.transform.SetParent(_cloudRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cloudSprites[i % _cloudSprites.Count];
                sr.sortingOrder = sortingOrder;

                float scale = Mathf.Lerp(0.42f, 0.87f, (float)rng.NextDouble()); // 60% of previous scale
                go.transform.localScale = new Vector3(scale, scale, 1f);

                float alpha = Mathf.Lerp(0.55f, 0.75f, (float)rng.NextDouble()); // max 75% opacity
                sr.color = new Color(1f, 1f, 1f, alpha);

                float x = Mathf.Lerp(-halfW - 2f, halfW + 2f, (i + (float)rng.NextDouble() * 0.6f) / cloudCount);
                float y = Mathf.Lerp(halfH * 0.35f, halfH * 0.9f, (float)rng.NextDouble()); // upper sky

                _clouds.Add(new CloudItem
                {
                    transform = go.transform,
                    localOffset = new Vector2(x, y),
                    speed = Mathf.Lerp(minSpeed, maxSpeed, (float)rng.NextDouble()),
                    halfWidth = sr.bounds.extents.x
                });
            }

            UpdateCloudPositions();
        }

        private void LateUpdate()
        {
            if (_cam == null || _cloudRoot == null) return;

            float halfH = _cam.orthographicSize;
            float halfW = halfH * Mathf.Max(1.6f, _cam.aspect);
            float dt = Time.deltaTime;

            for (int i = 0; i < _clouds.Count; i++)
            {
                var c = _clouds[i];
                c.localOffset.x -= c.speed * dt;
                if (c.localOffset.x < -halfW - c.halfWidth - 1f)
                {
                    c.localOffset.x = halfW + c.halfWidth + 1f;
                }
            }

            UpdateCloudPositions();
        }

        private void UpdateCloudPositions()
        {
            Vector3 camPos = _cam.transform.position;
            for (int i = 0; i < _clouds.Count; i++)
            {
                var c = _clouds[i];
                c.transform.position = new Vector3(camPos.x + c.localOffset.x, camPos.y + c.localOffset.y, 15f);
            }
        }

        private static Sprite CreateCloudSprite(int w, int h, int seed)
        {
            // Crisp pixel-art cloud (low-res grid + Point filter)
            int pw = 48, ph = 20;
            var tex = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            var rng = new System.Random(seed);
            Vector3[] puffs =
            {
                new Vector3(pw * 0.25f, ph * 0.42f, ph * 0.28f),
                new Vector3(pw * 0.43f, ph * 0.58f, ph * 0.36f),
                new Vector3(pw * 0.62f, ph * 0.52f, ph * 0.32f),
                new Vector3(pw * 0.77f, ph * 0.40f, ph * 0.26f),
                new Vector3(pw * (0.48f + (float)(rng.NextDouble() - 0.5) * 0.08f), ph * 0.35f, ph * 0.28f)
            };

            Color topWhite = new Color(1f, 1f, 1f, 1f);
            Color shadeBlue = new Color(0.84f, 0.93f, 1f, 1f);

            for (int y = 0; y < ph; y++)
            {
                for (int x = 0; x < pw; x++)
                {
                    bool inside = false;
                    for (int p = 0; p < puffs.Length; p++)
                    {
                        float dx = x - puffs[p].x;
                        float dy = y - puffs[p].y;
                        if (dx * dx + dy * dy <= puffs[p].z * puffs[p].z)
                        {
                            inside = true;
                            break;
                        }
                    }
                    if (!inside) tex.SetPixel(x, y, Color.clear);
                    else tex.SetPixel(x, y, y < ph * 0.36f ? shadeBlue : topWhite);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, pw, ph), new Vector2(0.5f, 0.5f), 10f);
        }
    }
}
