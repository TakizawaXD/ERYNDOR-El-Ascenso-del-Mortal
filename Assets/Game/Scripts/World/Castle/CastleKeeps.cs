using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The ten castles seen from outside (v2.0). Each is a fortress you walk through: the outer gate, two low walls
    /// in a zigzag, an inner gate shut by a portcullis, and behind it the ward: barracks to the left, the prison to the right
    /// and the keep, whose door leads to the inside (the four floors of Tools/GameGen/castles.py). Each has its own trial
    /// (CastleTrial): what must be done in the passages for the portcullis to rise. Nothing grows within the walls.
    /// The scene does not change: at load the old gatehouse goes, its sign and its door (MapGate Castle_x:IN) move here.
    /// Art: Tools/ArtGen2/keeps.py (Resources/Keeps).</summary>
    public class CastleKeeps : MonoBehaviour
    {
        public class Site
        {
            public char biome; public string name; public int x, row;      // cell of the outer gate
            public string[] foes, strong; public Color light;
            public Vector2 Gate => new Vector2(x + 0.5f, MapDB.SurfaceH - row);
            public Vector2 Door => Gate + new Vector2(0, KeepY);
            public Rect Area => new Rect(Gate.x - Half - 1.5f, Gate.y - 2f, Half * 2 + 3f, Back + 6f);
            /// <summary>What is cleared: the fortress and a strip around it, so that no crown of a tree hangs over the walls.</summary>
            public Rect Clear => new Rect(Gate.x - Half - 4f, Gate.y - 7f, Half * 2 + 8f, Back + 13f);
            public string FoundFlag => "castle_seen_" + biome;
        }

        static Site S(char b, string name, int x, int row, Color light, string[] foes, string[] strong) =>
            new Site { biome = b, name = name, x = x, row = row, light = light, foes = foes, strong = strong };
        static string[] L(params string[] t) => t;

        public static readonly Site[] All =
        {
            S('a', "CASTILLO DE ROCAGRÍS", 257, 175, new Color(1f, 0.68f, 0.32f), L("GoblinAxe", "Skeleton", "Orc", "GoblinRider"), L("Orc", "GoblinShaman", "SkeletonSpear")),
            S('b', "FORTALEZA DE LAS RAÍCES", 364, 151, new Color(1f, 0.8f, 0.4f), L("WolfWarrior", "GoblinAxe", "GoblinShaman"), L("Werewolf", "GoblinViking")),
            S('c', "BASTIÓN DE LOS PRIMORDIALES", 301, 386, new Color(0.5f, 0.95f, 1f), L("Skeleton", "SkeletonSpear", "EyeWatcher"), L("ShieldBrute", "KnightFallen", "SkeletonWarrior")),
            S('d', "CASTILLO DE LA NOCHE ETERNA", 240, 437, new Color(1f, 0.35f, 0.35f), L("BloodMonster", "Maw", "Bat"), L("ScytheCultist", "BloodToxic", "Reaper")),
            S('e', "LA CRIPTA DEL ESPECTRO FATUO", 366, 71, new Color(0.6f, 0.88f, 1f), L("Skeleton", "OrcFrost", "WolfWarrior"), L("SkeletonWarrior", "Werewolf", "Reaper")),
            S('f', "ALCÁZAR DE LAS ARENAS", 450, 315, new Color(1f, 0.8f, 0.4f), L("Skeleton", "SkeletonAxe", "ImpTrident"), L("OrcDesert", "Minotaur", "DarkSpearman")),
            S('g', "FORTALEZA DE CENIZA", 427, 184, new Color(1f, 0.5f, 0.15f), L("ImpBlade", "FlameSkull", "FireSlug"), L("Hellhound", "DemonAsh", "ImpBladeWar", "ImpTridentWar")),
            S('h', "TORRE NEGRA DEL BRUJO", 446, 70, new Color(0.78f, 0.45f, 1f), L("ImpChain", "EyeWatcher", "ImpCrossbow"), L("DarkSpearman", "DemonAxeWar", "HellWarlockWar", "ImpCrossbowWar")),
            S('i', "CASTILLO REAL MALDITO", 361, 361, new Color(1f, 0.85f, 0.5f), L("Skeleton", "SkeletonSpear", "SkeletonAxe"), L("KnightFallen", "ShieldBrute", "HellKnightSpear")),
            S('j', "FORTALEZA DE LOS AHOGADOS", 625, 374, new Color(0.45f, 1f, 0.85f), L("OrcCorsair", "GoblinViking", "SkeletonAxe"), L("OrcCorsair", "Tentacle", "Minotaur")),
        };

        // the plan (cells from the outer gate, y up)
        public const float Half = 16f, KeepY = 30f, Back = 37f, Inner = 20f;
        const float LowA = 6.7f, LowB = 13f, Ward = 8.5f, WakeRange = 48f;

        readonly HashSet<char> _awake = new HashSet<char>();
        float _next;

        public static void Schedule()
        {
            if (FindAnyObjectByType<CastleKeeps>() == null) new GameObject("CastleKeeps").AddComponent<CastleKeeps>();
        }

        public static Site Near(Vector2 p)
        {
            foreach (var s in All) if (s.Area.Contains(p)) return s;
            return null;
        }

        void Start()
        {
            WorldPrep.Run("Despejando los castillos", this, ClearGround);
            foreach (var s in All) { var site = s; WorldPrep.Run("Levantando los castillos", this, () => { Raise(site); CastleTrial.Set(transform.Find("Keep_" + site.biome), site); }); }
        }

        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.4f;
            var p = PlayerController.Current;
            if (p == null || GameManager.State == null) return;
            Vector2 at = p.transform.position;
            foreach (var s in All)
            {
                float d = Vector2.Distance(at, s.Gate + Vector2.up * (KeepY * 0.5f));
                if (d < WakeRange && _awake.Add(s.biome)) Garrison(s);
                if (d < 24f && GameManager.State.Set(s.FoundFlag))
                {
                    UIRoot.TitleCard(s.name, CastleTrial.Def(s.biome).name);
                    Sfx.Jingle("discover");
                }
            }
        }

        // ------------------------------------------------------------------ clearing
        /// <summary>The old flat gatehouses go, and the trees, rocks and wanderers where the fortresses stand.</summary>
        static void ClearGround()
        {
            int n = SceneryStore.Clear(p => p.x < 720f && Cleared(p));
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null) continue;
                var t = sr.transform;
                if (t.name.StartsWith("CastleGate_")) { t.gameObject.SetActive(false); Destroy(t.gameObject); n++; continue; }
                if (t.position.x >= 720f || !Cleared(t.position) || !Scenery(t)) continue;
                t.gameObject.SetActive(false); Destroy(t.gameObject); n++;
            }
            foreach (var e in FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (e != null && !e.isBoss && Cleared(e.transform.position)) { e.gameObject.SetActive(false); Destroy(e.gameObject); }
            Debug.Log($"CastleKeeps: {n} pieces of scenery cleared");
        }

        static bool Cleared(Vector2 p)
        {
            foreach (var s in All) if (s.Clear.Contains(p)) return true;
            return false;
        }

        /// <summary>Trees, bushes, rocks and flowers hang from Nature, ruins and props from Decor; the orchards, tufts, herbs
        /// and loose boulders of the land from groups of their own (their animals and everything else stay).</summary>
        public static bool Scenery(Transform t)
        {
            if (t.name == "mountain_rock" || t.name == "mesa") return true;            // the red rocks of the canyon hang from Buildings
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name == "Decor" || p.name == "Nature" || p.name == "GrassTufts" || p.name == "Gathering") return true;
                if (p.name == "FarmLife") return t.GetComponentInParent<Rigidbody2D>() == null;
            }
            return false;
        }

        // ------------------------------------------------------------------ building
        static readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();
        public static Sprite Art(string name)
        {
            if (!_art.TryGetValue(name, out var s) || s == null) _art[name] = s = Resources.Load<Sprite>("Keeps/" + name);
            return s;
        }

        public static SpriteRenderer Put(Transform root, Sprite sp, Vector2 at, Vector2 col = default, float colY = 0, int order = 0)
        {
            var go = new GameObject(sp != null ? sp.name : "piece");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.sortingOrder = order;
            if (col != default) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = col; bc.offset = new Vector2(0, colY); }
            return sr;
        }

        static void Solid(Transform root, float x0, float y0, float x1, float y1)
        {
            var go = new GameObject("solid"); go.transform.SetParent(root, false);
            go.transform.position = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        }

        /// <summary>The keep (10 cells wide) with its open doorway in the middle; also the castles of the south.</summary>
        public static Transform Keep(Transform root, char b, Vector2 foot, Color light)
        {
            var t = Put(root, Art(b + "_keep"), foot).transform;
            Solid(t, foot.x - 4.8f, foot.y, foot.x - 1.1f, foot.y + 4f);
            Solid(t, foot.x + 1.1f, foot.y, foot.x + 4.8f, foot.y + 4f);
            Solid(t, foot.x - 1.1f, foot.y + 1.9f, foot.x + 1.1f, foot.y + 4f);
            LightGlow.Attach(t, new Vector2(-2f, 2.4f), 2.2f, light, 0.7f, true);
            LightGlow.Attach(t, new Vector2(2f, 2.4f), 2.2f, light, 0.7f, true);
            LightGlow.Attach(t, new Vector2(0, 4.2f), 2.4f, light, 0.5f);
            return t;
        }

        static void Row(Transform root, string art, float x0, float x1, float y)
        {
            var w = Art(art);
            for (float x = x0 + 1f; x < x1; x += 2f) Put(root, w, new Vector2(x, y));
            Solid(root, x0, y, x1, y + 0.9f);
        }

        void Raise(Site s)
        {
            char b = s.biome;
            var root = new GameObject("Keep_" + b).transform;
            root.SetParent(transform, false);
            Vector2 g = s.Gate;
            void Wall(string kind, float x0, float x1, float y) => Row(root, b + "_" + kind, g.x + x0, g.x + x1, g.y + y);
            void Post(float x, float y) => Put(root, Art(b + "_post"), g + new Vector2(x, y), new Vector2(1.3f, 1f), 0.5f);

            var fl = Put(root, Art(b + "_floor"), g + new Vector2(0, 0f), default, 0, -48);
            fl.drawMode = SpriteDrawMode.Tiled; fl.size = new Vector2(Half * 2f, Back + 0.5f);

            // the outer wall and its gate
            Wall("wall", -Half, -4f, 0); Wall("wall", 4f, Half, 0);
            Put(root, Art(b + "_gate"), g); Jambs(root, g, 4f);
            // the passages: the first opens on the right, the second on the left
            Wall("low", -Half, 10f, LowA); Post(10.8f, LowA - 0.2f);
            Wall("low", -10f, Half, LowB); Post(-10.8f, LowB - 0.2f);
            // the inner gate, between four towers
            Wall("wall", -Half, -6f, Inner); Wall("wall", 6f, Half, Inner);
            Put(root, Art(b + "_gate2"), g + new Vector2(0, Inner)); Jambs(root, g + new Vector2(0, Inner), 6f);
            // the back
            Wall("wall", -Half, Half, Back);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * Half;
                for (float y = 1f; y < Back; y += 2f) Put(root, Art(b + "_side"), g + new Vector2(x, y));
                Solid(root, g.x + x - 0.9f, g.y, g.x + x + 0.9f, g.y + Back + 1f);
                foreach (float y in new[] { -0.2f, 12.6f, 25f, Back - 0.2f })
                {
                    var tw = Put(root, Art(b + "_tower"), g + new Vector2(x, y), new Vector2(2.6f, 1.4f), 0.7f);
                    LightGlow.Attach(tw.transform, new Vector2(0, 3f), 1.8f, s.light, 0.45f);
                }
                // the ward: a wall with a way through to the barracks (left) and the prison (right)
                foreach (float y in new[] { 21f, 23f, 30f, 32f, 34f, 35f }) Put(root, Art(b + "_side"), g + new Vector2(side * Ward, y));
                Solid(root, g.x + side * Ward - 0.85f, g.y + Inner, g.x + side * Ward + 0.85f, g.y + 25.4f);
                Solid(root, g.x + side * Ward - 0.85f, g.y + 28.4f, g.x + side * Ward + 0.85f, g.y + Back);
                Post(side * Ward, 24.6f); Post(side * Ward, 28.4f);
                Brazier(root, g + new Vector2(side * 4.6f, -0.8f), s.light);
                Brazier(root, g + new Vector2(side * 3f, 24.6f), s.light);
                Put(root, Art("stake"), g + new Vector2(side * 6.4f, -1f), new Vector2(0.4f, 0.3f), 0.15f);
            }
            Keep(root, b, s.Door, s.light);
            Dress(root, s);
            MoveDoor(s);
            var poi = new GameObject("poi"); poi.transform.SetParent(root, false); poi.transform.position = g;
        }

        /// <summary>The solid sides of a gate: its arch is 2.2 cells wide.</summary>
        static void Jambs(Transform root, Vector2 at, float half)
        {
            Solid(root, at.x - half, at.y, at.x - 1.1f, at.y + 1.4f);
            Solid(root, at.x + 1.1f, at.y, at.x + half, at.y + 1.4f);
        }

        public static SpriteRenderer Brazier(Transform root, Vector2 at, Color light)
        {
            var fr = SouthLands.Art("Keeps/brazier_anim_20x32");
            var sr = Put(root, fr.Length > 0 ? fr[0] : null, at, new Vector2(0.8f, 0.4f), 0.2f);
            if (fr.Length > 1) sr.gameObject.AddComponent<FrameLoop>().Init(fr, 8f);
            LightGlow.Attach(sr.transform, new Vector2(0, 1.2f), 2.8f, light, 0.7f, true);
            return sr;
        }

        static void Dress(Transform root, Site s)
        {
            Vector2 g = s.Gate;
            void P(string art, float x, float y, float w, float h) => Put(root, Art(art), g + new Vector2(x, y), new Vector2(w, h), h * 0.5f);
            void D(string art, float x, float y) { var fr = SouthLands.Art("CastleDecor/castle_" + art); if (fr.Length > 0) Put(root, fr[0], g + new Vector2(x, y), new Vector2(0.8f, 0.4f), 0.2f); }
            void H(string art, float x, float y, float w) { var fr = SouthLands.Art("Homestead/mueble_" + art); if (fr.Length > 0) Put(root, fr[0], g + new Vector2(x, y), new Vector2(w, 0.5f), 0.25f); }
            // the passages: barricades to go around, bones against the walls
            P("barricade", 6f, 9.6f, 2f, 0.6f); P("barricade", -3f, 16.2f, 2f, 0.6f);
            D("bones", -14f, 5.7f); D("skeleton", 5f, 5.7f); D("skullpile", 14f, 11.9f); D("bones", -5f, 12f); D("skeleton", 13.6f, 18.9f); D("pike", -13.8f, 18.9f);
            // the barracks
            P(s.biome + "_tent", -12.3f, 31.5f, 2.2f, 0.8f); P(s.biome + "_tent", -12.3f, 23.4f, 2.2f, 0.8f);
            H("weapon_rack", -12.3f, 35.6f, 1.6f); H("dummy", -10.6f, 35.4f, 0.6f); H("barrel", -14.2f, 27.6f, 0.8f); H("crate", -14.2f, 28.7f, 0.8f);
            // the prison
            P("cage", 11f, 31.5f, 1.3f, 0.6f); P("cage", 13.4f, 31.5f, 1.3f, 0.6f); P("cage", 11f, 23.4f, 1.3f, 0.6f); D("chains", 14f, 35.4f); D("bones", 11.4f, 35.4f);
            // the rewards: one in the passages, one with the prisoners, one in the barracks
            Reward(root, s, g + new Vector2(-14f, 9.4f), 18); Reward(root, s, g + new Vector2(14f, 23.4f), 32); Reward(root, s, g + new Vector2(-10.6f, 22.6f), 46);
        }

        static void Reward(Transform root, Site s, Vector2 at, int coins)
        {
            var a = GameAssets.I;
            if (a == null || a.hellChest == null || a.hellChest.Length == 0) return;
            var sr = Put(root, a.hellChest[0], at, new Vector2(0.85f, 0.55f), 0.3f);
            sr.gameObject.SetActive(false);                                    // its Start reads the fields below
            var ch = sr.gameObject.AddComponent<Chest>();
            ch.frames = a.hellChest; ch.coins = coins; ch.potions = 1; ch.arrows = 8; ch.promptHeight = 1.4f;
            sr.gameObject.SetActive(true);
        }

        /// <summary>The door to the inside (and the sign that stood by it) come to the new keep.</summary>
        static void MoveDoor(Site s)
        {
            var gate = MapGate.Find($"Castle_{s.biome}:IN");
            if (gate == null) { Debug.LogWarning("CastleKeeps: no door for " + s.name); return; }
            Vector2 old = gate.transform.position;
            gate.transform.position = s.Door + new Vector2(0, 0.9f);
            gate.arrival = s.Door + new Vector2(0, -1.4f);
            foreach (var sign in FindObjectsByType<Sign>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (sign != null && sign.text != null && sign.text.StartsWith(s.name) && ((Vector2)sign.transform.position - old).sqrMagnitude < 144f)
                    sign.transform.position = s.Gate + new Vector2(-3.2f, -2.2f);
        }

        // ------------------------------------------------------------------ the garrison
        // where they stand: gate, first passage, second, before the inner gate | barracks, prison, ward
        static readonly Vector2[] Posts =
        {
            new Vector2(-3f, -3f), new Vector2(3f, -3f),
            new Vector2(-12f, 3.4f), new Vector2(-8f, 4.4f), new Vector2(-6f, 2.6f), new Vector2(5f, 3.8f), new Vector2(8f, 2.6f), new Vector2(11f, 4.2f), new Vector2(13.5f, 6f),
            new Vector2(12.5f, 10f), new Vector2(9f, 10.6f), new Vector2(3f, 9.4f), new Vector2(0f, 10.8f), new Vector2(-4f, 9.6f), new Vector2(-8f, 10.6f), new Vector2(-13f, 11.4f), new Vector2(-13.4f, 13.4f),
            new Vector2(-11f, 16.4f), new Vector2(-7f, 17.6f), new Vector2(-1f, 17.8f), new Vector2(4f, 16f), new Vector2(8f, 17.6f), new Vector2(12f, 16.4f),
            new Vector2(-11f, 25.6f), new Vector2(-13f, 26.2f), new Vector2(-10.6f, 29.6f), new Vector2(-13.6f, 29.8f), new Vector2(-10.8f, 33.6f),
            new Vector2(11f, 26f), new Vector2(13.4f, 27.4f), new Vector2(11.6f, 29.4f), new Vector2(13f, 34f),
            new Vector2(-5.6f, 23.4f), new Vector2(5.6f, 23.4f), new Vector2(-6.4f, 28.4f), new Vector2(6.4f, 28.4f),
        };

        /// <summary>The soldiers of the place, stronger as you go in, and the champion before the keep. They are residents:
        /// those you kill stay dead for a while, even if you leave (GameManager.DefeatedFor).</summary>
        void Garrison(Site s)
        {
            var root = transform.Find("Keep_" + s.biome);
            var rng = new System.Random(s.biome * 7919);
            int n = 0;
            for (int i = 0; i < Posts.Length; i++)
                if (Soldier(root, s, rng, Posts[i], rng.Next(8) < 1 + i / 9) != null) n++;
            Soldier(root, s, rng, new Vector2(0, KeepY - 3f), true, EnemyRank.Champion);
            var trial = root.GetComponentInChildren<CastleTrial>(); if (trial != null) trial.Wake();
            Debug.Log($"CastleKeeps: {n} soldiers hold {s.name}");
        }

        public static EnemyController Soldier(Transform root, Site s, System.Random rng, Vector2 off, bool strong, EnemyRank? rank = null, bool resident = true)
        {
            var list = strong ? s.strong : s.foes;
            string type = list[rng.Next(list.Length)]; if (rng.Next(100) < (strong ? 30 : 18)) type = BeastDB.Keep(s.biome, rng.NextDouble()) ?? type;       // the beasts of the land live here too (BeastDB)
            bool elite = strong && rng.Next(4) == 0;
            Vector2 at = s.Gate + off;
            at = new Vector2(Mathf.Round(at.x * 10f) / 10f, Mathf.Round(at.y * 10f) / 10f);
            if (resident && GameManager.DefeatedFor(GameManager.CurrentMap, at) > 0) return null;
            var prefab = GameAssets.I != null ? GameAssets.I.EnemyPrefab(type) : null;
            if (prefab == null) return null;
            var e = Instantiate(prefab, at, Quaternion.identity, root).GetComponent<EnemyController>();
            if (e == null) return null;
            e.activeAt = ActiveTime.Always;
            e.Setup(rank ?? (elite ? EnemyRank.Elite : EnemyRank.Normal), Mathf.Max(2, GameManager.State.Threat), false);
            return e;
        }
    }
}
