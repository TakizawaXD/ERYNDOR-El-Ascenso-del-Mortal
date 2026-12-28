using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The cats (v1.1.0), drawn in code - our own art, no pack. A side view on a 28x20 canvas (16 px per unit like
    /// everything else): body, haunch, chest, head with two ears (pink inside), eyes with a pupil and a glint, nose, a pale
    /// muzzle, whiskers, four legs with paws, a long tail; lit from above with a darker belly side and a dark rim. Eight
    /// coats (ginger tabby, black, white, grey tabby, calico, siamese, tortoiseshell, tuxedo); tamed cats wear a red collar
    /// with a gold bell. Poses: idle (tail sway and a blink), walk, run, sit, scratch (paw up, claws out), sleep (curled).
    /// Sprites face right with the pivot at the feet.</summary>
    public static class CatArt
    {
        public const int W = 28, H = 20;

        public static readonly string[] CoatNames = { "atigrado naranja", "negro", "blanco", "atigrado gris", "calicó", "siamés", "carey", "esmoquin" };
        public static int Coats => CoatNames.Length;

        public class Set
        {
            public Sprite[] idle, walk, run, sit, scratch, sleep;
        }

        static readonly Dictionary<int, Set> Cache = new Dictionary<int, Set>();

        public static Set Get(int coat, bool collar)
        {
            coat = Mathf.Abs(coat) % Coats;
            int key = coat * 2 + (collar ? 1 : 0);
            if (Cache.TryGetValue(key, out var s) && s.idle[0] != null) return s;
            s = new Set
            {
                idle = new[] { Draw(coat, collar, Pose.Stand(0, -1)), Draw(coat, collar, Pose.Stand(0, 0)), Draw(coat, collar, Pose.Stand(0, 1)), Draw(coat, collar, Pose.Stand(0, 0, blink: true)) },
                walk = new[] { Draw(coat, collar, Pose.Stand(1, 0)), Draw(coat, collar, Pose.Stand(2, 1)), Draw(coat, collar, Pose.Stand(3, 0)), Draw(coat, collar, Pose.Stand(4, -1)) },
                run = new[] { Draw(coat, collar, Pose.Run(0)), Draw(coat, collar, Pose.Run(1)), Draw(coat, collar, Pose.Run(2)), Draw(coat, collar, Pose.Run(3)) },
                sit = new[] { Draw(coat, collar, Pose.Sit(false)), Draw(coat, collar, Pose.Sit(true)) },
                scratch = new[] { Draw(coat, collar, Pose.Scratch(0)), Draw(coat, collar, Pose.Scratch(1)), Draw(coat, collar, Pose.Scratch(2)) },
                sleep = new[] { Draw(coat, collar, Pose.Sleep(0)), Draw(coat, collar, Pose.Sleep(1)) },
            };
            Cache[key] = s;
            return s;
        }

        // ================================================================ poses
        struct Leg { public Vector2 top, foot; public bool far; }

        class Pose
        {
            public Vector2 body = new Vector2(12, 8.2f); public float bodyRx = 7.2f, bodyRy = 3.5f;
            public Vector2 head = new Vector2(20.5f, 11.5f); public float headR = 3.9f;
            public List<Leg> legs = new List<Leg>();
            public List<Vector2> tail = new List<Vector2>();
            public bool eyesShut, mouthOpen, curled, sitting;
            public Vector2? paw;                               // the scratching paw's tip
            public float earTilt;

            static List<Vector2> Tail(Vector2 root, float sway, float lift)
            {
                var t = new List<Vector2>();
                for (int i = 0; i <= 10; i++)
                {
                    float u = i / 10f;
                    t.Add(root + new Vector2(-u * 4.2f + Mathf.Sin(u * 2.6f) * sway * u, u * lift + Mathf.Sin(u * 3.1f) * 1.2f * u));
                }
                return t;
            }

            public static Pose Stand(int step, int sway, bool blink = false)
            {
                var p = new Pose { eyesShut = blink };
                float[] lift = { 0, 1, 0, 0, 1 }; float[] swing = { 0, 1.3f, 0, -1.3f, 0 };
                float bob = step == 2 || step == 4 ? 0.4f : 0f;
                p.body.y += bob; p.head.y += bob;
                // far legs first (darker), then near
                p.legs.Add(new Leg { top = new Vector2(7.5f, 7f), foot = new Vector2(7.5f - swing[step], 1 + lift[(step + 2) % 5]), far = true });
                p.legs.Add(new Leg { top = new Vector2(16.5f, 7f), foot = new Vector2(16.5f + swing[step], 1 + lift[step]), far = true });
                p.legs.Add(new Leg { top = new Vector2(6f, 7f), foot = new Vector2(6f + swing[step], 1 + lift[step]) });
                p.legs.Add(new Leg { top = new Vector2(15f, 7f), foot = new Vector2(15f - swing[step], 1 + lift[(step + 2) % 5]) });
                p.tail = Tail(new Vector2(5.2f, 9.6f + bob), sway * 1.4f, 7f);
                return p;
            }

            public static Pose Run(int f)
            {
                var p = new Pose { bodyRx = 7.8f, bodyRy = 3.1f };
                p.earTilt = -0.8f;
                float stretch = f == 1 || f == 3 ? 1.6f : -0.6f;
                p.body = new Vector2(12.5f, 8.6f + (f == 1 ? 0.6f : 0)); p.head = new Vector2(21.3f + stretch * 0.2f, 10.6f + (f == 1 ? 0.6f : 0));
                Vector2[][] feet =
                {
                    new[] { new Vector2(4, 1), new Vector2(5.5f, 1), new Vector2(17, 2), new Vector2(18.5f, 1) },
                    new[] { new Vector2(1.5f, 3), new Vector2(3, 2.5f), new Vector2(21, 3), new Vector2(22.5f, 2.5f) },
                    new[] { new Vector2(9, 1), new Vector2(10, 2), new Vector2(13, 1), new Vector2(14, 2) },
                    new[] { new Vector2(2.5f, 2), new Vector2(4, 1), new Vector2(20, 1), new Vector2(21.5f, 2) },
                };
                var ft = feet[f % 4];
                p.legs.Add(new Leg { top = new Vector2(7.5f, 7.6f), foot = ft[0], far = true });
                p.legs.Add(new Leg { top = new Vector2(16.8f, 7.6f), foot = ft[2], far = true });
                p.legs.Add(new Leg { top = new Vector2(6.3f, 7.6f), foot = ft[1] });
                p.legs.Add(new Leg { top = new Vector2(15.6f, 7.6f), foot = ft[3] });
                p.tail = Tail(new Vector2(5f, 9.6f), f % 2 == 0 ? 0.6f : -0.6f, 2.2f);
                return p;
            }

            public static Pose Sit(bool blink)
            {
                var p = new Pose { sitting = true, eyesShut = blink, bodyRx = 4.6f, bodyRy = 4.6f };
                p.body = new Vector2(12, 6); p.head = new Vector2(16.2f, 13.6f);
                p.legs.Add(new Leg { top = new Vector2(15.6f, 9f), foot = new Vector2(16.6f, 1), far = true });
                p.legs.Add(new Leg { top = new Vector2(14.6f, 9f), foot = new Vector2(15.2f, 1) });
                p.legs.Add(new Leg { top = new Vector2(10.5f, 3f), foot = new Vector2(12.5f, 1) });   // the folded hind paw
                var t = new List<Vector2>();
                for (int i = 0; i <= 10; i++) { float u = i / 10f; t.Add(new Vector2(8.2f + u * 9.5f, 1.6f + Mathf.Sin(u * 3.1f) * 0.6f - u * 0.2f)); }
                p.tail = t;
                return p;
            }

            public static Pose Scratch(int f)
            {
                var p = Stand(0, 0);
                p.mouthOpen = f > 0; p.earTilt = -1.2f;
                p.body = new Vector2(12.4f, 8f); p.head = new Vector2(20.8f, 11.2f - (f == 2 ? 0.6f : 0));
                p.legs.RemoveAt(3);                             // the near front leg becomes the swiping paw
                Vector2[] tips = { new Vector2(22.5f, 14.5f), new Vector2(26f, 10.5f), new Vector2(24.5f, 5.5f) };
                p.paw = tips[f % 3];
                p.tail = Tail(new Vector2(5.2f, 9.6f), 0f, 9f);  // bristling straight up
                return p;
            }

            public static Pose Sleep(int f)
            {
                var p = new Pose { curled = true, eyesShut = true, bodyRx = 7.5f, bodyRy = 3.6f + f * 0.25f };
                p.body = new Vector2(13, 4.6f); p.head = new Vector2(19.2f, 5f); p.headR = 3.4f;
                var t = new List<Vector2>();
                for (int i = 0; i <= 12; i++) { float a = Mathf.PI * (1.05f + i / 12f * 0.85f); t.Add(new Vector2(13 + Mathf.Cos(a) * 7.6f, 4.2f + Mathf.Sin(a) * 2.6f)); }
                p.tail = t;
                return p;
            }
        }

        // ================================================================ coats
        struct Coat { public Color32 baseC, dark, light, eye; public int pattern; }   // pattern: 0 plain, 1 stripes, 2 patches, 3 points, 4 mottled, 5 tuxedo

        static Coat CoatOf(int i)
        {
            switch (i)
            {
                case 0: return new Coat { baseC = C(232, 142, 62), dark = C(170, 86, 34), light = C(252, 224, 186), eye = C(120, 200, 90), pattern = 1 };
                case 1: return new Coat { baseC = C(42, 38, 50), dark = C(24, 22, 30), light = C(70, 66, 82), eye = C(240, 210, 70), pattern = 0 };
                case 2: return new Coat { baseC = C(240, 238, 232), dark = C(196, 194, 204), light = C(255, 255, 255), eye = C(110, 170, 250), pattern = 0 };
                case 3: return new Coat { baseC = C(142, 146, 156), dark = C(86, 88, 98), light = C(214, 214, 220), eye = C(230, 190, 70), pattern = 1 };
                case 4: return new Coat { baseC = C(244, 240, 232), dark = C(40, 36, 44), light = C(232, 140, 60), eye = C(150, 200, 80), pattern = 2 };
                case 5: return new Coat { baseC = C(238, 224, 198), dark = C(84, 62, 52), light = C(250, 244, 228), eye = C(90, 160, 250), pattern = 3 };
                case 6: return new Coat { baseC = C(46, 38, 40), dark = C(26, 20, 22), light = C(210, 120, 50), eye = C(230, 170, 60), pattern = 4 };
                default: return new Coat { baseC = C(36, 34, 42), dark = C(20, 18, 24), light = C(244, 242, 238), eye = C(140, 210, 110), pattern = 5 };
            }
        }

        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        static Color32 Mul(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; return (h & 0xffff) / 65535f; }

        enum Part { None, Body, Head, Leg, FarLeg, Tail, Ear, EarIn, Muzzle }

        /// <summary>The coat colour of one pixel of one body part (pattern, belly, points), before the light.</summary>
        static Color32 Fur(Coat c, Part part, int x, int y, Pose p)
        {
            Color32 col = c.baseC;
            bool belly = (part == Part.Body && y < p.body.y - p.bodyRy * 0.25f) || part == Part.Muzzle;
            switch (c.pattern)
            {
                case 1:   // tabby: stripes across the back, rings on the tail and legs, an M on the brow
                    if (part == Part.Body && !belly && Mathf.Sin(x * 1.35f + y * 0.35f) > 0.45f) col = c.dark;
                    if (part == Part.Tail && Mathf.Sin(x * 1.6f + y * 1.6f) > 0.5f) col = c.dark;
                    if ((part == Part.Leg || part == Part.FarLeg) && y > 2 && (y % 3) == 0) col = c.dark;
                    if (part == Part.Head && y > p.head.y + 1 && ((x + y) % 2 == 0) && Mathf.Abs(x - p.head.x) < 2.2f) col = c.dark;
                    if (belly || (part == Part.Body && y < p.body.y - p.bodyRy * 0.4f)) col = c.light;
                    break;
                case 2:   // calico: white with orange and black patches
                    float n = Hash(x / 3, y / 3, 7);
                    if (part != Part.Muzzle && !belly) col = n < 0.3f ? c.light : n < 0.55f ? c.dark : c.baseC;
                    if (part == Part.Tail) col = (x / 3) % 2 == 0 ? c.dark : c.light;
                    break;
                case 3:   // siamese: cream body, dark face mask, ears, legs and tail
                    if (part == Part.Tail || part == Part.Leg || part == Part.FarLeg || part == Part.Ear) col = c.dark;
                    if (part == Part.Head && Vector2.Distance(new Vector2(x, y), p.head + new Vector2(1.8f, -0.8f)) < 2.6f) col = c.dark;
                    if (part == Part.Muzzle) col = Mul(c.dark, 1.2f);
                    break;
                case 4:   // tortoiseshell: black and orange mottled
                    if (Hash(x / 2, y / 2, 11) < 0.38f) col = c.light;
                    break;
                case 5:   // tuxedo: black with a white chest, paws and muzzle
                    if (part == Part.Muzzle || (part == Part.Body && x > p.body.x + 2 && y < p.body.y + 1)) col = c.light;
                    if ((part == Part.Leg || part == Part.FarLeg) && y <= 2) col = c.light;
                    break;
                default:
                    if (belly) col = Mul(c.baseC, c.baseC.r > 200 ? 1f : 1.25f);
                    break;
            }
            if (c.pattern == 0 && part == Part.Muzzle) col = Mul(c.baseC, c.baseC.r > 200 ? 1f : 1.35f);
            if (part == Part.EarIn) col = C(236, 150, 160);
            if (part == Part.FarLeg) col = Mul(col, 0.72f);
            return col;
        }

        // ================================================================ drawing
        static Sprite Draw(int coatIndex, bool collar, Pose p)
        {
            var coat = CoatOf(coatIndex);
            var part = new Part[W * H];
            var light = new float[W * H];

            void Put(int x, int y, Part what, float shade) { if (x < 0 || y < 0 || x >= W || y >= H) return; part[y * W + x] = what; light[y * W + x] = shade; }
            void Ellipse(Vector2 c, float rx, float ry, Part what)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - c.x) / rx, dy = (y + 0.5f - c.y) / ry;
                        if (dx * dx + dy * dy <= 1f) Put(x, y, what, 1.08f + 0.22f * Mathf.Clamp(dy, -1, 1) - 0.06f * Mathf.Clamp(dx, -1, 1));
                    }
            }
            void Line(Vector2 a, Vector2 b, float r, Part what)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        Vector2 q = new Vector2(x + 0.5f, y + 0.5f), ab = b - a;
                        float h = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.001f, Vector2.Dot(ab, ab)));
                        if ((q - a - ab * h).magnitude <= r) Put(x, y, what, 1f - 0.1f * (1 - h));
                    }
            }
            void Tri(Vector2 a, Vector2 b, Vector2 c, Part what)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        Vector2 q = new Vector2(x + 0.5f, y + 0.5f);
                        float e0 = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x), e1 = (c.x - b.x) * (q.y - b.y) - (c.y - b.y) * (q.x - b.x), e2 = (a.x - c.x) * (q.y - c.y) - (a.y - c.y) * (q.x - c.x);
                        if ((e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0)) Put(x, y, what, 1.1f);
                    }
            }

            // back to front: far legs, tail, body, near legs, head
            foreach (var l in p.legs) if (l.far) { Line(l.top, l.foot + Vector2.up * 0.5f, 1.05f, Part.FarLeg); }
            for (int i = 0; i < p.tail.Count - 1; i++) Line(p.tail[i], p.tail[i + 1], Mathf.Lerp(1.25f, 0.95f, i / (float)p.tail.Count), Part.Tail);
            if (p.sitting)
            {
                Ellipse(p.body, p.bodyRx, p.bodyRy, Part.Body);                                      // the haunch
                Ellipse(new Vector2(14.6f, 9.6f), 2.9f, 4.2f, Part.Body);                            // the upright chest
            }
            else
            {
                Ellipse(p.body, p.bodyRx, p.bodyRy, Part.Body);
                if (!p.curled) { Ellipse(p.body + new Vector2(-p.bodyRx * 0.55f, 0.3f), 3.2f, 3.4f, Part.Body); Ellipse(p.body + new Vector2(p.bodyRx * 0.55f, 0.5f), 3f, 3.3f, Part.Body); }
            }
            foreach (var l in p.legs) if (!l.far) { Line(l.top, l.foot + Vector2.up * 0.5f, 1.15f, Part.Leg); }
            if (p.paw.HasValue) Line(new Vector2(17f, 8f), p.paw.Value, 1.15f, Part.Leg);
            // the head: skull, cheeks, muzzle, two ears
            Vector2 h = p.head; float r = p.headR;
            Vector2 e1a = h + new Vector2(-2.6f, 2.2f), e1t = h + new Vector2(-1.9f + p.earTilt, 5.6f), e1b = h + new Vector2(-0.2f, 3.2f);
            Vector2 e2a = h + new Vector2(0.4f, 3.3f), e2t = h + new Vector2(2.1f + p.earTilt, 5.9f), e2b = h + new Vector2(2.9f, 2.3f);
            if (!p.curled) { Tri(e1a, e1t, e1b, Part.Ear); Tri(e2a, e2t, e2b, Part.Ear); }
            else { Tri(h + new Vector2(-1.5f, 2f), h + new Vector2(-0.4f, 4.6f), h + new Vector2(1f, 2.4f), Part.Ear); }
            Ellipse(h, r * 1.05f, r * 0.92f, Part.Head);
            Ellipse(h + new Vector2(r * 0.65f, -r * 0.45f), r * 0.55f, r * 0.42f, Part.Muzzle);
            if (!p.curled)
            {
                Tri(Vector2.Lerp(e1a, e1t, 0.25f) + new Vector2(0.4f, 0), Vector2.Lerp(e1t, h, 0.15f), Vector2.Lerp(e1b, e1t, 0.3f), Part.EarIn);
                Tri(Vector2.Lerp(e2a, e2t, 0.3f), Vector2.Lerp(e2t, h, 0.15f), Vector2.Lerp(e2b, e2t, 0.25f) - new Vector2(0.4f, 0), Part.EarIn);
            }

            // colour + light
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var pt = part[y * W + x];
                    if (pt == Part.None) continue;
                    var c = Fur(coat, pt, x, y, p);
                    px[y * W + x] = pt == Part.EarIn ? c : Mul(c, light[y * W + x]);
                }

            // face details
            void Px(float fx, float fy, Color32 c) { int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy); if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }
            var ink = C(22, 16, 24);
            if (p.eyesShut)
            {
                Px(h.x + 0.3f, h.y + 0.2f, ink); Px(h.x + 1.3f, h.y + 0.2f, ink);
                if (!p.curled) { Px(h.x + 2.7f, h.y + 0.2f, ink); }
            }
            else
            {
                // near eye: iris, pupil slit, glint; far eye smaller
                Px(h.x + 0.6f, h.y + 0.9f, coat.eye); Px(h.x + 0.6f, h.y - 0.1f, coat.eye); Px(h.x + 1.6f, h.y + 0.9f, Mul(coat.eye, 0.8f));
                Px(h.x + 1.6f, h.y - 0.1f, ink);
                Px(h.x + 0.6f, h.y + 0.9f, C(255, 255, 240));
                Px(h.x + 2.9f, h.y + 0.4f, coat.eye); Px(h.x + 2.9f, h.y - 0.4f, ink);
            }
            Px(h.x + r * 0.95f, h.y - r * 0.28f, C(236, 120, 140));                                 // nose
            if (p.mouthOpen) { Px(h.x + r * 0.8f, h.y - r * 0.75f, C(150, 30, 40)); Px(h.x + r * 0.95f, h.y - r * 0.75f, C(255, 255, 255)); }
            else Px(h.x + r * 0.75f, h.y - r * 0.7f, Mul(ink, 2f));

            // claws
            if (p.paw.HasValue) { var t = p.paw.Value; Px(t.x + 0.6f, t.y + 0.6f, C(255, 255, 250)); Px(t.x + 1.1f, t.y - 0.2f, C(255, 255, 250)); Px(t.x + 0.6f, t.y - 0.9f, C(255, 255, 250)); }

            // collar and bell
            if (collar && !p.curled)
            {
                Vector2 n0 = h + new Vector2(-3.0f, -2.6f);
                for (int i = 0; i < 3; i++) Px(n0.x + i * 0.9f, n0.y - i * 0.3f, C(176, 30, 44));
                Px(n0.x + 1.9f, n0.y - 1.3f, C(255, 214, 80));
            }

            // the dark rim
            var outC = Mul(coat.dark, coat.dark.r < 60 ? 0.6f : 0.42f); outC = new Color32((byte)Mathf.Min(outC.r, 50), (byte)Mathf.Min(outC.g, 40), (byte)Mathf.Min(outC.b, 50), 255);
            var outPx = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (px[y * W + x].a > 0) continue;
                    bool edge = (x > 0 && px[y * W + x - 1].a > 0) || (x < W - 1 && px[y * W + x + 1].a > 0) || (y > 0 && px[(y - 1) * W + x].a > 0) || (y < H - 1 && px[(y + 1) * W + x].a > 0);
                    if (edge) outPx[y * W + x] = outC;
                }
            // whiskers poke out past the rim
            if (!p.curled)
            {
                var wc = new Color32(235, 235, 235, 190);
                void Wh(float fx, float fy) { int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy); if (x >= 0 && y >= 0 && x < W && y < H && outPx[y * W + x].a == 0) outPx[y * W + x] = wc; }
                Wh(h.x + r + 1.2f, h.y - r * 0.2f); Wh(h.x + r + 2.2f, h.y - r * 0.05f); Wh(h.x + r + 1.2f, h.y - r * 0.55f); Wh(h.x + r + 2.2f, h.y - r * 0.7f);
            }

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "cat" };
            tex.SetPixels32(outPx); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.02f), 16f);
        }

        /// <summary>A little pink heart (stroking).</summary>
        public static Sprite Heart()
        {
            if (_heart) return _heart;
            _heart = TownLife.Pixels(new[] { ".#.#.", "#####", "#####", ".###.", "..#.." }, new Color32(255, 110, 140, 255));
            return _heart;
        }
        static Sprite _heart;
    }
}
