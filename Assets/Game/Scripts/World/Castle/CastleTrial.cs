using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The trial of a castle (v2.0): the inner gate is shut and each fortress asks for something else before its
    /// portcullis rises: a captain with the key, roots to cut, runes in order, darkness to push back, the cold, a race
    /// against the sand, valves among fire jets, crystals that shoot, a horn that calls three waves, or the tide.
    /// Once passed it stays passed (flag trial_x).</summary>
    public class CastleTrial : MonoBehaviour
    {
        public class Info { public string name, rule; public int spikes, jets, saws; }
        static Info T(string name, string rule, int spikes = 0, int jets = 0, int saws = 0) => new Info { name = name, rule = rule, spikes = spikes, jets = jets, saws = saws };

        static readonly Dictionary<char, Info> Defs = new Dictionary<char, Info>
        {
            ['a'] = T("LA LLAVE DEL CAPITÁN", "EL CAPITÁN DE LA GUARDIA LLEVA LA LLAVE. BÚSCALO EN EL SEGUNDO PASADIZO Y VÉNCELO.", 1),
            ['b'] = T("LAS TRES RAÍCES", "TRES RAÍCES VIVAS SUJETAN EL RASTRILLO. CÓRTALAS A GOLPES Y NO PISES LOS ESPINOS: ENVENENAN."),
            ['c'] = T("EL ORDEN DE LAS RUNAS", "CUATRO RUNAS SE ENCIENDEN POR TURNOS. MIRA EL ORDEN Y TÓCALAS IGUAL; SI TE EQUIVOCAS, DESPIERTAN LOS GUARDIANES.", 2),
            ['d'] = T("LA NOCHE SIN FUEGO", "AQUÍ DENTRO LA OSCURIDAD MUERDE. ENCIENDE LOS CUATRO BRASEROS PARA ECHARLA.", 2),
            ['e'] = T("EL ALIENTO HELADO", "EL FRÍO TE CONGELA LEJOS DEL FUEGO. VE DE HOGUERA EN HOGUERA Y ENCIENDE LAS CUATRO.", 2),
            ['f'] = T("LA CARRERA DE ARENA", "LA PALANCA DEL PRIMER PASADIZO ALZA EL RASTRILLO CUARENTA SEGUNDOS. CORRE ENTRE LAS TRAMPAS Y CRÚZALO.", 4, 0, 2),
            ['g'] = T("LAS VÁLVULAS DE LA FRAGUA", "EL SUELO ESCUPE FUEGO. CIERRA LAS TRES VÁLVULAS: CADA UNA APAGA UNA PARTE.", 0, 12),
            ['h'] = T("LOS OJOS DEL BRUJO", "CUATRO CRISTALES TE DISPARAN DESDE LOS PASADIZOS. RÓMPELOS TODOS.", 2, 2),
            ['i'] = T("EL CUERNO DEL REY", "TOCA EL CUERNO ANTE LA PUERTA INTERIOR Y RESISTE LAS TRES OLEADAS DE LA GUARDIA REAL.", 3, 0, 2),
            ['j'] = T("LA MAREA", "EL MAR ENTRA Y SALE DE LOS PASADIZOS. CUANDO SUBA, SÚBETE A UNA BALSA. GIRA LAS TRES RUEDAS PARA ECHARLO.", 2),
        };
        public static Info Def(char b) => Defs[b];
        public static string Flag(char b) => "trial_" + b;
        public static bool Passed(char b) => GameManager.State != null && GameManager.State.Has(Flag(b));

        CastleKeeps.Site _s; AmbushBars _bars; TrialNode _gate;
        readonly List<TrialNode> _nodes = new List<TrialNode>();
        readonly List<GameObject> _things = new List<GameObject>();       // roots, crystals: gone when broken
        readonly List<CastleTrap> _jets = new List<CastleTrap>();
        readonly List<EnemyController> _foes = new List<EnemyController>();
        readonly List<Vector2> _rafts = new List<Vector2>();
        int[] _order; int _step, _total, _wave; bool _open, _awake, _running, _wet; float _next, _shoot, _show; SpriteRenderer _tide;
        System.Random _rng;

        Vector2 G => _s.Gate;
        char B => _s.biome;

        public static void Set(Transform root, CastleKeeps.Site s)
        {
            var t = new GameObject("trial").AddComponent<CastleTrial>();
            t.transform.SetParent(root, false); t._s = s; t.Build();
        }

        static CastleTrial Of(char b)
        {
            foreach (var t in FindObjectsByType<CastleTrial>(FindObjectsSortMode.None)) if (t.B == b) return t;
            return null;
        }

        /// <summary>Where the mission should lead inside the walls: what is left of the trial, then the door of the keep.</summary>
        public static Vector2 Target(CastleKeeps.Site s, Vector2 from)
        {
            var t = Passed(s.biome) ? null : Of(s.biome); if (t == null) return s.Door;
            Vector2 best = s.Gate + new Vector2(0, CastleKeeps.Inner - 1.5f); float d = float.MaxValue;
            void Try(Vector2 at) { float k = (at - from).sqrMagnitude; if (k < d) { d = k; best = at; } }
            foreach (var n in t._nodes) if (n != null && !n.done) Try(n.transform.position);
            foreach (var g in t._things) if (g != null) Try(g.transform.position);
            foreach (var e in t._foes) if (Alive(e)) Try(e.transform.position);
            return best;
        }

        // ------------------------------------------------------------------ setting it up
        Transform Root => transform;
        SpriteRenderer Put(string art, float x, float y, float w = 0, float h = 0) =>
            CastleKeeps.Put(Root, CastleKeeps.Art(art), G + new Vector2(x, y), w > 0 ? new Vector2(w, h) : default, h * 0.5f);

        TrialNode Node(SpriteRenderer sr, System.Action<TrialNode> use, float prompt = 1.8f)
        {
            var n = sr.gameObject.AddComponent<TrialNode>(); n.use = use; n.promptHeight = prompt; n.index = _nodes.Count; _nodes.Add(n); return n;
        }

        static void Frame(TrialNode n, string sheet, int f)
        {
            var fr = SouthLands.Art("Keeps/" + sheet); if (fr.Length > f) n.GetComponent<SpriteRenderer>().sprite = fr[f];
        }

        void Build()
        {
            _rng = new System.Random(B * 131 + GameManager.State.worldSeed);
            Traps();
            if (Passed(B)) { _open = true; return; }
            // the portcullis of the inner gate; asking it tells the rule
            var fr = SouthLands.Art("Keeps/" + B + "_bars_anim_36x44");
            var sr = CastleKeeps.Put(Root, fr.Length > 0 ? fr[0] : null, G + new Vector2(0, CastleKeeps.Inner - 0.05f), new Vector2(2.4f, 0.8f), 0.4f);
            _bars = sr.gameObject.AddComponent<AmbushBars>(); _bars.frames = fr; _bars.Close();
            _gate = new GameObject("ask").AddComponent<TrialNode>(); _gate.transform.SetParent(Root, false);
            _gate.transform.position = G + new Vector2(0, CastleKeeps.Inner - 0.6f); _gate.promptHeight = 2.2f;
            _gate.use = n => { Sfx.Play("block"); UIRoot.ShowDialog(Def(B).name + ". " + Def(B).rule); };

            switch (B)
            {
                case 'b':
                    foreach (var at in new[] { new Vector2(-14f, 4f), new Vector2(14f, 9.4f), new Vector2(9f, 18.4f) }) Thing("root", at, 5, 1.4f);
                    break;
                case 'h':
                    foreach (var at in new[] { new Vector2(-13.6f, 3.6f), new Vector2(14f, 11.4f), new Vector2(-14f, 17.8f), new Vector2(13.6f, 17.8f) })
                    { var g = Thing("crystal", at, 5, 0.9f); LightGlow.Attach(g.transform, new Vector2(0, 1.2f), 2.4f, _s.light, 0.8f, true); }
                    break;
                case 'c':
                    _order = new[] { 0, 1, 2, 3 }; for (int i = 3; i > 0; i--) { int j = _rng.Next(i + 1); (_order[i], _order[j]) = (_order[j], _order[i]); }
                    for (int i = 0; i < 4; i++) { var r = CastleKeeps.Put(Root, null, G + new Vector2(-6f + i * 4f, 17f)); Frame(Node(r, Rune, 1.3f), "rune_anim_24x18", 0); r.sortingOrder = -40; }
                    break;
                case 'd': case 'e':
                    foreach (var at in new[] { new Vector2(-10f, 4.8f), new Vector2(13f, 8.6f), new Vector2(-13.4f, 15.6f), new Vector2(10f, 18.4f) }) Node(Put("brazier_off", at.x, at.y, 0.8f, 0.4f), Light, 2f);
                    break;
                case 'f': Frame(Node(CastleKeeps.Put(Root, null, G + new Vector2(-14f, 4.2f), new Vector2(0.8f, 0.4f), 0.2f), Lever), "valve_anim_24x28", 0); break;
                case 'g': case 'j':
                    foreach (var at in new[] { new Vector2(-13.8f, 4.4f), new Vector2(13.8f, 11f), new Vector2(12f, 18.4f) }) Frame(Node(CastleKeeps.Put(Root, null, G + at, new Vector2(0.8f, 0.4f), 0.2f), Valve), "valve_anim_24x28", 0);
                    break;
                case 'i': Node(Put("horn", 4f, 18f, 1f, 0.4f), Horn); break;
            }
            if (B == 'j')
            {
                foreach (var at in new[] { new Vector2(-6f, 3f), new Vector2(3f, 3.6f), new Vector2(12f, 4.4f), new Vector2(9f, 9f), new Vector2(0f, 10f), new Vector2(-9f, 10f), new Vector2(-12f, 16f), new Vector2(-4f, 17.6f), new Vector2(6f, 17f) })
                { Put("raft", at.x, at.y).sortingOrder = -39; _rafts.Add(G + at + new Vector2(0, 0.55f)); }
                _tide = CastleKeeps.Put(Root, CastleKeeps.Art("tide"), G + new Vector2(0, 0.9f), default, 0, -41);
                _tide.drawMode = SpriteDrawMode.Tiled; _tide.size = new Vector2(CastleKeeps.Half * 2f - 1.8f, CastleKeeps.Inner - 0.9f); _tide.color = Color.clear;
            }
            _total = _nodes.Count + _things.Count;
        }

        GameObject Thing(string art, Vector2 at, int hits, float w)
        {
            var g = Put(art, at.x, at.y, w, 0.8f).gameObject;
            var br = g.AddComponent<Breakable>(); br.hits = hits; br.coinChance = 1f; br.potionChance = 0.3f;
            br.OnBreak = () => { _things.Remove(g); Count(_total - _things.Count); };
            _things.Add(g); return g;
        }

        /// <summary>The traps of the passages: they are there in every visit, and the enemies fall in them too.</summary>
        void Traps()
        {
            var d = Def(B);
            var lines = new[] { new Vector2(13.4f, 7.2f), new Vector2(-13.4f, 13.6f), new Vector2(0f, 3.6f), new Vector2(4f, 11f) };
            var sp = SouthLands.Art("Keeps/trap_spiketrap_anim_16x24"); var jt = SouthLands.Art("Keeps/trap_firejet_anim_16x48"); var sw = SouthLands.Art("Keeps/trap_saw_anim_44x26");
            for (int k = 0; k < d.spikes && k < lines.Length && sp.Length > 3; k++)
                for (int i = -1; i <= 1; i++)
                {
                    // across the openings of the walls; in the open, a line you may walk around
                    var t = CastleKeeps.Put(Root, sp[0], G + lines[k] + (k < 2 ? new Vector2(i, 0) : new Vector2(0, i)), default, 0, -46).gameObject.AddComponent<SpikeTrap>();
                    t.frames = sp; t.period = 2.8f; t.offset = k * 0.7f + i * 0.25f;
                }
            for (int k = 0; k < d.jets && jt.Length > 5; k++)
            {
                int row = k % 3, col = k / 3;
                var sr = CastleKeeps.Put(Root, jt[0], G + new Vector2(-10f + col * 6f + row * 1.4f, row == 0 ? 3.6f : row == 1 ? 10.2f : 17f));
                LightGlow.Attach(sr.transform, new Vector2(0, 1.4f), 2.4f, new Color(1f, 0.5f, 0.15f), 0.7f, true);
                var t = sr.gameObject.AddComponent<FireJet>(); t.frames = jt; t.period = 3.2f; t.offset = k * 0.55f; _jets.Add(t);
            }
            for (int k = 0; k < d.saws && sw.Length > 0; k++)
            {
                float y = k == 0 ? 11.4f : 15.2f; var t = CastleKeeps.Put(Root, sw[0], G + new Vector2(-6f, y)).gameObject.AddComponent<SawBlade>();
                t.frames = sw; t.a = G + new Vector2(-7f, y); t.b = G + new Vector2(2f + k * 5f, y); t.speed = 3f;
            }
            if (B == 'b')
                foreach (var at in new[] { new Vector2(-10f, 3.4f), new Vector2(-3f, 4.4f), new Vector2(7f, 4.8f), new Vector2(10f, 11.2f), new Vector2(1f, 9f), new Vector2(-7f, 11.4f), new Vector2(-6f, 16f), new Vector2(3f, 18f) })
                { Put("thorns", at.x, at.y).sortingOrder = -39; _rafts.Add(G + at + new Vector2(0, 0.4f)); }
            if (Passed(B)) foreach (var j in _jets) if (j) j.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ what each one asks
        /// <summary>The garrison has come: the captain of the first castle takes his place.</summary>
        public void Wake()
        {
            if (_awake || _open) return;
            _awake = true;
            if (B != 'a') return;
            var e = CastleKeeps.Soldier(transform.parent, _s, _rng, new Vector2(-2f, 10.4f), true, EnemyRank.Champion, false);
            if (e != null) _foes.Add(e); else Open();
        }

        static bool Alive(EnemyController e) => e != null && e.health != null && !e.health.IsDead;

        void Count(int n)
        {
            if (_open) return;
            if (n >= _total) { Open(); return; }
            Sfx.Play("select", 0.8f); UIRoot.Toast($"{Def(B).name}: {n}/{_total}", 2f);
        }

        int Done { get { int n = 0; foreach (var x in _nodes) if (x.done) n++; return n; } }

        void Light(TrialNode n)
        {
            n.done = true; n.GetComponent<SpriteRenderer>().enabled = false;
            foreach (var c in n.GetComponents<Collider2D>()) c.enabled = false;
            CastleKeeps.Brazier(Root, n.transform.position, new Color(1f, 0.7f, 0.35f));
            Sfx.PlayAt("fire_ignite", n.transform.position, 0.8f); Count(Done);
        }

        void Valve(TrialNode n)
        {
            n.done = true; Frame(n, "valve_anim_24x28", 1); Sfx.Play("gate", 0.7f);
            for (int i = 0; i < _jets.Count; i++) if (i % 3 == n.index && _jets[i]) { Fx.Spawn(FxKind.Dust, _jets[i].transform.position); _jets[i].gameObject.SetActive(false); }
            Count(Done);
        }

        void Rune(TrialNode n)
        {
            if (n.index == _order[_step])
            {
                n.done = true; Frame(n, "rune_anim_24x18", 1); Fx.Spawn(FxKind.Sparkle, n.transform.position); _step++; Count(_step); return;
            }
            Sfx.Play("error"); UIRoot.Toast("ORDEN EQUIVOCADO: LOS GUARDIANES DESPIERTAN", 2.2f); _step = 0;
            foreach (var r in _nodes) { r.done = false; Frame(r, "rune_anim_24x18", 0); }
            for (int i = 0; i < 2; i++) Call(new Vector2(-3f + i * 6f, 15.6f), false);
        }

        void Call(Vector2 off, bool strong)
        {
            Fx.Spawn(FxKind.Poof, G + off + Vector2.up * 0.3f);
            var e = CastleKeeps.Soldier(transform.parent, _s, _rng, off, strong, EnemyRank.Normal, false);
            if (e != null) { e.aggroRange = Mathf.Max(e.aggroRange, 14f); _foes.Add(e); }
        }

        void Horn(TrialNode n)
        {
            if (_running) return;
            _running = true; n.done = true; _wave = 0; Sfx.Play("summon"); CameraFollow.Shake(0.3f, 0.08f);
            UIRoot.TitleCard("EL CUERNO DEL REY", "RESISTE TRES OLEADAS"); StartCoroutine(Waves(n));
        }

        IEnumerator Waves(TrialNode n)
        {
            for (_wave = 1; _wave <= 3; _wave++)
            {
                yield return new WaitForSeconds(1.4f);
                UIRoot.Toast($"OLEADA {_wave}/3", 2f); Sfx.Play("summon", 0.7f);
                for (int i = 0; i < 3 + _wave; i++) { Call(new Vector2(i % 2 == 0 ? -12f + i : 12f - i, 15f + i % 3 * 1.4f), i < _wave); yield return new WaitForSeconds(0.25f); }
                while (_foes.Exists(Alive))
                {
                    var p = PlayerController.Current;
                    // whoever flees or falls must blow it again
                    if (p == null || p.health.IsDead || Vector2.Distance(p.transform.position, G + new Vector2(0, 16f)) > 34f)
                    { foreach (var e in _foes) if (Alive(e)) Destroy(e.gameObject); _foes.Clear(); _running = false; n.done = false; yield break; }
                    yield return new WaitForSeconds(0.3f);
                }
                _foes.Clear();
            }
            Open();
        }

        void Lever(TrialNode n)
        {
            if (_running) return;
            StartCoroutine(Race(n));
        }

        IEnumerator Race(TrialNode n)
        {
            _running = true; n.done = true; Frame(n, "valve_anim_24x28", 1); _bars.Open(); _gate.done = true; Sfx.Play("gate");
            UIRoot.TitleCard("¡CORRE!", "EL RASTRILLO CAE EN CUARENTA SEGUNDOS");
            for (int t = 40; t > 0; t--)
            {
                if (t == 20 || t == 10 || t <= 5) { UIRoot.Toast(t + " SEGUNDOS", 0.9f); Sfx.Play("select", 0.6f); }
                for (int k = 0; k < 5; k++)
                {
                    var p = PlayerController.Current;
                    if (p != null && _s.Area.Contains(p.transform.position) && p.transform.position.y > G.y + CastleKeeps.Inner + 1.2f) { Open(); yield break; }
                    yield return new WaitForSeconds(0.2f);
                }
            }
            _bars.Close(); Sfx.Play("gate"); CameraFollow.Shake(0.2f, 0.06f); UIRoot.Toast("EL RASTRILLO HA CAÍDO. VUELVE A LA PALANCA", 2.4f);
            n.done = false; _gate.done = false; Frame(n, "valve_anim_24x28", 0); _running = false;
        }

        void Open()
        {
            if (_open) return;
            _open = true; _foes.Clear();
            GameManager.State.Set(Flag(B));
            if (_bars) _bars.Open(); if (_gate) _gate.done = true;
            foreach (var n in _nodes) n.done = true;
            foreach (var j in _jets) if (j) j.gameObject.SetActive(false);
            Sfx.Play("gate"); Sfx.Jingle("discover"); CameraFollow.Shake(0.3f, 0.08f);
            UIRoot.TitleCard("RETO SUPERADO", "LA PUERTA INTERIOR ESTÁ ABIERTA"); Progression.AddXP(30 + 12 * Nature.Lord(B));
            GameManager.AutoSave(false, true);
        }

        // ------------------------------------------------------------------ what each one does to you
        void Update()
        {
            var p = PlayerController.Current;
            if (_tide != null) _tide.color = Color.Lerp(_tide.color, new Color(1, 1, 1, _wet && !_open ? 1f : 0f), Time.deltaTime * 2.5f);
            if (p == null || p.health == null || p.health.IsDead) return;
            Vector2 at = p.transform.position, d = at - G;
            bool inside = Mathf.Abs(d.x) < CastleKeeps.Half && d.y > 0.5f && d.y < CastleKeeps.Inner;
            if (B == 'c' && !_open) ShowOrder(inside);
            if (Time.time < _next) return;
            _next = Time.time + 0.4f;
            if (B == 'b' && inside) foreach (var t in _rafts) if ((t - at).sqrMagnitude < 0.8f) StatusFx.Apply(p.health, "ponzona", 4f, true);
            if (_open) return;
            // already in the ward (the race won, or a game from before the trials): the way out must be open
            if (Mathf.Abs(d.x) < CastleKeeps.Half && d.y > CastleKeeps.Inner + 1.4f && d.y < CastleKeeps.Back) { Open(); return; }
            if (B == 'a' && _awake && !_foes.Exists(Alive)) { UIRoot.Toast("EL CAPITÁN SUELTA LA LLAVE", 2f); Open(); return; }
            if (B == 'j') Tide(p, at, inside);
            if (!inside) return;
            if (B == 'd') StatusFx.Apply(p.health, "oscuridad", 1.6f, true);
            if (B == 'e' && !Warm(at)) StatusFx.Apply(p.health, "congelacion", 1.6f, true);
            if (B == 'h' && Time.time > _shoot) Shoot(p, at);
        }

        bool Warm(Vector2 at)
        {
            if ((at - G).y < 2.5f) return true;                     // the braziers of the gate
            foreach (var n in _nodes) if (n.done && ((Vector2)n.transform.position - at).sqrMagnitude < 36f) return true;
            return false;
        }

        void Shoot(PlayerController p, Vector2 at)
        {
            _shoot = Time.time + 2.4f; var a = GameAssets.I; if (a == null) return;
            foreach (var g in _things)
            {
                if (g == null) continue;
                Vector2 from = (Vector2)g.transform.position + Vector2.up * 1.1f, to = at + Vector2.up * 0.4f - from;
                if (to.sqrMagnitude < 90f) Projectile.Fire(a.magicBoltPrefab != null ? a.magicBoltPrefab : a.fireballPrefab, from + to.normalized * 0.9f, to, 5.5f, Mathf.Max(3, Mathf.CeilToInt(p.health.maxHP * 0.08f)), Team.Enemy, g.transform);
            }
        }

        void Tide(PlayerController p, Vector2 at, bool inside)
        {
            float ph = Mathf.Repeat(Time.time, 15f); bool wet = ph > 9f;
            if (wet != _wet) { _wet = wet; if (inside) { UIRoot.Toast(wet ? "¡SUBE LA MAREA!" : "LA MAREA BAJA", 1.6f); Sfx.Play("splash", 0.8f); } }
            if (!wet || !inside || ph < 10.2f) return;
            foreach (var r in _rafts) if (Mathf.Abs(r.x - at.x) < 1.2f && Mathf.Abs(r.y - at.y) < 0.9f) return;
            StatusFx.Apply(p.health, "asfixia", 1.6f, true);
            p.health.Damage(new DamageInfo { amount = Mathf.Max(1, Mathf.CeilToInt(p.health.maxHP * 0.02f)), source = Team.Neutral, element = Element.None });
        }

        /// <summary>The runes light one after another, in the order asked, until the first is touched.</summary>
        void ShowOrder(bool inside)
        {
            if (!inside || _step > 0) return;
            _show += Time.deltaTime; int k = (int)(_show / 0.8f) % 7;
            for (int i = 0; i < 4; i++) Frame(_nodes[_order[i]], "rune_anim_24x18", i == k ? 1 : 0);
        }
    }
}
