using UnityEngine;

namespace WoodsGame
{
    /// <summary>Your cat (v1.1.0). It trots after you and sits at your feet; stand still long enough and it curls up to sleep.
    /// When a monster comes near you it bristles ("¡Fsss!"), runs at it and scratches - quick claw swipes that grow with your
    /// level. Monsters do not bother with it. Talk to it (E) to stroke it, tell it to wait or follow, or change cats.</summary>
    public class PetCat : CatBase
    {
        public int index;
        public string catName = "Michi";
        EnemyController _target;
        float _nextLook, _nextSwipe, _swipeAt, _stillFor, _nextMeow;
        bool _swiping, _swipeHit;
        Vector2 _lastHero;
        float _side = 0.9f;
        int _combo;

        public static PetCat Current { get; private set; }

        public static PetCat Spawn(int index, Vector2 at)
        {
            var c = Cats.Get(index);
            var go = new GameObject("PetCat_" + c.name);
            go.transform.position = at;
            var cat = go.AddComponent<PetCat>();
            cat.index = index; cat.catName = c.name;
            cat.Build(c.coat, true);
            return cat;
        }

        protected override void OnEnable() { base.OnEnable(); Current = this; }
        protected override void OnDisable() { base.OnDisable(); if (Current == this) Current = null; }

        public override bool CanInteract => !busy && _target == null;
        public override float NearBias => 1.5f;

        public static int Damage(PlayerState s) => Mathf.Clamp(1 + (s != null ? s.level : 1) / 4, 1, 8);

        protected override void Update()
        {
            base.Update();
            if (GameManager.Paused || sr == null) return;
            var p = PlayerController.Current;
            var s = GameManager.State;
            if (p == null || s == null) { Animate(); return; }
            Vector2 hero = p.transform.position, me = transform.position;
            float dHero = Vector2.Distance(me, hero);
            bool waits = s.catWaits;

            // far behind (a door, a jump, a teleport): it catches up at once
            if (!waits && dHero > 16f) { transform.position = hero + new Vector2(-_side, -0.3f); Fx.Spawn(FxKind.Poof, transform.position); return; }

            if (busy) { Animate(); return; }
            if (_swiping) { Swipe(); Animate(); return; }

            // a monster near you: go for it
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.25f;
                if (_target != null && (_target.health.IsDead || _target.ally || Vector2.Distance(_target.transform.position, hero) > 9f)) _target = null;
                if (_target == null && !p.health.IsDead)
                {
                    float best = 6.5f;
                    foreach (var e in EnemyController.Active)
                    {
                        if (e == null || e.ally || e.health.IsDead) continue;
                        float dh = Vector2.Distance(e.transform.position, hero);
                        if (dh > 6.5f || Vector2.Distance(e.transform.position, me) > (waits ? 4f : 10f)) continue;
                        if (dh < best) { best = dh; _target = e; }
                    }
                    if (_target != null)
                    {
                        UIRoot.Popup(me + Vector2.up * 1.1f, "¡Fsss!", new Color(1f, 0.6f, 0.5f));
                        if (Time.time > _nextMeow) { _nextMeow = Time.time + 6f; Sfx.PlayAt("cat_meow", me, 0.7f); }
                    }
                }
            }

            if (_target != null)
            {
                Vector2 t = _target.transform.position;
                Vector2 spot = t + new Vector2(me.x < t.x ? -0.75f : 0.75f, -0.05f);
                if (Vector2.Distance(me, spot) > 0.25f)
                {
                    Step(spot, 5.6f);
                    Play(Anim.Run);
                }
                else
                {
                    FaceTo(t.x - me.x);
                    if (Time.time >= _nextSwipe) { _swiping = true; _swipeHit = false; _swipeAt = Time.time; Play(Anim.Scratch); Sfx.PlayAt("swing_light", me, 0.35f); }
                    else Play(Anim.Idle);
                }
                Animate();
                return;
            }

            if (waits)
            {
                // sits where you left it, dozes off after a while
                _stillFor += Time.deltaTime;
                Play(_stillFor > 10f ? Anim.Sleep : Anim.Sit);
                Animate();
                return;
            }

            // following: trots after you and sits at your feet; you stand still a long time and it curls up to sleep
            bool heroMoved = (hero - _lastHero).sqrMagnitude > 0.0004f;
            _lastHero = hero;
            _stillFor = heroMoved ? 0 : _stillFor + Time.deltaTime;
            if (heroMoved && Mathf.Abs(p.transform.position.x - me.x) > 0.2f && Random.value < 0.01f) _side = -_side;
            Vector2 want = hero + new Vector2(_side, -0.35f);
            float dWant = Vector2.Distance(me, want);
            if (dWant > 3.2f) { Step(want, 6f); Play(Anim.Run); }
            else if (dWant > 0.7f) { Step(want, 2.8f); Play(Anim.Walk); }
            else
            {
                vel = Vector2.zero;
                FaceTo(hero.x - me.x);
                Play(_stillFor > 14f ? Anim.Sleep : _stillFor > 3f ? Anim.Sit : Anim.Idle);
            }
            Animate();
        }

        void Swipe()
        {
            float t = Time.time - _swipeAt;
            if (!_swipeHit && t >= 0.1f)
            {
                _swipeHit = true;
                if (_target != null && !_target.health.IsDead && Vector2.Distance(_target.transform.position, transform.position) < 1.4f)
                {
                    var s = GameManager.State;
                    _combo++;
                    bool flurry = _combo % 4 == 0;                // every fourth swipe: a two-pawed flurry
                    int dmg = Damage(s) * (flurry ? 2 : 1);
                    Vector2 dir = ((Vector2)_target.transform.position - (Vector2)transform.position).normalized;
                    if (_target.health.Damage(new DamageInfo { amount = dmg, direction = dir, knockback = flurry ? 3.5f : 1.5f, source = Team.Player, crit = flurry, attacker = transform, proc = true }))
                    {
                        Fx.Spawn(FxKind.Sparkle, _target.Body);
                        var c = Cats.Get(index); c.scratches++; Cats.Put(index, c);
                    }
                }
            }
            if (t >= 0.32f) { _swiping = false; _nextSwipe = Time.time + 0.75f; Play(Anim.Idle); }
        }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            var c = Cats.Get(index);
            string text = $"Tu gato {CoatLabel(c.coat)}. Ha dado {c.scratches} zarpazos a los monstruos.";
            var opts = new System.Collections.Generic.List<string> { "Acariciar", s.catWaits ? "Sígueme" : "Espera aquí" };
            var acts = new System.Collections.Generic.List<System.Action>
            {
                () => { WorldUI.CloseAll(); StartCoroutine(Stroke(p)); },
                () =>
                {
                    s.catWaits = !s.catWaits; _stillFor = 0;
                    UIRoot.Toast(s.catWaits ? catName.ToUpperInvariant() + " TE ESPERA AQUÍ" : catName.ToUpperInvariant() + " VUELVE A SEGUIRTE", 1.6f);
                    WorldUI.CloseAll();
                },
            };
            if (Cats.Count > 1) { opts.Add("Cambiar de gato"); acts.Add(() => PickCat(transform.position)); }
            opts.Add("Volver"); acts.Add(WorldUI.CloseAll);
            WorldUI.Choice(catName, text, opts.ToArray(), acts.ToArray(), art.sit[0]);
        }

        /// <summary>Which of your cats walks with you (the others wait at home).</summary>
        public static void PickCat(Vector2 at)
        {
            var s = GameManager.State;
            var opts = new System.Collections.Generic.List<string>();
            var acts = new System.Collections.Generic.List<System.Action>();
            for (int i = 0; i < s.cats.Count; i++)
            {
                int k = i; var c = Cats.Get(i);
                opts.Add((i == s.activeCat ? "· " : "") + c.name + " (" + CoatLabel(c.coat) + ")");
                acts.Add(() =>
                {
                    WorldUI.CloseAll();
                    if (k == s.activeCat) return;
                    s.activeCat = k; s.catWaits = false;
                    if (Current != null) { Fx.Spawn(FxKind.Poof, Current.transform.position); Destroy(Current.gameObject); }
                    Spawn(k, at);
                    UIRoot.Toast(Cats.Get(k).name.ToUpperInvariant() + " TE ACOMPAÑA", 1.6f);
                });
            }
            opts.Add("Volver"); acts.Add(WorldUI.CloseAll);
            WorldUI.Choice("Tus gatos", "¿Quién te acompaña? Los demás te esperan en casa.", opts.ToArray(), acts.ToArray());
        }
    }
}
