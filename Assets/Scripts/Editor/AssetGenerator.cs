using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Adventurer2D.Editor
{
    public static class AssetGenerator
    {
        public static void GenerateAllAssets()
        {
            GenerateAudio();
            AssetDatabase.Refresh();
        }

        private static void GenerateSprites()
        {
            Directory.CreateDirectory("Assets/Art/Sprites");
            Directory.CreateDirectory("Assets/Art/Tiles");

            // Player (32x40 cartoon hero)
            SaveBoxCharacter("Assets/Art/Sprites/player.png", 32, 40, new Color(0.2f, 0.6f, 1f), new Color(1f, 0.8f, 0.6f), true);
            // Enemies
            SaveBoxCharacter("Assets/Art/Sprites/enemy_walker.png", 32, 28, new Color(0.85f, 0.25f, 0.3f), new Color(1f, 0.9f, 0.3f), false);
            SaveBoxCharacter("Assets/Art/Sprites/enemy_jumper.png", 32, 32, new Color(0.3f, 0.85f, 0.35f), new Color(0.9f, 1f, 0.4f), false);
            SaveBoxCharacter("Assets/Art/Sprites/enemy_flyer.png", 32, 28, new Color(0.65f, 0.3f, 0.9f), new Color(1f, 0.5f, 0.9f), false);
            SaveBoxCharacter("Assets/Art/Sprites/dummy.png", 28, 40, new Color(0.75f, 0.5f, 0.25f), new Color(0.9f, 0.2f, 0.2f), false);
            // Boss (64x64)
            SaveBoxCharacter("Assets/Art/Sprites/boss.png", 64, 64, new Color(0.45f, 0.15f, 0.55f), new Color(1f, 0.3f, 0.2f), false);

            // Projectiles & Pickups
            SaveCircle("Assets/Art/Sprites/projectile.png", 16, Color.white);
            SaveCircle("Assets/Art/Sprites/coin.png", 24, new Color(1f, 0.82f, 0.1f));
            SaveHeart("Assets/Art/Sprites/heart.png", 32);
            SaveFlag("Assets/Art/Sprites/flag.png", 32, 48);
            SaveSpike("Assets/Art/Sprites/spike.png", 32, 24);

            // Tiles & Platforms
            SaveTile("Assets/Art/Tiles/tile_grass.png", 32, new Color(0.45f, 0.3f, 0.18f), new Color(0.25f, 0.75f, 0.3f));
            SaveTile("Assets/Art/Tiles/tile_cave.png", 32, new Color(0.28f, 0.26f, 0.35f), new Color(0.42f, 0.4f, 0.52f));
            SaveTile("Assets/Art/Tiles/tile_sky.png", 32, new Color(0.72f, 0.76f, 0.85f), new Color(0.92f, 0.95f, 1f));
            SaveTile("Assets/Art/Tiles/platform.png", 64, new Color(0.55f, 0.38f, 0.2f), new Color(0.8f, 0.6f, 0.35f));

            // Background
            SaveGradient("Assets/Art/Sprites/bg_sky.png", 64, 64, new Color(0.35f, 0.65f, 0.95f), new Color(0.75f, 0.9f, 1f));
        }

        private static void SaveBoxCharacter(string path, int w, int h, Color body, Color accent, bool isHero)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < 2 || x >= w - 2 || y < 2 || y >= h - 2)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }
                    bool border = x == 2 || x == w - 3 || y == 2 || y == h - 3;
                    if (border) { tex.SetPixel(x, y, Color.black); continue; }

                    Color c = y > h * 0.65f ? accent : body;
                    if (isHero && y > h * 0.78f) c = new Color(0.95f, 0.25f, 0.25f); // bandana
                    // Eyes
                    if (y >= h * 0.55f && y <= h * 0.65f && ((x >= w * 0.55f && x <= w * 0.65f) || (x >= w * 0.75f && x <= w * 0.85f)))
                        c = Color.black;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveCircle(string path, int size, Color fill)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.45f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (d > r) tex.SetPixel(x, y, Color.clear);
                    else if (d > r - 1.5f) tex.SetPixel(x, y, Color.black);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveHeart(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)size) * 2.4f - 1.2f;
                    float ny = (y / (float)size) * 2.4f - 1.0f;
                    float eq = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                    tex.SetPixel(x, y, eq <= 0f ? new Color(1f, 0.2f, 0.3f) : Color.clear);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveFlag(string path, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x >= 4 && x <= 7) tex.SetPixel(x, y, new Color(0.75f, 0.75f, 0.8f));
                    else if (x > 7 && x < w - 2 && y > h * 0.5f && y < h - 3) tex.SetPixel(x, y, Color.white);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveSpike(string path, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float half = (1f - (y / (float)h)) * (w * 0.5f);
                    float dx = Mathf.Abs(x - w * 0.5f);
                    tex.SetPixel(x, y, dx <= half ? new Color(0.85f, 0.85f, 0.9f) : Color.clear);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveTile(string path, int size, Color baseCol, Color topCol)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (y >= size - 6) tex.SetPixel(x, y, topCol);
                    else if (y == 0 || x == 0 || x == size - 1) tex.SetPixel(x, y, baseCol * 0.7f);
                    else tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveGradient(string path, int w, int h, Color top, Color bottom)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)h);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spritePixelsPerUnit = 32f;
                    ti.filterMode = FilterMode.Point;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void GenerateAudio()
        {
            Directory.CreateDirectory("Assets/Audio/Music");
            Directory.CreateDirectory("Assets/Audio/SFX");

            // Music loops
            WriteMelodyWav("Assets/Audio/Music/adventure_bgm.wav", new[] { 261.6f, 329.6f, 392f, 523.2f, 392f, 329.6f, 293.6f, 392f }, 0.28f, 0.22f);
            WriteMelodyWav("Assets/Audio/Music/boss_theme.wav", new[] { 196f, 233.1f, 261.6f, 196f, 293.7f, 261.6f, 233.1f, 174.6f }, 0.22f, 0.28f);
            WriteMelodyWav("Assets/Audio/Music/sad_retry.wav", new[] { 220f, 196f, 174.6f, 164.8f }, 0.65f, 0.2f);
            WriteMelodyWav("Assets/Audio/Music/victory_jingle.wav", new[] { 523.2f, 659.2f, 783.9f, 1046.5f }, 0.25f, 0.25f);

            // SFX
            WriteToneWav("Assets/Audio/SFX/coin.wav", 987.8f, 1318.5f, 0.14f, 0.35f);
            WriteToneWav("Assets/Audio/SFX/jump.wav", 280f, 620f, 0.15f, 0.35f);
            WriteToneWav("Assets/Audio/SFX/dash.wav", 450f, 150f, 0.12f, 0.35f);
            WriteToneWav("Assets/Audio/SFX/shoot.wav", 720f, 220f, 0.09f, 0.3f);
            WriteToneWav("Assets/Audio/SFX/whoosh.wav", 480f, 160f, 0.14f, 0.32f);
            WriteToneWav("Assets/Audio/SFX/impact.wav", 190f, 60f, 0.12f, 0.4f);
            WriteToneWav("Assets/Audio/SFX/hit.wav", 220f, 110f, 0.1f, 0.4f);
            WriteToneWav("Assets/Audio/SFX/hurt.wav", 180f, 75f, 0.22f, 0.45f);
            WriteToneWav("Assets/Audio/SFX/checkpoint.wav", 523.2f, 1046.5f, 0.3f, 0.35f);
            WriteToneWav("Assets/Audio/SFX/parry.wav", 880f, 1760f, 0.18f, 0.4f);
            WriteToneWav("Assets/Audio/SFX/button.wav", 600f, 800f, 0.07f, 0.3f);
        }

        private static void WriteToneWav(string path, float startFreq, float endFreq, float duration, float volume)
        {
            int sampleRate = 22050;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            short[] data = new short[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = 1f - t;
                data[i] = (short)(Mathf.Sin(phase) * env * volume * short.MaxValue);
            }
            SaveWav(path, data, sampleRate);
        }

        private static void WriteMelodyWav(string path, float[] freqs, float noteDur, float volume)
        {
            int sampleRate = 22050;
            int noteSamples = Mathf.CeilToInt(sampleRate * noteDur);
            short[] data = new short[noteSamples * freqs.Length];
            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)noteSamples;
                    float env = Mathf.Sin(t * Mathf.PI);
                    float val = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate));
                    data[n * noteSamples + i] = (short)(val * env * volume * short.MaxValue);
                }
            }
            SaveWav(path, data, sampleRate);
        }

        private static void SaveWav(string path, short[] samples, int sampleRate)
        {
            using var fs = new FileStream(path, FileMode.Create);
            using var bw = new BinaryWriter(fs);
            int byteCount = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + byteCount);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(byteCount);
            foreach (short s in samples) bw.Write(s);
        }
    }
}
