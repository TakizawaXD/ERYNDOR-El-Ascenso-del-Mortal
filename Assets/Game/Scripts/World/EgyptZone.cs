using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>La Pirámide de las Dunas (2026-12-07): in the Dunas del Oasis of the Southern Lands stands a stepped pyramid
    /// of sandstone you can climb. Four tiers, each a terrace you walk around; a staircase cut in the middle of the south
    /// face takes you from one to the next, up to the summit, where the first climb is rewarded. An avenue of columns
    /// between two obelisks leads to it, two stone lions keep its foot, and the dead of the tombs guard it.
    /// Everything (picture, cliffs, scenery) is made here when the world loads.</summary>
    public class EgyptZone : MonoBehaviour
    {
        // the pyramid's footprint: cells x 420..446, south rows 501..522 -> world x 420..446, y -523..-501
        static readonly Vector2 Origin = new Vector2(420f, -523f);
        const float W = 26f, H = 22f, Face = 1.5f, StepX = 3f, StepB = 3f, StepT = 1.5f;
        const int Tiers = 4;
        const float StairL = 12f, StairR = 14f;
        const int Px = 16;
        const string Flag = "pyramid_top";

        WorldInfo _wi;
        bool _rewarded;

        static float L(int k) => StepX * k;
        static float R(int k) => W - StepX * k;
        static float B(int k) => StepB * k;
        static float T(int k) => H - StepT * k;

        public static void Schedule(WorldInfo wi)
        {
            if (wi.southRows <= 0 || FindAnyObjectByType<EgyptZone>() != null) return;
            // the ground under it and its avenue: no dune grass or palms through the stones
            for (int r = 498; r <= 540; r++)
                for (int x = 414; x <= 452; x++) SouthLands.SetEntity(x, r, ' ');
            var go = new GameObject("EgyptZone");
            go.transform.SetParent(wi.transform, false);
            go.AddComponent<EgyptZone>()._wi = wi;
        }

        void Start()
        {
            _rewarded = GameManager.State != null && GameManager.State.Has(Flag);
            WorldPrep.Run("Despertando el desierto", this, () => { BuildPyramid(); BuildCliffs(); BuildScenery(); BuildGuards(); });
        }

        // ---------------------------------------------------------------- collision
        void BuildCliffs()
        {
            int layer = 0;
            foreach (var tm in FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision") { layer = tm.gameObject.layer; break; }
            var go = new GameObject("PyramidCliffs");
            go.transform.SetParent(transform, false);
            go.layer = layer;
            for (int k = 0; k < Tiers; k++)
            {
                // west, north and east sides of the tier (open at the south: the face is there)
                var e = go.AddComponent<EdgeCollider2D>();
                e.points = new[] { P(L(k), B(k)), P(L(k), T(k)), P(R(k), T(k)), P(R(k), B(k)) };
                e.edgeRadius = 0.05f;
                // the south face, both sides of the stairs
                Box(go, L(k), B(k), StairL, B(k) + Face);
                Box(go, StairR, B(k), R(k), B(k) + Face);
            }
        }

        static Vector2 P(float x, float y) => Origin + new Vector2(x, y);

        static void Box(GameObject go, float x0, float y0, float x1, float y1)
        {
            if (x1 - x0 < 0.05f) return;
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(x1 - x0, y1 - y0);
            b.offset = Origin + new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
        }

        // ---------------------------------------------------------------- the picture
        static readonly Color Top = new Color(0.86f, 0.74f, 0.5f), TopDark = new Color(0.76f, 0.63f, 0.4f);
        static readonly Color FaceC = new Color(0.66f, 0.5f, 0.3f), FaceDark = new Color(0.5f, 0.36f, 0.2f);
        static readonly Color Rim = new Color(0.97f, 0.88f, 0.64f), Glyph = new Color(0.36f, 0.24f, 0.13f);
        static readonly Color Tread = new Color(0.92f, 0.82f, 0.58f), Riser = new Color(0.58f, 0.43f, 0.25f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f), GoldDark = new Color(0.78f, 0.55f, 0.14f);

        void BuildPyramid()
        {
            int w = Mathf.RoundToInt(W * Px), h = Mathf.RoundToInt(H * Px);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Pyramid" };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / Px, y = (j + 0.5f) / Px;
                    int k = -1;
                    for (int t = Tiers - 1; t >= 0; t--)
                        if (x >= L(t) && x < R(t) && y >= B(t) && y < T(t)) { k = t; break; }
                    if (k < 0) continue;
                    px[j * w + i] = Pixel(x, y, k, i, j);
                }
            // the capstone: a golden pyramidion on the summit
            float cx = W / 2f, cy = (B(Tiers - 1) + Face + T(Tiers - 1)) / 2f + 0.6f;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / Px - cx, y = (j + 0.5f) / Px - cy;
                    if (y < -0.9f || y > 1.1f) continue;
                    float half = 1.3f * (1.1f - y) / 2f;
                    if (Mathf.Abs(x) > half) continue;
                    var c = x < 0 ? Gold : GoldDark;
                    if (y < -0.75f) c = Color.Lerp(c, Color.black, 0.3f);
                    px[j * w + i] = c;
                }
            tex.SetPixels32(px); tex.Apply(false);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Px);
            var go = new GameObject("Pyramid");
            go.transform.SetParent(transform, false);
            go.transform.position = Origin;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = -88;
            WorldPictures.AddGround(sp, new Rect(Origin.x, Origin.y, W, H));
        }

        static Color32 Pixel(float x, float y, int k, int i, int j)
        {
            uint hh = (uint)(i * 73856093 ^ j * 19349663); hh = (hh ^ (hh >> 13)) * 1274126177u;
            float n = ((hh & 255) / 255f - 0.5f) * 0.05f;
            Color c;
            bool stairs = x >= StairL && x < StairR && y < B(Tiers - 1) + Face;
            bool face = y < B(k) + Face;
            if (stairs)
            {
                float s = y * 4f;                                         // four steps per cell
                float f = s - Mathf.Floor(s);
                c = f < 0.28f ? Riser : Tread;
                if (x < StairL + 0.15f || x > StairR - 0.15f) c = Color.Lerp(c, FaceDark, 0.6f);
            }
            else if (face)
            {
                float fy = y - B(k);
                c = Color.Lerp(FaceDark, FaceC, fy / Face);
                float course = fy * 4f; if (course - Mathf.Floor(course) < 0.12f) c = Color.Lerp(c, FaceDark, 0.5f);
                float brick = x + (Mathf.Floor(course) % 2) * 0.5f; if (brick - Mathf.Floor(brick) < 0.06f) c = Color.Lerp(c, FaceDark, 0.4f);
                // a band of carved signs along the base
                if (k == 0 && fy > 0.35f && fy < 1.1f)
                {
                    int gx = Mathf.FloorToInt(x * 2f), gy = Mathf.FloorToInt((fy - 0.35f) * 4f);
                    uint g = (uint)(gx * 2654435761u ^ gy * 40503u);
                    float lx = x * 2f - gx, ly = (fy - 0.35f) * 4f - gy;
                    bool mark = (g % 5) switch
                    {
                        0 => Mathf.Abs(lx - 0.5f) < 0.12f,                                     // a staff
                        1 => Mathf.Abs(Mathf.Sqrt((lx - 0.5f) * (lx - 0.5f) + (ly - 0.5f) * (ly - 0.5f)) - 0.3f) < 0.09f,   // a ring
                        2 => ly > 0.7f || Mathf.Abs(lx - 0.5f) < 0.1f,                         // a cross-bar
                        3 => Mathf.Abs(lx - ly) < 0.12f,                                       // a slash
                        _ => false,
                    };
                    if (mark) c = Glyph;
                }
            }
            else
            {
                // the terrace top: big slabs
                float sx = x - Mathf.Floor(x), sy = y * 1.5f - Mathf.Floor(y * 1.5f);
                c = Top;
                if (sx < 0.05f || sy < 0.07f) c = TopDark;
                if (y < B(k) + Face + 0.12f) c = Rim;                       // the sunlit lip of the terrace
                // the shade of the tier above on its east side
                if (k + 1 < Tiers && x >= R(k + 1) && x < R(k + 1) + 0.5f && y >= B(k + 1) && y < T(k + 1)) c = Color.Lerp(c, FaceDark, 0.35f);
                // the foot of the tier above, so every terrace reads: a dark line on its west side, a shadow line north
                if (k + 1 < Tiers && x >= L(k + 1) - 0.15f && x < L(k + 1) && y >= B(k + 1) && y < T(k + 1) + 0.15f) c = Color.Lerp(c, FaceDark, 0.55f);
                if (k + 1 < Tiers && y >= T(k + 1) && y < T(k + 1) + 0.15f && x >= L(k + 1) - 0.15f && x < R(k + 1) + 0.15f) c = Color.Lerp(c, FaceDark, 0.45f);
                // the outer rim of this tier on its west, north and east
                if (x < L(k) + 0.1f || x >= R(k) - 0.1f || y >= T(k) - 0.1f) c = Color.Lerp(c, Rim, 0.6f);
            }
            return new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
        }

        // ---------------------------------------------------------------- scenery: obelisks, an avenue of columns, two lions
        void BuildScenery()
        {
            float mid = W / 2f;
            Prop("Obelisk", Obelisk(), new Vector2(mid - 4.5f, -1.2f), new Vector2(0.8f, 0.5f));
            Prop("Obelisk", Obelisk(), new Vector2(mid + 4.5f, -1.2f), new Vector2(0.8f, 0.5f));
            Prop("Lion", Lion(false), new Vector2(mid - 8f, -1.4f), new Vector2(1.6f, 0.6f));
            Prop("Lion", Lion(true), new Vector2(mid + 8f, -1.4f), new Vector2(1.6f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float y = -4f - i * 3f;
                Prop("Column", Column(), new Vector2(mid - 2.8f, y), new Vector2(0.8f, 0.45f));
                Prop("Column", Column(), new Vector2(mid + 2.8f, y), new Vector2(0.8f, 0.45f));
            }
        }

        void Prop(string name, Sprite s, Vector2 local, Vector2 col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = Origin + local;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = 0; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = col; bc.offset = new Vector2(0, col.y / 2f);
        }

        static Sprite _obelisk, _column, _lionL, _lionR;

        static Sprite Make(int w, int h, System.Func<int, int, Color> f, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            tex.SetPixels32(px); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), Px);
        }

        static Sprite Obelisk() => _obelisk ??= Make(14, 64, (x, y) =>
        {
            // a tapering shaft on a plinth, a gilded tip, signs carved down its face
            if (y < 6) return x >= 1 && x <= 12 ? (y == 5 ? Rim : x < 4 ? FaceDark : FaceC) : Color.clear;
            float half = Mathf.Lerp(4.5f, 2.5f, (y - 6) / 48f);
            if (y >= 54) half = Mathf.Lerp(2.5f, 0f, (y - 54) / 10f);
            float dx = x - 6.5f;
            if (Mathf.Abs(dx) > half + 0.01f) return Color.clear;
            if (y >= 54) return dx < 0 ? Gold : GoldDark;
            Color c = dx < -half + 1.2f ? Top : dx > half - 1.2f ? FaceDark : FaceC;
            if (Mathf.Abs(dx) < 1f && y > 12 && y < 50 && (y % 7 == 0 || ((y / 7) % 2 == 0 && y % 7 == 3))) c = Glyph;
            return c;
        }, "Obelisk");

        static Sprite Column() => _column ??= Make(14, 40, (x, y) =>
        {
            float dx = x - 6.5f;
            if (y < 3) return Mathf.Abs(dx) < 6f ? (y == 2 ? Rim : FaceDark) : Color.clear;          // base
            if (y >= 33)                                                                             // lotus capital
            {
                float half = Mathf.Lerp(3.5f, 6.5f, (y - 33) / 6f);
                if (Mathf.Abs(dx) > half) return Color.clear;
                return y == 39 ? Rim : (x % 3 == 0 ? FaceDark : Top);
            }
            if (Mathf.Abs(dx) > 3.5f) return Color.clear;
            Color c = dx < -2f ? Top : dx > 2f ? FaceDark : FaceC;
            if (y % 8 == 0) c = Color.Lerp(c, FaceDark, 0.5f);
            if (Mathf.Abs(dx) < 1.2f && y % 8 == 4) c = Glyph;
            return c;
        }, "Column");

        static Sprite Lion(bool flip)
        {
            var s = flip ? _lionR : _lionL;
            if (s) return s;
            // a stone lion lying on a plinth, head up, looking out to the avenue
            s = Make(32, 26, (x, y) =>
            {
                int xx = flip ? 31 - x : x;
                if (y < 5) return xx >= 1 && xx <= 30 ? (y == 4 ? Rim : FaceDark) : Color.clear;            // plinth
                bool body = y < 12 && xx >= 3 && xx <= 24 && !(y > 9 && xx < 6);                          // the lying body
                bool paws = y < 7 && xx >= 22 && xx <= 30;
                float hx = xx - 23.5f, hy = y - 15.5f;
                bool head = hx * hx / 25f + hy * hy / 36f < 1f;                                            // head and mane
                bool tail = y >= 5 && y < 8 && xx >= 0 && xx < 4;
                if (!(body || paws || head || tail)) return Color.clear;
                Color c = body || tail ? FaceC : paws ? Top : Top;
                if (head && hy > 3f) c = FaceC;                                                            // the headdress
                if (head && Mathf.Abs(hy - 1f) < 0.6f && hx > 0f && hx < 3f) c = Glyph;                    // the eye line
                if (head && hy > 2f && ((int)(hy * 2f) % 2 == 0)) c = Color.Lerp(c, Gold, 0.45f);          // striped headdress
                if (y == 5 && body) c = FaceDark;
                return c;
            }, "Lion");
            if (flip) _lionR = s; else _lionL = s;
            return s;
        }

        // ---------------------------------------------------------------- guardians and the summit
        static readonly (string type, Vector2 at)[] Guards =
        {
            ("SkeletonWarrior", new Vector2(-3f, 4f)), ("SkeletonWarrior", new Vector2(29f, 4f)),
            ("SkeletonSpear", new Vector2(-2.5f, 15f)), ("SkeletonSpear", new Vector2(28.5f, 15f)),
            ("Skeleton", new Vector2(8f, -7f)), ("Skeleton", new Vector2(18f, -7f)),
            ("ScytheCultist", new Vector2(13f, -15f)),
            ("SkeletonAxe", new Vector2(7.5f, 12f)), ("SkeletonAxe", new Vector2(18.5f, 12f)),     // archers on the third terrace
        };

        void BuildGuards()
        {
            var a = GameAssets.I;
            if (a == null) return;
            foreach (var (type, at) in Guards)
            {
                var prefab = a.EnemyPrefab(type);
                if (prefab == null) continue;
                Instantiate(prefab, Origin + at, Quaternion.identity);
            }
        }

        void Update()
        {
            if (_rewarded) return;
            var p = PlayerController.Current;
            if (p == null || p.health == null || p.health.IsDead) return;
            Vector2 local = (Vector2)p.transform.position - Origin;
            int top = Tiers - 1;
            if (local.x < L(top) || local.x > R(top) || local.y < B(top) + Face || local.y > T(top)) return;
            _rewarded = true;
            var s = GameManager.State;
            if (s == null || !s.Set(Flag)) return;
            s.coins += 150;
            s.Give("elixir", 1);
            Progression.AddXP(60);
            Sfx.Play("victory", 0.7f);
            Fx.Spawn(FxKind.Sparkle, p.Body);
            UIRoot.TitleCard("LA CIMA DE LA PIRÁMIDE", "150 MONEDAS Y UN ELIXIR DEL SABIO");
        }
    }
}
