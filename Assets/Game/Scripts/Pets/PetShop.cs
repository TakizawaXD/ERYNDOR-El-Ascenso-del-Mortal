using UnityEngine;

namespace WoodsGame
{
    /// <summary>The pet shop of every town (v1.1.0): a little stall with a striped awning, a paw-print sign, a cushion and a
    /// fish bowl, and "MASCOTAS" floating over it. It sells the exotic companions (ExoticPets), and the town's stray
    /// cats can already be tamed with a bit of meat.</summary>
    public class PetShop : Interactable
    {
        static Sprite _stall;

        public static PetShop Spawn(Vector2 at)
        {
            var go = new GameObject("PetShop");
            go.transform.position = at;
            var shop = go.AddComponent<PetShop>();
            shop.promptHeight = 2.7f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Stall();
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.3f, 0.6f); col.offset = new Vector2(0, 0.3f);
            // the sign over the awning
            Sign(go.transform, "MASCOTAS", new Color(1f, 0.85f, 0.35f), 2.95f);
            LightGlow.Attach(go.transform, new Vector2(0, 1.4f), 2.2f, new Color(1f, 0.8f, 0.55f), 0.45f, false);
            return shop;
        }

        /// <summary>A word that floats over a stall (also the doctors').</summary>
        public static void Sign(Transform stall, string word, Color c, float height)
        {
            var label = new GameObject("Sign");
            label.transform.SetParent(stall, false);
            label.transform.localPosition = new Vector3(0, height, 0);
            Text(label.transform, word, new Color(0.12f, 0.06f, 0.1f), new Vector3(0.06f, -0.06f, 0), 299);
            Text(label.transform, word, c, Vector3.zero, 300);
            label.AddComponent<Bob>();
        }

        static void Text(Transform parent, string s, Color c, Vector3 offset, int order)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            var a = GameAssets.I;
            var font = a && a.font ? a.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = s; tm.color = c;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.fontSize = font.dynamic ? 32 : Mathf.Max(8, font.fontSize);
            tm.characterSize = 4f / tm.fontSize;                  // ~0.4 units tall (TextMesh: fontSize x size / 10)
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
        }

        class Bob : MonoBehaviour
        {
            Vector3 _base;
            void Start() => _base = transform.localPosition;
            void Update() => transform.localPosition = _base + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.06f;
        }

        public override void Interact(PlayerController p)
        {
            ExoticPets.OpenShop();
        }

        // ================================================================ the stall, drawn in code (40 x 44 px)
        static Sprite Stall()
        {
            if (_stall) return _stall;
            const int W = 40, H = 44;
            var px = new Color32[W * H];
            Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
            void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }
            void Rect(int x0, int y0, int x1, int y1, Color32 c) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) P(x, y, c); }
            void Disc(float cx, float cy, float r, Color32 c) { for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) P(x, y, c); }

            Color32 wood = C(150, 98, 58), woodD = C(104, 64, 38), woodL = C(186, 130, 80), ink = C(40, 24, 22);
            // posts
            Rect(3, 0, 5, 33, woodD); Rect(34, 0, 36, 33, woodD); Rect(4, 0, 4, 33, wood); Rect(35, 0, 35, 33, wood);
            // counter with planks
            Rect(2, 2, 37, 13, wood);
            for (int y = 3; y <= 13; y += 4) Rect(2, y, 37, y, woodD);
            for (int x = 8; x < 37; x += 9) Rect(x, 2, x, 13, woodD);
            Rect(1, 13, 38, 15, woodL); Rect(1, 13, 38, 13, woodD);
            // the paw-print board on the front
            Rect(13, 4, 26, 12, C(240, 226, 196)); Rect(14, 4, 25, 4, C(200, 180, 150));
            { var paw = C(120, 70, 60); Rect(18, 6, 21, 8, paw); Rect(17, 7, 22, 7, paw); P(18, 5, paw); P(21, 5, paw);   // pad
              Rect(15, 9, 16, 10, paw); Rect(18, 10, 19, 11, paw); Rect(20, 10, 21, 11, paw); Rect(23, 9, 24, 10, paw); }     // four toes
            // on the counter: a cushion with a ball of yarn, a fish bowl
            Rect(5, 16, 15, 18, C(170, 60, 80)); Rect(6, 19, 14, 19, C(200, 80, 100)); Rect(5, 16, 15, 16, C(130, 40, 60));
            Disc(12f, 20.6f, 1.7f, C(90, 150, 220)); P(11, 21, C(160, 200, 250));
            Disc(28f, 19f, 3.6f, C(150, 205, 235)); Rect(24, 21, 32, 23, new Color32(0, 0, 0, 0));       // the bowl, open at the top
            Rect(25, 20, 31, 20, C(200, 235, 250)); Rect(25, 16, 31, 16, C(110, 170, 210)); P(26, 18, C(220, 245, 255));
            Rect(26, 18, 28, 19, C(250, 150, 40)); P(29, 19, C(250, 150, 40)); P(26, 19, ink);
            // the awning: pink and cream stripes, a scalloped edge
            for (int y = 30; y <= 38; y++)
                for (int x = 0; x < W; x++)
                {
                    bool stripe = ((x + (38 - y) / 2) / 4) % 2 == 0;
                    P(x, y, stripe ? C(232, 112, 140) : C(250, 238, 220));
                }
            for (int x = 0; x < W; x++) { int k = x % 4; if (k == 1 || k == 2) P(x, 29, ((x / 4) % 2 == 0) ? C(200, 84, 112) : C(226, 212, 190)); }
            Rect(0, 38, 39, 39, C(170, 70, 96));
            // the sign on top with a cat face
            Rect(13, 39, 26, 43, woodD); Rect(14, 40, 25, 42, C(240, 226, 196));
            Rect(17, 40, 22, 42, C(232, 142, 62)); P(17, 42, C(232, 142, 62)); P(16, 43, woodD); P(23, 43, woodD);
            P(18, 41, ink); P(21, 41, ink); P(19, 40, C(236, 120, 140)); P(20, 40, C(236, 120, 140));

            // a dark rim
            var outPx = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (px[y * W + x].a > 0) continue;
                    bool edge = (x > 0 && px[y * W + x - 1].a > 0) || (x < W - 1 && px[y * W + x + 1].a > 0) || (y > 0 && px[(y - 1) * W + x].a > 0) || (y < H - 1 && px[(y + 1) * W + x].a > 0);
                    if (edge) outPx[y * W + x] = C(36, 22, 20);
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "pet_shop" };
            tex.SetPixels32(outPx); tex.Apply();
            _stall = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.02f), 16f);
            return _stall;
        }
    }
}
