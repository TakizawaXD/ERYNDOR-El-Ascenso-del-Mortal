using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What can be used in Hell (2026-12-25): levers that rebuild a bridge, slabs that cross the lava, doors with a key of
    /// their own, hollow walls, cages, altars, portals to the Earth, ores, signs and people (HellThings.cs, HellPeople.cs).</summary>
    public partial class HellDimension
    {
        /// <summary>Structures with a solid foot (width, depth).</summary>
        static readonly Dictionary<string, Vector2> Solid = new Dictionary<string, Vector2>
        {
            ["castillo"] = new Vector2(12.6f, 3.4f), ["templo"] = new Vector2(10f, 2.6f), ["torre"] = new Vector2(3f, 1.3f), ["casa"] = new Vector2(4.4f, 1.8f), ["arco"] = new Vector2(7f, 0.9f), ["estatua"] = new Vector2(1.7f, 0.8f),
            ["mausoleo"] = new Vector2(3.6f, 1.5f), ["tumba"] = new Vector2(1.1f, 0.5f), ["columna"] = new Vector2(1.2f, 0.6f), ["costillas"] = default, ["craneo"] = new Vector2(4.8f, 2f), ["catapulta"] = new Vector2(2.6f, 0.9f), ["estandarte"] = default,
            ["arma"] = default, ["estante"] = new Vector2(2.2f, 0.6f), ["volcan"] = new Vector2(14f, 4.5f), ["cristal"] = new Vector2(1.3f, 0.5f),
        };
        static readonly string[] Moving = { "templo", "volcan", "estandarte", "cristal", "castillo", "arco", "craneo", "catapulta" };

        readonly List<HellLever> _levers = new List<HellLever>(); readonly List<(string id, string key, Vector2 at)> _doors = new List<(string, string, Vector2)>();
        readonly Dictionary<char, HellRift> _rifts = new Dictionary<char, HellRift>(); readonly List<Vector2> _secrets = new List<Vector2>();
        bool _firstUp;
        static Vector2 Foot(Vector2 at) => at - new Vector2(0, 0.45f);
        SpriteRenderer Fx_(string name, Vector2 at, int frame = 0, int order = 0, bool sort = true) { var f = PackFx.Frames("HellFx/" + name); return Sprite(name, f.Length > 0 ? f[Mathf.Min(frame, f.Length - 1)] : null, at, order, sort); }
        static void Box(Component on, float w, float h, float y = 0f) { var b = on.gameObject.AddComponent<BoxCollider2D>(); b.size = new Vector2(w, h); b.offset = new Vector2(0, y + h * 0.5f); }
        static void Loop(SpriteRenderer sr, string name, float fps) { var f = PackFx.Frames("HellFx/" + name); if (f.Length < 2) return; var an = sr.gameObject.AddComponent<SpriteAnim>(); an.frames = f; an.fps = fps; an.loop = true; an.destroyAtEnd = false; }

        void Thing(GameAssets a, string[] p)
        {
            int I(int k) => int.Parse(p[k]); var st = GameManager.State;
            switch (p[0])
            {
                case "LEVER": { var at = Foot(World(I(2), I(3))); var sr = Fx_("palanca", at); Box(sr, 0.8f, 0.4f); var l = sr.gameObject.AddComponent<HellLever>(); l.name = "HellLever_" + p[1]; l.flag = "hell_lever_" + p[1]; l.promptHeight = 1.7f; _levers.Add(l); break; }
                case "PLATFORM":
                {
                    Vector2 q = World(I(1), I(2)), r = World(I(3), I(4)), d = (q - r).normalized; var sr = Fx_("losa", q, 0, -97, false); var m = sr.gameObject.AddComponent<MovingPlatform>(); m.name = "HellPlatform";
                    m.a = q + d * 0.4f; m.b = r - d * 0.4f; m.speed = 1.5f; m.wait = 1.8f; m.half = new Vector2(1.55f, 1.25f); break;
                }
                case "NPC": HellPerson.Spawn(transform, p[1], Foot(World(I(2), I(3))), false); Mark(p[1] == "mercader" ? "mercader" : p[1] == "herrero" ? "forja" : "npc", HellPerson.NameOf(p[1]), World(I(2), I(3))); break;
                case "SACRIFICE": { var at = Foot(World(I(1), I(2))); var sr = Fx_("sacrificio", at); Loop(sr, "sacrificio", 7f); Box(sr, 3f, 1.1f); var h = sr.gameObject.AddComponent<HellSacrifice>(); h.name = "HellSacrifice"; h.flag = $"altar_{p[1]}_{p[2]}"; h.promptHeight = 3f; LightGlow.Attach(sr.transform, new Vector2(0, 1.4f), 3.4f, new Color(1f, 0.3f, 0.25f), 0.7f, true); Mark("altar", "ALTAR DE SACRIFICIO", at); break; }
                case "RIFT": { var at = Foot(World(I(2), I(3))); _rifts[p[1][0]] = HellRift.Spawn(transform, p[1][0], at, false); Mark("portal", "PORTAL DE " + (_regionNames.TryGetValue(p[1][0], out var n) ? n : ""), at); break; }
                case "CAGE": { var at = Foot(World(I(2), I(3))); string f = "hell_cage_" + p[1]; Later(at, () => { bool open = GameManager.State.Has(f); var sr = Fx_(open ? "jaula_abierta" : "jaula", at); Box(sr, 1.6f, 0.6f); if (open) return; Loop(sr, "jaula", 6f); var c = sr.gameObject.AddComponent<HellCage>(); c.name = "HellCage"; c.flag = f; c.promptHeight = 2.2f; LightGlow.Attach(sr.transform, new Vector2(0, 0.9f), 1.8f, new Color(0.45f, 0.95f, 0.9f), 0.6f, true); }); Mark("jaula", f, at); break; }
                case "SIGN": { var at = Foot(World(I(2), I(3))); var sr = Fx_("cartel", at); Box(sr, 0.4f, 0.3f); var s = sr.gameObject.AddComponent<Sign>(); s.promptHeight = 2f; s.text = SignText(p[1][0]); break; }
                case "ORE":
                {
                    var at = Foot(World(I(2), I(3))); int kind = System.Array.IndexOf(CraftDB.GatherKinds, p[1]); if (kind < 0) break; string name = "ore_" + p[1];
                    Later(at, () => { var f = PackFx.Frames("HellFx/" + name); var sr = Sprite("Ore", f.Length > 0 ? f[0] : null, at, 0, true); Box(sr, 1.2f, 0.45f); var g = sr.gameObject.AddComponent<Gatherable>(); g.kind = kind; g.ready = sr.sprite; g.picked = f.Length > 1 ? f[1] : null; g.promptHeight = 1.7f; if (p[1] == "cristal_demonio" || p[1] == "flor_ceniza") LightGlow.Attach(sr.transform, new Vector2(0, 0.6f), 1.6f, new Color(1f, 0.35f, 0.45f), 0.5f, true); });
                    Mark("mineral", CraftDB.Get(p[1])?.name.ToUpperInvariant(), at); break;
                }
                case "VAULT":
                {
                    var at = Foot(World(I(2), I(3))); var f = PackFx.Frames("HellFx/puerta"); var sr = Sprite("HellVault_" + p[1], f.Length > 0 ? f[0] : null, at, 0, true); Box(sr, 1.3f, 0.9f); var g = sr.gameObject.AddComponent<LockedGate>();
                    g.keyFlag = "hell_key_" + p[1]; g.keyName = p[1] == "0" ? "LLAVE DEL GENERAL" : "LLAVE DE DITE"; g.gateName = "CÁMARA DEL TESORO"; g.openFlag = "hell_vault_" + p[1]; g.closed = f.Length > 0 ? f[0] : null; g.opened = f.Length > 1 ? f[1] : null; g.promptHeight = 2.4f; Mark("camara", "CÁMARA DEL TESORO", at); break;
                }
                case "SHELTER": { var at = Foot(World(I(2), I(3))); string k = p[1]; HellShelter.Spots.Add(new HellShelter.Spot { at = at + Vector2.up * 0.4f, kind = k }); Later(at, () => HellShelter.Spawn(_into != null ? _into : transform, k, at)); Mark("refugio", k == "cueva" ? "CUEVA: PROTEGE DE TODO" : k == "cupula" ? "CÚPULA DE OBSIDIANA: PROTEGE DE TODO" : "REFUGIO DE PIELES", at); break; }
                case "KEY": { if (st.Has("hell_key_" + p[1])) break; var at = Foot(World(I(2), I(3))); var sr = Fx_("llave", at); Loop(sr, "llave", 8f); var k = sr.gameObject.AddComponent<CastleKey>(); k.name = "HellKey_" + p[1]; k.id = "hell_key_" + p[1]; k.keyName = p[1] == "0" ? "LLAVE DEL GENERAL" : "LLAVE DE DITE"; k.line = p[1] == "0" ? "ABRE UNA CÁMARA EN EL OSARIO" : "ABRE UNA CÁMARA JUNTO AL LAGO DEL AZUFRE"; LightGlow.Attach(sr.transform, new Vector2(0, 0.4f), 1.8f, new Color(1f, 0.8f, 0.35f), 0.8f, true); break; }
                case "SECRET":
                {
                    string id = "hell_secret_" + p[1]; var at = Foot(World(I(2), I(3))); _secrets.Add(World(I(2), I(3) - 3)); Mark("secreto", id, at); if (st.Has(id)) break;
                    var sr = Fx_("muro", at); Box(sr, 1.3f, 1f); var bk = sr.gameObject.AddComponent<Breakable>(); bk.hits = 3; bk.coinChance = 0; bk.potionChance = 0; var w = sr.gameObject.AddComponent<SecretWall>(); w.name = "HellSecret_" + p[1]; w.id = id; break;
                }
            }
        }

        static string SignText(char r) => r switch
        {
            'A' => "«DEJAD TODA PISA... ESPERANZA». ALGUIEN HA TACHADO UNA PALABRA. DEBAJO: «NORTE, EL TRONO. OESTE, CENIZA. ESTE, HUESOS. LAS PIEDRAS FRÍAS SON LAS ÚNICAS QUE NO MIENTEN».",
            'I' => "«PROHIBIDO BAÑARSE». LA PINTURA SIGUE FRESCA. DEBAJO: «QUIEN QUIERA MÁS AIRE, QUE BUSQUE LA MINA. QUIEN QUIERA MENOS, TAMBIÉN».",
            'E' => "«PUENTES EN OBRAS DESDE LA CREACIÓN DEL MUNDO. LOS QUE BRILLAN EN ROJO SE HUNDEN. EL HERRERO NO DEVUELVE EL DINERO».",
            _ => "«TEMPLO DE LAS BRASAS. LOS SACRIFICIOS SE ENTREGAN EN EL ALTAR, NO EN LA PUERTA. LAS ALMAS, DE OCHO EN OCHO».",
        };

        /// <summary>After reading the map: gives every lever the broken bridge nearest to it.</summary>
        void Things()
        {
            var a = GameAssets.I; var groups = new List<List<Vector2Int>>(); var seen = new HashSet<Vector2Int>();
            for (int r = 0; r < _h; r++) for (int x = 0; x < _w; x++)
                {
                    var c0 = new Vector2Int(x, r); if (_ter[r][x] != 'B' || !seen.Add(c0)) continue; var g = new List<Vector2Int>(); var q = new Queue<Vector2Int>(); q.Enqueue(c0);
                    while (q.Count > 0) { var c = q.Dequeue(); g.Add(c); foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down }) { var n = c + d; if (T(n.x, n.y) == 'B' && seen.Add(n)) q.Enqueue(n); } }
                    groups.Add(g);
                }
            foreach (var l in _levers)
            {
                var me = Cell(l.transform.position); List<Vector2Int> best = null; float bd = 1e9f; foreach (var g in groups) foreach (var c in g) { float d = (c - me).sqrMagnitude; if (d < bd) { bd = d; best = g; } }
                if (best == null) continue; best.Sort((p, q) => (p - me).sqrMagnitude.CompareTo((q - me).sqrMagnitude)); l.bridge = best; if (GameManager.State.Has(l.flag)) foreach (var c in best) Raise(a, c, false);
            }
            _firstUp = GameManager.State.Has("boss_HQ");
        }

        void Raise(GameAssets a, Vector2Int c, bool show)
        {
            if (!_raised.Add(c)) return; var at = World(c.x, c.y); var sr = Sprite("RaisedBridge", a.hellGround, at, -98); sr.drawMode = SpriteDrawMode.Tiled; sr.size = Vector2.one * 1.02f;
            if (show) { Fx.Spawn(FxKind.Dust, at); Sfx.PlayAt("stone_break", at, 0.6f); CameraFollow.Shake(0.12f, 0.04f); }
        }
        /// <summary>The lever is down: stone by stone the bridge comes back.</summary>
        public static void Rebuild(HellLever l) { if (_root != null) _root.StartCoroutine(_root.RebuildRoutine(l)); }
        IEnumerator RebuildRoutine(HellLever l) { foreach (var c in new List<Vector2Int>(l.bridge)) { Raise(GameAssets.I, c, true); yield return new WaitForSeconds(0.16f); } }
        public static bool Raised(Vector2Int c) => _root != null && _root._raised.Contains(c);
        public static Vector2 At(Vector2Int c) => _root.World(c.x, c.y);

        /// <summary>The first summoner wakes when the three giants are down.</summary>
        void Extra() { if (_firstUp || _firstAt == default || GiantsDown < 3) return; _firstUp = true; SpawnFirst(GameAssets.I, _firstAt, "EL PRIMER INVOCADOR"); }

        public static HellRift Rift(char r) => _root != null && _root._rifts.TryGetValue(r, out var v) ? v : null;
        /// <summary>A hidden room nobody has opened yet (the wandering portal knows them).</summary>
        public static Vector2? Unopened() { if (_root == null) return null; for (int i = 0; i < _root._secrets.Count; i++) if (!GameManager.State.Has("hell_secret_" + (i + 2)) && !GameManager.State.Has("hell_peek_" + i)) { GameManager.State.Set("hell_peek_" + i); return _root._secrets[i]; } return null; }
        /// <summary>From the Earth, through one of its portals, to a point of Hell.</summary>
        public static void EnterAt(char region)
        {
            if (_root == null) Build(); if (!_root._rifts.TryGetValue(region, out var r)) return; Vector2 to = (Vector2)r.transform.position + Vector2.down * 1.6f; _root._ahead = to; _root._curRegion = '\0';
            GameManager.Travel(to, Vector2.down, () => { GameManager.State.Set(Souls.HellEnteredFlag); Sfx.Play("hell_portal", 0.8f); Fx.Spawn(FxKind.Summon, to); Quests.Refresh(); });
        }
    }
}
