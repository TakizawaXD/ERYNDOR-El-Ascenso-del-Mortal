using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Things the map does not mark (2026-12-25). Eighteen places off the roads; some only show in the fog, the rain, the
    /// night or their season. Nobody points at them: a rumour, a track, or your own feet. And some rooms hide something too.</summary>
    public class HiddenPlaces : MonoBehaviour
    {
        class Kind { public string name, art, clue, found, when; public Func<bool> open; public int coins; public string mat; public int n; public Color glow; }
        static bool Night => DayNight.IsNight;
        static WeatherSystem.Sky Sky => WeatherSystem.Current != null ? WeatherSystem.Current.Weather : WeatherSystem.Sky.Clear;
        static readonly Kind[] Kinds =
        {
            new Kind { name = "Altar olvidado", art = "Living/altar_anim_28x34", clue = "Un altar sin nombre", found = "Alguien dejó flores aquí hace cien años. No se han secado.", when = "", open = () => true, coins = 30, mat = "flor_luna", n = 2, glow = new Color(0.7f, 0.85f, 1f) },
            new Kind { name = "Altar de la niebla", art = "Living/altar_anim_28x34", clue = "Una piedra que solo se ve con niebla", found = "La niebla se aparta de la piedra. Aquí rezaban los que se perdían.", when = "con niebla", open = () => Sky == WeatherSystem.Sky.Fog, coins = 60, mat = "ectoplasma", n = 3, glow = new Color(0.8f, 0.9f, 1f) },
            new Kind { name = "Piedra que canta", art = "Living/altar_anim_28x34", clue = "Una piedra que suena cuando llueve", found = "Cada gota da una nota. Es una nana.", when = "con lluvia", open = () => WeatherSystem.Current != null && WeatherSystem.Current.Raining, coins = 50, mat = "cristal", n = 2, glow = new Color(0.5f, 0.75f, 1f) },
            new Kind { name = "Faroles sin dueño", art = "Living/farolillo_anim_8x16", clue = "Una luz que se enciende sola", found = "Una fila de faroles encendidos y ni una huella. Uno lleva tu nombre.", when = "de noche", open = () => Night, coins = 45, mat = "aceite", n = 3, glow = new Color(1f, 0.75f, 0.4f) },
            new Kind { name = "Carro perdido", art = "Living/carro_roto", clue = "Un carro que nunca llegó", found = "La lona está podrida, pero el cerrojo aguantó todos estos inviernos.", when = "", open = () => true, coins = 55, mat = "tela", n = 4, glow = new Color(1f, 0.85f, 0.5f) },
            new Kind { name = "Hoguera fría", art = "Living/cenizas", clue = "Un campamento que se abandonó con prisa", found = "Dejaron la cena a medias y un diario: «Si lees esto, no sigas las luces».", when = "", open = () => true, coins = 25, mat = "racion", n = 1, glow = new Color(1f, 0.6f, 0.35f) },
            new Kind { name = "Tesoro de contrabandista", art = "Living/tesoro", clue = "Una equis que solo se ve sin nieve ni hojas", found = "Monedas de tres reinos distintos. El que las enterró no volvió por ninguna.", when = "en verano", open = () => Seasons.Current == Season.Summer, coins = 110, mat = "plata", n = 2, glow = new Color(1f, 0.85f, 0.4f) },
            new Kind { name = "Ofrenda de invierno", art = "Living/cofre", clue = "Una caja que los del norte dejan en la nieve", found = "«Para quien pase frío.» No hay firma. Nunca la hay.", when = "en invierno", open = () => Seasons.Current == Season.Winter, coins = 60, mat = "racion", n = 2, glow = new Color(0.7f, 0.9f, 1f) },
            new Kind { name = "Árbol de los deseos", art = "Living/banderines_anim_64x32", clue = "Cintas atadas donde nadie vive", found = "Cada cinta es un deseo. Lees uno: «Que alguien encuentre esto».", when = "en primavera", open = () => Seasons.Current == Season.Spring, coins = 40, mat = "flor_cerezo", n = 3, glow = new Color(1f, 0.7f, 0.85f) },
        };
        class Place { public string id; public Kind k; public Vector2 at; public string town; public GameObject go; }
        static readonly List<Place> _all = new List<Place>(); static WorldInfo _of; static int _seed;
        public static int Total => Kinds.Length * 2;
        public static int Found => WorldSim.Life == null ? 0 : WorldSim.Life.finds.Count;

        static bool Ready()
        {
            var wi = WorldInfo.Current; if (wi == null || !WorldSim.Awake_ || Roads.Count == 0) return false; if (_of == wi && _seed == WorldEvents.Seed) return true;
            foreach (var p in _all) if (p.go != null) Destroy(p.go); _all.Clear(); _of = wi; _seed = WorldEvents.Seed; var rng = new System.Random(_seed * 31 + 7);
            for (int i = 0; i < Total; i++)
            {
                var t = WorldSim.Towns[(i * 7 + _seed % 10 + 10) % WorldSim.Towns.Length]; Vector2 at = Vector2.zero;
                for (int k = 0; k < 6 && at == Vector2.zero; k++) { at = Roads.Around(t, 34f, 110f, () => (float)rng.NextDouble()); if (at != Vector2.zero) { Vector2 off = at + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 30f; if (Roads.Clear(wi, off) && !Roads.Paved(off)) at = off; } }
                if (at != Vector2.zero) _all.Add(new Place { id = "s" + i, k = Kinds[i % Kinds.Length], at = at, town = t.id });
            }
            return true;
        }
        static bool Known(string id) { foreach (var f in WorldSim.Life.finds) if (f.StartsWith(id + "|")) return true; return false; }

        float _next;
        void Update()
        {
            if (Time.time < _next || GameManager.Paused || !Ready()) return; _next = Time.time + 1f; Vector2 me = PlayerController.Current.transform.position; bool outside = WorldSim.Outside;
            foreach (var p in _all)
            {
                bool near = outside && (p.at - me).sqrMagnitude < 26f * 26f && !Known(p.id) && p.k.open();
                if (near && p.go == null) Show(p); else if (!near && p.go != null && !Walker.OnScreen(p.at)) { Destroy(p.go); p.go = null; }
                if (p.go != null && UnityEngine.Random.value < 0.6f) Motes.One(p.at + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), 0.3f), new Vector2(0, 0.5f), p.k.glow, 1.4f, 1f);
            }
        }
        static void Show(Place p)
        {
            p.go = new GameObject("Hidden_" + p.k.name); p.go.transform.position = p.at; var sr = Props.Put(p.go.transform, p.k.art, p.at); if (sr == null) return;
            LightGlow.Attach(p.go.transform, new Vector2(0, 0.6f), 1.8f, p.k.glow, 0.45f); var q = p; Spot.Add(p.go, () => Take(q), 1.6f);
        }
        static void Take(Place p)
        {
            if (Known(p.id)) return; var s = GameManager.State; WorldSim.Life.finds.Add($"{p.id}|{p.k.name}|{s.day}|{p.town}"); int coins = p.k.coins + s.level * 4; s.coins += coins;
            Pickup.GrantOrDrop(p.k.mat, p.k.n, p.at); s.AddXpSafe(25 + s.level * 5); Fx.Spawn(FxKind.Sparkle, p.at + Vector2.up * 0.6f); Sfx.Play("victory", 0.5f);
            UIRoot.TitleCard(p.k.name.ToUpperInvariant(), $"LUGAR OCULTO {Found}/{Total} · +{coins} MONEDAS"); UIRoot.ShowDialog(p.k.found); Destroy(p.go); p.go = null; GameManager.AutoSave();
        }

        /// <summary>What a traveller says about the nearest one you have not found (null: nothing to tell).</summary>
        public static string Clue(Vector2 me)
        {
            if (!Ready()) return null; Place best = null; float bd = 300f * 300f;
            foreach (var p in _all) { float d = (p.at - me).sqrMagnitude; if (d < bd && !Known(p.id)) { bd = d; best = p; } }
            if (best == null) return null; Vector2 v = best.at - WorldSim.Get(best.town).Center; string dir = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? v.x > 0 ? "este" : "oeste" : v.y > 0 ? "norte" : "sur";
            return $"{best.k.clue}, al {dir} de {WorldSim.NameOf(best.town)}" + (best.k.when != "" ? $". Dicen que solo se encuentra {best.k.when}." : ". No está en ningún mapa.");
        }
        /// <summary>For tests: every place and its condition.</summary>
        public static IEnumerable<(string id, Vector2 at, bool open)> Places() { if (Ready()) foreach (var p in _all) yield return (p.id, p.at, p.k.open()); }

        // ------------------------------------------------------------ inside the houses
        static readonly string[] Papers =
        {
            "Una tabla suelta. Debajo, unas monedas y una nota: «Para la boda. No tocar. Esto va por ti, Aldo».", "Tras el ladrillo hay una bolsa y una lista de deudas. Todas están tachadas.",
            "Un hueco en la pared con un juguete de madera y unas monedas. Alguien creció y lo olvidó.", "Una carta sin enviar: «Vuelve cuando quieras. La puerta no tiene llave». Y unas monedas para el viaje.",
        };
        /// <summary>One room in four has a loose board: the same ones all through the game.</summary>
        public static void Nook(Interior r)
        {
            var s = GameManager.State; if (r == null || s == null) return; int h = (Mathf.RoundToInt(r.outside.x) * 73856093 ^ Mathf.RoundToInt(r.outside.y) * 19349663 ^ WorldEvents.Seed) & 0x7fffffff; string key = "hueco_" + h;
            if (h % 4 != 0 || s.Has(key)) return; Vector2 at = Vector2.zero; var rng = new System.Random(h);
            for (int i = 0; i < 30 && at == Vector2.zero; i++) { var q = new Vector2(Mathf.Lerp(r.bounds.xMin + 1f, r.bounds.xMax - 1f, (float)rng.NextDouble()), Mathf.Lerp(r.bounds.yMin + 1f, r.bounds.yMax - 2f, (float)rng.NextDouble())); if (Walker.Open(q) && (q - r.entry).sqrMagnitude > 4f && Walker.ClearWay(r.entry, q)) at = q; }
            if (at == Vector2.zero) return; var go = new GameObject("Nook"); go.transform.position = at; go.AddComponent<NookGlint>().room = r;
            Spot.Add(go, () => { if (s.Has(key)) return; s.Set(key); int c = 12 + h % 20 + s.level * 2; s.coins += c; Sfx.Play("coin", 0.7f); UIRoot.Toast($"+{c} MONEDAS", 1.8f); UIRoot.ShowDialog(Papers[h / 4 % Papers.Length]); Destroy(go); }, 0.9f);
        }
    }

    /// <summary>A glint on the floor of a room, only while you are in it.</summary>
    public class NookGlint : MonoBehaviour
    {
        public Interior room; float _t;
        void Update() { if (Interior.Current != room) { Destroy(gameObject); return; } if (Time.time < _t) return; _t = Time.time + 1.3f; Motes.One(transform.position, new Vector2(0, 0.3f), new Color(1f, 0.9f, 0.55f), 0.9f, 1f); }
    }
}
