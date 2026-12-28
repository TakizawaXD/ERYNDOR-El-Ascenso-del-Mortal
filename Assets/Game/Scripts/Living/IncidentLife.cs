using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Draws the incidents of WorldSim when the hero comes near, and lets the hero change how they end (2026-12-25).
    /// Whatever is ignored, WorldSim settles on its own.</summary>
    public class IncidentLife : MonoBehaviour
    {
        class Stage { public IncidentState i; public GameObject root; public readonly List<EnemyController> foes = new List<EnemyController>(); public readonly List<Walker> folk = new List<Walker>(); public bool fought; public Beast beast; public float reinforce; }
        readonly List<Stage> _on = new List<Stage>(); float _next; WorldLife _life;
        public static IncidentLife I { get; private set; }
        /// <summary>No foes while the tests ask for a quiet world.</summary>
        public static bool Force; static bool Foes => SpawnDirector.Enabled || Force;
        public int Shown => _on.Count; public static Walker Merc { get; private set; }

        void Awake() { I = this; WorldSim.Ended += i => { var s = _on.Find(x => x.i == i); if (s != null) Close(s, true); }; }

        public static string Hint(IncidentState i)
        {
            string t = WorldSim.NameOf(i.town);
            switch (i.kind)
            {
                case "caravana": return $"Han asaltado una caravana que iba a {t}. Si alguien se da prisa, aún salva la carga.";
                case "campamento": return $"{Factions.Name(i.faction)} tienen un campamento cerca de {t}. Están contando espadas.";
                case "asedio": return $"¡{t} está bajo ataque! Cualquier brazo vale.";
                case "perdido": return $"{i.other} salió de {t} y no ha vuelto.";
                case "aventurero": return $"El gremio busca a {i.other}. Se le vio por última vez cerca de {t}.";
                case "animal": return $"Una {i.other} de {t} anda suelta por el campo.";
                case "fiera": return $"Hay una fiera cerca de {t} que ya no teme a los perros.";
                case "mercader": return $"Un mercader errante ha acampado cerca de {t}. Trae cosas que no se ven aquí.";
                case "mercenarios": return $"Unos mercenarios acampan cerca de {t}. Buscan quien les pague.";
                case "enfermo": return $"En {t} hay fiebre y faltan hierbas curativas.";
            }
            return "Algo pasa cerca de " + t + ".";
        }
        public static string Title(IncidentState i) => i.kind == "caravana" ? "Caravana asaltada" : i.kind == "campamento" ? "Campamento enemigo" : i.kind == "asedio" ? "Pueblo bajo ataque" : i.kind == "perdido" ? "Viajero perdido" : i.kind == "aventurero" ? "Aventurero desaparecido"
            : i.kind == "animal" ? "Animal escapado" : i.kind == "fiera" ? "La fiera" : i.kind == "mercader" ? "Mercader errante" : i.kind == "mercenarios" ? "Mercenarios" : "Fiebre en el pueblo";

        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.5f;
            if (!WorldSim.Awake_) { foreach (var s in _on.ToArray()) Close(s, false); if (Merc != null) { Merc.Return(); Merc = null; } return; }
            if (GameManager.Paused) return; var l = WorldSim.Life;
            if (l != _life) { _life = l; foreach (var s in _on.ToArray()) Close(s, false); if (Merc != null) { Merc.Return(); Merc = null; } }
            Hired(l); if (!WorldSim.Outside) return;
            Vector2 hero = PlayerController.Current.transform.position;
            foreach (var i in l.incidents.ToArray())
            {
                Vector2 at = new Vector2(i.x, i.y); float d = (at - hero).magnitude; if (d > 30f || _on.Exists(s => s.i == i)) continue;
                if (d < 13f && i.kind != "asedio" && i.kind != "enfermo" && l.hour - i.born < 1f && Walker.OnScreen(at)) continue;         // never pops up before your eyes
                Open(i, at);
            }
            foreach (var s in _on.ToArray()) Tick(s, hero);
        }

        static readonly Collider2D[] Near = new Collider2D[24];
        /// <summary>The clearest place around: open ground where no trunk stands close and no crown hides the scene.</summary>
        static Vector2 Glade(Vector2 at)
        {
            Vector2 best = at; float top = -999f; var wi = WorldInfo.Current; if (wi == null) return at;
            for (int k = 0; k < 60; k++)
            {
                Vector2 p = k == 0 ? at : at + Random.insideUnitCircle * 11f; if (!Walker.Open(p, 0.5f) || wi.TownAt(p) != wi.TownAt(at)) continue; float mark = -(p - at).magnitude * 0.15f;
                for (int a = 0; a < 8; a++) if (!wi.Walkable(p + new Vector2(Mathf.Cos(a * 0.785f), Mathf.Sin(a * 0.785f) * 0.7f) * 3f)) mark -= 1.5f;
                int n = Physics2D.OverlapBox(p + Vector2.down * 1.2f, new Vector2(8f, 7f), 0, ContactFilter2D.noFilter, Near);
                for (int j = 0; j < n; j++) if (Near[j] != null && !Near[j].isTrigger && (Near[j].attachedRigidbody == null || Near[j].attachedRigidbody.bodyType == RigidbodyType2D.Static)) mark -= 1f;
                if (mark > top) { top = mark; best = p; }
            }
            return best;
        }

        void Open(IncidentState i, Vector2 at)
        {
            if (!i.busy && i.kind != "enfermo") { at = Glade(at); i.x = at.x; i.y = at.y; }
            var s = new Stage { i = i, root = new GameObject("Incident_" + i.kind) }; s.root.transform.position = at; var r = s.root.transform; _on.Add(s); var t = WorldSim.Get(i.town); int lv = GameManager.State.level;
            switch (i.kind)
            {
                case "caravana":
                    Props.Put(r, "Living/carro_roto", at, 0, true); Props.Put(r, "Homestead/mueble_crate", at + new Vector2(-1.8f, -0.5f), 0, true); Props.Put(r, "Homestead/mueble_sacks", at + new Vector2(1.9f, -0.4f)); Props.Put(r, "Homestead/mueble_barrel", at + new Vector2(2.4f, 0.8f));
                    Folk(s, false, at + new Vector2(0.4f, 1.3f), "Mercader", new[] { "¡Se lo llevan todo!", "¡Ayuda, por lo que más quieras!" }).busy = true; Raid(s, at, 4 + lv / 12, true); break;
                case "campamento":
                    for (int k = 0; k < 3; k++) Props.Put(r, "Living/tienda_anim_40x32", at + new Vector2(-3f + k * 3f, 2f - Mathf.Abs(k - 1) * -0.6f), i.faction == "culto" ? 1 : i.faction == "corsarios" ? 1 : 2, true);
                    Props.Fire(r, at); Props.Put(r, "Homestead/empalizada", at + new Vector2(-4.4f, -0.6f), 0, true); Props.Put(r, "Homestead/empalizada", at + new Vector2(4.4f, -0.6f), 0, true); Props.Put(r, "Homestead/mueble_crate", at + new Vector2(3.1f, 0.4f), 0, true);
                    var b = new GameObject("Banner"); b.transform.SetParent(r, false); b.transform.position = at + new Vector2(0, 2.6f); b.AddComponent<TownBanner>().Build(Factions.Get(i.faction).col, false); Raid(s, at, 5 + lv / 12, true); break;
                case "asedio":
                    for (int k = 0; k < 3; k++) { var g = Folk(s, true, at + (t.Center - at).normalized * 3f + Random.insideUnitCircle * 1.5f, "Soldado", new[] { "¡Aguantad la línea!", "¡Por " + t.name + "!" }); if (g != null) g.role = "guardia"; }
                    Raid(s, at, 6 + lv / 10, true); s.reinforce = Time.time + 14f; UIRoot.Toast($"¡{t.name.ToUpperInvariant()} SE DEFIENDE! ÚNETE A LA GUARDIA", 3f); break;
                case "aventurero": { var w = Folk(s, true, at, i.other, new[] { "¡Detrás de ti!", "No me queda mucha fuerza..." }); if (w != null) { w.damage = 1; w.talk = _ => Rescue(s); } Props.Put(r, "Living/cenizas", at + new Vector2(1.4f, -0.4f)); Raid(s, at, 3 + lv / 15, false); break; }
                case "perdido": { var w = Folk(s, false, at, i.other, new[] { "¿Hola? ¿Hay alguien?", "Este árbol ya lo he visto. Tres veces." }); if (w != null) { w.Sit(true); w.talk = _ => Guide(s); } break; }
                case "animal": s.beast = Beast.Make(i.other, at, r); if (s.beast != null) Spot.Add(s.beast.gameObject, () => { s.i.busy = true; s.beast.leader = PlayerController.Current.transform; UIRoot.Toast($"LA {i.other.ToUpperInvariant()} TE SIGUE: LLÉVALA A {t.name.ToUpperInvariant()}", 2.6f); }, 1.2f, () => s.beast.leader == null); break;
                case "fiera": if (Foes) { var e = Foe(at, BeastDB.Beast(WorldInfo.Current.RegionAt(at), DayNight.IsNight) ?? (t.culture == "norte" ? "WolfWarrior" : "Werewolf"), EnemyRank.Champion); if (e != null) s.foes.Add(e); } Props.Put(r, "South/Nature/log", at + new Vector2(1.5f, 0.5f)); break;
                case "mercader":
                    Props.Put(r, "Living/carro_rojo_anim_48x40", at + new Vector2(-2.2f, 0.5f), 0, true); Props.Put(r, "Living/tienda_anim_40x32", at + new Vector2(2.2f, 1.2f), 0, true); Props.Fire(r, at + new Vector2(0, -0.9f));
                    { var w = Folk(s, false, at, "Mercader errante", new[] { "Pasa, pasa. Mirar no cuesta.", "Lo que no vendo hoy, mañana vale el doble." }); if (w != null) w.talk = _ => Pedlar(i); } break;
                case "mercenarios":
                    Props.Put(r, "Living/tienda_anim_40x32", at + new Vector2(-2f, 1.4f), 2, true); Props.Put(r, "Living/tienda_anim_40x32", at + new Vector2(2f, 1.4f), 2, true); Props.Fire(r, at);
                    for (int k = 0; k < 3; k++) { var w = Folk(s, true, at + new Vector2(-1.4f + k * 1.4f, k == 1 ? 1f : 0.2f), "Mercenario", new[] { "Paga primero. Morir es extra.", "He servido a tres reyes. Dos ya no están." }); if (w != null) { w.face = at - (Vector2)w.transform.position; w.talk = Hire; } } break;
                case "enfermo": { var w = Folk(s, false, at + new Vector2(1.6f, -1.2f), "Curandera", new[] { "Agua, calma y hierbas. Me falta lo último.", "Otra cama más..." }); if (w != null) w.talk = _ => Heal(s); break; }
            }
        }

        Walker Folk(Stage s, bool fighter, Vector2 at, string name, string[] lines) { var w = Walker.Rent(Looks.Any(fighter), at, name, "suceso"); if (w == null) return null; w.lines = lines; w.coward = false; s.folk.Add(w); return w; }

        void Raid(Stage s, Vector2 at, int n, bool chief)
        {
            if (!Foes) return; var f = Factions.Get(s.i.faction); if (f.troop.Length == 0) f = Factions.Get("bandidos");
            for (int k = 0; k < n; k++) { var e = Foe(at + Random.insideUnitCircle.normalized * Random.Range(1.6f, 3.8f), f.troop[Random.Range(0, f.troop.Length)], chief && k == 0 ? EnemyRank.Elite : EnemyRank.Normal); if (e != null) s.foes.Add(e); }
        }
        static EnemyController Foe(Vector2 at, string type, EnemyRank rank)
        {
            for (int k = 0; k < 12 && !Walker.Open(at, 0.35f); k++) at += Random.insideUnitCircle * 1.2f;
            if (!Walker.Open(at, 0.3f)) return null; var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(type) : null; if (pf == null) return null;
            var e = Instantiate(pf, at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; e.Setup(rank, GameManager.State.Threat, false); return e;
        }

        void Tick(Stage s, Vector2 hero)
        {
            var i = s.i; Vector2 at = new Vector2(i.x, i.y); float d = (at - hero).magnitude; if (d < 9f) i.known = true;
            if (d > 48f && !i.busy) { Close(s, false); return; }
            if (s.foes.Count > 0)
            {
                int alive = 0; foreach (var e in s.foes) if (e != null && !e.health.IsDead) alive++;
                if (!s.fought && d < 12f) { s.fought = true; i.busy = true; }
                if (i.busy && d > 40f && alive > 0) i.busy = false;
                if (i.kind == "asedio" && alive <= 2 && s.reinforce > 0 && Time.time > s.reinforce) { s.reinforce = 0; Raid(s, at, 4, false); alive = 9; UIRoot.Toast("¡LLEGA OTRA OLEADA!", 1.8f); }
                if (alive == 0)
                {
                    if (i.kind == "aventurero") { if (!i.won) { i.won = true; foreach (var w in s.folk) w.Say("Creía que no salía de esta. Gracias.", 3.5f); } }
                    else if (i.kind == "fiera") WorldSim.Win(i, 45, 70); else WorldSim.Win(i, i.kind == "asedio" ? 110 : i.kind == "campamento" ? 80 : 55, i.kind == "asedio" ? 140 : 80);
                }
            }
            if (i.busy && (i.kind == "perdido" || i.kind == "animal"))
            {
                var t = WorldSim.Here; Transform who = i.kind == "animal" ? s.beast != null ? s.beast.transform : null : s.folk.Count > 0 ? s.folk[0].transform : null;
                if (who == null) { i.busy = false; return; }
                i.x = who.position.x; i.y = who.position.y;                                             // it is wherever it walks now
                if (t != null && t.id == i.town && ((Vector2)who.position - hero).magnitude < 14f) { if (s.folk.Count > 0) s.folk[0].Say("¡Mi casa! No sé cómo agradecértelo.", 3f); WorldSim.Win(i, i.kind == "animal" ? 20 : 35, 45); }
            }
        }

        void Close(Stage s, bool slow)
        {
            _on.Remove(s); s.i.busy = false;
            foreach (var w in s.folk) { if (slow && w.Near(24f)) Leaver.Off(w, WorldSim.Get(s.i.town).Center); else w.Return(); }
            foreach (var e in s.foes) if (e != null && !e.health.IsDead && !(slow && s.i.won)) { if (!Walker.OnScreen(e.transform.position)) Destroy(e.gameObject); }
            if (s.root) Destroy(s.root, slow ? 25f : 0f);
        }

        // ------------------------------------------------------------ what you can do
        void Rescue(Stage s)
        {
            foreach (var e in s.foes) if (e != null && !e.health.IsDead) { UIRoot.ShowDialog(s.i.other.ToUpperInvariant() + ": ¡Hablamos cuando dejen de querer matarnos!"); return; }
            WorldSim.Win(s.i, 50, 90); var p = PlayerController.Current; Pickup.GrantOrDrop(Random.value < 0.5f ? "medicina" : "plata", 1, p.transform.position); UIRoot.ShowDialog(s.i.other.ToUpperInvariant() + ": Dile al gremio que sigo en la lista. Y toma, te lo has ganado.");
        }
        void Guide(Stage s)
        {
            var i = s.i; var w = s.folk[0]; if (i.busy) { UIRoot.ShowDialog($"{i.other.ToUpperInvariant()}: {WorldSim.NameOf(i.town)}, por favor. Yo te sigo."); return; }
            WorldUI.Choice(i.other, $"Me he perdido. Soy de {WorldSim.NameOf(i.town)}. Si me acompañas hasta allí, mi familia te lo agradecerá.", new[] { "Sígueme", "Ahora no puedo" }, new System.Action[]
            { () => { WorldUI.CloseAll(); i.busy = true; w.Sit(false); w.follow = PlayerController.Current.transform; w.speed = 2f; var q = GameManager.State; var c = WorldSim.Get(i.town).Center; q.pinX = c.x; q.pinY = c.y; q.pinName = WorldSim.NameOf(i.town).ToUpperInvariant(); q.pinMap = GameManager.CurrentMap; UIRoot.Toast("TE SIGUE · DESTINO MARCADO EN EL MAPA", 2.4f); }, WorldUI.CloseAll });
        }
        static void Pedlar(IncidentState i)
        {
            var s = GameManager.State; string key = "errante_" + i.id; int cost = 90 + s.level * 12;
            WorldUI.Choice("Mercader errante", "Traigo género de donde nadie vuelve. Y una pieza que no debería vender.", new[] { "Comerciar", s.Has(key) ? "La pieza ya es tuya" : $"La pieza envuelta en tela ({cost})", "¿Qué se cuenta?", "Adiós" }, new System.Action[]
            {
                () => WorldUI.OpenShop("exotic", ""),
                () => { if (s.Has(key) || s.coins < cost) { Sfx.Play("error"); return; } s.coins -= cost; s.Set(key); WorldUI.CloseAll(); var it = ItemDB.RollFor(s, Rarity.Rare, Rarity.Epic); if (it != null) Pickup.DropItem(it, (Vector2)PlayerController.Current.transform.position + Vector2.down * 0.6f); Sfx.Play("buy"); },
                () => { WorldUI.CloseAll(); UIRoot.ShowDialog("MERCADER ERRANTE: " + Rumors.Hear(WorldSim.Get(i.town))); }, WorldUI.CloseAll,
            });
        }
        static void Heal(Stage s)
        {
            var g = GameManager.State; int have = g.InBag("hierba");
            WorldUI.Choice("Curandera", $"Hay fiebre en {WorldSim.NameOf(s.i.town)}. Con {s.i.n} hierbas curativas bajaría en una noche. (Llevas {have})", new[] { have >= s.i.n ? $"Dar {s.i.n} hierbas" : "Aún no las tengo", "Volveré" }, new System.Action[]
            { () => { WorldUI.CloseAll(); if (g.InBag("hierba") < s.i.n) return; g.Consume("hierba", s.i.n, false); Factions.Please("orden", 10); WorldSim.Win(s.i, 15, 60); }, WorldUI.CloseAll });
        }

        // ------------------------------------------------------------ mercenaries
        static void Hire(Walker w)
        {
            var s = GameManager.State; var l = WorldSim.Life; int cost = 40 + s.level * 6;
            if (l.merc != "" && WorldSim.Now < l.mercUntil) { UIRoot.ShowDialog("MERCENARIO: Ya llevas uno a sueldo. Dos se pelean por el botín."); return; }
            WorldUI.Choice("Mercenario", $"Un día entero contigo, espada incluida: {cost} monedas. No cavo, no cocino y no canto.", new[] { $"Contratar ({cost})", "No, gracias" }, new System.Action[]
            { () => { WorldUI.CloseAll(); if (s.coins < cost) { UIRoot.Toast("TE FALTAN MONEDAS", 1.6f); return; } s.coins -= cost; l.merc = Looks.Any(true)?.name ?? ""; l.mercUntil = WorldSim.Now + 24f; Sfx.Play("coin"); UIRoot.Toast("EL MERCENARIO TE ACOMPAÑA UN DÍA", 2.4f); GameManager.AutoSave(); }, WorldUI.CloseAll });
        }
        void Hired(WorldLife l)
        {
            var p = PlayerController.Current; bool on = l.merc != "" && WorldSim.Now < l.mercUntil && !Beyond.Inside;
            if (l.merc != "" && WorldSim.Now >= l.mercUntil) { l.merc = ""; UIRoot.Toast("EL MERCENARIO HA CUMPLIDO SU DÍA Y SE MARCHA", 2.4f); }
            if (!on) { if (Merc != null) { Merc.Return(); Merc = null; } return; }
            if (Merc == null) { Merc = Walker.Rent(Looks.Get(l.merc), (Vector2)p.transform.position + Vector2.left, "Mercenario", "mercenario"); if (Merc == null) return; Merc.fighter = true; Merc.coward = false; Merc.follow = p.transform; Merc.speed = 2.1f; Merc.damage = 4 + GameManager.State.level / 2; Merc.followGap = 1.6f; Merc.lines = new[] { "Tú mandas. Hasta mañana.", "¿Falta mucho? Cobro por día, no por legua.", "Bonita espada. ¿Tienes herederos?" }; }
            if (((Vector2)Merc.transform.position - (Vector2)p.transform.position).sqrMagnitude > 15f * 15f) Merc.transform.position = (Vector2)p.transform.position + Vector2.left;
        }
    }

    /// <summary>Somebody whose part is over walks away and goes back to the pool out of sight.</summary>
    public class Leaver : MonoBehaviour
    {
        Walker _w; float _until;
        public static void Off(Walker w, Vector2 to) { var l = new GameObject("Leaver").AddComponent<Leaver>(); l._w = w; l._until = Time.time + 60f; w.follow = null; w.busy = false; w.talk = null; w.Sit(false); w.home = w.transform.position; w.Goal = to; }
        void Update() { if (_w == null) { Destroy(gameObject); return; } if (Walker.OnScreen(_w.transform.position) && Time.time < _until) return; _w.Return(); Destroy(gameObject); }
        void OnDestroy() { if (_w != null) _w.Return(); }
    }
}
