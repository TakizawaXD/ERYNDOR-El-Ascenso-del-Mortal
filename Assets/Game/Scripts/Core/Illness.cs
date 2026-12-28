using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Illnesses (v2.0). Unlike the statuses of a fight (StatusFx) they stay with you for days, get worse after the first
    /// one and never kill: they make you slower, weaker or easier to hurt until you take the right remedy, see a doctor or
    /// let three days pass. They come from the cold, the sun, swamps, bites, dirty wounds and raw food. Saved in
    /// PlayerState.ill as "id|minute".</summary>
    public class Illness : MonoBehaviour
    {
        public class Def { public StatusDef fx; public string id, remedy, symptoms, cause; public int price; }

        static Def D(string id, string name, Color c, int glyph, string remedy, int price, string symptoms, string cause, float speed = 1, float heal = 1, float regen = 1, float damage = 1, int armor = 0, float dark = 0) =>
            new Def { id = id, remedy = remedy, price = price, symptoms = symptoms, cause = cause, fx = new StatusDef { id = id, name = name, color = c, glyph = glyph, dmg = 0, speed = speed, heal = heal, regen = regen, damage = damage, armor = armor, dark = dark } };

        public static readonly Def[] All =
        {
            D("gripe", "Gripe", new Color(0.6f, 0.85f, 1f), 7, "jarabe", 25, "Te cansas antes y estornudas", "El frío y la lluvia, sobre todo en invierno", regen: 0.7f, speed: 0.95f),
            D("alergia", "Alergia", new Color(1f, 0.65f, 0.8f), 10, "jarabe", 20, "Te lloran los ojos y te falta el aire", "Coger plantas en primavera", regen: 0.8f, dark: 0.15f),
            D("insolacion", "Insolación", new Color(1f, 0.7f, 0.25f), 11, "sales", 25, "Mareo: caminas despacio", "El mediodía de verano y los desiertos", speed: 0.88f, regen: 0.85f),
            D("pantano", "Fiebre del pantano", new Color(0.6f, 0.8f, 0.3f), 4, "quinina", 40, "Fiebre: tus golpes pierden fuerza", "Los pantanos y sus aguas", damage: 0.85f, regen: 0.85f),
            D("rabia", "Rabia", new Color(0.9f, 0.3f, 0.3f), 9, "suero", 50, "Pegas más fuerte, pero las curas apenas te sirven", "Mordiscos de lobos, ratas y murciélagos", heal: 0.5f, damage: 1.06f),
            D("infeccion", "Herida infectada", new Color(0.75f, 0.5f, 0.35f), 6, "pomada", 30, "Las curas te sirven menos", "Que te hieran cuando te queda poca vida", heal: 0.7f, damage: 0.95f),
            D("intoxicacion", "Intoxicación", new Color(0.55f, 0.9f, 0.35f), 5, "carbon", 25, "El estómago revuelto: menos aguante y armadura floja", "Comida cruda y criaturas tóxicas", regen: 0.75f, armor: 1),
            D("mal_ceniza", "Mal de ceniza", new Color(0.7f, 0.65f, 0.7f), 13, "balsamo", 45, "Te arden los pulmones: más lento y más débil", "Respirar mucho rato en tierras quemadas", speed: 0.93f, damage: 0.9f),
        };
        public const string Panacea = "panacea";
        public const float Worse = 1440f, Passes = 4320f, Immune = 2880f;       // game minutes

        public static Def Get(string id) { foreach (var d in All) if (d.id == id) return d; return null; }
        static PlayerState S => GameManager.State;
        static float Now => Homestead.Now;

        // what you have now, read from the save only when it changes
        static readonly List<(Def d, float since)> _now = new List<(Def, float)>(); static List<string> _of; static int _n = -1;
        static List<(Def d, float since)> Mine
        {
            get
            {
                var l = S?.ill; if (l == null) { _now.Clear(); _of = null; return _now; }
                if (_of == l && _n == l.Count) return _now;
                _of = l; _n = l.Count; _now.Clear();
                foreach (var x in l) { var a = x.Split('|'); var d = Get(a[0]); if (d != null) _now.Add((d, a.Length > 1 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var t) ? t : Now)); }
                return _now;
            }
        }
        public static bool Any => Mine.Count > 0;
        public static List<Def> List() { var l = new List<Def>(); foreach (var x in Mine) l.Add(x.d); return l; }
        public static bool Has(string id) { foreach (var x in Mine) if (x.d.id == id) return true; return false; }
        public static bool Bad(string id) { foreach (var x in Mine) if (x.d.id == id) return Now - x.since > Worse; return false; }

        // ---------------------------------------------------------------- what they do (StatusFx multiplies these in)
        public static float Mul(System.Func<StatusDef, float> f)
        {
            float m = 1f; var l = Mine;
            for (int i = 0; i < l.Count; i++) { float k = f(l[i].d.fx); m *= k < 1f && Now - l[i].since > Worse ? 1f - (1f - k) * 1.5f : k; }
            return m;
        }
        public static int Armor { get { int a = 0; foreach (var x in Mine) a += x.d.fx.armor; return a; } }
        public static float Dark { get { float a = 0; foreach (var x in Mine) a = Mathf.Max(a, x.d.fx.dark); return a; } }
        public static void Show(List<(StatusDef def, float left, float total)> to) { foreach (var x in Mine) to.Add((x.d.fx, Mathf.Max(3f, Passes - (Now - x.since)), Passes)); }

        // ---------------------------------------------------------------- falling ill and getting well
        public static bool Catch(string id, bool sure = false)
        {
            var d = Get(id); if (d == null || S == null || Has(id)) return false;
            if (!sure)
            {
                if (S.level < 3 || Mine.Count >= (S.level < 20 ? 1 : 2) || Coop.Online && Beyond.Inside) return false;
                foreach (var x in S.immune) { var a = x.Split('|'); if (a[0] == id && a.Length > 1 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var t) && Now < t) return false; }
                if (Random.value < S.StatusResist) return false;                         // Voluntad
            }
            S.ill.Add(id + "|" + Now.ToString("0", CultureInfo.InvariantCulture)); _n = -1;
            Sfx.Play("cancel", 0.6f); UIRoot.TitleCard("ENFERMEDAD: " + d.fx.name.ToUpperInvariant(), d.symptoms.ToUpperInvariant() + ". BUSCA UN MÉDICO O TOMA " + CraftDB.Get(d.remedy).name.ToUpperInvariant());
            return true;
        }

        public static void Cure(string id, bool quiet = false)
        {
            if (S == null || S.ill.RemoveAll(x => x.Split('|')[0] == id) == 0) return; _n = -1;
            S.immune.RemoveAll(x => x.Split('|')[0] == id); S.immune.Add(id + "|" + (Now + Immune).ToString("0", CultureInfo.InvariantCulture));
            if (quiet) return;
            var p = PlayerController.Current; if (p) Fx.Spawn(FxKind.Heal, p.Body);
            UIRoot.Toast("CURADO: " + Get(id).fx.name.ToUpperInvariant(), 2.2f);
        }
        public static void CureAll() { foreach (var d in List()) Cure(d.id); }

        public static bool IsRemedy(string item) { if (item == Panacea) return true; foreach (var d in All) if (d.remedy == item) return true; return false; }
        public static bool Helps(string item) { foreach (var x in Mine) if (item == Panacea || x.d.remedy == item) return true; return false; }
        public static void Take(string item) { if (IsRemedy(item)) foreach (var d in List()) if (item == Panacea || d.remedy == item) Cure(d.id); }

        /// <summary>Raw food now and then sits badly.</summary>
        public static void Ate(string id) { if ((id == "bayas" || id == "tomate" || id == "zanahoria" || id == "maiz" || id == "manzana") && Random.value < 0.03f) Catch("intoxicacion"); }
        public static void Picked() { if (Seasons.Current == Season.Spring && Random.value < 0.05f) Catch("alergia"); }

        /// <summary>After a blow: bites, venom and dirty wounds.</summary>
        public static void FromHit(Health hero, DamageInfo d)
        {
            if (d.source != Team.Enemy || d.dot || d.attacker == null) return;
            var e = d.attacker.GetComponentInParent<EnemyController>(); string t = e != null ? e.typeId ?? "" : "";
            if ((t.Contains("Wolf") || t.Contains("Bat") || t.Contains("Rat")) && Random.value < 0.025f) Catch("rabia");
            else if ((t.Contains("Slime") || t.Contains("Toxic")) && Random.value < 0.02f) Catch("intoxicacion");
            else if (!d.ranged && hero.hp < hero.maxHP * 0.3f && Random.value < 0.05f) Catch("infeccion");
        }

        // ---------------------------------------------------------------- the air, the sun and the swamps
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<Illness>() == null) { var go = new GameObject("Illness"); DontDestroyOnLoad(go); go.AddComponent<Illness>(); } }

        float _next, _sneeze; readonly HashSet<string> _told = new HashSet<string>(); PlayerState _for;

        void Update()
        {
            var p = PlayerController.Current; if (p == null || S == null || LevelInfo.Current == null || GameManager.Paused || WorldUI.PanelOpen || p.health.IsDead) return;
            if (_for != S) { _for = S; _told.Clear(); _next = Time.time + 30f; }
            var l = Mine;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var (d, since) = l[i]; float age = Now - since;
                if (age > Passes) { Cure(d.id, true); UIRoot.Toast("SE TE HA PASADO: " + d.fx.name.ToUpperInvariant(), 2.4f); break; }
                if (age > Worse) { if (_told.Add(d.id)) UIRoot.Toast(d.fx.name.ToUpperInvariant() + " VA A PEOR", 2.4f); } else _told.Remove(d.id);
            }
            if (Time.time > _sneeze && (Has("gripe") || Has("alergia"))) { if (_sneeze > 0) { p.DrainStamina(8f); UIRoot.Popup(p.Body + Vector2.up * 0.8f, "¡ACHÍS!", new Color(0.7f, 0.9f, 1f)); } _sneeze = Time.time + Random.Range(18f, 40f); }
            if (Time.time < _next) return;
            _next = Time.time + 20f; Air(p);
        }

        static void Air(PlayerController p)
        {
            var wi = WorldInfo.Current; if (wi == null || Interior.Current != null || Beyond.Inside || BuildMode.Sheltered(p.transform.position)) return;
            char r = wi.RegionAt(p.transform.position); var w = WeatherSystem.Current; bool under = WorldInfo.PlayerUnderground, wet = !under && w != null && w.Raining && w.Kind == WeatherSystem.Precip.Rain; var s = Seasons.Current; int h = DayNight.Hour;
            bool Chance(float c) => Random.value < c;
            if (Survival.InCold && Survival.Warmth < 45f && Chance(s == Season.Winter ? 0.06f : 0.035f) || wet && Chance(s == Season.Autumn ? 0.025f : 0.012f)) Catch("gripe");
            else if (!under && !wet && h >= 11 && h < 17 && (Desert(r) ? Chance(s == Season.Summer ? 0.035f : 0.015f) : s == Season.Summer && !Survival.ColdRegion(r) && Chance(0.008f))) Catch("insolacion");
            else if (Swamp(r) && Chance(0.02f)) Catch("pantano");
            else if (Burnt(r) && Chance(0.02f)) Catch("mal_ceniza");
        }
        static bool Swamp(char r) => r == 'V' || r == 'W' || r == '+';
        static bool Desert(char r) => r == 'f' || r == ')' || r == '8' || r == 'R' || r == '>';
        static bool Burnt(char r) => r == 'g' || r == '&' || r == '@';
    }
}
