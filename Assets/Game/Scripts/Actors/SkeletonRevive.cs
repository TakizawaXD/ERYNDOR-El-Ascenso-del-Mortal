using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The skeletons do not stay down (2026-12-07). The blow that should kill one makes it fall apart into a pile
    /// of bones that rattles on the floor; a few seconds later the bones pull together and it stands up again with half its
    /// life. To finish it for good, smash the pile: three more blows (more than two) and it breaks for ever, and only then
    /// it drops its loot and its experience. Holy blows and fire destroy it at once. Added to every skeleton that is not a
    /// boss nor one of your raised allies.</summary>
    public class SkeletonRevive : MonoBehaviour
    {
        const float RiseAfter = 4.5f;
        const int HitsToBreak = 3;

        EnemyController _e;
        Health _h;
        GameObject _pile;
        readonly List<SpriteRenderer> _hidden = new List<SpriteRenderer>();
        bool _down, _finishing;
        int _hits;
        float _since;
        static Sprite _bones;

        public static bool IsSkeleton(EnemyController e) =>
            e != null && !e.isBoss && !e.ally && !string.IsNullOrEmpty(e.typeId) && e.typeId.StartsWith("Skeleton");

        public static void Attach(EnemyController e)
        {
            if (!IsSkeleton(e) || e.GetComponent<SkeletonRevive>() != null) return;
            e.gameObject.AddComponent<SkeletonRevive>();
        }

        void Awake()
        {
            _e = GetComponent<EnemyController>();
            _h = GetComponent<Health>();
            if (_h != null) _h.beforeDeath = BeforeDeath;
        }

        void OnDestroy() { if (_h != null && _h.beforeDeath == BeforeDeath) _h.beforeDeath = null; if (_pile) Destroy(_pile); }

        bool BeforeDeath(DamageInfo d)
        {
            if (_finishing) return false;
            if (d.element == Element.Holy || d.element == Element.Fire) return Finish();
            if (!_down) { Collapse(); return true; }
            _hits++;
            _since = Time.time;                                  // every blow keeps it down a little longer
            Fx.Spawn(FxKind.Dust, (Vector2)transform.position + Random.insideUnitCircle * 0.2f);
            Sfx.PlayAt("break", transform.position, 0.6f);
            if (_pile) StartCoroutine(Shake(_pile.transform));
            if (_hits >= HitsToBreak) return Finish();
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 0.8f, _hits + "/" + HitsToBreak, new Color(0.9f, 0.88f, 0.8f));
            return true;
        }

        /// <summary>Let the blow kill it: the body shows again so it dies (and leaves its loot) like any enemy.</summary>
        bool Finish()
        {
            _finishing = true;
            if (_down) Stand();
            if (_pile) Destroy(_pile);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, "¡HECHO AÑICOS!", new Color(1f, 0.95f, 0.7f));
            return false;
        }

        void Collapse()
        {
            _down = true; _hits = 0; _since = Time.time;
            _e.Hold(0.1f);
            var rb = GetComponent<Rigidbody2D>();
            if (rb) rb.linearVelocity = Vector2.zero;
            _hidden.Clear();
            foreach (var r in GetComponentsInChildren<SpriteRenderer>())
                if (r.enabled && !r.gameObject.name.Contains("Shadow") && r.gameObject.name != "prompt") { r.enabled = false; _hidden.Add(r); }
            _e.enabled = false;                                   // no moving, no attacking while it is bones
            if (_bones == null)
            {
                var all = Resources.LoadAll<Sprite>("CastleDecor/castle_bones");
                _bones = all != null && all.Length > 0 ? all[0] : null;
            }
            _pile = new GameObject("SkeletonBones");
            _pile.transform.position = transform.position;
            var sr = _pile.AddComponent<SpriteRenderer>();
            sr.sprite = _bones; sr.sortingOrder = -5;
            Fx.Spawn(FxKind.Dust, transform.position);
            Sfx.PlayAt("break", transform.position, 0.8f);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, "SE DESMORONA...", new Color(0.85f, 0.82f, 0.75f));
        }

        void Update()
        {
            if (!_down || _finishing || GameManager.Paused) return;
            if (_pile) _pile.transform.position = transform.position;
            // the bones start to tremble a moment before they rise
            if (_pile && Time.time - _since > RiseAfter - 1f) _pile.transform.localPosition = (Vector2)transform.position + new Vector2(Mathf.Sin(Time.time * 40f) * 0.04f, 0f);
            if (Time.time - _since >= RiseAfter) StartCoroutine(Rise());
        }

        IEnumerator Rise()
        {
            _down = false;
            if (_pile) Destroy(_pile);
            Fx.Spawn(FxKind.Summon, transform.position, -1, 4f);
            Sfx.PlayAt("summon", transform.position, 0.5f);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.3f, "¡SE RECONSTRUYE!", new Color(0.8f, 0.9f, 1f));
            // the pack drew it climbing out of the ground (its Summon animation)
            foreach (var r in _hidden) if (r) r.enabled = true;
            _e.PlayAnim("CastSpell");
            PackFx.Play("circle", transform.position, Color.white, 1.2f, 10f, -20);
            Motes.Burst(transform.position, new Color(0.45f, 1f, 0.45f), 16, 1.5f, true, 2f, 0.4f);
            yield return new WaitForSeconds(0.5f);
            _hidden.Clear();
            if (_h != null && !_h.IsDead) _h.hp = Mathf.Max(1, _h.maxHP / 2);
            _e.enabled = true;
        }

        void Stand()
        {
            _down = false;
            foreach (var r in _hidden) if (r) r.enabled = true;
            _hidden.Clear();
            if (_e) _e.enabled = true;
        }

        static IEnumerator Shake(Transform t)
        {
            Vector3 p = t.position;
            for (int i = 0; i < 6 && t; i++) { t.position = p + (Vector3)(Random.insideUnitCircle * 0.06f); yield return null; }
            if (t) t.position = p;
        }
    }
}
