using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The creatures of a shared world: one player moves each of them, the others see its reflection.</summary>
    public partial class LiveCoop
    {
        const int MaxFoes = 14;
        readonly Dictionary<string, EnemyController> _puppets = new Dictionary<string, EnemyController>(), _known = new Dictionary<string, EnemyController>();
        readonly Dictionary<EnemyController, string> _ids = new Dictionary<EnemyController, string>();
        readonly HashSet<string> _noPrefab = new HashSet<string>();
        readonly List<EnemyController> _near = new List<EnemyController>(); readonly List<string> _late = new List<string>();
        int _seq; float _nextLook; EnemyController _falling;

        /// <summary>Same creature, same name in every machine: the residents by their kind and home, the wandering ones by who made them.</summary>
        string IdOf(EnemyController e)
        {
            if (_ids.TryGetValue(e, out var id)) return id;
            id = e.spawned || e.summoner != null ? Key + "#" + ++_seq : Resident(e); _ids[e] = id; _known[id] = e; return id;
        }
        static string Resident(EnemyController e) => "R" + e.typeId + "|" + Mathf.RoundToInt(e.Home.x * 4f) + "|" + Mathf.RoundToInt(e.Home.y * 4f);

        EnemyController Puppet(string id) => !string.IsNullOrEmpty(id) && _puppets.TryGetValue(id, out var e) && e != null ? e : null;
        EnemyController Mine(string id) { if (string.IsNullOrEmpty(id) || !_known.TryGetValue(id, out var e) || e == null) return null; return e.net == null ? e : null; }

        EnemyController Local(string id)
        {
            if (_known.TryGetValue(id, out var e) && e != null) return e;
            if (id[0] != 'R' || Time.unscaledTime < _nextLook) return null;
            _nextLook = Time.unscaledTime + 3f;                                     // the residents, looked up now and then
            foreach (var x in FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!x.spawned && !x.ally && x.net == null && x.Home != Vector2.zero) _known[Resident(x)] = x;
            return _known.TryGetValue(id, out e) ? e : null;
        }

        CoopFoe[] MyFoes(Vector2 me)
        {
            if (_mates.Count == 0) return null;
            _near.Clear();
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.net != null || e.ally || e.health.IsDead || e.Dormant || e.noLoot && e.fixedStats) continue;     // not the reflections, nor your own summons and soul
                Vector2 at = e.transform.position;
                foreach (var m in _mates.Values) if (m.play && Vector2.Distance(m.at, at) < FoeRange) { _near.Add(e); break; }
            }
            if (_near.Count == 0) return null;
            if (_near.Count > MaxFoes) { _near.Sort((a, b) => Vector2.SqrMagnitude((Vector2)a.transform.position - me).CompareTo(Vector2.SqrMagnitude((Vector2)b.transform.position - me))); _near.RemoveRange(MaxFoes, _near.Count - MaxFoes); }
            var l = new CoopFoe[_near.Count];
            for (int i = 0; i < l.Length; i++)
            {
                var e = _near[i]; Vector2 at = e.transform.position;
                var f = new CoopFoe { i = IdOf(e), t = e.typeId, x = C(at.x), y = C(at.y), fx = (int)e.facing.x, fy = (int)e.facing.y, h = e.health.hp, m = e.health.maxHP, k = (int)e.rank + (e.noLoot || e.summoner != null ? 10 : 0), s = C(e.transform.localScale.y) };
                Pose(e.AnimCtrl ? e.AnimCtrl.Animator : null, out f.v, out f.a, out f.r); l[i] = f;
            }
            return l;
        }

        void FoeState(string from, CoopFoe f)
        {
            if (string.IsNullOrEmpty(f.i) || PlayerController.Current == null) return;
            var e = Puppet(f.i);
            if (e == null)
            {
                Vector2 at = new Vector2(f.x, f.y) / 100f; if (Vector2.Distance(at, PlayerController.Current.transform.position) > 24f) return;
                var mine = Local(f.i);
                if (mine != null && mine.health.IsDead) return;
                if (mine != null && mine.gameObject.activeInHierarchy)
                {
                    if (!mine.Dormant && string.CompareOrdinal(Key, from) < 0) return;    // I go first: I move it, the other will give way
                    e = mine; e.net = e.gameObject.AddComponent<NetPuppet>();
                }
                else
                {
                    if (_noPrefab.Contains(f.t ?? "")) return;
                    var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(f.t) : null; if (pf == null) { _noPrefab.Add(f.t ?? ""); return; }
                    e = Instantiate(pf, at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.bossFlag = "";
                    e.net = e.gameObject.AddComponent<NetPuppet>(); e.net.guest = true;
                    e.Setup((EnemyRank)Mathf.Clamp(f.k % 10, 0, 2), 1, false); if (f.k >= 10) { e.noLoot = true; e.xpReward = 0; e.coins = 0; }
                }
                _puppets[f.i] = e; e.net.Take(e, f.i, from);
            }
            else if (e.net == null || e.health.IsDead) return;
            else if (e.net.owner != from) { if (string.CompareOrdinal(e.net.owner, from) < 0 && Time.unscaledTime - e.net.seen < 1.5f) return; e.net.owner = from; }
            e.net.Got(f);
        }

        void FoeDied(string id)
        {
            var e = Puppet(id); if (e == null || e.health.IsDead) return;
            _falling = e; try { e.net.LetDie(); e.health.Kill(); } finally { _falling = null; }
            _puppets.Remove(id);
        }

        void FoesUpdate()
        {
            _late.Clear();
            foreach (var kv in _puppets) if (kv.Value == null || kv.Value.net == null || Time.unscaledTime - kv.Value.net.seen > 2.5f) _late.Add(kv.Key);
            foreach (var id in _late) { var e = _puppets[id]; _puppets.Remove(id); if (e != null && e.net != null && !e.health.IsDead) e.net.Release(); }
            if (_ids.Count > 400) { _ids.Clear(); }
        }
        void ReleaseFoes() { foreach (var e in _puppets.Values) if (e != null && e.net != null && !e.health.IsDead) e.net.Release(); _puppets.Clear(); _known.Clear(); _ids.Clear(); }

        // ------------------------------------------------------------ called by the game
        /// <summary>A creature that I move has died: the others must see it fall (and get their part).</summary>
        public static void EnemyDied(EnemyController e)
        {
            if (!Live || I._mates.Count == 0 || e == null || e.net != null || e == I._falling || e.ally) return;
            I._dead.Add(I.IdOf(e));
        }
        /// <summary>I have hit a reflection: whoever moves it applies the blow.</summary>
        public void HitFoe(string id, DamageInfo d) { if (_hits.Count < 40) _hits.Add(Pack(id, "", d)); }
        public static void Stunned(EnemyController e, float seconds) { if (Live && e.net != null) I._hits.Add(new CoopHit { i = e.net.id, st = Mathf.RoundToInt(seconds * 1000f) }); }
        /// <summary>A creature that I move has hit another hero.</summary>
        public void HitMate(string key, DamageInfo d)
        {
            var by = d.attacker ? d.attacker.GetComponentInParent<EnemyController>() : null;
            if (by != null && by.net != null) return; if (_hits.Count < 40) _hits.Add(Pack("P" + key, by != null ? IdOf(by) : "", d));
        }
        static CoopHit Pack(string id, string by, DamageInfo d) => new CoopHit { i = id, by = by, a = d.amount, dx = C(d.direction.x), dy = C(d.direction.y), kb = C(d.knockback), el = (int)d.element, hv = d.heavy, cr = d.crit, rg = d.ranged, me = by.Length > 0 };

        /// <summary>With a friend near only one of you brings wandering creatures (otherwise there would be twice as many).</summary>
        public static bool OtherSpawns
        {
            get
            {
                if (!Live) return false; var p = PlayerController.Current; if (p == null) return false;
                foreach (var m in I._mates.Values) if (m.play && string.CompareOrdinal(m.key, I.Key) < 0 && Vector2.Distance(m.at, p.transform.position) < 20f) return true;
                return false;
            }
        }
    }

    /// <summary>The reflection of a creature that another player moves: no will of its own, it goes where it is told.</summary>
    public class NetPuppet : MonoBehaviour
    {
        [System.NonSerialized] public string id = "", owner = ""; [System.NonSerialized] public float seen; [System.NonSerialized] public bool guest;
        EnemyController _e; Rigidbody2D _rb; Glider _g; System.Func<DamageInfo, bool> _before; bool _taken, _dying; float _nextCheck, _lastHit = -9f;
        readonly List<Behaviour> _brains = new List<Behaviour>();

        public void Take(EnemyController e, string id, string owner)
        {
            _e = e; this.id = id; this.owner = owner; seen = Time.unscaledTime; _rb = GetComponent<Rigidbody2D>(); _g = new Glider(e.transform, e.AnimCtrl ? e.AnimCtrl.Animator : null);
            _taken = true; e.health.Damaged += Hurt; e.BeReflection(); Calm();
        }

        /// <summary>The minds that drive bosses and beasts stop while it is a reflection (some are born a moment later).</summary>
        void Calm()
        {
            foreach (var b in GetComponents<Behaviour>())
                if (b.enabled && (b is BossBrain || b is LordBrain || b is HellBrain || b is SwampQueen || b is SummonerBoss || b is SummonerRites || b is BeastMind)) { b.StopAllOf(); b.enabled = false; _brains.Add(b); }
            if (!_dying && _e.health.beforeDeath != (System.Func<DamageInfo, bool>)Hold) { _before = _e.health.beforeDeath; _e.health.beforeDeath = Hold; }
        }
        bool Hold(DamageInfo d) => true;                                   // only its owner decides when it dies

        void Hurt(DamageInfo d)
        {
            if (_dying || LiveCoop.I == null || d.source != Team.Player || d.dot || d.net) return;
            _lastHit = Time.unscaledTime; LiveCoop.I.HitFoe(id, d);
        }

        public void Got(CoopFoe f)
        {
            seen = Time.unscaledTime; _g.Got(new Vector2(f.x, f.y) / 100f, f.v, f.a, f.r); _e.Face(new Vector2(f.fx, f.fy));
            if (guest && f.s > 10) _e.transform.localScale = new Vector3(f.s / 100f, f.s / 100f, 1f);
            if (Time.unscaledTime - _lastHit > 0.45f) _e.health.Sync(Mathf.Max(1, f.h), f.m);
        }

        void Update()
        {
            if (!_taken || _e == null || _e.health.IsDead) return;
            if (Time.unscaledTime >= _nextCheck) { _nextCheck = Time.unscaledTime + 0.5f; Calm(); }
            _g.Move(_rb);
        }

        void OffHooks() { if (!_taken) return; _taken = false; _e.health.Damaged -= Hurt; if (_e.health.beforeDeath == (System.Func<DamageInfo, bool>)Hold) _e.health.beforeDeath = _before; }
        public void LetDie() { _dying = true; OffHooks(); foreach (var b in _brains) if (b) b.enabled = true; }

        /// <summary>Nobody moves it any more: a resident gets its own will back, a visitor leaves.</summary>
        public void Release()
        {
            OffHooks(); foreach (var b in _brains) if (b) b.enabled = true;
            _e.net = null; if (guest) Destroy(gameObject); else Destroy(this);
        }
    }

    static class BehaviourExt { public static void StopAllOf(this Behaviour b) { if (b is MonoBehaviour m) m.StopAllCoroutines(); } }
}
