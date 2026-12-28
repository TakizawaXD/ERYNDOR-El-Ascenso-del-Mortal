using UnityEngine;

namespace WoodsGame
{
    /// <summary>A stray cat in a town (v1.1.0). It wanders the streets, naps in the sun and sits to watch you when you come
    /// close. Offer it meat a couple of times (cooked meat wins it over at once) and it becomes yours: it gets a collar and
    /// follows you, scratching the monsters that come for you. Each town has its own strays; a tamed one does not come back.</summary>
    public class StrayCat : CatBase
    {
        public string id;
        Vector2 _home, _target;
        float _nextThink, _napUntil;
        int Trust { get { var s = GameManager.State; if (s == null) return 0; for (int i = 3; i > 0; i--) if (s.Has(Key(i))) return i; return 0; } }
        string Key(int n) => "cat_trust_" + id + "_" + n;

        public static StrayCat Spawn(string id, int coat, Vector2 at)
        {
            var go = new GameObject("StrayCat_" + id);
            go.transform.position = at;
            var c = go.AddComponent<StrayCat>();
            c.id = id; c._home = c._target = at;
            c.Build(coat, false);
            c._nextThink = Time.time + Random.Range(0.5f, 2f);
            return c;
        }

        public override bool CanInteract => !busy;

        protected override void Update()
        {
            base.Update();
            if (GameManager.Paused || sr == null) return;
            if (busy) { Animate(); return; }
            var p = PlayerController.Current;
            Vector2 me = transform.position;
            float dHero = p ? Vector2.Distance(me, p.transform.position) : 99f;
            if (dHero > 30f) { Animate(); return; }

            if (p && dHero < 2.6f)
            {
                // it stops and watches you
                vel = Vector2.zero;
                FaceTo(p.transform.position.x - me.x);
                Play(Anim.Sit);
                Animate();
                return;
            }
            if (Time.time < _napUntil) { Play(Anim.Sleep); Animate(); return; }
            if (Time.time >= _nextThink)
            {
                _nextThink = Time.time + Random.Range(2.5f, 6f);
                float r = Random.value;
                if (r < 0.2f) _napUntil = Time.time + Random.Range(6f, 14f);
                _target = r < 0.5f ? me : _home + Random.insideUnitCircle * 3.5f;
            }
            if (Vector2.Distance(me, _target) > 0.15f) { Step(_target, 1.3f); Play(Anim.Walk); }
            else Play(vel.sqrMagnitude < 0.01f && Random.value < 0.002f ? Anim.Sit : anim == Anim.Walk ? Anim.Idle : anim);
            Animate();
        }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            int trust = Trust;
            string coatName = CoatLabel(coat);
            string text = trust == 0 ? $"Un gato callejero {coatName}. Te mira con desconfianza... quizá con algo de comer."
                        : $"El gato {coatName} te reconoce y ronronea. Parece que confía un poco más en ti.";
            if (Cats.Count >= Cats.Max) text += $"\n(Ya tienes {Cats.Max} gatos.)";
            bool food = Cats.HasFood(s);
            var opts = new System.Collections.Generic.List<string>();
            var acts = new System.Collections.Generic.List<System.Action>();
            if (Cats.Count < Cats.Max)
            {
                opts.Add(food ? "Darle carne" : "Darle carne (no llevas)");
                acts.Add(() => { WorldUI.CloseAll(); if (food) Feed(p); else UIRoot.Toast("NO LLEVAS CARNE · CAZA UN JABALÍ O COMPRA EN EL PUEBLO", 2.2f); });
            }
            opts.Add("Acariciar"); acts.Add(() => { WorldUI.CloseAll(); StartCoroutine(Stroke(p)); });
            opts.Add("Dejarlo"); acts.Add(WorldUI.CloseAll);
            WorldUI.Choice("Gato callejero", text, opts.ToArray(), acts.ToArray(), art.sit[0]);
        }

        void Feed(PlayerController p)
        {
            var s = GameManager.State;
            string ate = Cats.EatFood(s);
            if (ate == null) return;
            int trust = Trust + (ate == Cats.Cooked ? 2 : 1);
            for (int i = 1; i <= Mathf.Min(trust, 3); i++) s.Set(Key(i));
            StartCoroutine(Stroke(p, () =>
            {
                if (trust < 2) { UIRoot.Toast("SE LO COME TODO... Y TE MIRA. VUELVE A DARLE DE COMER", 2.2f); return; }
                Tame();
            }));
        }

        void Tame()
        {
            var s = GameManager.State;
            s.Set(Cats.TamedFlag + id);
            int k = Cats.Add(coat);
            var c = Cats.Get(k);
            bool hadOne = s.activeCat >= 0 && PetCat.Current != null;
            if (hadOne) { Fx.Spawn(FxKind.Poof, PetCat.Current.transform.position); Destroy(PetCat.Current.gameObject); }
            s.activeCat = k; s.catWaits = false;
            PetCat.Spawn(k, transform.position);
            Fx.Spawn(FxKind.Sparkle, (Vector2)transform.position + Vector2.up * 0.5f);
            Sfx.Play("confirm");
            UIRoot.TitleCard("¡NUEVO COMPAÑERO!", $"{c.name.ToUpperInvariant()} TE SIGUE · ARAÑA A LOS MONSTRUOS" + (hadOne ? " · CAMBIA DE GATO HABLANDO CON ÉL" : ""));
            Destroy(gameObject);
        }
    }
}
