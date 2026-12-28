using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Phases and signature attacks on top of EnemyController (which keeps doing melee, chasing and its own ranged shot).
    /// Phase 2 at 2/3 of the life, phase 3 at 1/3: each phase adds moves and shortens the pause between them.
    ///   warlord   Gorgrak: ground slams (shockwaves), calls desert raiders, throws axes in a fan
    ///   mother    Madre de Sangre: spit rings, spawns toxic slimes, spiral of spit
    ///   demon     Señor Demonio: fireball fans, meteors on your position, fire spiral, ash imps
    ///   colossus  Coloso de Escarcha: frost shockwaves, falling icicles, ice shard bursts
    ///   summoner  El Invocador: violet orb fans, soul rings and a spiral (his minions come from SummonerBoss)
    ///   gorgrak, coloso, diablo   the giants with a fight of their own: BossBrain.Giants.cs</summary>
    [RequireComponent(typeof(EnemyController))]
    public partial class BossBrain : MonoBehaviour
    {
        public string pattern = "warlord";
        public Color fxColor = Color.white;
        public string[] minions = { };
        public int maxMinions = 4;
        public float cooldown = 4.2f;

        public int Phase { get; private set; } = 1;
        public int MovesDone { get; private set; }
        public string LastMove { get; private set; } = "";
        public bool Busy => _busy;
        public IReadOnlyList<EnemyController> Spawned => _spawned;

        EnemyController _e;
        float _next;
        bool _busy;
        int _turn;
        readonly List<EnemyController> _spawned = new List<EnemyController>();

        void Awake() { _e = GetComponent<EnemyController>(); }
        void Start() { GiantInit(); }

        void OnEnable() { Phase = 1; _busy = false; _crumbled = false; _next = 0; }      // a creature that comes back starts over

        void Update()
        {
            if (_e.health.IsDead) { Crumble(); return; }
            VoidRemember(); if (GameManager.Paused || _e.Asleep || !_e.Engaged || _busy || _e.ally) return;
            var p = PlayerController.Current;
            if (p == null || p.health.IsDead) return;
            float hp = _e.health.hp / (float)_e.health.maxHP;
            int want = hp <= 0.34f ? 3 : hp <= 0.67f ? 2 : 1;
            if (want > Phase) { StartCoroutine(Run(Void ? VoidRage(want) : IsGiant ? Rage(want) : PhaseShift(want))); return; }
            if (_next == 0) _next = Time.time + 2f;
            if (Time.time < _next) return;
            if (Vector2.Distance(p.transform.position, transform.position) > _e.aggroRange * 2.2f) return;
            StartCoroutine(Run(NextMove(p)));
        }

        /// <summary>Forces the next special move now (tests and debugging).</summary>
        public void ForceMove() { _next = Time.time; }

        IEnumerator Run(IEnumerator r)
        {
            _busy = true;
            yield return r;
            _busy = false;
            _next = Time.time + cooldown * (Phase == 3 ? 0.55f : Phase == 2 ? 0.75f : 1f) * Random.Range(0.85f, 1.15f);
        }

        IEnumerator PhaseShift(int to)
        {
            Phase = to;
            _e.Hold(1.6f);
            _e.PlayAnim("CastSpell");
            Sfx.Play("boss_phase");
            CameraFollow.Shake(0.5f, 0.2f);
            Fx.Spawn(FxKind.Summon, transform.position, -1, 10f);
            UIRoot.Toast(to == 2 ? "«¡AÚN NO HE EMPEZADO!»" : "«¡ARDERÁS CONMIGO!»", 2.2f);
            BossHud.Phase(to);
            var arena = GetComponentInParent<BossArena>() ?? BossArena.For(_e);
            if (arena) arena.Flare(to);
            yield return new WaitForSeconds(0.8f);
            yield return Wave(1);                     // every phase change knocks you back
        }

        // ------------------------------------------------------------ move tables
        IEnumerator NextMove(PlayerController p)
        {
            _turn++;
            var moves = new List<System.Func<IEnumerator>>();
            if (IsGiant) GiantMoves(p, moves);
            else switch (pattern)
            {
                case "warlord":
                    moves.Add(() => Wave(Phase == 3 ? 2 : 1));
                    if (Phase >= 2) { moves.Add(() => Summon(2)); moves.Add(() => Fan(p, GameAssets.I.arrowPrefab, Phase == 3 ? 7 : 5, 50f, 8f)); }
                    if (Phase >= 3) moves.Add(() => Meteors(p, 4));
                    break;
                case "mother":
                    moves.Add(() => Burst(GameAssets.I.spitPrefab, Phase == 1 ? 8 : 12, 6.5f));
                    if (Phase >= 2) { moves.Add(() => Summon(3)); moves.Add(() => Wave(1)); }
                    if (Phase >= 3) moves.Add(() => Spiral(GameAssets.I.spitPrefab, 3, 2.4f));
                    break;
                case "demon":
                    moves.Add(() => Fan(p, GameAssets.I.fireballPrefab, Phase == 1 ? 5 : 7, 60f, 7f));
                    moves.Add(() => Meteors(p, Phase == 1 ? 3 : 5));
                    if (Phase >= 2) moves.Add(() => Spiral(GameAssets.I.fireballPrefab, 4, 2.6f));
                    if (Phase >= 3) { moves.Add(() => Summon(2)); moves.Add(() => Wave(2)); }
                    break;
                case "inferno":   // the infernal lich of Hell: never stops burning you, and calls fire creatures again and again
                    moves.Add(() => Fan(p, GameAssets.I.fireballPrefab, Phase == 1 ? 5 : 7, 70f, 7.5f));
                    moves.Add(() => Summon(Phase == 3 ? 3 : 2));
                    moves.Add(() => Meteors(p, Phase == 1 ? 3 : 5));
                    moves.Add(() => Spiral(GameAssets.I.fireballPrefab, Phase == 3 ? 5 : 3, 2.8f));
                    if (Phase >= 2) moves.Add(() => Burst(GameAssets.I.fireballPrefab, Phase == 3 ? 18 : 12, 6.5f));
                    if (Phase >= 3) moves.Add(() => Fan(p, GameAssets.I.fireballPrefab, 9, 110f, 8f));
                    break;
                case "lich":      // the liches of the dungeons: soul bolts, the dead rise, then the whole crypt burns
                    moves.Add(() => Fan(p, GameAssets.I.fireballPrefab, Phase == 1 ? 3 : 5, 40f, 6.5f));
                    moves.Add(() => Summon(Phase == 1 ? 1 : 2));
                    if (Phase >= 2) moves.Add(() => Spiral(GameAssets.I.fireballPrefab, 3, 2.4f));
                    if (Phase >= 3) { moves.Add(() => Burst(GameAssets.I.fireballPrefab, 12, 5.5f)); moves.Add(() => Meteors(p, 4)); }
                    break;
                case "colossus":
                    moves.Add(() => Wave(Phase == 1 ? 1 : 2));
                    if (Phase >= 2) moves.Add(() => Meteors(p, 5));
                    if (Phase >= 3) { moves.Add(() => Burst(GameAssets.I.arrowPrefab, 14, 7.5f)); moves.Add(() => Summon(2)); }
                    break;
                // ---- the dungeon masters (2026-11-30): every one fights in its own way
                case "crypt":     // El Rey Sepultado: bone spikes along the floor, souls that hunt you, the dead rise, a cage of bones
                    moves.Add(() => Line(p, Phase == 1 ? 6 : 9, FxKind.Dust, 1));
                    moves.Add(() => Homing(GameAssets.I.fireballPrefab, Phase == 1 ? 3 : 5, 3.6f, Element.None));
                    moves.Add(() => Summon(Phase == 1 ? 1 : 2));
                    if (Phase >= 2) moves.Add(() => Cage(p, 10, 2.3f, FxKind.Dust));
                    if (Phase >= 3) { moves.Add(() => Spiral(GameAssets.I.fireballPrefab, 4, 2.4f)); moves.Add(() => Line(p, 12, FxKind.Dust, 3)); }
                    break;
                case "frostlich": // El Lich de Escarcha: rings of ice that close on you, a blizzard, freezing fans
                    moves.Add(() => Cage(p, 12, 2.4f, FxKind.Splash));
                    moves.Add(() => FanE(p, GameAssets.I.fireballPrefab, Phase == 1 ? 5 : 7, 70f, 5.5f, Element.Frost));
                    moves.Add(() => Blizzard(p, Phase == 1 ? 8 : 14, 2.2f));
                    if (Phase >= 2) moves.Add(() => Summon(2));
                    if (Phase >= 3) { moves.Add(() => Burst(GameAssets.I.fireballPrefab, 16, 5f)); moves.Add(() => Cage(p, 16, 3.2f, FxKind.Splash)); }
                    break;
                case "emberlich": // El Lich de Brasas: walls of fire that run along the floor, spirals, falling embers
                    moves.Add(() => Line(p, Phase == 1 ? 8 : 11, FxKind.Explosion, Phase == 3 ? 3 : 1));
                    moves.Add(() => Spiral(GameAssets.I.fireballPrefab, Phase == 1 ? 2 : 3, 2.6f));
                    moves.Add(() => Meteors(p, Phase == 1 ? 4 : 6));
                    if (Phase >= 2) moves.Add(() => FanE(p, GameAssets.I.fireballPrefab, 7, 90f, 7f, Element.Fire));
                    if (Phase >= 3) { moves.Add(() => Rings(3, FxKind.Explosion)); moves.Add(() => Summon(2)); }
                    break;
                case "bloodlich": // El Lich de Sangre: drinks your life, rains blood, its children hunt you
                    moves.Add(() => Burst(GameAssets.I.spitPrefab ? GameAssets.I.spitPrefab : GameAssets.I.fireballPrefab, Phase == 1 ? 10 : 14, 6f));
                    moves.Add(() => Drain(p));
                    moves.Add(() => Summon(Phase == 1 ? 2 : 3));
                    if (Phase >= 2) moves.Add(() => Homing(GameAssets.I.spitPrefab ? GameAssets.I.spitPrefab : GameAssets.I.fireballPrefab, 4, 3.8f, Element.Venom));
                    if (Phase >= 3) { moves.Add(() => Spiral(GameAssets.I.spitPrefab ? GameAssets.I.spitPrefab : GameAssets.I.fireballPrefab, 4, 2.6f)); moves.Add(() => Drain(p)); }
                    break;
                case "forge":     // El Gólem del Horno: slams, rings of lava that grow out of it, a rain of slag
                    moves.Add(() => Wave(Phase == 3 ? 3 : Phase));
                    moves.Add(() => Rings(Phase == 1 ? 2 : 3, FxKind.Explosion));
                    moves.Add(() => Meteors(p, Phase == 1 ? 4 : 7));
                    if (Phase >= 2) moves.Add(() => Summon(2));
                    if (Phase >= 3) moves.Add(() => Burst(GameAssets.I.fireballPrefab, 18, 6f));
                    break;
                case "warlock":   // El Archibrujo: vanishes and strikes from behind, hunting orbs, cages, a whirl of fire
                    moves.Add(() => BlinkFan(p));
                    moves.Add(() => Homing(GameAssets.I.fireballPrefab, Phase == 1 ? 3 : 5, 4.2f, Element.Fire));
                    moves.Add(() => Cage(p, 12, 2.5f, FxKind.Explosion));
                    if (Phase >= 2) moves.Add(() => Spiral(GameAssets.I.fireballPrefab, 5, 2.4f));
                    if (Phase >= 3) { moves.Add(() => BlinkFan(p)); moves.Add(() => Summon(3)); }
                    break;
                case "minotaur":  // El Minotauro del Abismo: charges across the hall, the floor cracks in lines, quakes
                    moves.Add(() => Charge(p));
                    moves.Add(() => Line(p, Phase == 1 ? 7 : 10, FxKind.Dust, Phase == 3 ? 3 : 1));
                    moves.Add(() => Wave(Phase == 1 ? 1 : 2));
                    if (Phase >= 2) { moves.Add(() => Charge(p)); moves.Add(() => Summon(2)); }
                    if (Phase >= 3) moves.Add(() => Rings(2, FxKind.Dust));
                    break;
                case "plaguelich": // El Lich Pestilente (2026-12-05): its own skulls, poison and fire, and it thinks
                    PlagueMoves(p, moves);
                    break;
                default:   // summoner
                    moves.Add(() => Fan(p, GameAssets.I.fireballPrefab, 3, 36f, 6.5f));
                    if (Phase >= 2) { moves.Add(() => Burst(GameAssets.I.fireballPrefab, 10, 5.5f)); moves.Add(() => Wave(1)); }
                    if (Phase >= 3) moves.Add(() => Spiral(GameAssets.I.fireballPrefab, 3, 2.2f));
                    break;
            }
            // cycle through the table so every move is seen, with a little randomness
            var m = moves[(_turn + (Random.value < 0.3f ? 1 : 0)) % moves.Count];
            MovesDone++;
            yield return m();
        }

        int Dmg(int baseDmg) => baseDmg + (Phase - 1);

        // ------------------------------------------------------------ moves
        IEnumerator Wave(int count)
        {
            LastMove = "wave";
            _e.Hold(0.8f + count * 0.5f);
            for (int i = 0; i < count; i++)
            {
                _e.PlayAnim("HeavyAttack");
                yield return new WaitForSeconds(0.45f);
                Sfx.Play("quake"); Sfx.Play("wave", 0.7f);
                CameraFollow.Shake(0.35f, 0.15f);
                Fx.Spawn(FxKind.Dust, transform.position);
                BossWave.Spawn(transform.position, fxColor, 5.5f + Phase * 0.5f, 9f, Dmg(2), transform);
                yield return new WaitForSeconds(0.5f);
            }
        }

        IEnumerator Burst(GameObject prefab, int n, float speed)
        {
            LastMove = "burst";
            _e.Hold(1.0f);
            _e.PlayAnim("SpecialAttack");
            yield return new WaitForSeconds(0.45f);
            float off = Random.value * 360f;
            for (int i = 0; i < n; i++) Shoot(prefab, Quaternion.Euler(0, 0, off + i * 360f / n) * Vector2.right, speed);
            Sfx.Play(pattern == "colossus" || pattern == "frostlich" ? "ice" : "fireball");
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Fan(PlayerController p, GameObject prefab, int n, float spread, float speed)
        {
            LastMove = "fan";
            _e.Hold(0.9f);
            _e.Face(p.Body - _e.Body);
            _e.PlayAnim("SpecialAttack");
            yield return new WaitForSeconds(0.45f);
            if (p == null) yield break;
            Vector2 aim = (p.Body - _e.Body).normalized;
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0 : -spread / 2 + spread * i / (n - 1);
                Shoot(prefab, Quaternion.Euler(0, 0, a) * aim, speed);
            }
            Sfx.Play(pattern == "warlord" ? "heavy_swing" : "fireball");
            yield return new WaitForSeconds(0.25f);
        }

        IEnumerator Spiral(GameObject prefab, int arms, float seconds)
        {
            LastMove = "spiral";
            _e.Hold(seconds + 0.4f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.35f);
            float t = 0, ang = Random.value * 360f;
            while (t < seconds && !_e.health.IsDead)
            {
                for (int k = 0; k < arms; k++) Shoot(prefab, Quaternion.Euler(0, 0, ang + k * 360f / arms) * Vector2.right, 5f);
                ang += 17f;
                if (Mathf.FloorToInt(t * 10) % 3 == 0) Sfx.Play("fireball", 0.35f);
                yield return new WaitForSeconds(0.16f);
                t += 0.16f;
            }
        }

        IEnumerator Meteors(PlayerController p, int n)
        {
            LastMove = "meteors";
            _e.Hold(0.9f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.4f);
            if (p == null) yield break;
            Vector2 at = p.transform.position;
            BossMarker.Spawn(at, fxColor, 1.2f, 1.1f, Dmg(2), transform, pattern == "colossus" ? FxKind.Splash : FxKind.Explosion);
            for (int i = 1; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * 3.2f;
                BossMarker.Spawn(at + o, fxColor, 1.1f, 1.1f + i * 0.18f, Dmg(2), transform, pattern == "colossus" ? FxKind.Splash : FxKind.Explosion);
            }
            Sfx.Play(pattern == "colossus" ? "ice" : "fireball");
        }

        IEnumerator Summon(int n)
        {
            LastMove = "summon";
            _spawned.RemoveAll(m => m == null || m.health.IsDead);
            if (minions.Length == 0 || _spawned.Count >= maxMinions) { yield return Wave(1); yield break; }
            _e.Hold(1.2f);
            _e.PlayAnim("CastSpell");
            Sfx.Play("summon");
            var spots = new List<Vector2>();
            for (int i = 0; i < n && _spawned.Count + spots.Count < maxMinions; i++)
            {
                float a = (i / (float)n) * 360f + Random.value * 40f;
                Vector2 at = (Vector2)transform.position + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * Random.Range(2.4f, 3.4f);
                var wi = WorldInfo.Current;
                if (wi != null && !wi.Walkable(at)) at = (Vector2)transform.position + Random.insideUnitCircle * 1.5f;
                spots.Add(at);
                Fx.Spawn(FxKind.Summon, at, -1, 10f);
            }
            yield return new WaitForSeconds(0.8f);
            int threat = Mathf.Max(2, GameManager.State.Threat);
            for (int i = 0; i < spots.Count; i++)
            {
                var prefab = GameAssets.I ? GameAssets.I.EnemyPrefab(CaveForms.At(minions[(i + _turn) % minions.Length], spots[i])) : null;
                if (prefab == null) continue;
                var m = Instantiate(prefab, spots[i], Quaternion.identity).GetComponent<EnemyController>();
                m.spawned = true; m.summoner = _e; m.activeAt = ActiveTime.Always;
                m.Setup(EnemyRank.Normal, threat, false);
                m.aggroRange = 12f;
                if (Beyond.Contains(spots[i])) m.gameObject.AddComponent<HellBrain>();     // Hell's summons dodge the lava too
                _spawned.Add(m);
                Fx.Spawn(FxKind.Poof, spots[i]);
            }
        }

        // ------------------------------------------------------------ moves of the dungeon masters (2026-11-30)
        Vector2 Feet(PlayerController p) => p.transform.position;

        /// <summary>A line of eruptions running from the boss along the floor toward you (spikes, fire, cracks); with
        /// lines &gt; 1 two more lines open at +-35 degrees.</summary>
        IEnumerator Line(PlayerController p, int n, FxKind fx, int lines)
        {
            LastMove = "line";
            _e.Hold(0.8f + n * 0.05f);
            _e.Face(p.Body - _e.Body);
            _e.PlayAnim("HeavyAttack");
            yield return new WaitForSeconds(0.4f);
            if (p == null) yield break;
            Vector2 from = transform.position, aim = (Feet(p) - from).normalized;
            for (int l = 0; l < lines; l++)
            {
                Vector2 d = Quaternion.Euler(0, 0, l == 0 ? 0 : l == 1 ? 35f : -35f) * aim;
                for (int i = 1; i <= n; i++)
                    BossMarker.Spawn(from + d * (i * 0.95f), fxColor, 0.6f, 0.45f + i * 0.07f, Dmg(2), transform, fx);
            }
            Sfx.Play("quake", 0.8f);
            CameraFollow.Shake(0.25f, 0.1f);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>A ring of blasts around you with one gap: get out through it before the centre goes off.</summary>
        IEnumerator Cage(PlayerController p, int n, float radius, FxKind fx)
        {
            LastMove = "cage";
            _e.Hold(1.1f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.35f);
            if (p == null) yield break;
            Vector2 c = Feet(p);
            int gap = Random.Range(0, n);
            for (int i = 0; i < n; i++)
            {
                if (i == gap || i == (gap + 1) % n) continue;
                Vector2 at = c + (Vector2)(Quaternion.Euler(0, 0, i * 360f / n) * Vector2.right) * radius;
                BossMarker.Spawn(at, fxColor, 0.75f, 1.0f, Dmg(2), transform, fx);
            }
            BossMarker.Spawn(c, fxColor, radius * 0.8f, 1.6f, Dmg(3), transform, fx);       // then the inside goes off
            Sfx.Play(pattern == "frostlich" ? "ice" : "summon", 0.8f);
        }

        /// <summary>Rings of blasts growing out of the boss, one after the other.</summary>
        IEnumerator Rings(int rings, FxKind fx)
        {
            LastMove = "rings";
            _e.Hold(0.9f + rings * 0.3f);
            _e.PlayAnim("HeavyAttack");
            yield return new WaitForSeconds(0.45f);
            Vector2 c = transform.position;
            for (int r = 0; r < rings; r++)
            {
                float rad = 1.6f + r * 1.5f;
                int n = 8 + r * 5;
                float off = r * 13f;
                for (int i = 0; i < n; i++)
                    BossMarker.Spawn(c + (Vector2)(Quaternion.Euler(0, 0, off + i * 360f / n) * Vector2.right) * rad, fxColor, 0.65f, 0.6f + r * 0.35f, Dmg(2), transform, fx);
            }
            Sfx.Play("quake"); CameraFollow.Shake(0.3f, 0.12f);
        }

        /// <summary>Small blasts raining all around you for a while.</summary>
        IEnumerator Blizzard(PlayerController p, int n, float seconds)
        {
            LastMove = "blizzard";
            _e.Hold(seconds + 0.4f);
            _e.PlayAnim("CastSpell");
            Sfx.Play("ice");
            for (int i = 0; i < n && p != null && !_e.health.IsDead; i++)
            {
                Vector2 at = Feet(p) + Random.insideUnitCircle * 2.6f;
                BossMarker.Spawn(at, fxColor, 0.7f, 0.85f, Dmg(2), transform, FxKind.Splash);
                yield return new WaitForSeconds(seconds / n);
            }
        }

        /// <summary>Slow orbs that turn toward you for a couple of seconds.</summary>
        IEnumerator Homing(GameObject prefab, int n, float speed, Element el)
        {
            LastMove = "homing";
            _e.Hold(1.0f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Quaternion.Euler(0, 0, i * 360f / n + 45f) * Vector2.right;
                var pr = Shoot(prefab, d, speed, el);
                if (pr) { pr.life = 4.5f; var h = pr.gameObject.AddComponent<HomingShot>(); h.turn = 140f; h.seconds = 2.4f; h.speed = speed; }
            }
            Sfx.Play("summon", 0.6f);
        }

        /// <summary>A fan of shots that carry an element (frost slows you, fire burns).</summary>
        IEnumerator FanE(PlayerController p, GameObject prefab, int n, float spread, float speed, Element el)
        {
            LastMove = "fan";
            _e.Hold(0.9f);
            _e.Face(p.Body - _e.Body);
            _e.PlayAnim("SpecialAttack");
            yield return new WaitForSeconds(0.45f);
            if (p == null) yield break;
            Vector2 aim = (p.Body - _e.Body).normalized;
            for (int i = 0; i < n; i++) Shoot(prefab, Quaternion.Euler(0, 0, -spread / 2 + spread * i / Mathf.Max(1, n - 1)) * aim, speed, el);
            Sfx.Play(el == Element.Frost ? "ice" : "fireball");
        }

        /// <summary>Drinks your life: if you stand close, you lose some and it heals; it always heals a little.</summary>
        IEnumerator Drain(PlayerController p)
        {
            LastMove = "drain";
            _e.Hold(1.4f);
            _e.PlayAnim("CastSpell");
            Sfx.Play("summon", 0.7f);
            for (int k = 0; k < 4 && p != null && !_e.health.IsDead; k++)
            {
                Fx.Spawn(FxKind.Blood, p.Body);
                Fx.Spawn(FxKind.Heal, _e.Body);
                if (Vector2.Distance(p.transform.position, transform.position) < 4.5f && !p.health.Invulnerable)
                    p.health.Damage(new DamageInfo { amount = 1, direction = (p.Body - _e.Body).normalized, knockback = 0f, source = _e.health.team, attacker = transform });
                _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 60));
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>Vanishes and appears behind you, then throws a fan.</summary>
        IEnumerator BlinkFan(PlayerController p)
        {
            LastMove = "blink";
            Fx.Spawn(FxKind.Poof, _e.Body);
            Sfx.Play("blink", 0.8f);
            var wi = WorldInfo.Current;
            var rb = GetComponent<Rigidbody2D>();
            for (int i = 0; i < 8 && p != null; i++)
            {
                Vector2 t = (Vector2)p.transform.position - p.facing * Random.Range(2.6f, 3.4f) + Random.insideUnitCircle * 0.8f;
                if (wi != null && !wi.Walkable(t)) continue;
                if (rb) rb.position = t; transform.position = t;
                break;
            }
            Fx.Spawn(FxKind.Summon, transform.position, -1, 6f);
            yield return new WaitForSeconds(0.25f);
            if (p != null) yield return FanE(p, GameAssets.I.fireballPrefab, Phase == 1 ? 5 : 7, 60f, 7f, Element.Fire);
        }

        // ------------------------------------------------------------ El Lich Pestilente
        // It reads the fight instead of cycling: too close -> it vanishes and reappears far away, behind a skull volley;
        // you keep moving -> it aims where you will be; you stand still or hide in a corner -> miasma under your feet;
        // already poisoned -> it sets you on fire too (and the other way round), so the two keep eating you.
        void PlagueMoves(PlayerController p, List<System.Func<IEnumerator>> moves)
        {
            float dist = Vector2.Distance(p.transform.position, transform.position);
            var prb = p.GetComponent<Rigidbody2D>();
            bool moving = prb && prb.linearVelocity.sqrMagnitude > 1f;
            bool poisoned = Poison.IsPoisoned(p.health), burning = Burning.IsBurning(p.health);
            if (dist < 2.4f) { moves.Add(() => PlagueEscape(p)); return; }
            if (!moving && Random.value < 0.75f) { moves.Add(() => Miasma(p, Phase == 1 ? 3 : 5)); return; }
            if (poisoned && !burning) { moves.Add(() => FireSkulls(p, Phase == 1 ? 3 : 4)); return; }
            if (burning && !poisoned) { moves.Add(() => PlagueVolley(p, Phase == 1 ? 3 : 5)); return; }
            moves.Add(() => PlagueVolley(p, Phase == 1 ? 3 : 5));
            moves.Add(() => Miasma(p, Phase == 1 ? 3 : 5));
            moves.Add(() => FireSkulls(p, Phase == 1 ? 2 : 4));
            moves.Add(() => Summon(Phase == 1 ? 1 : 2));
            if (Phase >= 2) moves.Add(() => PlagueEscape(p));
            if (Phase >= 3) { moves.Add(() => PlagueNova(Phase == 3 ? 16 : 12)); moves.Add(() => MiasmaRing(p)); }
        }

        /// <summary>Where the player will be in <paramref name="t"/> seconds (its velocity, against walls).</summary>
        Vector2 Lead(PlayerController p, float t)
        {
            var prb = p.GetComponent<Rigidbody2D>();
            Vector2 at = (Vector2)p.transform.position + (prb ? prb.linearVelocity * t : Vector2.zero);
            var wi = WorldInfo.Current;
            return wi == null || wi.Walkable(at) ? at : (Vector2)p.transform.position;
        }

        /// <summary>A fan of plague skulls aimed where you are going (poison).</summary>
        IEnumerator PlagueVolley(PlayerController p, int n)
        {
            LastMove = "plague_volley";
            _e.Hold(1.0f);
            _e.Face(p.Body - _e.Body);
            _e.PlayAnim("SpecialAttack");
            yield return new WaitForSeconds(0.5f);
            if (p == null) yield break;
            float speed = 6.5f + Phase * 0.5f;
            Vector2 target = Lead(p, Vector2.Distance(p.Body, _e.Body) / speed) + Vector2.up * (p.Body.y - p.transform.position.y);
            Vector2 aim = (target - _e.Body).normalized;
            float spread = 16f + 8f * n;
            for (int i = 0; i < n; i++)
                LichFx.Shoot(LichFx.Kind.Plague, _e.Body + aim * 0.8f, Quaternion.Euler(0, 0, n == 1 ? 0 : -spread / 2 + spread * i / (n - 1)) * aim,
                             speed, Dmg(_e.rangedDamage), _e.health.team, transform);
            Sfx.Play("magic", 0.7f);
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>Fire skulls that hunt you (they burn).</summary>
        IEnumerator FireSkulls(PlayerController p, int n)
        {
            LastMove = "fire_skulls";
            _e.Hold(1.1f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.45f);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Quaternion.Euler(0, 0, i * 360f / n + 30f) * Vector2.right;
                var pr = LichFx.Shoot(LichFx.Kind.Ember, _e.Body + d * 0.7f, d, 4.2f, Dmg(_e.rangedDamage), _e.health.team, transform);
                if (pr) { pr.life = 4.8f; var h = pr.gameObject.AddComponent<HomingShot>(); h.turn = 120f + Phase * 20f; h.seconds = 2.6f; h.speed = 4.2f; }
            }
            Sfx.Play("fireball", 0.7f);
        }

        /// <summary>Pools of miasma under you and where you are running to: a moment to step away, then they poison.</summary>
        IEnumerator Miasma(PlayerController p, int n)
        {
            LastMove = "miasma";
            _e.Hold(0.9f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.35f);
            if (p == null) yield break;
            MiasmaPool.Spawn(LichFx.Kind.Plague, p.transform.position, 1.3f, 0.9f, 5f, Phase, transform);
            MiasmaPool.Spawn(LichFx.Kind.Plague, Lead(p, 1.2f), 1.3f, 1.1f, 5f, Phase, transform);
            var wi = WorldInfo.Current;
            for (int i = 2; i < n; i++)
            {
                Vector2 at = (Vector2)p.transform.position + Random.insideUnitCircle.normalized * Random.Range(2f, 3.5f);
                if (wi != null && !wi.Walkable(at)) continue;
                MiasmaPool.Spawn(i % 3 == 2 && Phase >= 2 ? LichFx.Kind.Ember : LichFx.Kind.Plague, at, 1.2f, 1.2f, 5f, Phase, transform);
            }
            Sfx.Play("summon", 0.5f);
        }

        /// <summary>Phase 3: a ring of miasma closes around you, only one gap left.</summary>
        IEnumerator MiasmaRing(PlayerController p)
        {
            LastMove = "miasma_ring";
            _e.Hold(1.0f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.4f);
            if (p == null) yield break;
            Vector2 c = p.transform.position;
            int gap = Random.Range(0, 8);
            for (int i = 0; i < 8; i++)
                if (i != gap) MiasmaPool.Spawn(i % 2 == 0 ? LichFx.Kind.Plague : LichFx.Kind.Ember, c + (Vector2)(Quaternion.Euler(0, 0, i * 45f) * Vector2.right) * 2.6f, 1.1f, 1.3f, 4f, 2, transform);
            Sfx.Play("summon", 0.7f);
        }

        /// <summary>Too close: it melts into smoke, leaves a pool where it stood and comes back far from you, shooting.</summary>
        IEnumerator PlagueEscape(PlayerController p)
        {
            LastMove = "plague_escape";
            Fx.Spawn(FxKind.Poof, _e.Body);
            Sfx.Play("blink", 0.8f);
            MiasmaPool.Spawn(LichFx.Kind.Plague, transform.position, 1.4f, 0.5f, 4f, Phase, transform);
            var wi = WorldInfo.Current;
            var rb = GetComponent<Rigidbody2D>();
            Vector2 best = transform.position; float bestD = 0;
            for (int i = 0; i < 14 && p != null; i++)
            {
                Vector2 t = (Vector2)p.transform.position + Random.insideUnitCircle.normalized * Random.Range(5f, 7.5f);
                if (wi != null && !wi.Walkable(t)) continue;
                float d = Vector2.Distance(t, p.transform.position);
                if (d > bestD) { bestD = d; best = t; }
            }
            if (rb) rb.position = best; transform.position = best;
            LichFx.Play(LichFx.Circle(LichFx.Kind.Plague), best, 18f, -10);
            yield return new WaitForSeconds(0.3f);
            if (p != null) yield return PlagueVolley(p, Phase == 1 ? 3 : 5);
        }

        /// <summary>Phase 3: skulls of both kinds burst out in every direction.</summary>
        IEnumerator PlagueNova(int n)
        {
            LastMove = "plague_nova";
            _e.Hold(1.2f);
            _e.PlayAnim("CastSpell");
            yield return new WaitForSeconds(0.55f);
            CameraFollow.Shake(0.3f, 0.12f);
            float off = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Quaternion.Euler(0, 0, off + i * 360f / n) * Vector2.right;
                LichFx.Shoot(i % 2 == 0 ? LichFx.Kind.Plague : LichFx.Kind.Ember, _e.Body + d * 0.8f, d, 5.2f, Dmg(_e.rangedDamage), _e.health.team, transform);
            }
            Sfx.Play("magic_burst", 0.8f);
        }

        /// <summary>Lowers its head, then charges in a straight line; the floor it crosses breaks behind it.</summary>
        IEnumerator Charge(PlayerController p)
        {
            LastMove = "charge";
            _e.Hold(1.6f);
            _e.Face(p.Body - _e.Body);
            _e.PlayAnim("HeavyAttack");
            MonsterVoices.Roar(_e, 0.6f);
            Vector2 from = transform.position, aim = (Feet(p) - from).normalized;
            float len = Mathf.Min(9f, Vector2.Distance(from, Feet(p)) + 2.5f);
            for (int i = 1; i <= Mathf.CeilToInt(len); i++) Fx.Spawn(FxKind.Dust, from + aim * i);        // the warning
            yield return new WaitForSeconds(0.6f);
            var rb = GetComponent<Rigidbody2D>();
            var wi = WorldInfo.Current;
            float t = 0, dur = 0.4f; Vector2 last = from;
            while (t < dur)
            {
                t += Time.deltaTime;
                Vector2 at = from + aim * len * Mathf.Clamp01(t / dur);
                if (wi != null && !wi.Walkable(at)) break;
                if (rb) rb.position = at; transform.position = at; last = at;
                if (p != null && !p.health.Invulnerable && Vector2.Distance(p.transform.position, at) < 1.1f)
                    p.health.Damage(new DamageInfo { amount = Dmg(3), direction = aim, knockback = 10f, source = _e.health.team, heavy = true, attacker = transform });
                yield return null;
            }
            CameraFollow.Shake(0.45f, 0.18f);
            Sfx.Play("quake");
            BossWave.Spawn(last, fxColor, 6f, 4.5f, Dmg(2), transform);
            for (float d = 1f; d < Vector2.Distance(from, last); d += 1f)
                BossMarker.Spawn(from + aim * d, fxColor, 0.55f, 0.35f + d * 0.04f, Dmg(1), transform, FxKind.Dust);
        }

        void Shoot(GameObject prefab, Vector2 dir, float speed) => Shoot(prefab, dir, speed, Element.None);

        Projectile Shoot(GameObject prefab, Vector2 dir, float speed, Element el)
        {
            if (prefab == null) return null;
            var pr = Projectile.Fire(prefab, _e.Body + dir * 0.9f, dir, speed, Dmg(_e.rangedDamage > 0 ? _e.rangedDamage : 2), _e.health.team, transform);
            if (pr == null) return null;
            pr.life = 3.2f;
            pr.element = el;
            var sr = pr.GetComponentInChildren<SpriteRenderer>();
            if (sr) sr.color = el == Element.Frost ? new Color(0.6f, 0.88f, 1f) : Color.Lerp(Color.white, fxColor, 0.65f);
            return pr;
        }

        bool _crumbled;
        void Crumble()
        {
            if (_crumbled) return;
            _crumbled = true;
            if (IsGiant) { StopAllCoroutines(); _busy = false; GiantClear(); }
            foreach (var m in _spawned) if (m != null && !m.health.IsDead) { Fx.Spawn(FxKind.Poof, m.Body); Destroy(m.gameObject); }
            _spawned.Clear();
        }

        void OnDestroy() { foreach (var m in _spawned) if (m != null) Destroy(m.gameObject); }
    }
}
