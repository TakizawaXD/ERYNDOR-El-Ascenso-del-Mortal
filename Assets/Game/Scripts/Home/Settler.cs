using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One neighbour of your base: strolls around it, talks with E, and the guard shoots at what comes near.</summary>
    public class Settler : Interactable
    {
        public string who;
        Rigidbody2D _rb; Animator _an; Vector2 _to, _face = Vector2.down, _last; float _wait, _shot, _heal, _stuck;
        static readonly int X = Animator.StringToHash("MoveX"), Y = Animator.StringToHash("MoveY"), M = Animator.StringToHash("IsMoving"), S = Animator.StringToHash("Speed");

        /// <summary>The body of a townsperson, without their old life.</summary>
        public static Settler Spawn(string who, Vector2 at)
        {
            var bodies = new List<Villager>(FindObjectsByType<Villager>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            bodies.RemoveAll(v => v == null || v.Def == null || v.Def.nightOwl || v.GetComponent<VillagerHome>() != null || CastleGuard.IsGuard(v.gameObject, v.Def.job));
            if (bodies.Count == 0) return null;
            bodies.Sort((a, b) => string.CompareOrdinal(a.npcId, b.npcId));
            int k = 0; foreach (char c in who) k = k * 31 + c;
            var src = bodies[(k & 0x7fffffff) % bodies.Count].gameObject;
            bool was = src.activeSelf; src.SetActive(false);
            var go = Instantiate(src, at, Quaternion.identity); src.SetActive(was);
            go.name = "Settler_" + who; DestroyImmediate(go.GetComponent<Villager>());
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            foreach (var c in go.GetComponentsInChildren<Collider2D>(true)) c.enabled = true;
            var s = go.AddComponent<Settler>(); s.who = who; s.promptHeight = 1.6f; go.SetActive(true);
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.enabled = true;
            return s;
        }

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>(); _an = GetComponentInChildren<Animator>();
            _to = transform.position; _wait = Time.time + Random.Range(1f, 4f);
        }

        protected override void OnEnable() { base.OnEnable(); Settlers.All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Settlers.All.Remove(this); }

        bool Guest => GameManager.State != null && GameManager.State.guest == who;

        protected override void Update()
        {
            base.Update();
            if (GameManager.Paused) return;
            Vector2 me = transform.position, d = _to - me; bool go = Time.time > _wait && d.magnitude > 0.2f;
            if (go && ((Vector2)me - _last).sqrMagnitude < 0.00002f) { if ((_stuck += Time.deltaTime) > 0.7f) { _stuck = 0; _to = me; go = false; } }
            _last = me;
            if (!go && Time.time > _wait && d.magnitude <= 0.2f)
            {
                _wait = Time.time + Random.Range(3f, 9f);
                var at = HomeBase.Spot(1.5f, Guest ? 5f : 9f); if (at != null) _to = at.Value;
            }
            if (go) _face = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y));
            if (_rb) _rb.linearVelocity = go ? d.normalized * 1.6f : Vector2.zero;
            if (_an) { _an.SetFloat(X, _face.x); _an.SetFloat(Y, _face.y); _an.SetBool(M, go); _an.SetFloat(S, go ? 0.5f : 0f); }
            if (Time.time > _shot && !Guest && who.StartsWith("guardia|")) { _shot = Time.time + 1.8f; ArrowTower.Shoot(me + Vector2.up * 0.7f, 8f, 1.4f); }
        }

        public override void Interact(PlayerController p)
        {
            var t = Settlers.Of(who); var s = GameManager.State; string name = Settlers.NameOf(who);
            Vector2 d = p.transform.position - transform.position; _face = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y)); _wait = Time.time + 4f;
            if (Guest)
            {
                WorldUI.Choice(name, $"He visto tu casa desde el camino. Busco un techo y sé trabajar: {t.line.ToLowerInvariant()}. ¿Me quedo?", new[] { "Bienvenido a casa", "Ahora no", "No, sigue tu camino" }, new System.Action[]
                { () => { Settlers.Accept(who); WorldUI.CloseAll(); }, WorldUI.CloseAll, () => { s.guest = ""; UIRoot.Toast(name.ToUpperInvariant() + " SE MARCHA", 1.8f); WorldUI.CloseAll(); } });
                return;
            }
            if (t.id == "curandero") Illness.CureAll();                                   // a healer at home: no need to travel
            if (t.id == "curandero" && Time.time > _heal && s.hp < s.maxHP) { _heal = Time.time + 120f; p.Heal(Mathf.Max(4, s.maxHP / 3)); Fx.Spawn(FxKind.Heal, p.Body); Sfx.Play("heal"); }
            WorldUI.Choice(name + ", " + t.name.ToLowerInvariant(), t.line + $".\nVecinos: {s.settlers.Count}. Camas: {HomeBase.Beds}.", new[] { "Buen trabajo", "Tienes que marcharte" }, new System.Action[]
            { WorldUI.CloseAll, () => { s.settlers.Remove(who); UIRoot.Toast(name.ToUpperInvariant() + " SE MARCHA", 1.8f); GameManager.AutoSave(false, true); WorldUI.CloseAll(); } });
        }
    }
}
