using System.IO;
using UnityEditor;
using UnityEngine;

namespace Adventurer2D.Editor
{
    public static class ScreenshotCheck
    {
        [MenuItem("2d-Adventurer/Capture Screenshots")]
        public static void CaptureAll()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ScreenshotCheck] Main Camera not found.");
                return;
            }

            Directory.CreateDirectory("Screenshots");
            float[] xs = { 8f, 200f, 435f };
            string[] names = { "Screenshots/start.png", "Screenshots/middle.png", "Screenshots/end.png" };

            Vector3 origPos = cam.transform.position;
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

            for (int i = 0; i < xs.Length; i++)
            {
                cam.transform.position = new Vector3(xs[i], 3f, -10f);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                File.WriteAllBytes(names[i], tex.EncodeToPNG());
            }

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            cam.transform.position = origPos;

            Debug.Log("[ScreenshotCheck] Saved Screenshots/start.png, middle.png, end.png");
        }
    }
}
