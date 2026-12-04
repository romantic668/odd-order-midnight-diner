using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder.UI
{
    /// <summary>
    /// PLACEHOLDER UI ART. Every UI shape (rounded panels, circles, stars, small icons) is
    /// rasterised once at start-up from signed-distance functions, so the interface needs
    /// no imported textures and stays crisp. Sprites are white and tinted by Image.color.
    /// </summary>
    public static class UISprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Rounded => Get("rounded", () => Sliced(96, 30f, p => SdRoundBox(p, new Vector2(46f, 46f), 30f)));
        public static Sprite RoundedOutline => Get("rounded_outline", () => Sliced(96, 30f, p => Mathf.Abs(SdRoundBox(p, new Vector2(43f, 43f), 27f)) - 3f));
        public static Sprite Circle => Get("circle", () => Simple(128, p => p.magnitude - 60f));
        public static Sprite Ring => Get("ring", () => Simple(128, p => Mathf.Abs(p.magnitude - 50f) - 9f));
        public static Sprite Glow => Get("glow", () => Gradient(128));

        public static Sprite Star => Get("star", () => Simple(128, p => SdPolygon(p, StarPoints(5, 58f, 26f)) - 3f));
        public static Sprite Triangle => Get("triangle", () => Simple(64, p => SdPolygon(p, new[] { new Vector2(-26f, 20f), new Vector2(26f, 20f), new Vector2(0f, -24f) }) - 3f));
        public static Sprite Check => Get("check", () => Simple(96, p => Mathf.Min(SdSegment(p, new Vector2(-30f, -2f), new Vector2(-10f, -24f)), SdSegment(p, new Vector2(-10f, -24f), new Vector2(32f, 24f))) - 8f));
        public static Sprite Cross => Get("cross", () => Simple(96, p => Mathf.Min(SdSegment(p, new Vector2(-26f, -26f), new Vector2(26f, 26f)), SdSegment(p, new Vector2(-26f, 26f), new Vector2(26f, -26f))) - 8f));
        public static Sprite Pause => Get("pause", () => Simple(96, p => Mathf.Min(SdRoundBox(p - new Vector2(-17f, 0f), new Vector2(10f, 28f), 6f), SdRoundBox(p - new Vector2(17f, 0f), new Vector2(10f, 28f), 6f))));
        public static Sprite Play => Get("play", () => Simple(96, p => SdPolygon(p, new[] { new Vector2(-20f, -28f), new Vector2(-20f, 28f), new Vector2(30f, 0f) }) - 5f));

        public static Sprite Coin => Get("coin", () => Simple(128, p =>
        {
            float disc = p.magnitude - 58f;
            float groove = Mathf.Abs(p.magnitude - 42f) - 3.5f;
            float bar = SdRoundBox(p, new Vector2(5f, 20f), 4f);
            return Mathf.Max(disc, -Mathf.Min(groove, bar));
        }));

        public static Sprite Lock => Get("lock", () => Simple(128, p =>
        {
            float body = SdRoundBox(p - new Vector2(0f, -16f), new Vector2(40f, 32f), 10f);
            float shackle = Mathf.Max(Mathf.Abs((p - new Vector2(0f, 14f)).magnitude - 26f) - 8f, -(p.y - 10f));
            float keyhole = (p - new Vector2(0f, -14f)).magnitude - 9f;
            return Mathf.Max(Mathf.Min(body, shackle), -keyhole);
        }));

        public static Sprite Camera => Get("camera", () => Simple(128, p =>
        {
            float body = SdRoundBox(p - new Vector2(0f, -6f), new Vector2(52f, 34f), 10f);
            float bump = SdRoundBox(p - new Vector2(-18f, 32f), new Vector2(16f, 10f), 5f);
            float lensHole = Mathf.Abs((p - new Vector2(0f, -6f)).magnitude - 17f) - 5f;
            return Mathf.Max(Mathf.Min(body, bump), -lensHole);
        }));

        public static Sprite Person => Get("person", () => Simple(128, p =>
        {
            float head = (p - new Vector2(0f, 28f)).magnitude - 22f;
            float body = SdRoundBox(p - new Vector2(0f, -30f), new Vector2(34f, 24f), 22f);
            return Mathf.Min(head, body);
        }));

        public static Sprite Heart => Get("heart", () => Simple(128, p =>
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
            float lobes = (q - new Vector2(22f, 16f)).magnitude - 30f;
            float tip = SdPolygon(q, new[] { new Vector2(0f, -50f), new Vector2(48f, 0f), new Vector2(0f, 26f) });
            return Mathf.Min(lobes, tip) - 1f;
        }));

        // ------------------------------------------------------------- generation

        private static Sprite Get(string key, Func<Sprite> build)
        {
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            sprite = build();
            sprite.name = "ui_" + key;
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D Rasterise(int size, Func<Vector2, float> sdf)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float alpha = Mathf.Clamp01(0.5f - sdf(p));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Sprite Simple(int size, Func<Vector2, float> sdf)
        {
            var texture = Rasterise(size, sdf);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite Sliced(int size, float radius, Func<Vector2, float> sdf)
        {
            var texture = Rasterise(size, sdf);
            float border = radius + 6f;
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static Sprite Gradient(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // ------------------------------------------------- signed-distance helpers

        private static float SdRoundBox(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        private static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float sign = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) sign = -sign;
            }
            return sign * Mathf.Sqrt(d);
        }

        private static Vector2[] StarPoints(int points, float outer, float inner)
        {
            var result = new Vector2[points * 2];
            for (int i = 0; i < result.Length; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                float r = i % 2 == 0 ? outer : inner;
                result[i] = new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            }
            return result;
        }
    }
}
