using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The doctor of every town and city (v2.0), a herbalist beside a linen tent of drying herbs: tells you what you have, cures
    /// it, sells remedies and gives the errands that teach how to make them (Doctors).</summary>
    public class Doctor : Interactable
    {
        public static readonly List<Doctor> All = new List<Doctor>();
        public string town = "", who = "Médico"; Sprite[] _art; SpriteRenderer _sr; float _ph;
        static readonly string[] Names = { "Médica Inés", "Médico Baltasar", "Médica Oriana", "Médico Anselmo", "Médica Zaida", "Médico Teo", "Médica Leocadia", "Médico Iván", "Médica Mirta", "Médico Celso", "Médica Noa", "Médico Ubaldo" };
        protected override bool Cullable => true;

        /// <summary>One tent on free ground near the middle of every town.</summary>
        public static void PlaceAll(WorldInfo wi)
        {
            if (All.Count > 0) return;
            var root = new GameObject("Doctors").transform; int k = 0; Physics2D.SyncTransforms();
            foreach (var t in MapDB.Places)
            {
                if (t.kind != "town") continue;
                bool put = false;
                for (int i = 0; i < 260 && !put; i++)
                {
                    float a = i * 2.4f + 1.1f, r = 4f + i * 0.08f; Vector2 at = t.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!Clear(wi, at, i < 200)) continue;
                    put = true; Spawn(root, at, t.id, k);
                }
                if (!put) Debug.LogWarning("[Doctor] no room in " + t.id);
                k++;
            }
        }

        static bool Clear(WorldInfo wi, Vector2 at, bool roomy)
        {
            for (float x = -2f; x <= 2.6f; x += 0.75f) for (float y = -1.2f; y <= 1.3f; y += 0.8f) { var q = at + new Vector2(x, y); if (!wi.Walkable(q) || Fishing.Water(q)) return false; }
            return Physics2D.OverlapBox(at + new Vector2(0.3f, 0.5f), roomy ? new Vector2(5.2f, 4f) : new Vector2(4.6f, 2.4f), 0) == null;
        }

        public static Doctor Spawn(Transform root, Vector2 at, string town, int k)
        {
            var tent = CastleKeeps.Put(root, HomeArt.One("consulta"), at, new Vector2(3.6f, 0.9f), 0.45f); tent.name = "Consulta_" + town;
            PetShop.Sign(tent.transform, "MÉDICO", new Color(0.6f, 1f, 0.7f), 3.9f); LightGlow.Attach(tent.transform, new Vector2(0, 1.2f), 2.4f, new Color(1f, 0.95f, 0.8f), 0.45f, false);
            var art = HomeArt.Frames("medico" + k % 4 + "_anim_32x32");
            var sr = CastleKeeps.Put(root, art != null && art.Length > 0 ? art[0] : null, at + new Vector2(1.5f, -0.75f), new Vector2(0.6f, 0.35f), 0.15f);
            var d = sr.gameObject.AddComponent<Doctor>(); d.name = "Doctor_" + town; d.town = town; d.who = Names[k % Names.Length]; d._art = art; d._sr = sr; d._ph = k; d.promptHeight = 1.9f;
            return d;
        }

        void Awake() => All.Add(this);
        void OnDestroy() => All.Remove(this);
        protected override void Update()
        {
            base.Update();
            if (_art == null || _art.Length == 0 || !_sr) return;
            _sr.sprite = _art[Mathf.FloorToInt(Time.time * 6f + _ph) % _art.Length];
            var p = PlayerController.Current; if (p) _sr.flipX = p.transform.position.x < transform.position.x - 0.3f;      // looks at who comes
        }

        public static Vector2? Nearest(string except = null)
        {
            var p = PlayerController.Current; if (p == null) return null; Doctor best = null; float bd = float.MaxValue;
            foreach (var d in All) { if (d == null || d.town == except) continue; float q = ((Vector2)d.transform.position - (Vector2)p.transform.position).sqrMagnitude; if (q < bd) { bd = q; best = d; } }
            return best != null ? (Vector2?)((Vector2)best.transform.position + Vector2.down) : null;
        }

        // ------------------------------------------------------------ the consultation
        static int Price(Illness.Def d) { var s = GameManager.State; return s.level < 6 ? 0 : (d.price + 2 * s.level) * (Illness.Bad(d.id) ? 2 : 1); }

        public override void Interact(PlayerController p) => Main();

        void Main()
        {
            var s = GameManager.State; var ill = Illness.List(); var o = new List<string>(); var a = new List<Action>(); string text;
            if (ill.Count == 0) text = "Lengua, pulso, ojos... Estás bien. Cosa rara en alguien que vive de recibir golpes.";
            else { var d = ill[0]; text = $"Lo que tienes es {d.fx.name.ToLowerInvariant()}{(Illness.Bad(d.id) ? ", y ya va a peor" : "")}. {d.symptoms}."; if (ill.Count > 1) text += $" Y además {ill[1].fx.name.ToLowerInvariant()}."; }
            foreach (var d in ill) { var dd = d; int c = Price(d); o.Add($"Cúrame: {d.fx.name.ToLowerInvariant()}" + (c > 0 ? $" ({c} monedas)" : " (gratis)")); a.Add(() => Cure(dd, c)); }
            if (s.hp < s.maxHP && s.healDay != s.day) { o.Add("Véndame las heridas (gratis, una vez al día)"); a.Add(() => { s.healDay = s.day; var p = PlayerController.Current; if (p) { p.Heal(s.maxHP); Fx.Spawn(FxKind.Heal, p.Body); } Sfx.Play("heal"); WorldUI.CloseAll(); }); }
            var j = Doctors.Now(s);
            if (j != null) { o.Add(!s.docOn ? "¿Puedo ayudarte en algo?" : Doctors.Ready(j, s, town) ? "Aquí tienes lo que pediste" : "Sobre tu encargo..."); a.Add(Errand); }
            else if (s.docDay != s.day) { o.Add("¿Hay algún paciente hoy?"); a.Add(Patient); }
            o.Add("Comprar remedios"); a.Add(Shop); o.Add("¿Qué enfermedades hay?"); a.Add(() => Book(0)); o.Add("Adiós"); a.Add(WorldUI.CloseAll);
            Say(text, o, a);
        }

        void Say(string text, List<string> o, List<Action> a) => WorldUI.Choice(who, text, o.ToArray(), a.ToArray(), HomeArt.Icon("jarabe"));

        void Cure(Illness.Def d, int cost)
        {
            var s = GameManager.State;
            if (s.coins < cost) { Sfx.Play("cancel", 0.6f); Say("No te alcanza. Ayúdame con un encargo y te enseño a prepararte el remedio tú mismo.", new List<string> { "Volver" }, new List<Action> { Main }); return; }
            s.coins -= cost; Illness.Cure(d.id); Sfx.Play("heal"); GameManager.AutoSave(false, true); WorldUI.CloseAll();
        }

        void Errand()
        {
            var s = GameManager.State; var j = Doctors.Now(s); string rec = CraftDB.Get(j.recipe).name.ToLowerInvariant();
            if (!s.docOn) { Say(j.ask + $"\n{Doctors.What(j, s)} Te enseñaré la receta: {rec}.", new List<string> { "Cuenta conmigo", "Ahora no" }, new List<Action> { () => { Doctors.Accept(town); UIRoot.Toast("ENCARGO: " + j.title, 2.2f); WorldUI.CloseAll(); }, Main }); return; }
            if (Doctors.Ready(j, s, town)) { Doctors.Finish(town); Say(j.done + $"\nAprendes a preparar: {rec}. Se fabrica en cualquier campamento.", new List<string> { "Gracias" }, new List<Action> { WorldUI.CloseAll }); return; }
            Say(Doctors.What(j, s) + " Aquí te espero.", new List<string> { "Volver" }, new List<Action> { Main });
        }

        void Patient()
        {
            var s = GameManager.State; var (item, n, pay) = Doctors.Patient(s); string what = CraftDB.Get(item).name.ToLowerInvariant();
            Say($"Hay alguien en la camilla y me he quedado sin nada. Necesito {n} de {what}. Llevas {s.InBag(item)}. Pago: {pay} monedas.", new List<string> { s.InBag(item) >= n ? "Aquí lo tienes" : "Lo prepararé", "Volver" }, new List<Action>
            { () => { if (!s.Consume(item, n, false)) { WorldUI.CloseAll(); return; } s.docDay = s.day; s.coins += pay; s.AddXpSafe(20 + 6 * s.level); Sfx.Play("sell"); UIRoot.Toast($"PACIENTE A SALVO: +{pay} MONEDAS", 2.4f); GameManager.AutoSave(false, true); WorldUI.CloseAll(); }, Main });
        }

        static readonly string[] Stock = { "jarabe", "pomada", "carbon", "sales", "suero", "quinina", "balsamo" };
        void Shop()
        {
            var s = GameManager.State; var o = new List<string>(); var a = new List<Action>();
            foreach (var id in Stock) { var it = id; var m = CraftDB.Get(id); int c = m.price * 3; o.Add($"{m.name} · {c} monedas"); a.Add(() => { if (s.coins < c || s.Room(it) < 1) { Sfx.Play("cancel", 0.6f); UIRoot.Toast(s.coins < c ? "NO TIENES BASTANTES MONEDAS" : "NO TE CABE", 1.8f); return; } s.coins -= c; s.Give(it, 1); Sfx.Play("sell"); Shop(); }); }
            o.Add("Volver"); a.Add(Main);
            Say($"Hecho por mí sale caro. Hecho por ti, casi nada.\nTienes {s.coins} monedas.", o, a);
        }

        void Book(int i)
        {
            var d = Illness.All[i]; Say($"{d.fx.name}. {d.symptoms}.\nCausa: {d.cause.ToLowerInvariant()}. Remedio: {CraftDB.Get(d.remedy).name.ToLowerInvariant()}.", new List<string> { "Siguiente", "Volver" }, new List<Action> { () => Book((i + 1) % Illness.All.Length), Main });
        }
    }
}
