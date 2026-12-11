using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VerityShooter.Utils
{
    /// <summary>Procedural textures: terrain layers, clouds, UI sprites and the Verity face.</summary>
    public static class TextureFactory
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static Texture2D _white;

        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    Color[] pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                    _white.SetPixels(pixels);
                    _white.Apply();
                }
                return _white;
            }
        }

        public static Texture2D GrassTexture(int size = 256)
        {
            string key = "grass" + size;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = NewTileable(size);
            Color[] px = new Color[size * size];
            System.Random rng = new System.Random(4112);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.035f + 7.1f, y * 0.035f + 2.4f);
                    float n2 = Mathf.PerlinNoise(x * 0.14f + 21.7f, y * 0.14f + 11.9f);
                    float blade = rng.NextDouble() < 0.09 ? (float)rng.NextDouble() * 0.22f - 0.08f : 0f;
                    float v = 0.22f + n * 0.16f + n2 * 0.07f + blade;
                    px[y * size + x] = new Color(0.18f + v * 0.55f, 0.42f + v * 0.72f, 0.16f + v * 0.32f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D DirtTexture(int size = 256)
        {
            string key = "dirt" + size;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = NewTileable(size);
            Color[] px = new Color[size * size];
            System.Random rng = new System.Random(9771);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f + 13.1f, y * 0.05f + 4.7f);
                    float pebble = rng.NextDouble() < 0.035 ? 0.14f : 0f;
                    float v = n * 0.18f + pebble;
                    px[y * size + x] = new Color(0.37f + v, 0.28f + v * 0.8f, 0.18f + v * 0.5f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D RockTexture(int size = 256)
        {
            string key = "rock" + size;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = NewTileable(size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.045f + 31.7f, y * 0.045f + 8.2f);
                    float crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.09f + 3f, y * 0.09f + 17f) - 0.5f);
                    crack = crack < 0.035f ? -0.13f : 0f;
                    float v = 0.36f + n * 0.22f + crack;
                    px[y * size + x] = new Color(v, v * 0.98f, v * 0.94f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D ForestFloorTexture(int size = 256)
        {
            string key = "forestfloor" + size;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = NewTileable(size);
            Color[] px = new Color[size * size];
            System.Random rng = new System.Random(713);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f + 2.7f, y * 0.06f + 12.4f);
                    float leaf = rng.NextDouble() < 0.08 ? 0.12f : 0f;
                    float v = 0.14f + n * 0.12f + leaf;
                    px[y * size + x] = new Color(0.16f + v * 0.75f, 0.22f + v * 0.9f, 0.1f + v * 0.45f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D WoodTexture(int size = 128, bool dark = false)
        {
            string key = "wood" + size + dark;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = NewTileable(size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.19f + 3.3f, y * 0.025f + 5.1f);
                    float knots = Mathf.PerlinNoise(x * 0.06f + 9.1f, y * 0.06f + 2.2f);
                    float v = grain * 0.16f + (knots > 0.72f ? 0.06f : 0f);
                    Color light = new Color(0.42f + v, 0.28f + v * 0.7f, 0.15f + v * 0.4f, 1f);
                    Color darkCol = new Color(0.24f + v, 0.16f + v * 0.6f, 0.09f + v * 0.4f, 1f);
                    px[y * size + x] = dark ? darkCol : light;
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D CloudTexture(int size = 256)
        {
            string key = "cloud" + size;
            if (Cache.TryGetValue(key, out Texture2D cached)) return cached;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float ny = (y + 0.5f) / size;
                    float edge = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));
                    float n = Mathf.PerlinNoise(nx * 4.2f + 1.3f, ny * 3.1f + 8.4f) * 0.62f
                              + Mathf.PerlinNoise(nx * 9.7f + 4.1f, ny * 7.2f + 2.7f) * 0.38f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((n - 0.46f) * 2.8f));
                    a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge * 7f));
                    px[y * size + x] = new Color(1f, 1f, 1f, a * 0.85f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            Cache[key] = tex;
            return tex;
        }

        public static Sprite RoundedSprite(int radius = 14, int size = 64)
        {
            string key = "round" + radius + ":" + size;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return Sprite.Create(cached, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0f);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Cache[key] = tex;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static Sprite CircleSprite(int size = 64)
        {
            string key = "circle" + size;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
                return Sprite.Create(cached, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Cache[key] = tex;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GradientSprite(Color bottom, Color top, int width = 8, int height = 128)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(height - 1));
                for (int x = 0; x < width; x++) px[y * width + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite DamageVignette(int size = 256)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / (size * 0.5f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.42f) * 2.2f));
                    px[y * size + x] = new Color(0.65f, 0.03f, 0.02f, a * 0.85f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Texture2D FaceTexture(Color tint)
        {
            string key = "face:" + ColorUtility.ToHtmlStringRGB(tint);
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            Texture2D source = LoadFaceSource();
            int w = source != null ? source.width : 512;
            int h = source != null ? source.height : 512;
            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            outTex.wrapMode = TextureWrapMode.Clamp;
            outTex.filterMode = FilterMode.Trilinear;
            Color[] px = new Color[w * h];

            if (source != null)
            {
                Color[] src = source.GetPixels();
                int count = Mathf.Min(src.Length, px.Length);
                for (int i = 0; i < count; i++)
                {
                    Color p = src[i];
                    float nx = (i % w + 0.5f) / w - 0.5f;
                    float ny = (i / w + 0.5f) / h - 0.5f;
                    bool outside = nx * nx + ny * ny > 0.235f;

                    // The original face is a yellow circle on a white square. Replace the
                    // white corners with the variant colour so the cap blends into the ball.
                    if (outside && p.r > 0.78f && p.g > 0.78f && p.b > 0.78f)
                    {
                        px[i] = tint;
                        continue;
                    }

                    // Keep black line work and white teeth, tint the yellow skin.
                    float max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
                    float min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                    if (max > 0.22f && max - min > 0.06f && p.r > p.b)
                    {
                        float lum = Mathf.Clamp01(p.grayscale * 1.15f);
                        Color mixed = new Color(
                            Mathf.Lerp(p.r, tint.r * lum, 0.62f),
                            Mathf.Lerp(p.g, tint.g * lum, 0.62f),
                            Mathf.Lerp(p.b, tint.b * lum, 0.62f),
                            1f);
                        px[i] = mixed;
                    }
                    else
                    {
                        px[i] = p;
                    }
                }
            }
            else
            {
                DrawFallbackFace(px, w, h, tint);
            }

            outTex.SetPixels(px);
            outTex.Apply(true, false);
            Cache[key] = outTex;
            return outTex;
        }

        public static Texture2D LoadTextureFromStreamingAssets(string fileName)
        {
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, fileName);
                if (!File.Exists(path)) return null;
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes)) return tex;
                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[VerityShooter] Face texture could not be loaded: " + e.Message);
            }
            return null;
        }

        private static Texture2D LoadFaceSource()
        {
            Texture2D streamed = LoadTextureFromStreamingAssets("verity_face.png");
            if (streamed != null) return streamed;
            Texture2D resource = Resources.Load<Texture2D>("Textures/verity_face");
            if (resource != null) return resource;
            return null;
        }

        private static void DrawFallbackFace(Color[] px, int w, int h, Color tint)
        {
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float radius = Mathf.Min(w, h) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    Color col = d <= radius ? tint : new Color(tint.r, tint.g, tint.b, 1f);
                    px[y * w + x] = col;
                }
            }

            // Eyes
            DrawEllipse(px, w, h, new Vector2(w * 0.38f, h * 0.62f), w * 0.055f, h * 0.12f, Color.black);
            DrawEllipse(px, w, h, new Vector2(w * 0.62f, h * 0.62f), w * 0.055f, h * 0.12f, Color.black);

            // Grin outline
            for (int i = 0; i < 64; i++)
            {
                float t = i / 63f;
                float x = Mathf.Lerp(w * 0.22f, w * 0.78f, t);
                float y = h * 0.43f - Mathf.Sin(t * Mathf.PI) * h * 0.08f;
                DrawEllipse(px, w, h, new Vector2(x, y), w * 0.035f, h * 0.045f, Color.black);
            }

            for (int i = 0; i < 7; i++)
            {
                float x = w * (0.3f + i * 0.067f);
                DrawEllipse(px, w, h, new Vector2(x, h * 0.41f), w * 0.025f, h * 0.05f, new Color(0.96f, 0.96f, 0.91f));
            }
        }

        private static void DrawEllipse(Color[] px, int w, int h, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(center.x + rx));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(center.y + ry));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x - center.x) / Mathf.Max(0.001f, rx);
                    float dy = (y - center.y) / Mathf.Max(0.001f, ry);
                    if (dx * dx + dy * dy <= 1f) px[y * w + x] = color;
                }
            }
        }

        private static Texture2D NewTileable(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            return tex;
        }
    }
}
