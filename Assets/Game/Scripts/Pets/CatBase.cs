using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What every cat shares (v1.1.0): its drawn body (CatArt), a soft shadow, the animation, walking that keeps to
    /// open ground, and being stroked (it purrs with its eyes shut while hearts float up).</summary>
    public abstract class CatBase : Interactable
    {
        public int coat;
        protected bool collar;
        protected CatArt.Set art;
        protected SpriteRenderer sr;
        protected enum Anim { Idle, Walk, Run, Sit, Scratch, Sleep }
        protected Anim anim;
        float _animT, _blinkAt;
        protected bool busy;                    // stroking or scratching: no walking
        protected Vector2 vel;

        public static float Scale => AnimalSize.Scale("cat");         // 2026-12-25: the size of a cat

        protected void Build(int coatIndex, bool withCollar)
        {
            coat = coatIndex; collar = withCollar;
            art = CatArt.Get(coat, collar);
            promptHeight = 1.25f;
            transform.localScale = Vector3.one * Scale;
            var body = new GameObject("Sprite");
            body.transform.SetParent(transform, false);
            sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = art.idle[0];
            var shadow = new GameObject("shadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0, 0.03f, 0);
            var ss = shadow.AddComponent<SpriteRenderer>();
            ss.sprite = TownLife.Pixels(new[] { ".#########.", "###########", ".#########." }, new Color32(0, 0, 0, 60));
            ss.sortingOrder = -40;
            _blinkAt = Time.time + Random.Range(2f, 5f);
        }

        protected void Play(Anim a) { if (anim != a) { anim = a; _animT = 0; } }

        protected void Animate()
        {
            if (sr == null) return;
            _animT += Time.deltaTime;
            Sprite[] f; int i;
            switch (anim)
            {
                case Anim.Walk: f = art.walk; i = (int)(_animT * 8f); break;
                case Anim.Run: f = art.run; i = (int)(_animT * 13f); break;
                case Anim.Scratch: f = art.scratch; i = Mathf.Min((int)(_animT * 11f), 2); sr.sprite = f[i]; return;
                case Anim.Sleep: f = art.sleep; i = (int)(_animT * 0.8f); break;
                case Anim.Sit:
                    f = art.sit; i = 0;
                    if (Time.time >= _blinkAt) { i = 1; if (Time.time > _blinkAt + 0.15f) _blinkAt = Time.time + Random.Range(2.5f, 6f); }
                    sr.sprite = f[i]; return;
                default:
                    // the tail sways slowly, a blink now and then
                    f = art.idle; i = new[] { 0, 1, 2, 1 }[(int)(_animT * 2.2f) % 4];
                    if (Time.time >= _blinkAt) { i = 3; if (Time.time > _blinkAt + 0.15f) _blinkAt = Time.time + Random.Range(2.5f, 6f); }
                    sr.sprite = f[i]; return;
            }
            sr.sprite = f[i % f.Length];
        }

        protected void FaceTo(float dx) { if (sr != null && Mathf.Abs(dx) > 0.02f) sr.flipX = dx < 0; }

        /// <summary>Walks towards a point; slides along water and walls instead of stepping into them.</summary>
        protected void Step(Vector2 target, float speed, float stopAt = 0.1f)
        {
            Vector2 pos = transform.position, to = target - pos;
            if (to.magnitude <= stopAt) { vel = Vector2.zero; return; }
            Vector2 d = to.normalized * Mathf.Min(speed * Time.deltaTime, to.magnitude - stopAt * 0.5f);
            var wi = WorldInfo.Current;
            Vector2 next = pos + d;
            if (wi != null && wi.IsWorld && !wi.Walkable(next))
            {
                if (wi.Walkable(pos + new Vector2(d.x, 0))) next = pos + new Vector2(d.x, 0);
                else if (wi.Walkable(pos + new Vector2(0, d.y))) next = pos + new Vector2(0, d.y);
                else next = pos;
            }
            vel = (next - pos) / Mathf.Max(Time.deltaTime, 0.0001f);
            transform.position = next;
            FaceTo(d.x);
        }

        // ---------------------------------------------------------------- stroking
        protected IEnumerator Stroke(PlayerController p, System.Action after = null)
        {
            busy = true;
            p.Face((Vector2)transform.position - (Vector2)p.transform.position);
            p.HoldStill(1.6f);
            FaceTo(p.transform.position.x - transform.position.x);
            Sfx.PlayAt("cat_purr", transform.position, 0.8f);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, "Rrr...", new Color32(0xff, 0xc8, 0x5a, 0xff));
            float t = 0, nextHeart = 0;
            Play(Anim.Sit);
            while (t < 1.6f)
            {
                sr.sprite = art.sit[1];
                if (t >= nextHeart) { nextHeart = t + 0.45f; Heart(); }
                t += Time.deltaTime;
                yield return null;
            }
            Sfx.PlayAt("cat_meow", transform.position, 0.7f);
            busy = false;
            after?.Invoke();
        }

        protected void Heart()
        {
            var go = new GameObject("heart");
            go.transform.position = (Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 1f);
            var h = go.AddComponent<SpriteRenderer>(); h.sprite = CatArt.Heart(); h.sortingOrder = 130;
            go.AddComponent<FloatAway>();
        }

        public static string CoatLabel(int coat) => CatArt.CoatNames[Mathf.Abs(coat) % CatArt.Coats];
    }
}
