using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>Things to do in the open country, for whoever finds them: no path, sign, notice nor map mark leads there (user, 2026-12-29: "quita los caminos de tierra, no quiero que guíes a los jugadores"). They lie along a hidden line that leaves the roads: a spilled cart, a wounded traveller, something buried, singing stones,
    /// targets to shoot, berries; and at the end a camp, a chest that is a trap or a shrine. Always the same ones in the same place; what they hold comes back every six days.
    /// Planned once when the world loads, raised when you come near. The art: Resources/Sendero (Tools/ArtGen2/senderos.py).</summary>
    public class Trails : MonoBehaviour
    {
        const int Side = 60; const float Near = 26f, Far = 40f; const int Again = 6;
        public class Site { public string kind; public Vector2 at; public int i; public Trail on; public bool Done => GameManager.State != null && GameManager.State.Has(Key); public string Key => $"sendero_{on.x}_{on.r}_{i}_{(GameManager.State == null ? 0 : GameManager.State.day) / Again}"; }
        public class Trail
        {
            public int x, r; public string name; public readonly List<Vector2> way = new List<Vector2>(); public readonly List<Site> sites = new List<Site>(); public GameObject root; public Action missing;
            public Vector2 Start => way[0]; public int Left => sites.Count(s => !s.Done); public readonly List<Walker> folk = new List<Walker>();
        }
        public static readonly List<Trail> All = new List<Trail>(); static readonly HashSet<Vector2Int> _cells = new HashSet<Vector2Int>(); static Trails _i; float _next;
        /// <summary>Is this cell part of a trail or of one of its places? Dens and wild plants keep off.</summary>
        public static bool On(Vector2 at) => _cells.Contains(Vector2Int.FloorToInt(at));

        public static void Apply(WorldInfo wi) { All.Clear(); _cells.Clear(); var go = new GameObject("Trails"); go.transform.SetParent(wi.transform, false); _i = go.AddComponent<Trails>(); }
        void Start() { WorldPrep.Run("Trazando los senderos", this, Plan); WorldPrep.Run("Despertando los hongos y los cristales", this, BiomePlay.Plan); WorldPrep.Run("Pisando los senderos", this, ClearWay); }
        void OnDestroy() { foreach (var t in All) Drop(t); if (_i == this) { _i = null; All.Clear(); _cells.Clear(); } }

        // ------------------------------------------------------------------ where they go
        static readonly string[] Who = { "del Carbonero", "de la Viuda", "del Zorro", "de los Tres Hermanos", "del Pastor", "de las Moras", "del Leñador", "de la Curandera", "del Peregrino", "de los Cuervos", "del Molinero", "de la Luna Vieja", "del Tejón", "de las Campanas", "del Contrabandista", "de la Hilandera", "del Ciego", "de los Novios", "del Cazador", "de la Fuente Seca" };

        void Plan()
        {
            var wi = WorldInfo.Current; if (wi == null || wi.terrainRows == null) return; var clock = System.Diagnostics.Stopwatch.StartNew(); var area = wi.PaintedArea; var off = new List<Vector2>();
            foreach (var p in SouthLands.Places) off.Add(SouthLands.World(p.x, p.r)); foreach (var p in WorldPOI.All) if (p != null) off.Add(p.transform.position); foreach (var d in FindObjectsByType<DungeonEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None)) off.Add(d.transform.position); foreach (var g in FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)) off.Add(g.transform.position);
            for (int gy = Mathf.FloorToInt(area.yMin / Side); gy * Side < area.yMax; gy++) for (int gx = 0; gx * Side < area.xMax; gx++)
            {
                var rng = new System.Random(gx * 7919 + gy * 104729 + 5); Trail made = null;
                for (int k = 0, tries = 0; k < 90 && tries < 10 && made == null; k++)
                {
                    var at = new Vector2(gx * Side + rng.Next(Side) + 0.5f, gy * Side + rng.Next(Side) + 0.5f); if (!area.Contains(at) || !Roads.Paved(at) || wi.TownAt(at) != null || RealmCity.Contains(at)) continue; tries++;
                    float turn = (float)rng.NextDouble() * 360f; for (int d = 0; d < 6 && made == null; d++) made = Walk(wi, rng, at, turn + d * 60f, off);
                }
                if (made == null) continue; made.name = Who[All.Count % Who.Length]; All.Add(made); foreach (var c in made.way) off.Add(c);
            }
            foreach (var t in All)
            {
                foreach (var s in t.sites) Mark(s.at, 3.2f, 3.6f);
            }
            Debug.Log($"[Senderos] {All.Count} senderos, {All.Sum(t => t.sites.Count)} cosas por hacer, {clock.ElapsedMilliseconds} ms");
        }
        /// <summary>The trees and stones on them go (a second job, so the loading screen keeps moving).</summary>
        static void ClearWay()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); int gone = SceneryStore.Clear(On); foreach (var c in _cells) { int r = -c.y - 1; if (r >= 0 && SouthLands.EntityAt(c.x, r) != ' ') { SouthLands.SetEntity(c.x, r, ' '); gone++; } }
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (sr != null && On(sr.transform.position) && CastleKeeps.Scenery(sr.transform)) { sr.gameObject.SetActive(false); Destroy(sr.gameObject); gone++; }
            Debug.Log($"[Senderos] {gone} adornos quitados, {clock.ElapsedMilliseconds} ms");
        }
        /// <summary>Keeps the ground of something else clear too (the games of the two living lands).</summary>
        public static void Keep(Vector2 at, float r) => Mark(at, r, r + 1f);
        /// <summary>Clears around a point, and further below it: what stands to the south covers the ground with its height.</summary>
        static void Mark(Vector2 at, float r, float south) { for (int y = Mathf.FloorToInt(at.y - south); y <= at.y + r; y++) for (int x = Mathf.FloorToInt(at.x - r); x <= at.x + r; x++) _cells.Add(new Vector2Int(x, y)); }

        static Trail Walk(WorldInfo wi, System.Random rng, Vector2 from, float angle, List<Vector2> off)
        {
            var t = new Trail { x = Mathf.FloorToInt(from.x), r = Mathf.FloorToInt(from.y) }; t.way.Add(from); float bend = 0f; int want = 27 + rng.Next(10); var at = from;
            for (int k = 1; k <= want; k++)
            {
                bend = Mathf.Clamp(bend + (float)(rng.NextDouble() - 0.5) * 22f, -34f, 34f); var dir = (Vector2)(Quaternion.Euler(0, 0, angle + bend) * Vector2.right); at += dir;
                bool ok = k < 4 ? wi.Walkable(at) && !wi.InShallows(at) : Roads.Clear(wi, at) && !Roads.Paved(at) && !Roads.Paved(at + Vector2.up * 2f) && !Roads.Paved(at + Vector2.down * 2f) && !Roads.Paved(at + Vector2.left * 2f) && !Roads.Paved(at + Vector2.right * 2f);
                if (ok) foreach (var o in off) if ((o - at).sqrMagnitude < 110f) { ok = false; break; }
                if (ok && k > 3 && RealmCity.Contains(at)) ok = false; if (!ok) { if (k < 22) return null; break; }
                t.way.Add(at);
            }
            var kinds = new List<string> { "carro", "herido", "cavar", "piedras", "dianas", "bayas" }; int n = t.way.Count - 1;
            for (int j = 0; j < 3; j++)
            {
                int k = Mathf.RoundToInt(n * (0.28f + 0.22f * j)); var side = Vector2.Perpendicular((t.way[k + 1] - t.way[k - 1]).normalized) * (rng.Next(2) * 2 - 1); string kind = kinds[rng.Next(kinds.Count)];
                foreach (float s in new[] { 1f, -1f }) { var q = t.way[k] + side * s * 3f; if (!Roads.Clear(wi, q) || Roads.Paved(q) || t.sites.Exists(z => (z.at - q).sqrMagnitude < 30f)) continue; kinds.Remove(kind); t.sites.Add(new Site { kind = kind, at = q, i = j, on = t }); break; }
            }
            if (t.sites.Count < 2) return null; t.sites.Add(new Site { kind = new[] { "campamento", "trampa", "santuario" }[rng.Next(3)], at = t.way[n], i = 3, on = t }); return t;
        }

        // ------------------------------------------------------------------ coming and going
        void Update()
        {
            var p = PlayerController.Current; if (p == null || GameManager.Paused || Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.35f; Vector2 at = p.transform.position;
            foreach (var t in All)
            {
                if (t.root == null && (t.way[t.way.Count / 2] - at).sqrMagnitude > 70f * 70f) continue; float d = float.MaxValue; for (int k = 0; k < t.way.Count; k += 3) d = Mathf.Min(d, (t.way[k] - at).sqrMagnitude);
                if (t.root == null) { if (d < Near * Near) { Raise(t); return; } } else if (d > Far * Far) { Drop(t); return; }
                else if (t.missing != null) { var again = t.missing; t.missing = null; again(); }
            }
        }
        static void Drop(Trail t) { t.missing = null; foreach (var w in t.folk) if (w) w.Return(); t.folk.Clear(); if (t.root) Destroy(t.root); t.root = null; }

        public static void Raise(Trail t)
        {
            if (t.root != null) return; t.root = new GameObject("Sendero_" + t.name); t.root.transform.position = t.Start; var root = t.root.transform;
            foreach (var s in t.sites) Make(s, root);
        }

        static SpriteRenderer Put(Transform root, string art, int w, float foot, Vector2 at, int frame, int order = 0)
        {
            var f = StripArt.Get("Sendero/" + art, w, foot); if (f.Length == 0) return null; var g = new GameObject(art); g.transform.SetParent(root, false); g.transform.position = at; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = f[Mathf.Min(frame, f.Length - 1)]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot; return sr;
        }
        static void Block(SpriteRenderer sr, float w) { if (!sr) return; var b = sr.gameObject.AddComponent<BoxCollider2D>(); b.size = new Vector2(w, 0.4f); b.offset = new Vector2(0, 0.2f); }

        // ------------------------------------------------------------------ what there is to do
        static PlayerState S => GameManager.State;
        static void Won(Site s, string say, int coins, string item = null, int n = 1)
        {
            if (s.Done) return; S.Set(s.Key); S.coins += coins; S.AddXpSafe(6 + S.level * 2); if (item != null) Pickup.GrantOrDrop(item, n, s.at); Fx.Spawn(FxKind.Sparkle, s.at + Vector2.up * 0.6f); Sfx.Play("victory", 0.45f); UIRoot.Toast(say + (coins > 0 ? $" · +{coins} MONEDAS" : ""), 2.4f);
        }
        static List<EnemyController> Foes(Site s, int n)
        {
            var from = new List<string>(); var kin = SpawnDirector.KindsOf(WorldInfo.Current.RegionAt(s.at)); if (kin != null) foreach (var k in kin) if (GameAssets.I.EnemyPrefab(k) != null && !(BeastDB.Is(k) && BeastDB.Get(k).tier >= 3)) from.Add(k); if (from.Count == 0) from.Add("GoblinAxe"); string one = from[Random.Range(0, from.Count)]; var l = new List<EnemyController>();
            for (int i = 0; i < n; i++) { var at = s.at + (Vector2)(Quaternion.Euler(0, 0, 90f + i * 360f / n) * Vector2.right) * 3.2f; if (!Walker.Open(at)) at = s.at + Vector2.down * (1.6f + i * 0.5f); var e = Castle.SpawnEnemy(one, at); if (e == null) continue; e.spawned = true; e.Alert(); l.Add(e); } return l;
        }
        static bool Fallen(List<EnemyController> l) => l != null && l.TrueForAll(e => e == null || e.health.IsDead);
        static Walker Folk(Site s, Vector2 at, string who, string role, Action<Walker> talk) { var w = Walker.Rent(Looks.Any(false), at, who, role); if (w == null) return null; w.busy = true; w.talk = talk; s.on.folk.Add(w); return w; }

        static void Make(Site s, Transform root)
        {
            switch (s.kind)
            {
                case "carro": Cart(s, root); break; case "herido": Hurt(s); break; case "cavar": Dig(s, root); break; case "piedras": Stones(s, root); break;
                case "dianas": Targets(s, root); break; case "bayas": Berries(s, root); break; case "campamento": Camp(s, root); break; case "trampa": Trap(s, root); break; default: Shrine(s, root); break;
            }
        }

        static void Cart(Site s, Transform root)
        {
            var cart = Props.Put(root, "Living/carro_roto", s.at, 0, true); if (!cart) return; List<EnemyController> foes = null; bool asked = false;
            var owner = Folk(s, s.at + Vector2.down * 1.4f + Vector2.right, "Buhonero", "viajero", w => w.Say(s.Done ? "Gracias a ti llegaré antes de la noche." : foes != null && !Fallen(foes) ? "¡Detrás de ti!" : "Se partió el eje... y no estoy solo aquí."));
            Spot.Add(cart.gameObject, () =>
            {
                if (asked && !Fallen(foes)) { UIRoot.Toast("PRIMERO, LOS QUE ACECHAN"); return; }
                if (asked) { Won(s, "EL CARRO ESTÁ A SALVO", 18 + S.level * 2, "tela", 2); if (owner) owner.Say("¡Me has salvado el negocio!"); return; }
                WorldUI.Choice("UN CARRO VOLCADO", "El eje está partido y la carga, por el suelo. Algo se mueve entre los matorrales.", new[] { $"Repararlo (madera 2, tienes {S.InBag("madera")})", "Defenderlo de lo que acecha", "Seguir tu camino" }, new Action[]
                {
                    () => { WorldUI.CloseAll(); if (S.InBag("madera") < 2) { UIRoot.Toast("TE FALTA MADERA"); return; } S.Consume("madera", 2, false); Won(s, "EL CARRO VUELVE A RODAR", 22 + S.level * 2, "cuero", 1); if (owner) owner.Say("¡Buenas manos! Toma, te lo has ganado."); },
                    () => { WorldUI.CloseAll(); asked = true; foes = Foes(s, 3); UIRoot.Toast("¡SALEN DE LOS MATORRALES!"); Sfx.Play("bell", 0.6f); }, () => WorldUI.CloseAll()
                });
            }, 1.7f, () => !s.Done);
        }

        static void Hurt(Site s)
        {
            Walker me = null; me = Folk(s, s.at, "Caminante herido", "viajero", w =>
            {
                if (s.Done) { w.Say("Ya puedo andar. Que los caminos te cuiden."); return; }
                WorldUI.Choice("UN CAMINANTE HERIDO", "Me mordió algo ahí atrás. No llego al camino así... ¿Llevas algo que cure?", new[] { $"Darle una medicina (tienes {S.InBag("medicina")})", $"Vendarlo (vendas: {S.InBag("venda")})", "No puedo ayudarte" }, new Action[]
                {
                    () => Cure("medicina", 1), () => Cure("venda", 1), () => { WorldUI.CloseAll(); w.Say("Lo entiendo. Ten cuidado tú también."); }
                });
                void Cure(string id, int n) { WorldUI.CloseAll(); if (S.InBag(id) < n) { UIRoot.Toast("NO TIENES"); return; } S.Consume(id, n, false); Fx.Spawn(FxKind.Heal, w.transform.position); w.Sit(false); Won(s, "HAS SALVADO UNA VIDA", 12 + S.level, Random.value < 0.5f ? "elixir" : "regreso", 1); w.Say("Guardaba esto para el final del viaje. Es tuyo."); }
            }); if (me == null) s.on.missing += () => Hurt(s); else if (!s.Done) me.Sit(true);      // nobody free to play him: again in a moment
        }

        static void Dig(Site s, Transform root)
        {
            int step = s.Done ? 3 : 0; var hole = Put(root, "cavar", 28, 5, s.at, step, -2); if (!hole) return; if (step == 0) LightGlow.Attach(hole.transform, new Vector2(0, 0.6f), 1.1f, new Color(1f, 0.9f, 0.5f), 0.35f);
            Spot.Add(hole.gameObject, () =>
            {
                step++; hole.sprite = StripArt.Get("Sendero/cavar", 28, 5)[Mathf.Min(3, step)]; Fx.Spawn(FxKind.Dust, s.at + Vector2.up * 0.3f); Sfx.PlayAt("hit", s.at, 0.6f); if (step < 3) { UIRoot.Toast(step == 1 ? "LA TIERRA ESTÁ REMOVIDA..." : "¡LA PALA DA CON ALGO!"); return; }
                if (Random.value < 0.25f) { Foes(s, 2); UIRoot.Toast("¡NO ERA UN TESORO... SOLO!"); } Won(s, "TESORO ENTERRADO", 25 + S.level * 3, new[] { "plata", "hierro", "cristal" }[Random.Range(0, 3)], 2);
            }, 1f, () => !s.Done && step < 3);
        }

        static void Stones(Site s, Transform root)
        {
            var frames = StripArt.Get("Sendero/piedras", 24, 4); if (frames.Length < 6) return; var stone = new SpriteRenderer[3]; var rng = new System.Random(s.Key.GetHashCode()); var song = new List<int>(); for (int i = 0; i < 4; i++) song.Add(rng.Next(3)); int step = 0; bool heard = false, busy = false;
            Color[] glow = { new Color(0.5f, 0.85f, 1f), new Color(1f, 0.55f, 0.8f), new Color(0.8f, 0.6f, 1f) };
            void Light(int k, bool on) { if (stone[k]) stone[k].sprite = frames[k * 2 + (on ? 1 : 0)]; if (on) { Motes.Burst((Vector2)stone[k].transform.position + Vector2.up, glow[k], 8, 1.6f); Sfx.PlayAt("bell", stone[k].transform.position, 0.45f + k * 0.15f); } }
            IEnumerator Flash(int k, float secs) { Light(k, true); yield return new WaitForSeconds(secs); if (!s.Done) Light(k, false); }
            IEnumerator Sing() { busy = true; yield return new WaitForSeconds(0.4f); foreach (int k in song) { yield return Flash(k, 0.55f); yield return new WaitForSeconds(0.18f); } busy = false; heard = true; step = 0; UIRoot.Toast("REPITE LA CANCIÓN"); }
            for (int k = 0; k < 3; k++)
            {
                int me = k; stone[k] = Put(root, "piedras", 24, 4, s.at + new Vector2((k - 1) * 2f, k == 1 ? 0.7f : 0f), k * 2 + (s.Done ? 1 : 0)); Block(stone[k], 1f); LightGlow.Attach(stone[k].transform, new Vector2(0, 1f), 1.7f, glow[k], 0.4f);
                Spot.Add(stone[k].gameObject, () =>
                {
                    if (!heard) { UIRoot.Toast("LAS PIEDRAS CANTAN. ESCUCHA."); _i.StartCoroutine(Sing()); return; }
                    if (song[step] != me) { Sfx.Play("error"); UIRoot.Toast("SE CALLAN. ESCUCHA OTRA VEZ."); heard = false; return; }
                    step++; if (step < song.Count) { _i.StartCoroutine(Flash(me, 0.3f)); return; } Won(s, "LAS PIEDRAS TE RECUERDAN", 15 + S.level * 2, "cristal", 2); for (int q = 0; q < 3; q++) Light(q, true);
                }, 2.3f, () => !busy && !s.Done);
            }
        }

        static void Targets(Site s, Transform root)
        {
            var post = Put(root, "cartel", 24, 3, s.at + Vector2.down * 0.6f, 0); Block(post, 0.5f); bool on = false; Vector2[] spots = { new Vector2(-2.6f, 0.4f), new Vector2(-1.4f, 1.9f), new Vector2(0.4f, 2.5f), new Vector2(2f, 1.7f), new Vector2(2.8f, 0.1f) };
            IEnumerator Round()
            {
                on = true; int hit = 0; var up = new List<GameObject>(); foreach (var d in spots) { var at = s.at + d; if (!Walker.Open(at)) at = s.at + d * 0.6f; var sr = Put(root, "diana", 24, 3, at, 0); var g = sr.gameObject; Fx.Spawn(FxKind.Poof, at); var c = g.AddComponent<BoxCollider2D>(); c.size = new Vector2(0.9f, 1.2f); c.offset = new Vector2(0, 0.7f); var b = g.AddComponent<Breakable>(); b.coinChance = b.potionChance = 0f; b.broken = StripArt.Get("Sendero/diana", 24, 3)[1]; b.OnBreak = () => { hit++; Sfx.PlayAt("hit", at); }; up.Add(g); }
                float end = Time.time + 12f; while (Time.time < end && hit < spots.Length) yield return null; if (hit >= spots.Length) { if (!s.Done) { S.arrows += 15; Won(s, "¡TODAS! · +15 FLECHAS", 16 + S.level * 2); } } else UIRoot.Toast($"{hit} DE {spots.Length}. VUELVE A INTENTARLO.");
                yield return new WaitForSeconds(1.5f); foreach (var g in up) if (g) { Fx.Spawn(FxKind.Poof, g.transform.position); Destroy(g); } on = false;
            }
            Spot.Add(post.gameObject, () => { UIRoot.Toast("¡CINCO DIANAS, DOCE SEGUNDOS!"); Sfx.Play("bell", 0.7f); _i.StartCoroutine(Round()); }, 1.4f, () => !on && !s.Done);
        }

        static void Berries(Site s, Transform root)
        {
            int left = 4; for (int k = 0; k < 4; k++)
            {
                var at = s.at + new Vector2((k - 1.5f) * 1.5f, k % 2 * 0.9f - 0.3f); var bush = Put(root, "bayas", 24, 3, at, s.Done ? 1 : 0); if (!bush) continue; bool picked = s.Done;
                Spot.Add(bush.gameObject, () => { picked = true; left--; bush.sprite = StripArt.Get("Sendero/bayas", 24, 3)[1]; Pickup.GrantOrDrop("bayas", 2, at); Fx.Spawn(FxKind.Dust, at + Vector2.up * 0.5f); if (left == 0) Won(s, "CESTA LLENA", 0, "hierba", 2); }, 1.2f, () => !picked);
            }
        }

        static void Camp(Site s, Transform root)
        {
            Props.Put(root, "Living/tienda_anim_40x32", s.at + new Vector2(-2.2f, 1f), 0, true); Props.Fire(root, s.at); var fire = new GameObject("Descanso"); fire.transform.SetParent(root, false); fire.transform.position = s.at; Folk(s, s.at + new Vector2(1.6f, 0.4f), "Peregrina", "viajero", w => w.Say(new[] { "Al fuego siempre le cabe uno más.", "Dicen que bajo la calzada vieja corre un río verde.", "Si oyes cantar a una piedra, contéstale." }[Random.Range(0, 3)]));
            Spot.Add(fire, () => { var p = PlayerController.Current; p.Heal(9999); Fx.Spawn(FxKind.Heal, p.transform.position); Sfx.Play("heal"); if (!s.Done) Won(s, "DESCANSAS JUNTO AL FUEGO", 0, "guiso", 1); else UIRoot.Toast("DESCANSAS JUNTO AL FUEGO"); }, 1.3f);
        }

        static void Trap(Site s, Transform root)
        {
            var art = SouthLands.Art("South/Props/chest_anim_16x16"); if (art == null || art.Length == 0) return; var g = new GameObject("CofreTrampa"); g.transform.SetParent(root, false); g.transform.position = s.at; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = art[s.Done ? art.Length - 1 : 0]; sr.spriteSortPoint = SpriteSortPoint.Pivot; Block(sr, 0.85f); List<EnemyController> foes = null;
            Spot.Add(g, () =>
            {
                if (foes == null) { foes = Foes(s, 4); UIRoot.Toast("¡ERA UNA TRAMPA!"); Sfx.Play("bell", 0.8f); return; } if (!Fallen(foes)) { UIRoot.Toast("ACABA CON ELLOS PRIMERO"); return; }
                sr.sprite = art[art.Length - 1]; Sfx.Play("chest"); Won(s, "EL BOTÍN ES TUYO", 45 + S.level * 4, new[] { "elixir", "obsidiana", "plata" }[Random.Range(0, 3)], 2);
            }, 1.1f, () => !s.Done);
        }

        static void Shrine(Site s, Transform root)
        {
            var altar = Props.Loop(root, "Living/altar_anim_28x34", s.at, 5f); if (!altar) return; Block(altar, 1.3f); LightGlow.Attach(altar.transform, new Vector2(0, 1f), 3f, new Color(0.7f, 0.9f, 1f), 0.6f, true);
            Spot.Add(altar.gameObject, () => WorldUI.Choice("SANTUARIO OLVIDADO", "La piedra está tibia. Alguien dejó velas que no se apagan.", new[] { "Rezar", "Ofrecer 20 monedas", "Marcharte" }, new Action[]
            {
                () => { WorldUI.CloseAll(); PlayerController.Current.Heal(9999); Fx.Spawn(FxKind.Heal, PlayerController.Current.transform.position); Won(s, "EL SANTUARIO TE BENDICE", 0, "hierba", 3); },
                () => { WorldUI.CloseAll(); if (S.coins < 20) { UIRoot.Toast("NO TIENES TANTO"); return; } S.coins -= 20; PlayerController.Current.Heal(9999); Won(s, "LA PIEDRA ACEPTA TU OFRENDA", 0, Random.value < 0.5f ? "elixir" : "aceite_sagrado", 1); }, () => WorldUI.CloseAll()
            }), 2.2f, () => !s.Done);
        }
    }
}
