using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The fights of the giants (2026-12-25); the Mother of Blood is in BossBrain.Madre. Art: Tools/CharAnim/gigantes*.py -> Resources/GiantFx/&lt;kind&gt;_*.
    ///   gorgrak  El Caudillo: an axe that comes back, a leap, a charge that leaves him dazed if you dodge it, a war banner
    ///            you must break, a whirlwind
    ///   coloso   Coloso de Escarcha: blocks of ice fall and stay; when the blizzard comes only a block keeps you alive
    ///   diablo   El Diablo: tridents from the sky, the floor opens in a grid, he flies and falls on you, and the pact: of four
    ///            seals only the golden one is safe, and it changes places
    /// Each one has a moment when he is open: he kneels and every blow hurts him half as much again.</summary>
    public partial class BossBrain
    {
        const string G = "GiantFx/";
        string _kind, _look; SummonerPose _pose; Transform _groot; GameObject _banner; float _open, _baseY; Transform _art;
        readonly List<IceBlock> _ice = new List<IceBlock>();
        public bool IsGiant => _kind != null;
        public bool Open => Time.time < _open;
        public GameObject Banner => _banner;
        public IReadOnlyList<IceBlock> Ice { get { _ice.RemoveAll(b => b == null); return _ice; } }
        /// <summary>How much of a blow he takes: more while he is open, less behind the colossus' armour or by the banner.</summary>
        public float Taken => !IsGiant ? 1f : Open ? 1.5f : _banner != null ? 0.5f : _eggs.Count > 0 && Eggs.Count > 0 ? 0.6f : _kind == "golem" && Phase >= 2 ? 0.7f : 1f;

        void GiantInit()
        {
            _kind = pattern == "madre" ? "madre" : pattern == "gorgrak" ? "orco" : pattern == "coloso" ? "golem" : pattern == "diablo" ? "diablo" : pattern == "titan" ? "golem" : pattern == "general" ? "orco" : pattern == "dragon" ? "dragon" : pattern.StartsWith("vacio_") ? "vacio" : null; if (_kind == null) return;
            _look = pattern == "titan" || pattern == "general" ? pattern : Void ? pattern.Substring(6) : _kind;          // the lords of Hell fight like their kin and look like themselves
            _pose = GetComponent<SummonerPose>(); if (_pose == null) _pose = gameObject.AddComponent<SummonerPose>(); _pose.set = G + _look + "_pose_"; _art = transform.Find("Sprite"); if (_art) _baseY = _art.localPosition.y;
        }

        Transform Groot { get { if (_groot == null) _groot = new GameObject("GiantFx_" + _kind).transform; return _groot; } }
        void GiantClear()
        {
            if (_groot) Destroy(_groot.gameObject); _groot = null; _banner = null; _ice.Clear(); _eggs.Clear(); _pools.Clear(); Drinking = false; _open = 0f; if (_pose) _pose.Stop(); Lift(0f);
            _e.health.SetInvulnerable(false); var sr = _art ? _art.GetComponent<SpriteRenderer>() : null; if (sr) sr.enabled = true;
            var c = GetComponent<Collider2D>(); if (c && !_e.health.IsDead) c.enabled = true;
        }
        void OnDisable() { if (_kind != null) { StopAllCoroutines(); _busy = false; GiantClear(); } }

        Element El => _look == "golem" ? Element.Frost : _kind == "diablo" || _kind == "dragon" || _look == "titan" ? Element.Fire : Element.None;
        bool Titan => _look == "titan"; bool General => _look == "general";
        static Vector2 Rot(Vector2 v, float deg) => Quaternion.Euler(0, 0, deg) * v;
        Vector2 To(PlayerController p) { var d = p ? Feet(p) - (Vector2)transform.position : Vector2.right; return d.sqrMagnitude < 0.01f ? Vector2.right : d.normalized; }
        void Lift(float y) { if (_art) _art.localPosition = new Vector3(_art.localPosition.x, _baseY + y / Mathf.Max(0.1f, transform.lossyScale.y), _art.localPosition.z); }

        /// <summary>Only the lords of Hell name their moves and give warnings; the bosses of the Earth just do them (user, 2026-12-25).</summary>
        bool Loud => HellDimension.Contains(transform.position);
        void Hint(string text, float seconds) { if (Loud && text != "") UIRoot.Toast(text, seconds); }

        void Say(string name, string move, float hold, PlayerController p, string pose = null, float fps = 9f, bool loop = false)
        {
            LastMove = move; if (Loud && name != "") UIRoot.Popup(_e.Body + Vector2.up * 3.4f, name, Color.Lerp(fxColor, Color.white, 0.35f)); _e.Hold(hold); if (p) _e.Face(p.Body - _e.Body);
            if (pose != null) _pose.Play(pose, fps, loop); Motes.Gather(_e.Body + Vector2.up, fxColor, 18, 2.4f, 0.4f);
        }

        GameObject Put(string fx, Vector2 at, float scale = 1f, float fps = 12f, int order = 90, bool loop = false)
        {
            var go = PackFx.Play(G + _look + "_" + fx, at, Color.white, scale, fps, order); if (go == null) return null;
            go.transform.SetParent(Groot, true); if (loop) { var an = go.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; }
            return go;
        }
        void Mark(Vector2 at, float r, float delay, int dmg, string fx, float scale = 1f) =>
            SkillMark.Spawn(at, r, delay, dmg, _e, fx == "" ? "" : G + _look + "_" + fx, fxColor, Color.white, El, scale).transform.SetParent(Groot, true);

        bool Room(Vector2 at)
        {
            var arena = BossArena.For(_e); if (arena != null && !arena.Contains(at, 1f)) return false;
            if (VoidDimension.Contains(at)) { for (int i = 0; i < 8; i++) if (VoidDimension.NoFloor(at + Rot(Vector2.right, i * 45) * 1.1f)) return false; }
            else if (HellDimension.Contains(at)) { for (int i = 0; i < 8; i++) if (HellDimension.InLava(at + Rot(Vector2.right, i * 45) * 0.9f)) return false; }
            else if (WorldInfo.Current != null && !WorldInfo.Current.Walkable(at)) return false;
            foreach (var c in Physics2D.OverlapCircleAll(at + Vector2.up * 0.7f, 0.9f)) if (!c.isTrigger && c.GetComponentInParent<Actor>() == null) return false;
            return true;
        }

        IEnumerator Kneel(float seconds, string toast)
        {
            _open = Time.time + seconds; _pose.Play("helpless", 5f, true); Hint(toast, 2f); Sfx.Play("guard_break"); Motes.Burst(_e.Body + Vector2.up, fxColor, 26, 4f);
            while (Time.time < _open && !_e.health.IsDead) { _e.Hold(0.3f); yield return null; }
            _pose.Stop();
        }

        void Strike(Vector2 at, float r, int dmg, float push = 8f)
        {
            Combat.Hit(at, r, new DamageInfo { amount = dmg, knockback = push, source = _e.health.team, heavy = true, element = El, ranged = true }, transform);
        }

        void GiantMoves(PlayerController p, List<System.Func<IEnumerator>> m)
        {
            if (Void) VoidMoves(p, m);
            else if (_kind == "madre") MotherMoves(p, m);
            else if (_kind == "orco")
            {
                m.Add(() => Axe(p)); m.Add(() => Leap(p, 1)); m.Add(() => Rush(p)); m.Add(() => Fault(p, Phase == 3 ? 5 : 3));
                if (Phase >= 2) { m.Add(() => WarBanner(p)); m.Add(() => Summon(2)); }
                if (Phase >= 3) { m.Add(() => Whirl(p)); m.Add(() => Leap(p, 3)); }
            }
            else if (_kind == "dragon")
            {
                m.Add(() => Breath(p)); m.Add(() => Fireballs(p)); m.Add(() => Flight(p)); m.Add(() => VolcanoRain(p, 4 + Phase * 2));
                if (Phase >= 2) { m.Add(() => FirePass(p)); m.Add(() => Fissures(p)); m.Add(() => Summon(2)); }
                if (Phase >= 3) m.Add(() => Cataclysm(p));
            }
            else if (_kind == "golem")
            {
                m.Add(() => Avalanche(p, 4 + Phase)); m.Add(() => Fault(p, Phase)); m.Add(() => Prison(p));
                if (Phase >= 2) { m.Add(() => Storm(p)); m.Add(() => Shards(p)); }
                if (Phase >= 3) { m.Add(() => Leap(p, 1)); m.Add(() => Summon(2)); }
            }
            else
            {
                m.Add(() => Tridents(p, 3 + Phase)); m.Add(() => Skulls(p)); m.Add(() => Fissures(p)); m.Add(() => Flight(p));
                if (Phase >= 2) { m.Add(() => Pact(p)); m.Add(() => Drag(p)); m.Add(() => Summon(2)); }
                if (Phase >= 3) m.Add(() => Apocalypse(p));
            }
        }

        /// <summary>Casts one move by its name right now (tests and captures).</summary>
        public bool Force(string move)
        {
            var p = PlayerController.Current; if (!IsGiant || p == null) return false; StopAllCoroutines(); GiantClear();
            IEnumerator r = move == "axe" ? Axe(p) : move == "leap" ? Leap(p, 1) : move == "charge" ? Rush(p) : move == "fault" ? Fault(p, 3) : move == "banner" ? WarBanner(p) : move == "whirl" ? Whirl(p)
                : move == "avalanche" ? Avalanche(p, 6) : move == "prison" ? Prison(p) : move == "storm" ? Storm(p) : move == "shards" ? Shards(p)
                : move == "tridents" ? Tridents(p, 5) : move == "skulls" ? Skulls(p) : move == "fissures" ? Fissures(p) : move == "flight" ? Flight(p) : move == "pact" ? Pact(p) : move == "drag" ? Drag(p) : move == "apocalypse" ? Apocalypse(p)
                : move == "breath" ? Breath(p) : move == "fireballs" ? Fireballs(p) : move == "meteors" ? VolcanoRain(p, 7) : move == "pass" ? FirePass(p) : move == "cataclysm" ? Cataclysm(p) : null;
            if (Mother) r = MotherMove(move, p); if (Void) r = VoidMove(move, p);
            if (r == null) return false; StartCoroutine(Run(r)); return true;
        }

        IEnumerator Rage(int to)
        {
            Phase = to; _e.Hold(2.2f); _pose.Play("rage", 8f, true); Sfx.Play("boss_phase"); Sfx.Play("boss_roar"); CameraFollow.Shake(0.7f, 0.22f); BossHud.Phase(to);
            UIRoot.Toast(Mother ? (to == 2 ? "«BEBED, HIJOS MÍOS»" : "«MI CORAZÓN LATE CON TU SANGRE»") : _kind == "dragon" ? (to == 2 ? "IGNARATH ABRE LAS ALAS" : "EL VOLCÁN RESPIRA CON ÉL") : Titan ? (to == 2 ? "LA ROCA SE PONE AL ROJO" : "SU CORAZÓN ES UN VOLCÁN") : General ? (to == 2 ? "«¡QUE NADIE RETROCEDA!»" : "«¡OTRA VEZ! ¡CARGAD OTRA VEZ!»") : _kind == "orco" ? (to == 2 ? "«¡POR LA HORDA!»" : "«¡TU CRÁNEO IRÁ A MI CINTO!»") : _kind == "golem" ? (to == 2 ? "EL HIELO SE CIERRA SOBRE SU CORAZÓN" : "LA MONTAÑA DESPIERTA") : to == 2 ? "«FIRMEMOS UN PACTO»" : "«ARRODÍLLATE ANTE EL ABISMO»", 2.4f);
            var arena = GetComponentInParent<BossArena>() ?? BossArena.For(_e); if (arena) arena.Flare(to);
            string fx = Mother ? "geyser" : _kind == "orco" ? "crack" : _kind == "golem" ? "spike" : "pillar";
            for (int ring = 0; ring < to; ring++)
            {
                float r = 2.8f + ring * 1.8f; int n = 8 + ring * 4;
                for (int i = 0; i < n; i++) Mark((Vector2)transform.position + Rot(Vector2.right, ring * 15f + i * 360f / n) * new Vector2(r, r * 0.8f), 0.75f, 0.8f, Dmg(2), fx);
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(0.6f); _pose.Stop();
        }

        // ------------------------------------------------------------ shared
        /// <summary>He leaps out of the way of everything and falls where you were; the third leap of a row leaves him open.</summary>
        IEnumerator Leap(PlayerController p, int times)
        {
            for (int k = 0; k < times && p != null && !_e.health.IsDead; k++)
            {
                Say(_kind == "golem" ? "DERRUMBE" : General ? "SALTO DEL GENERAL" : "SALTO DEL CAUDILLO", "leap", 1.7f, p, "leap", 7f); Sfx.PlayAt("boss_roar", transform.position, 0.6f); yield return new WaitForSeconds(0.32f);
                Vector2 from = transform.position, to = Feet(p); for (int i = 0; i < 8 && !Room(to); i++) to = Vector2.Lerp(to, from, 0.25f); if (!Room(to)) to = from;
                var c = GetComponent<Collider2D>(); if (c) c.enabled = false; Mark(to, 2f, 0.62f, Dmg(3), "");
                for (float t = 0; t < 0.62f; t += Time.deltaTime) { float q = t / 0.62f; _e.PlaceAt(Vector2.Lerp(from, to, q)); Lift(Mathf.Sin(q * Mathf.PI) * 4.2f); yield return null; }
                _e.PlaceAt(to); Lift(0f); if (c) c.enabled = true; CameraFollow.Shake(0.45f, 0.2f); Sfx.Play("hammer_slam"); PackFx.Play(G + (General ? "general_dust" : "orco_dust"), to, Titan || _kind == "dragon" ? new Color(1f, 0.75f, 0.5f) : _kind == "golem" ? new Color(0.75f, 0.9f, 1f) : Color.white, 1f, 14f, 20);
                for (int i = 0; i < 8; i++) Mark(to + Rot(Vector2.right, i * 45f + 20f) * new Vector2(3.1f, 2.4f), 0.65f, 0.35f, Dmg(1), _kind == "golem" ? "spike" : "crack", 0.8f);
                yield return new WaitForSeconds(0.55f);
            }
            _pose.Stop(); if (times > 1) yield return Kneel(2.4f, "¡ESTÁ SIN ALIENTO! ¡ATACA!");
        }

        /// <summary>The floor breaks in lines that run toward you.</summary>
        IEnumerator Fault(PlayerController p, int lines)
        {
            Say(Titan ? "PÚAS DE MAGMA" : _kind == "golem" ? "PÚAS DEL GLACIAR" : "FALLA DE GUERRA", "fault", 1.3f, p); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.45f); CameraFollow.Shake(0.3f, 0.14f); Sfx.Play("hammer_slam");
            Vector2 aim = To(p), at = transform.position; string fx = _kind == "golem" ? "spike" : "crack";
            for (int l = 0; l < lines; l++) for (int i = 0; i < 8; i++) Mark(at + Rot(aim, (l - (lines - 1) / 2f) * 30f) * (1.9f + i * 1.05f), 0.7f, 0.3f + i * 0.11f, Dmg(2), fx, 0.9f + i * 0.03f);
            yield return new WaitForSeconds(0.8f);
        }

        // ------------------------------------------------------------ Gorgrak
        IEnumerator Axe(PlayerController p)
        {
            Say(General ? "HACHA DEL GENERAL" : "HACHA DEL CAUDILLO", "axe", 1.2f, p, "strike", 9f); yield return new WaitForSeconds(0.4f); Sfx.PlayAt("heavy_swing", transform.position, 1f); int n = Phase == 1 ? 1 : Phase == 2 ? 2 : 3; Vector2 aim = To(p);
            for (int i = 0; i < n; i++) { var g = Put("axe", _e.Body, 1f, 20f, 95, true); if (g) g.AddComponent<ReturningAxe>().Set(_e, Rot(aim, (i - (n - 1) / 2f) * 34f), 8f, Dmg(2)); }
            yield return new WaitForSeconds(0.9f);
        }

        IEnumerator Rush(PlayerController p)
        {
            Say("EMBESTIDA", "charge", 2.4f, p, "roar", 9f); Sfx.Play("boss_roar", 0.7f); Put("roar", _e.Body + _e.facing * 2f, 1f, 9f, 96); Vector2 aim = To(p), from = transform.position; float len = 9f;
            for (int i = 1; i < 9; i++) Mark(from + aim * (i * 1.1f), 0.95f, 0.75f + i * 0.045f, 0, ""); yield return new WaitForSeconds(0.75f);
            _pose.Stop(); bool hit = false, wall = false; float gone = 0f, dust = 0f;
            for (float t = 0; gone < len && t < 1.6f && !_e.health.IsDead; t += Time.deltaTime)
            {
                Vector2 at = transform.position, next = at + aim * 11f * Time.deltaTime; if (!Room(next + aim * 0.4f)) { wall = true; break; }
                _e.PlaceAt(next); _e.Face(aim); gone += 11f * Time.deltaTime; if (gone > dust) { dust += 1.3f; Put("crack", at, 0.5f, 18f, -5); }
                if (!hit && p != null && !p.health.IsDead && !p.health.Invulnerable && Vector2.Distance(Feet(p), next) < 1.7f)
                    hit = p.health.Damage(new DamageInfo { amount = Dmg(3), direction = aim, knockback = 12f, source = _e.health.team, heavy = true, attacker = transform });
                yield return null;
            }
            CameraFollow.Shake(0.4f, 0.18f); Sfx.Play("quake"); if (wall) PackFx.Play(G + "orco_dust", transform.position, Color.white, 0.8f, 14f, 20);
            if (!hit) yield return Kneel(wall ? 3f : 2f, "¡HA FALLADO LA EMBESTIDA! ¡ATACA!");
        }

        /// <summary>While the banner stands he and his orcs are furious and blows barely hurt him: break it.</summary>
        IEnumerator WarBanner(PlayerController p)
        {
            if (_banner != null) { yield return Fault(p, 3); yield break; }
            Say("ESTANDARTE DE GUERRA", "banner", 1.3f, p, "roar", 7f); yield return new WaitForSeconds(0.6f);
            Vector2 at = transform.position; for (int k = 0; k < 12; k++) { at = (Vector2)transform.position + Random.insideUnitCircle.normalized * 3.2f; if (Room(at)) break; at = (Vector2)transform.position + To(p) * 1.8f; }
            _banner = Put("banner", at, 1f, 7f, 0, true); if (_banner == null) yield break; _banner.name = "WarBanner"; var b = _banner.AddComponent<BossTotem>(); b.Set(_e, Mathf.Max(6, _e.health.maxHP / 9), 16f, () => { foreach (var o in _spawned) if (o != null) o.Frenzy(0.6f); _e.Frenzy(0.6f); });
            CameraFollow.Shake(0.3f, 0.12f); Sfx.Play("hammer_slam"); Hint("¡DERRIBA EL ESTANDARTE! LE DA FUERZA", 2.4f); yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Whirl(PlayerController p)
        {
            Say("TORBELLINO DE ACERO", "whirl", 5f, p, "strike", 8f); yield return new WaitForSeconds(0.6f); float next = 0f, flip = 0f; var ring = Put("axe", _e.Body, 1.9f, 30f, 95, true); var rb = GetComponent<Rigidbody2D>();
            for (float t = 0; t < 3.6f && p != null && !_e.health.IsDead; t += Time.deltaTime)
            {
                _e.Hold(0.3f); Vector2 at = transform.position, to = at + To(p) * 3.3f * Time.deltaTime; if (Room(to)) _e.PlaceAt(to); if (ring) ring.transform.position = _e.Body;
                if (Time.time > flip) { flip = Time.time + 0.09f; _e.Face(_e.facing.x > 0 ? Vector2.left : Vector2.right); if (_pose.Current == "") _pose.Play("strike", 16f, true); }
                if (Time.time > next) { next = Time.time + 0.45f; Strike(at + Vector2.up * 0.5f, 2.5f, Dmg(1)); Sfx.PlayAt("heavy_swing", at, 0.8f); }
                yield return null;
            }
            if (rb) rb.linearVelocity = Vector2.zero; if (ring) Destroy(ring); yield return Kneel(2.8f, "¡ESTÁ MAREADO! ¡ATACA!");
        }

        // ------------------------------------------------------------ Coloso de Escarcha
        IEnumerator Avalanche(PlayerController p, int n)
        {
            Say(Titan ? "LLUVIA DE ROCA" : "AVALANCHA", "avalanche", 1.5f, p, "roar", 8f); Sfx.Play("dng_rumble"); CameraFollow.Shake(0.8f, 0.08f); yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < n && p != null; i++) { StartCoroutine(Boulder(Feet(p) + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 4f), i % 2 == 1)); yield return new WaitForSeconds(0.22f); }
            yield return new WaitForSeconds(0.8f);
        }
        IEnumerator Boulder(Vector2 at, bool stays)
        {
            Mark(at, 1f, 1f, Dmg(2), ""); yield return new WaitForSeconds(0.7f); Put("fall", at + Vector2.down * 0.3f, 1f, 13f, 92); yield return new WaitForSeconds(0.38f); Sfx.PlayAt("ice", at, 0.8f);
            if (stays && Ice.Count < 4 && Room(at) && (PlayerController.Current == null || Vector2.Distance(Feet(PlayerController.Current), at) > 1.1f)) Block(at);
        }
        void Block(Vector2 at)
        {
            var g = Put("block", at, 1f, 5f, 0, true); if (g == null) return; g.name = "IceBlock"; var c = g.AddComponent<BoxCollider2D>(); c.size = new Vector2(2.4f, 0.9f); c.offset = new Vector2(0, 0.35f); var b = g.AddComponent<IceBlock>(); b.life = 26f; b.owner = _e; b.rock = Titan; g.GetComponent<SpriteRenderer>().spriteSortPoint = SpriteSortPoint.Pivot; _ice.Add(b);
        }

        IEnumerator Prison(PlayerController p)
        {
            Say(Titan ? "JAULA DE MAGMA" : "PRISIÓN DE HIELO", "prison", 1.4f, p, "roar", 9f); yield return new WaitForSeconds(0.4f); if (p == null) yield break; Vector2 c = Feet(p); float gap = Random.value * 360f; int n = 12;
            for (int i = 0; i < n; i++) { float a = i * 360f / n; if (Mathf.Abs(Mathf.DeltaAngle(a, gap)) < 32f) continue; Mark(c + Rot(Vector2.right, a) * new Vector2(2.5f, 2.1f), 0.7f, 0.7f, Dmg(1), "spike"); }
            yield return new WaitForSeconds(0.55f); for (int k = 0; k < 3; k++) { Mark(c, 1.1f + k * 0.35f, 0.75f, Dmg(2), "spike", 1f + k * 0.2f); yield return new WaitForSeconds(0.4f); }
        }

        IEnumerator Shards(PlayerController p)
        {
            Say(Titan ? "ESQUIRLAS ARDIENTES" : "LANZAS DE HIELO", "shards", 1.4f, p); _e.PlayAnim("SpecialAttack"); yield return new WaitForSeconds(0.45f);
            for (int v = 0; v < Phase; v++) { Vector2 aim = To(p); for (int i = -2; i <= 2; i++) Fire("shard", _e.Body + Vector2.up * 0.5f, Rot(aim, i * 13f + (v % 2) * 6f), 8f, 1.1f); Sfx.PlayAt("ice", transform.position, 0.8f); yield return new WaitForSeconds(0.35f); }
        }

        /// <summary>The blizzard fills the arena: whoever has no block of ice between him and the colossus freezes. Then his core cools.</summary>
        IEnumerator Storm(PlayerController p)
        {
            Say(Titan ? "OLA DE CALOR" : "VENTISCA", "storm", 7f, p, "rage", 7f, true); Hint(Titan ? "¡LA OLA DE CALOR! ESCÓNDETE TRAS UN BLOQUE DE ROCA" : "¡LA VENTISCA! ESCÓNDETE TRAS UN BLOQUE DE HIELO", 2.8f); Sfx.Play("boss_roar"); Vector2 me = transform.position;
            for (int i = 0; i < 6 && Ice.Count < 2; i++) for (int k = 0; k < 20; k++)
            { Vector2 at = me + Rot(Vector2.right, Random.value * 360f) * Random.Range(3f, 4.6f); if (!Room(at) || p != null && Vector2.Distance(at, Feet(p)) < 1.4f) continue; Put("fall", at, 1f, 13f, 92); yield return new WaitForSeconds(0.35f); Block(at); break; }
            yield return new WaitForSeconds(1.7f); float bite = 0f, puff = 0f;
            for (float t = 0; t < 3.4f && p != null && !_e.health.IsDead; t += Time.deltaTime)
            {
                _e.Hold(0.3f); if (Time.time > puff) { puff = Time.time + 0.05f; for (int i = 0; i < 2; i++) { Vector2 d = Rot(Vector2.right, Random.value * 360f); var g = Put("gust", me + Vector2.up + d * Random.Range(1.5f, 6f), 1f, 14f, 115); if (g) g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); } Motes.Fan(_e.Body, Rot(Vector2.right, Random.value * 360f), Color.white, 6, 9f, 60f, false); }
                if (Time.time > bite) { bite = Time.time + 0.5f; Sfx.PlayAt("ice", me, 0.5f); if (!Sheltered(p) && !p.health.Invulnerable) { Vector2 d = To(p); p.health.Damage(new DamageInfo { amount = Dmg(1), direction = d, knockback = 3f, source = _e.health.team, element = El, ranged = true, attacker = transform }); } }
                yield return null;
            }
            foreach (var b in Ice) b.Shatter(); PackFx.Play(G + _look + "_shatter", _e.Body + Vector2.up, Color.white, 1f, 12f, 116); yield return Kneel(4f, "¡SU NÚCLEO ESTÁ AL DESCUBIERTO! ¡ATACA!");
        }
        public bool Sheltered(PlayerController p)
        {
            Vector2 a = transform.position, b = Feet(p), ab = b - a; float L = ab.magnitude; if (L < 0.1f) return false;
            foreach (var i in Ice) { Vector2 q = (Vector2)i.transform.position + Vector2.up * 0.35f; float k = Vector2.Dot(q - a, ab) / (L * L); if (k > 0.1f && k < 0.97f && (a + ab * k - q).magnitude < 1.25f && L - k * L < 3.2f) return true; }
            return false;
        }

        // ------------------------------------------------------------ Ignarath
        /// <summary>He sweeps his fire from one side to the other: run round him, not away from him.</summary>
        IEnumerator Breath(PlayerController p)
        {
            Say("ALIENTO DE IGNARATH", "breath", 3.4f, p, "roar", 7f); Sfx.Play("hell_dragon", 0.8f); yield return new WaitForSeconds(0.55f); if (p == null) yield break; float a0 = Mathf.Atan2(To(p).y, To(p).x) * Mathf.Rad2Deg, side = Random.value < 0.5f ? -1f : 1f; int steps = 11 + Phase * 2; float bite = 0f;
            for (int i = 0; i < 6; i++) Mark((Vector2)transform.position + Rot(Vector2.right, a0 - side * 52f) * (1.8f + i * 1.1f), 0.7f, 0.45f, 0, ""); yield return new WaitForSeconds(0.45f);
            for (int s = 0; s < steps && !_e.health.IsDead; s++)
            {
                _e.Hold(0.4f); Vector2 d = Rot(Vector2.right, a0 + side * Mathf.Lerp(-52f, 62f, s / (steps - 1f))), m = _e.Body + d * 1.6f; if (s % 3 == 0) Sfx.PlayAt("fireball", m, 0.6f);
                var g = Put("breath", m + d * 2.2f, 1.25f, 13f, 96); if (g) g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); Motes.Fan(m, d, new Color(1f, 0.6f, 0.2f), 5, 9f, 18f);
                Vector2 q = p != null ? p.Body - (Vector2)transform.position : Vector2.zero; if (p != null && Time.time > bite && !p.health.Invulnerable && q.magnitude < 7.4f && Vector2.Angle(q, d) < 13f + 14f / Mathf.Max(1f, q.magnitude))
                { bite = Time.time + 0.5f; p.health.Damage(new DamageInfo { amount = Dmg(2), direction = d, knockback = 3f, source = _e.health.team, element = Element.Fire, ranged = true, attacker = transform }); }
                yield return new WaitForSeconds(0.11f);
            }
            yield return Kneel(Phase == 3 ? 1.6f : 2.3f, "¡SE HA QUEDADO SIN FUEGO! ¡ATACA!");
        }

        IEnumerator Fireballs(PlayerController p)
        {
            Say("ESCUPITAJOS DE MAGMA", "fireballs", 1.8f, p, "strike", 8f); yield return new WaitForSeconds(0.45f);
            for (int v = 0; v < Phase + 1; v++) { Vector2 aim = To(p); int n = v % 2 == 0 ? 3 : 4; for (int i = 0; i < n; i++) Fire("ball", _e.Body + aim * 1.4f + Vector2.up * 0.6f, Rot(aim, (i - (n - 1) / 2f) * 17f), 7f); Sfx.PlayAt("fireball", transform.position, 0.8f); yield return new WaitForSeconds(0.45f); }
        }

        IEnumerator VolcanoRain(PlayerController p, int n)
        {
            Say("LLUVIA DEL VOLCÁN", "meteors", 1.8f, p, "roar", 8f); Sfx.Play("hell_eruption", 0.7f); CameraFollow.Shake(0.9f, 0.1f); yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < n && p != null; i++) { StartCoroutine(MeteorFall(Feet(p) + (i % 3 == 0 ? Vector2.zero : Random.insideUnitCircle * 4.4f))); yield return new WaitForSeconds(0.24f); }
            yield return new WaitForSeconds(0.8f);
        }
        IEnumerator MeteorFall(Vector2 at) { Mark(at, 1.15f, 1f, Dmg(2), ""); yield return new WaitForSeconds(0.72f); Put("meteor", at + Vector2.down * 0.3f, 1f, 13f, 92); yield return new WaitForSeconds(0.28f); Sfx.PlayAt("bomb", at, 0.6f); CameraFollow.Shake(0.12f, 0.06f); }

        /// <summary>He takes off and crosses the arena twice, burning a lane; the shadow says where.</summary>
        IEnumerator FirePass(PlayerController p)
        {
            Say("PASADA DE FUEGO", "pass", 6f, p, "leap", 6f); yield return new WaitForSeconds(0.4f); Sfx.Play("hell_dragon", 0.8f); var c = GetComponent<Collider2D>(); if (c) c.enabled = false; var sr = _art ? _art.GetComponent<SpriteRenderer>() : null; Vector2 home = transform.position; _e.health.SetInvulnerable(true);
            for (float t = 0; t < 0.45f; t += Time.deltaTime) { Lift(t / 0.45f * 13f); yield return null; } if (sr) sr.enabled = false; var sh = Put("shadow", home, 1.4f, 8f, -20, true);
            for (int k = 0; k < (Phase == 3 ? 3 : 2) && p != null; k++)
            {
                Vector2 d = Rot(Vector2.right, k * 90f + Random.Range(-25f, 25f)), at = Feet(p); for (int i = -7; i <= 7; i++) for (int w = -1; w <= 1; w += 2) Mark(at + d * (i * 1.05f) + new Vector2(-d.y, d.x) * (w * 0.55f), 0.75f, 1.05f + (i + 7) * 0.045f, Dmg(2), "pillar", 0.8f);
                for (float t = 0; t < 1.75f; t += Time.deltaTime) { _e.Hold(0.3f); if (sh) sh.transform.position = at + d * Mathf.Lerp(-11f, 11f, Mathf.Clamp01((t - 0.75f) / 0.9f)); yield return null; }
            }
            if (sh) Destroy(sh); Vector2 to = Room(home) ? home : (Vector2)transform.position; Mark(to, 2f, 0.5f, Dmg(3), ""); yield return new WaitForSeconds(0.4f); _e.PlaceAt(to); if (sr) sr.enabled = true; for (float t = 0; t < 0.25f; t += Time.deltaTime) { Lift((1f - t / 0.25f) * 13f); yield return null; }
            Lift(0f); if (c) c.enabled = true; _e.health.SetInvulnerable(false); CameraFollow.Shake(0.5f, 0.2f); Sfx.Play("hammer_slam"); _pose.Stop(); yield return Kneel(2.2f, "¡HA ATERRIZADO MAL! ¡ATACA!");
        }

        /// <summary>The mountain erupts with him: meteors everywhere and rings of fire; afterwards he can barely stand.</summary>
        IEnumerator Cataclysm(PlayerController p)
        {
            Say("CATACLISMO", "cataclysm", 6.5f, p, "rage", 8f, true); Sfx.Play("hell_eruption"); CameraFollow.Shake(1.6f, 0.14f); yield return new WaitForSeconds(0.8f); Vector2 c = transform.position;
            for (int i = 0; i < 22 && p != null && !_e.health.IsDead; i++)
            {
                _e.Hold(0.4f); StartCoroutine(MeteorFall(i % 4 == 0 ? Feet(p) : c + Rot(Vector2.right, i * 137.5f) * Mathf.Sqrt(i + 1f) * 1.7f));
                if (i % 7 == 3) for (int k = 0; k < 14; k++) Mark(c + Rot(Vector2.right, k * 360f / 14 + i * 4f) * new Vector2(3f + i * 0.13f, 2.4f + i * 0.1f), 0.75f, 0.9f, Dmg(2), "pillar", 0.8f);
                yield return new WaitForSeconds(0.2f);
            }
            yield return new WaitForSeconds(0.6f); yield return Kneel(3.6f, "¡IGNARATH SE TAMBALEA! ¡ATACA!");
        }

        // ------------------------------------------------------------ El Diablo
        Projectile Fire(string art, Vector2 from, Vector2 dir, float speed, float scale = 1f)
        {
            var s = Projectile.Fire(GameAssets.I.fireballPrefab, from, dir, speed, Dmg(2), _e.health.team, transform); if (s == null) return null; s.element = El; s.life = 3f; s.transform.SetParent(Groot, true);
            var f = PackFx.Frames(G + _look + "_" + art); var sr = s.GetComponentInChildren<SpriteRenderer>(); if (sr == null || f.Length == 0) return s;
            sr.sprite = f[0]; sr.color = Color.white; sr.flipY = dir.x < 0f; var an = sr.GetComponent<SpriteAnim>(); if (an == null) an = sr.gameObject.AddComponent<SpriteAnim>(); an.frames = f; an.fps = 12f; an.loop = true; an.destroyAtEnd = false; s.transform.localScale *= scale; s.gameObject.AddComponent<MoteTrail>().color = fxColor; return s;
        }

        IEnumerator Tridents(PlayerController p, int n)
        {
            Say("LLUVIA DE TRIDENTES", "tridents", 1.5f, p, "roar", 8f); yield return new WaitForSeconds(0.5f); var rb = p ? p.GetComponent<Rigidbody2D>() : null;
            for (int i = 0; i < n && p != null; i++)
            {
                Vector2 at = Feet(p) + (rb ? rb.linearVelocity * 0.45f : Vector2.zero) + (i % 2 == 0 ? Vector2.zero : Random.insideUnitCircle * 2.2f); StartCoroutine(Drop(at)); if (Phase == 3) StartCoroutine(Drop(at + Rot(Vector2.right, Random.value * 360f) * 2.4f));
                yield return new WaitForSeconds(0.34f);
            }
            yield return new WaitForSeconds(0.7f);
        }
        IEnumerator Drop(Vector2 at) { Mark(at, 0.95f, 0.85f, Dmg(2), ""); yield return new WaitForSeconds(0.68f); Put("trident", at + Vector2.down * 0.2f, 1f, 13f, 92); Sfx.PlayAt("heavy_swing", at, 0.5f); }

        IEnumerator Skulls(PlayerController p)
        {
            Say("CRÁNEOS DEL ABISMO", "skulls", 1.6f, p); _e.PlayAnim("SpecialAttack"); yield return new WaitForSeconds(0.4f);
            for (int v = 0; v < Phase + 1; v++) { Vector2 aim = To(p); int n = 5; for (int i = 0; i < n; i++) Fire("skull", _e.Body + Vector2.up * 0.4f, Rot(aim, (i - 2) * 20f + (v % 2) * 10f), 6.5f); Sfx.PlayAt("fireball", transform.position, 0.8f); yield return new WaitForSeconds(0.42f); }
        }

        /// <summary>The floor opens in a grid around you: stand in one of the squares.</summary>
        IEnumerator Fissures(PlayerController p)
        {
            Say("GRIETAS DEL INFIERNO", "fissures", 1.5f, p); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.45f); CameraFollow.Shake(0.5f, 0.16f); Sfx.Play("quake"); if (p == null) yield break;
            Vector2 c = Feet(p); float step = 2.7f; int k = Phase == 1 ? 1 : 2; float turn = Phase == 3 ? 45f : 0f;
            for (int w = 0; w < (Phase == 3 ? 2 : 1); w++)
            {
                for (int l = -k; l < k + 1; l++) for (int i = -4; i <= 4; i++) { Vector2 a = new Vector2(l * step, i * 1.05f), b = new Vector2(i * 1.05f, l * step); Mark(c + Rot(a, w * turn), 0.55f, 1f + Mathf.Abs(i) * 0.05f, Dmg(2), "fissure", 0.8f); if (l != 0 || Phase > 1) Mark(c + Rot(b, w * turn), 0.55f, 1f + Mathf.Abs(i) * 0.05f, Dmg(2), "fissure", 0.8f); }
                yield return new WaitForSeconds(1.25f);
            }
        }

        IEnumerator Flight(PlayerController p)
        {
            Say("ALAS DE LA NOCHE", "flight", 4.5f, p, "leap", 6f); yield return new WaitForSeconds(0.4f); Sfx.Play("boss_roar", 0.6f); var c = GetComponent<Collider2D>(); if (c) c.enabled = false; var sr = _art ? _art.GetComponent<SpriteRenderer>() : null; Vector2 back = transform.position; _e.health.SetInvulnerable(true);
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { Lift(t / 0.4f * 13f); yield return null; }
            if (sr) sr.enabled = false; var sh = Put("shadow", transform.position, 1.2f, 8f, -20, true); Vector2 at = transform.position;
            for (float t = 0; t < 1.7f && p != null; t += Time.deltaTime) { at = Vector2.MoveTowards(at, Feet(p), 6.2f * Time.deltaTime); if (sh) sh.transform.position = at; _e.Hold(0.3f); yield return null; }
            Vector2 to = at; for (int i = 0; i < 10 && !Room(to); i++) to = Vector2.Lerp(to, back, 0.2f); if (!Room(to)) to = back; if (sh) sh.transform.position = to; Mark(to, 2.2f, 0.6f, Dmg(4), ""); yield return new WaitForSeconds(0.35f);
            _e.PlaceAt(to); if (sr) sr.enabled = true; _pose.Play("leap", 9f); for (float t = 0; t < 0.25f; t += Time.deltaTime) { Lift((1f - t / 0.25f) * 13f); yield return null; }
            Lift(0f); if (c) c.enabled = true; _e.health.SetInvulnerable(false); if (sh) Destroy(sh); CameraFollow.Shake(0.6f, 0.24f); Sfx.Play("hammer_slam");
            for (int r = 0; r < Phase; r++) { int n = 8 + r * 4; for (int i = 0; i < n; i++) Mark(to + Rot(Vector2.right, r * 14f + i * 360f / n) * new Vector2(3f + r * 1.7f, 2.4f + r * 1.4f), 0.7f, 0.45f, Dmg(2), "pillar", 0.8f); yield return new WaitForSeconds(0.38f); }
            yield return new WaitForSeconds(0.3f); _pose.Stop();
        }

        /// <summary>Four seals: the golden one changes places, and then everything else burns.</summary>
        IEnumerator Pact(PlayerController p)
        {
            Say("EL PACTO", "pact", 7f, p, "rage", 6f, true); Hint("SIGUE EL SELLO DORADO: SOLO ÉL TE SALVA", 2.8f); Sfx.Play("bell"); if (p == null) yield break;
            Vector2 c = Feet(p); var at = new List<Vector2>(); float off = Random.value * 90f;
            for (int i = 0; i < 4; i++) { Vector2 q = c; for (float r = 3.2f; r > 0.9f; r -= 0.5f) { q = c + Rot(Vector2.right, off + i * 90f) * new Vector2(r, r * 0.8f); if (Room(q)) break; } if (Room(q) && at.TrueForAll(o => Vector2.Distance(o, q) > 1.9f)) at.Add(q); }
            if (at.Count == 0) at.Add(c); int gold = Random.Range(0, at.Count), hops = Phase == 3 ? 3 : 2; var seals = new List<GameObject>();
            for (int h = 0; h <= hops; h++)
            {
                foreach (var s in seals) if (s) Destroy(s); seals.Clear(); if (h > 0 && at.Count > 1) gold = (gold + Random.Range(1, at.Count)) % at.Count;
                for (int i = 0; i < at.Count; i++) seals.Add(Put(i == gold ? "sigil_gold" : "sigil_red", at[i], 0.62f, 8f, -24, true)); Sfx.PlayAt("magic_charge", at[gold], 1f); Motes.Ring(at[gold], new Color(1f, 0.85f, 0.3f), 18, 2f, true);
                yield return new WaitForSeconds(h == hops ? 1.25f : 0.8f); if (p == null || _e.health.IsDead) yield break;
            }
            bool safe = Vector2.Distance(Feet(p), at[gold]) < 1.75f; CameraFollow.Shake(0.7f, 0.25f); Sfx.Play("fire_ignite");
            for (int i = 0; i < 26; i++) { Vector2 q = c + Rot(Vector2.right, i * 137.5f) * Mathf.Sqrt(i + 0.5f) * 1.15f; if (Vector2.Distance(q, at[gold]) > 1.9f) Put("pillar", q + Vector2.down * 0.3f, 0.85f, 11f + i % 4, 92); }
            if (!safe && !p.health.IsDead) p.health.Damage(new DamageInfo { amount = Dmg(5), direction = To(p), knockback = 4f, source = _e.health.team, element = Element.Fire, heavy = true, ranged = true, attacker = transform });
            yield return new WaitForSeconds(0.6f); foreach (var s in seals) if (s) Destroy(s); _pose.Stop();
            if (safe) yield return Kneel(3.6f, "¡HAS BURLADO EL PACTO! ¡ATACA!");
        }

        IEnumerator Drag(PlayerController p)
        {
            Say("CADENAS DEL ABISMO", "drag", 3f, p, "roar", 7f); Sfx.Play("dng_chain"); yield return new WaitForSeconds(0.45f); if (p == null) yield break; var rb = p.GetComponent<Rigidbody2D>(); var f = PackFx.Frames("SummonerFx/chain"); var links = new List<Transform>();
            for (int i = 0; i < 16 && f.Length > 0; i++) { var l = new GameObject("link"); l.transform.SetParent(Groot); var sr = l.AddComponent<SpriteRenderer>(); sr.sprite = f[i % f.Length]; sr.color = new Color(1f, 0.6f, 0.4f); sr.sortingOrder = 40; links.Add(l.transform); }
            Mark(transform.position, 2.9f, 1.75f, Dmg(4), ""); Hint("¡CORRE! TE ARRASTRA HACIA ÉL", 1.6f);
            for (float t = 0; t < 1.7f && p != null && !p.health.IsDead && !_e.health.IsDead; t += Time.deltaTime)
            {
                _e.Hold(0.3f); Vector2 me = _e.Body, d = me - p.Body; if (rb && d.magnitude > 1.6f && !p.health.Invulnerable) rb.position += d.normalized * 2.7f * Time.deltaTime;
                for (int i = 0; i < links.Count; i++) if (links[i]) { links[i].position = Vector2.Lerp(me, p.Body, (i + 1f) / (links.Count + 1f)); links[i].rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
                yield return null;
            }
            foreach (var l in links) if (l) Destroy(l.gameObject); _e.PlayAnim("HeavyAttack"); for (int i = 0; i < 8; i++) Put("pillar", (Vector2)transform.position + Rot(Vector2.right, i * 45f) * new Vector2(2f, 1.6f), 0.8f, 13f, 92); CameraFollow.Shake(0.4f, 0.2f); yield return new WaitForSeconds(0.6f);
        }

        /// <summary>His last word: a spiral of skulls while pillars walk in from the edge.</summary>
        IEnumerator Apocalypse(PlayerController p)
        {
            Say("APOCALIPSIS", "apocalypse", 5.5f, p, "rage", 9f, true); Sfx.Play("boss_roar"); CameraFollow.Shake(1f, 0.12f); yield return new WaitForSeconds(0.7f); Vector2 c = transform.position;
            for (int i = 0; i < 26 && !_e.health.IsDead; i++)
            {
                _e.Hold(0.4f); for (int a = 0; a < 3; a++) Fire("skull", _e.Body, Rot(Vector2.right, i * 17f + a * 120f), 5f);
                if (i % 6 == 0) { float r = 7.6f - i * 0.18f; for (int k = 0; k < 10; k++) Mark(c + Rot(Vector2.right, k * 36f + i * 5f) * new Vector2(r, r * 0.8f), 0.8f, 0.9f, Dmg(2), "pillar", 0.9f); }
                yield return new WaitForSeconds(0.14f);
            }
            yield return Kneel(3f, "¡SU FUEGO SE AGOTA! ¡ATACA!");
        }
    }

    /// <summary>Gorgrak's axe: it flies out, turns and comes back to his hand; it can hurt you once each way.</summary>
    public class ReturningAxe : MonoBehaviour
    {
        EnemyController _o; Vector2 _from, _dir; float _len, _t; int _dmg; bool _out, _back;
        public void Set(EnemyController o, Vector2 dir, float len, int dmg) { _o = o; _dir = dir.normalized; _len = len; _dmg = dmg; _from = transform.position; }
        void Update()
        {
            if (GameManager.Paused) return; if (_o == null || _o.health.IsDead) { Destroy(gameObject); return; }
            _t += Time.deltaTime / 1.5f; bool back = _t > 0.5f; float k = Mathf.Sin(Mathf.Min(1f, _t) * Mathf.PI); Vector2 far = _from + _dir * _len, side = new Vector2(-_dir.y, _dir.x) * Mathf.Sin(_t * Mathf.PI * 2f) * 1.1f;
            transform.position = (back ? Vector2.Lerp(_o.Body, far, k) : Vector2.Lerp(_from, far, k)) + side; if (_t >= 1f) { Destroy(gameObject); return; }
            var p = PlayerController.Current; if (p == null || p.health.IsDead || p.health.Invulnerable || (back ? _back : _out) || Vector2.Distance(p.Body, transform.position) > 1.25f) return;
            if (p.health.Damage(new DamageInfo { amount = _dmg, direction = back ? -_dir : _dir, knockback = 7f, source = _o.health.team, heavy = true, ranged = true, attacker = _o.transform })) { if (back) _back = true; else _out = true; }
        }
    }

    /// <summary>Something of a boss that stands in the arena and can be broken (Gorgrak's banner).</summary>
    public class BossTotem : MonoBehaviour
    {
        EnemyController _o; float _until, _next; System.Action _pulse; Health _h; SpriteRenderer _sr; bool _gone;
        public Health Health => _h;
        public void Set(EnemyController o, int hp, float seconds, System.Action pulse)
        {
            _o = o; _until = Time.time + seconds; _pulse = pulse; _sr = GetComponent<SpriteRenderer>(); _sr.spriteSortPoint = SpriteSortPoint.Pivot; gameObject.layer = o.gameObject.layer;
            var c = gameObject.AddComponent<BoxCollider2D>(); c.size = new Vector2(1.6f, 1.4f); c.offset = new Vector2(0, 0.7f); _h = gameObject.AddComponent<Health>(); _h.team = o.health.team; _h.Init(hp); _h.Died += Fall; _h.Damaged += _ => { if (_sr) _sr.color = new Color(1f, 0.5f, 0.4f); };
            LightGlow.Attach(transform, new Vector2(0, 2f), 3f, new Color(1f, 0.4f, 0.2f), 0.7f, true);
        }
        void Fall() { if (_gone) return; _gone = true; UIRoot.Toast("¡EL ESTANDARTE HA CAÍDO!", 1.8f); Motes.Burst((Vector2)transform.position + Vector2.up, new Color(1f, 0.45f, 0.2f), 30, 4f); Sfx.PlayAt("break", transform.position, 1f); CameraFollow.Shake(0.2f, 0.1f); Destroy(gameObject); }
        void Update()
        {
            if (GameManager.Paused || _gone) return; if (_o == null || _o.health.IsDead || Time.time > _until) { _gone = true; Destroy(gameObject); return; }
            if (_sr) _sr.color = Color.Lerp(_sr.color, Color.white, Time.deltaTime * 6f); if (Time.time > _next) { _next = Time.time + 0.4f; _pulse?.Invoke(); Motes.Ring((Vector2)transform.position + Vector2.up * 0.2f, new Color(1f, 0.45f, 0.2f), 10, 2.4f, true); }
        }
    }

    /// <summary>A block of ice left by the avalanche: solid, and the only shelter from the blizzard.</summary>
    public class IceBlock : MonoBehaviour
    {
        public float life = 26f; public EnemyController owner; public bool rock; bool _gone;
        void Update() { if (GameManager.Paused) return; life -= Time.deltaTime; if (life <= 0f || owner == null || owner.health.IsDead) Shatter(); }
        public void Shatter() { if (_gone) return; _gone = true; Motes.Burst((Vector2)transform.position + Vector2.up, rock ? new Color(1f, 0.55f, 0.2f) : new Color(0.7f, 0.95f, 1f), 24, 3.5f); Sfx.PlayAt(rock ? "break" : "ice", transform.position, 0.8f); Destroy(gameObject); }
    }
}
