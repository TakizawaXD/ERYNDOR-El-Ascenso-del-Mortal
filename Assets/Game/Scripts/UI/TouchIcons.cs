using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The icons of the touch buttons (v1.1.0): no words, one clear picture per action, drawn once in code from
    /// simple shapes (smooth edges, a dark rim so they read over any ground). White, tinted by the button.</summary>
    public static class TouchIcons
    {
        const int N = 64;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ------------------------------------------------------------ shapes (coordinates -1..1, y up)
        static float Circle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;
        static float Ring(Vector2 p, Vector2 c, float r, float w) => Mathf.Abs(Vector2.Distance(p, c) - r) - w;
        static float Box(Vector2 p, Vector2 c, Vector2 half)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x) - half.x, Mathf.Abs(p.y - c.y) - half.y);
            return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }
        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float E(Vector2 u, Vector2 v) => (v.x - u.x) * (p.y - u.y) - (v.y - u.y) * (p.x - u.x);
            float e0 = E(a, b), e1 = E(b, c), e2 = E(c, a);
            bool inside = (e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0);
            float d = Mathf.Min(Seg(p, a, b, 0), Mathf.Min(Seg(p, b, c, 0), Seg(p, c, a, 0)));
            return inside ? -d : d;
        }
        static float U(params float[] d) { float m = float.MaxValue; foreach (var x in d) m = Mathf.Min(m, x); return m; }
        static float Cut(float a, float b) => Mathf.Max(a, -b);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        static readonly Dictionary<string, Func<Vector2, float>> Shapes = new Dictionary<string, Func<Vector2, float>>
        {
            ["attack"] = p => U(Tri(p, V(0.55f, 0.75f), V(0.75f, 0.55f), V(-0.25f, -0.35f)) - 0.02f, Tri(p, V(0.55f, 0.75f), V(0.75f, 0.55f), V(-0.35f, -0.25f)),
                                Seg(p, V(-0.45f, -0.15f), V(-0.15f, -0.45f), 0.08f), Seg(p, V(-0.35f, -0.35f), V(-0.62f, -0.62f), 0.07f), Circle(p, V(-0.68f, -0.68f), 0.1f)),
            ["heavy"] = p => U(Seg(p, V(-0.55f, -0.65f), V(0.25f, 0.15f), 0.08f), Box(Rot(p, V(0.3f, 0.3f), -45), V(0.3f, 0.3f), V(0.38f, 0.2f))),
            ["bow"] = p => U(p.x > -0.35f ? Ring(p, V(-0.35f, 0f), 0.72f, 0.07f) : 9f,Seg(p, V(-0.35f, 0.72f), V(-0.35f, -0.72f), 0.03f),
                             Seg(p, V(-0.6f, 0f), V(0.55f, 0f), 0.05f), Tri(p, V(0.75f, 0f), V(0.5f, 0.14f), V(0.5f, -0.14f))),
            ["magic"] = p => U(Star(p, V(0.1f, 0.15f), 0.55f, 0.22f), Circle(p, V(-0.55f, -0.5f), 0.12f), Circle(p, V(0.6f, -0.6f), 0.08f), Circle(p, V(-0.6f, 0.55f), 0.07f)),
            ["roll"] = p => U(Cut(Ring(p, V(0, 0), 0.55f, 0.1f), Box(p, V(0.35f, 0.35f), V(0.35f, 0.35f))), Tri(p, V(0.2f, 0.75f), V(0.2f, 0.3f), V(0.6f, 0.55f)),
                              Seg(p, V(-0.75f, -0.75f), V(-0.35f, -0.75f), 0.05f), Seg(p, V(-0.8f, -0.55f), V(-0.55f, -0.55f), 0.04f)),
            ["block"] = p => Shield(p, 1f),
            ["sheathe"] = p => U(Tri(p, V(-0.16f, 0.2f), V(0.16f, 0.2f), V(0f, -0.85f)), Box(p, V(0f, 0.28f), V(0.42f, 0.08f)), Box(p, V(0f, 0.55f), V(0.08f, 0.24f)), Circle(p, V(0f, 0.8f), 0.12f)),
            ["parry"] = p => U(Cut(Shield(p, 0.85f), Seg(p, V(-0.1f, 0.5f), V(0.15f, -0.45f), 0.08f)), Tri(p, V(0.35f, 0.85f), V(0.1f, 0.25f), V(0.45f, 0.35f)) , Tri(p, V(0.45f, 0.35f), V(0.2f, 0.4f), V(0.3f, -0.15f))),
            ["use"] = p => U(Box(p, V(0f, -0.25f), V(0.4f, 0.32f)) - 0.12f, Seg(p, V(-0.3f, -0.1f), V(-0.3f, 0.45f), 0.1f), Seg(p, V(-0.08f, -0.1f), V(-0.08f, 0.62f), 0.1f),
                             Seg(p, V(0.14f, -0.1f), V(0.14f, 0.58f), 0.1f), Seg(p, V(0.34f, -0.1f), V(0.34f, 0.42f), 0.09f), Seg(p, V(0.45f, -0.35f), V(0.7f, 0.05f), 0.1f)),
            ["potion"] = p => U(Circle(p, V(0f, -0.25f), 0.5f), Box(p, V(0f, 0.38f), V(0.16f, 0.22f)), Box(p, V(0f, 0.66f), V(0.24f, 0.08f))),
            ["cycle"] = p => U(Cut(Ring(p, V(0, 0), 0.5f, 0.09f), Box(p, V(0, 0), V(0.9f, 0.12f))), Tri(p, V(0.38f, 0.12f), V(0.75f, 0.12f), V(0.56f, -0.2f)), Tri(p, V(-0.38f, -0.12f), V(-0.75f, -0.12f), V(-0.56f, 0.2f))),
            ["pause"] = p => U(Box(p, V(-0.25f, 0), V(0.13f, 0.5f)) - 0.03f, Box(p, V(0.25f, 0), V(0.13f, 0.5f)) - 0.03f),
            ["menu"] = p => U(Box(p, V(-0.32f, 0.32f), V(0.2f, 0.2f)) - 0.04f, Box(p, V(0.32f, 0.32f), V(0.2f, 0.2f)) - 0.04f, Box(p, V(-0.32f, -0.32f), V(0.2f, 0.2f)) - 0.04f, Box(p, V(0.32f, -0.32f), V(0.2f, 0.2f)) - 0.04f),
            ["map"] = p => Cut(U(Tri(p, V(-0.7f, 0.55f), V(-0.25f, 0.7f), V(-0.25f, -0.7f)), Tri(p, V(-0.7f, 0.55f), V(-0.7f, -0.55f), V(-0.25f, -0.7f)),
                                 Box(p, V(0f, 0f), V(0.22f, 0.62f)), Tri(p, V(0.25f, 0.7f), V(0.7f, 0.55f), V(0.7f, -0.55f)), Tri(p, V(0.25f, 0.7f), V(0.25f, -0.7f), V(0.7f, -0.55f))),
                               U(Seg(p, V(-0.25f, 0.7f), V(-0.25f, -0.7f), 0.03f), Seg(p, V(0.25f, 0.7f), V(0.25f, -0.7f), 0.03f), Ring(p, V(0.45f, 0.1f), 0.12f, 0.035f))),
            ["journal"] = p => Cut(Box(p, V(0f, 0f), V(0.55f, 0.7f)) - 0.05f, U(Box(p, V(-0.42f, 0f), V(0.04f, 0.72f)), Seg(p, V(-0.2f, 0.3f), V(0.38f, 0.3f), 0.04f), Seg(p, V(-0.2f, 0.08f), V(0.38f, 0.08f), 0.04f), Seg(p, V(-0.2f, -0.14f), V(0.25f, -0.14f), 0.04f))),
            ["bag"] = p => U(Circle(p, V(0f, -0.28f), 0.55f), Box(p, V(0f, 0.3f), V(0.14f, 0.12f)), Tri(p, V(-0.12f, 0.36f), V(-0.5f, 0.72f), V(-0.02f, 0.62f)), Tri(p, V(0.12f, 0.36f), V(0.5f, 0.72f), V(0.02f, 0.62f)), Seg(p, V(-0.3f, 0.22f), V(0.3f, 0.22f), 0.06f)),
            ["sheet"] = p => U(Circle(p, V(0f, 0.38f), 0.28f), Cut(Circle(p, V(0f, -0.6f), 0.62f), Box(p, V(0f, -1.1f), V(1f, 0.4f)))),
            ["tree"] = p => U(Circle(p, V(0f, 0.25f), 0.48f), Circle(p, V(-0.35f, 0f), 0.3f), Circle(p, V(0.35f, 0f), 0.3f), Box(p, V(0f, -0.45f), V(0.1f, 0.35f))),
            ["build"] = p => Cut(U(Tri(p, V(-0.75f, 0.1f), V(0.75f, 0.1f), V(0f, 0.72f)), Box(p, V(0f, -0.3f), V(0.52f, 0.4f))), U(Box(p, V(0f, -0.45f), V(0.13f, 0.25f)), Box(p, V(0.3f, -0.12f), V(0.09f, 0.09f)))),
            ["summon"] = p => Cut(U(Circle(p, V(0f, 0.12f), 0.55f), Box(p, V(0f, -0.45f), V(0.3f, 0.2f))),
                                  U(Circle(p, V(-0.22f, 0.1f), 0.15f), Circle(p, V(0.22f, 0.1f), 0.15f), Tri(p, V(0f, -0.08f), V(-0.08f, -0.25f), V(0.08f, -0.25f)), Seg(p, V(-0.1f, -0.5f), V(-0.1f, -0.66f), 0.03f), Seg(p, V(0.1f, -0.5f), V(0.1f, -0.66f), 0.03f))),
            ["up"] = p => Tri(p, V(0f, 0.6f), V(-0.6f, -0.35f), V(0.6f, -0.35f)) - 0.04f,
            ["down"] = p => Tri(p, V(0f, -0.6f), V(-0.6f, 0.35f), V(0.6f, 0.35f)) - 0.04f,
            ["left"] = p => Tri(p, V(-0.6f, 0f), V(0.35f, 0.6f), V(0.35f, -0.6f)) - 0.04f,
            ["right"] = p => Tri(p, V(0.6f, 0f), V(-0.35f, 0.6f), V(-0.35f, -0.6f)) - 0.04f,
            ["ok"] = p => U(Seg(p, V(-0.55f, 0f), V(-0.15f, -0.42f), 0.12f), Seg(p, V(-0.15f, -0.42f), V(0.6f, 0.5f), 0.12f)),
            ["back"] = p => U(Cut(Ring(p, V(0.05f, -0.05f), 0.45f, 0.1f), Box(p, V(-0.5f, -0.3f), V(0.55f, 0.35f))), Tri(p, V(-0.7f, 0.4f), V(-0.15f, 0.75f), V(-0.15f, 0.05f))),
            ["loadout"] = p => U(Box(p, V(-0.45f, 0.45f), V(0.17f, 0.17f)) - 0.03f, Box(p, V(-0.45f, 0f), V(0.17f, 0.17f)) - 0.03f, Box(p, V(-0.45f, -0.45f), V(0.17f, 0.17f)) - 0.03f,
                                 Seg(p, V(-0.1f, 0.45f), V(0.65f, 0.45f), 0.07f), Seg(p, V(-0.1f, 0f), V(0.65f, 0f), 0.07f), Seg(p, V(-0.1f, -0.45f), V(0.65f, -0.45f), 0.07f)),
            ["one"] = p => Pips(p, 1), ["two"] = p => Pips(p, 2), ["three"] = p => Pips(p, 3),
        };

        static Vector2 Rot(Vector2 p, Vector2 c, float deg)
        {
            float a = -deg * Mathf.Deg2Rad, s = Mathf.Sin(a), co = Mathf.Cos(a);
            Vector2 d = p - c;
            return c + new Vector2(d.x * co - d.y * s, d.x * s + d.y * co);
        }

        static float Shield(Vector2 p, float k)
        {
            float top = Box(p, V(0f, 0.25f * k), V(0.55f * k, 0.42f * k)) - 0.05f;
            float tip = Tri(p, V(-0.6f * k, -0.1f * k), V(0.6f * k, -0.1f * k), V(0f, -0.8f * k));
            return Cut(U(top, tip), U(Seg(p, V(0f, 0.55f * k), V(0f, -0.55f * k), 0.05f), Seg(p, V(-0.4f * k, 0.2f * k), V(0.4f * k, 0.2f * k), 0.05f)));
        }

        static float Star(Vector2 p, Vector2 c, float r, float ri)
        {
            float best = float.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                float a0 = Mathf.PI / 2 + i * 2 * Mathf.PI / 5, a1 = a0 + Mathf.PI / 5, a2 = a0 - Mathf.PI / 5;
                Vector2 tip = c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                Vector2 v1 = c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * ri, v2 = c + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * ri;
                best = Mathf.Min(best, Tri(p, tip, v1, v2), Tri(p, c, v1, v2));
            }
            return best;
        }

        static float Pips(Vector2 p, int n)
        {
            float d = float.MaxValue;
            for (int i = 0; i < n; i++) d = Mathf.Min(d, Circle(p, V((i - (n - 1) / 2f) * 0.45f, 0f), 0.17f));
            return d;
        }

        /// <summary>The icon of this name (cached).</summary>
        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var sp) && sp) return sp;
            if (!Shapes.TryGetValue(name, out var f)) f = Shapes["menu"];
            var alpha = new float[N * N];
            const int SS = 3;                                     // supersampled edges
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float a = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / SS) / N * 2f - 1f, (y + (sy + 0.5f) / SS) / N * 2f - 1f) * 1.12f;
                            if (f(p) <= 0f) a += 1f;
                        }
                    alpha[y * N + x] = a / (SS * SS);
                }
            // a dark rim two pixels wide, so the white icon reads over grass, snow and sand alike
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float a = alpha[y * N + x], rim = 0;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= N || yy >= N || dx * dx + dy * dy > 5) continue;
                            rim = Mathf.Max(rim, alpha[yy * N + xx]);
                        }
                    float shade = Mathf.Lerp(0.08f, 1f, a);
                    byte v = (byte)(255 * shade);
                    px[y * N + x] = new Color32(v, v, v, (byte)(255 * Mathf.Max(a, rim * 0.6f)));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "touch_" + name };
            tex.SetPixels32(px); tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            Cache[name] = sp;
            return sp;
        }
    }
}
