using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>What happens in a kingdom: three events a day (9-12, 15-18, 19-22), sieges, successions, the round of the guard, and the slow drift
    /// of the realm from one day to the next, whether the hero is there or not.</summary>
    public partial class Court
    {
        static readonly int[] From = { 9, 15, 19 }, To = { 12, 18, 22 };
        static string _now = ""; public static string Now => I != null ? _now : ""; public static bool Siege { get; private set; } public static bool Fighting => I != null && (I._busy || I._round != null && I._thieves);
        int _slot = -1, _begun = -1; bool _busy; Transform _stage; readonly List<EnemyController> _foes = new List<EnemyController>(); List<Vector2> _round; float _roundFx; float _next; bool _thieves;
        public static Vector2? RoundTarget => I != null && I._round != null && I._round.Count > 0 ? I._round[0] : (Vector2?)null;
        int Key => S.day * 3 + Mathf.Max(0, _slot); public bool Did => R.eventDay == Key; void Mark() { R.eventDay = Key; R.events++; }

        public static int SlotAt(int h) { for (int i = 0; i < 3; i++) if (h >= From[i] && h < To[i]) return i; return -1; }
        public static string EventOf(Realms.Def d, int day, int slot)
        {
            if (slot < 0) return ""; var r = Realms.Of(d.id); int k = day + d.Index; if (slot == 1 && r.siegeDay == day) return "asedio"; if (slot == 0 && r.crownDay > 0 && r.crownDay <= day) return "sucesion";
            return slot == 0 ? new[] { "audiencia", "embajador", "desfile", "juicio" }[k % 4] : slot == 1 ? new[] { "torneo", "consejo", "instruccion", "feria" }[k % 4] : k % 2 == 0 ? "banquete" : "festival";
        }
        public static string EventName(string e) => e switch
        {
            "audiencia" => "audiencias públicas en el trono", "embajador" => "recepción de embajadores en el trono", "desfile" => "desfile de la guardia, del castillo a la plaza", "juicio" => "juicio en el salón de audiencias", "torneo" => "torneo en el cuartel",
            "consejo" => "sesión del consejo real", "instruccion" => "maniobras de los caballeros en el cuartel", "feria" => "día de feria en el mercado", "banquete" => "banquete en el comedor real", "festival" => "fiesta en la plaza mayor", "asedio" => "se esperan enemigos en la puerta", "sucesion" => "la corona hablará de su sucesión", _ => ""
        };
        string Programme() => string.Join(" ", Enumerable.Range(0, 3).Select(i => $"De {From[i]} a {To[i]}: {EventName(EventOf(D, S.day, i))}."));

        // ------------------------------------------------------------ the clock of the city
        void Update()
        {
            if (S == null || GameManager.Paused) return; bool here = RealmCity.PlayerInside && RealmCity.I == city; if (!here) { if (_now != "" || Siege) StopAll(); return; }
            Guard(); Where(); if (Time.time < _next || GameManager.Transitioning) return; _next = Time.time + 0.5f; int slot = SlotAt(DayNight.Hour); string e = EventOf(D, S.day, slot); if (Siege || _busy && _now is "torneo" or "instruccion" && _busy) return;
            if (slot != _slot || e != _now) { End(); _slot = slot; _now = e; } if (_now == "" || _begun == Key) return; _begun = Key; StartCoroutine(Begin(_now));
        }
        /// <summary>The name of each district and each great hall, when you walk into it.</summary>
        string _area = ""; float _areaAt;
        void Where()
        {
            if (Time.time < _areaAt || GameManager.Transitioning || MenuList.Overlay != null && MenuList.Overlay.activeInHierarchy) return; _areaAt = Time.time + 0.3f; var p = PlayerController.Current; if (p == null) return; var a = city.AreaAt(p.transform.position); if (a == null || a.name == _area) return;
            bool first = _area == ""; _area = a.name; if (!first && !string.IsNullOrEmpty(a.name)) UIRoot.Toast(a.name, 1.8f);
        }
        void End() { foreach (var e in _foes) if (e && !e.health.IsDead) Destroy(e.gameObject); _foes.Clear(); RealmFolk.EmptyCrowd(); if (_stage) Destroy(_stage.gameObject); _busy = false; CastleGuard.Truce = false; }
        public void StopAll() { StopAllCoroutines(); End(); if (Siege) { Siege = false; Lost("ABANDONAS LA DEFENSA"); } _now = ""; _slot = -1; _begun = -1; _round = null; }
        void OnDestroy() { Siege = false; CastleGuard.Truce = false; RealmFolk.EmptyCrowd(); if (I == this) { I = null; _now = ""; } }
        Transform Stage { get { if (_stage == null) { _stage = new GameObject("Escena").transform; _stage.SetParent(transform, false); } return _stage; } }
        void Deco(string art, Vector2 at, float fps = 5f) { if (fps > 0) Props.Loop(Stage, art, at, fps); else Props.Put(Stage, art, at); }
        Color Livery => Color.Lerp(Color.white, D.color, 0.35f); Color Silk(int i) => Color.HSVToRGB((i * 0.17f + D.Index * 0.1f) % 1f, 0.28f, 1f);
        Vector2 Around(Vector2 c, float near, float far) { for (int k = 0; k < 40; k++) { var q = c + Random.insideUnitCircle.normalized * Random.Range(near, far); if (RealmCity.Roomy(q)) return q; } return c; }

        IEnumerator Begin(string e)
        {
            yield return new WaitForSeconds(1.5f); if (e != "asedio") UIRoot.Toast("HOY: " + EventName(e).ToUpperInvariant(), 3.6f);
            switch (e)
            {
                case "desfile": yield return Parade(); break;
                case "torneo": case "instruccion": case "feria": case "festival": case "banquete": Dress(e); break;
                case "asedio": yield return Assault(); break;
            }
            while (_now == "festival") { yield return new WaitForSeconds(Random.Range(0.8f, 2f)); if (!DayNight.IsNight) continue; Vector2 at = city.Plaza + new Vector2(Random.Range(-7f, 7f), Random.Range(4f, 8f)); if (!Walker.OnScreen(at)) continue; Motes.Burst(at, Silk(Random.Range(0, 6)), 34, 4.2f, true, 0.3f, 0.05f); Sfx.PlayAt("bomb", at, 0.2f); }
        }

        void Dress(string e)
        {
            string area = e == "festival" ? "plaza" : e == "feria" ? "comercio" : e == "banquete" ? "comedor" : "militar"; Vector2 c = area == "plaza" ? city.Plaza : city.SpotIn(area, 5) ?? city.Plaza; int n = e == "banquete" ? 7 : 9;
            for (int i = 0; i < n; i++)
            {
                Vector2? spot = area == "plaza" ? Around(c, 3f, city.PlazaSize - 1.5f) : city.SpotIn(area, 40 + i); if (spot == null) continue; bool noble = e == "banquete" || e == "torneo" && i < 3;
                var w = RealmFolk.Extra("", spot.Value, noble ? "Noble de la corte" : "Vecindario", "fiesta", Silk(i), e == "festival" ? new[] { "¡Baila, que la noche es corta!", "Es la tercera jarra. O la quinta.", "Mi abuela bailaba mejor. Y con bastón." } : e == "torneo" ? new[] { "¡Apuesto por quien lleva mejor sombrero!", "¡Así se pelea! Digo, supongo." } : e == "feria" ? new[] { "¡Todo a mitad de precio! De un precio nuevo.", "He venido por sal y me voy con una cabra." } : noble ? new[] { "Prueba el pato. El pato no opina de política.", "Brindo por la corona. Y por sentarme lejos de los " + D.houses[i % 3] + "." } : new[] { "¡Mira qué formación!", "Mi hijo es el del medio. El que va al revés." }); if (w) w.face = (c - (Vector2)w.transform.position).normalized;
            }
            if (area == "plaza" || area == "comercio" || area == "militar") for (int i = 0; i < 4; i++) { Deco("Living/banderines_anim_64x32", c + new Vector2((i % 2 * 2 - 1) * 5f, 3.5f - i / 2 * 6f)); Deco("Living/farolillo_anim_8x16", c + new Vector2((i % 2 * 2 - 1) * 3f, 4f - i / 2 * 6f)); }
            if (e == "banquete") return; Vector2 h = Around(c, 1.2f, 3f); string who = e == "torneo" ? "Maestro de justas, torneo" : e == "instruccion" ? "Maestra de armas, maniobras" : e == "feria" ? "Feriante, rarezas" : "Pregonera, fiesta"; var host = RealmFolk.Extra(e == "torneo" || e == "instruccion" ? "HeroAxeKnight" : "NpcBruna", h, who, "fiesta", Livery, "¡Acércate!"); if (host == null) return;
            host.talk = w =>
            {
                if (e == "feria") Ask(w, "Vengo una vez cada cuatro días. Lo que no compres hoy, lo echarás de menos tres.", ("Ver rarezas", () => { if (!Did) { Mark(); Realms.Please(D, 2); R.treasury = Mathf.Min(100, R.treasury + 4); } WorldUI.OpenShop("exotic", ""); }), Bye);
                else if (e == "festival") Ask(w, Did ? "¡Otra ronda! Tú invitas. O yo. No me acuerdo." : "¡La plaza es de quien la baile! ¿Te atreves?", Did ? Bye : ("Bailar", (Action)(() => { WorldUI.CloseAll(); Mark(); StartCoroutine(Dance()); })), ("Mirar", WorldUI.CloseAll));
                else Ask(w, _busy ? "¡El asalto está en marcha! ¡Mira al frente!" : Did ? "Ya has dado espectáculo por hoy. Y del bueno." : e == "torneo" ? "Tres asaltos. Las armas son de verdad; los aplausos, también." : "Maniobras: aguanta dos oleadas junto a los nuestros.", _busy || Did ? Bye : ("Participar", (Action)(() => { WorldUI.CloseAll(); StartCoroutine(Joust(c, e == "torneo" ? 3 : 2, e == "instruccion")); })), Bye);
            };
        }
        IEnumerator Dance()
        {
            var p = PlayerController.Current; foreach (var w in RealmFolk.Crowd) if (w && w.Near(12f)) w.Goal = (Vector2)p.transform.position + Random.insideUnitCircle * 2.5f; for (int i = 0; i < 12; i++) { p.Face(new[] { Vector2.left, Vector2.up, Vector2.right, Vector2.down }[i % 4]); Motes.Burst((Vector2)p.transform.position + Vector2.up, Silk(i), 7, 1.8f); yield return new WaitForSeconds(0.28f); }
            Realms.Please(D, 4); R.unrest = Mathf.Max(0, R.unrest - 4); Progression.AddXP(40 + S.level * 6); foreach (var w in RealmFolk.Crowd) if (w && Random.value < 0.4f) w.Say("¡Otra! ¡Otra!", 1.8f);
        }

        // ------------------------------------------------------------ arms
        EnemyController Foe(string type, Vector2 at, EnemyRank rank)
        {
            var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(type) : null; if (pf == null) { Debug.LogWarning("[Reinos] no hay enemigo " + type); return null; } var e = Instantiate(pf, at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; e.Setup(rank, S.Threat, true); e.aggroRange = 26f; Fx.Spawn(FxKind.Poof, at); _foes.Add(e); return e;
        }
        bool Standing { get { _foes.RemoveAll(e => e == null || e.health.IsDead); return _foes.Count > 0; } }
        IEnumerator Joust(Vector2 c, int rounds, bool allies)
        {
            _busy = true; CastleGuard.Truce = !allies; for (int k = 1; k <= rounds; k++)
            {
                UIRoot.TitleCard(allies ? "MANIOBRAS" : "TORNEO REAL", $"ASALTO {k} DE {rounds}"); Sfx.Play("bell", 0.7f); yield return new WaitForSeconds(1.6f); for (int i = 0; i < k + 1; i++) Foe(D.foes[(i + k) % D.foes.Length], Around(PlayerController.Current.transform.position, 3.5f, 6f), k == rounds && i == 0 ? EnemyRank.Elite : EnemyRank.Normal);
                while (Standing) { var p = PlayerController.Current; if (p == null || p.health.IsDead || ((Vector2)p.transform.position - c).sqrMagnitude > 32f * 32f || Interior.Current != null) { UIRoot.Toast("ABANDONAS LA LIZA", 2f); End(); Dress(_now); yield break; } yield return new WaitForSeconds(0.3f); }
            }
            _busy = false; CastleGuard.Truce = false; Mark(); int n = 110 + S.level * 12; S.coins += n; Progression.AddXP(120 + S.level * 16); Realms.Please(D, allies ? 6 : 8); R.army = Mathf.Min(100, R.army + 5); if (!allies) { S.Set("reino_torneo"); var it = ItemDB.RollFor(S, Rarity.Rare, Rarity.Epic); if (it != null) Pickup.DropItem(it, (Vector2)PlayerController.Current.transform.position + Vector2.up * 0.5f); }
            Sfx.Jingle("victory"); UIRoot.TitleCard(allies ? "MANIOBRAS SUPERADAS" : "EL TORNEO ES TUYO", $"{n} MONEDAS Y EL APLAUSO DE {D.name.ToUpperInvariant()}"); foreach (var w in RealmFolk.Crowd) if (w && Random.value < 0.5f) w.Say("¡Bravo!", 2f); WorldSim.Tell(D.town, "fiesta", $"{S.DisplayName} gana en las armas de {D.name}."); Quests.Refresh();
        }
        void Train(Walker w) => Ask(w, One(w.lines), ("Entrenar un rato", () => { string k = "reino_entreno_"; if (S.Has(k + S.day)) { Ask(w, "Por hoy basta. El músculo crece cuando descansas. O eso le digo al general.", Bye); return; } S.flags.RemoveAll(f => f.StartsWith(k)); S.Set(k + S.day); Sfx.Play("block"); Progression.AddXP(70 + S.level * 14); Ask(w, "Has bajado el codo cuatro veces. Ayer habrían sido cinco.", Bye); }), Bye);

        IEnumerator Parade()
        {
            var path = city.Path(city.CastleDoor + Vector2.down * 2f, city.Plaza + Vector2.down * 2f); if (path == null || path.Count < 3) yield break; _busy = true; var line = new List<Walker>();
            for (int i = 0; i < 6; i++) { var a = Around(city.Plaza, 3f, city.PlazaSize - 1f); RealmFolk.Extra("", a, "Vecindario", "fiesta", Silk(i), "¡Viva la guardia!", "¡Ese es mi primo! ¡Mira al frente, primo!"); }
            for (int i = 0; i < 8; i++)
            {
                var w = RealmFolk.Extra(i % 3 == 1 ? "HeroSwordswoman" : "HeroCrusader", path[0] + new Vector2(i % 2 - 0.5f, 0.2f * i), "Caballería de la " + D.order, "desfile", Livery, "No puedo hablar. Estoy desfilando."); if (w == null) continue; w.speed = 1.7f; line.Add(w);
                if (i < 2) { var f = RealmArt.Get("bandera"); if (f.Length > 0) { var g = new GameObject("Enseña"); g.transform.SetParent(w.transform, false); g.transform.localPosition = new Vector3(0.45f, 0.5f, 0); g.transform.localScale = Vector3.one * 0.6f; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = f[0]; sr.sortingOrder = 1; g.AddComponent<FrameLoop>().Init(f, 8f); g.AddComponent<Banner>(); } }
            }
            if (line.Count == 0) yield break; RealmBell.Alarm = Time.time + 3f; int at = 1; while (_now == "desfile" && at < path.Count)
            {
                bool all = true; for (int i = 0; i < line.Count; i++) { var w = line[i]; if (!w || !w.gameObject.activeSelf) continue; int k = Mathf.Max(0, at - i / 2); Vector2 side = Vector2.Perpendicular((path[Mathf.Min(path.Count - 1, k)] - path[Mathf.Max(0, k - 1)]).normalized) * (i % 2 == 0 ? 0.55f : -0.55f); var to = path[Mathf.Min(k, path.Count - 1)] + side; if (((Vector2)w.transform.position - to).sqrMagnitude > 0.7f) { w.Goal = to; if (i < 2) all = false; } }
                if (all) at++; if (Random.value < 0.06f) Sfx.PlayAt("block", line[0].transform.position, 0.3f); yield return new WaitForSeconds(0.2f);
            }
            if (_now != "desfile") yield break;                                       // cut short by the next event: that one starts clean
            _busy = false; foreach (var w in line) if (w) { w.Swing(); w.home = w.transform.position; } if (line[0] && line[0].Near(16f) && !Did) { Mark(); Realms.Please(D, 3); UIRoot.Toast("HAS SEGUIDO EL DESFILE HASTA EL FINAL", 2.4f); }
        }

        // ------------------------------------------------------------ siege
        IEnumerator Assault()
        {
            Siege = true; RealmBell.Alarm = Time.time + 14f; Sfx.Play("boss_roar"); CameraFollow.Shake(0.6f, 0.1f); UIRoot.TitleCard("¡ENEMIGOS EN LA PUERTA!", "DEFIENDE LA ENTRADA DE " + D.name.ToUpperInvariant()); Vector2 gate = city.Entry + Vector2.up * 5f; int men = 3 + R.army / 14;
            for (int i = 0; i < men; i++) { var w = RealmFolk.Extra(i % 3 == 0 ? "HeroAxeKnight" : i % 3 == 1 ? "HeroSwordswoman" : "HeroCrusader", Around(gate + Vector2.up * 3f, 1f, 6f), "Defensa de la ciudad", "realeza", Livery, "¡Aguantad la línea!", "¡Por " + D.name + "!"); if (w) { w.sight = 13f; w.damage += 2; w.speed = 1.9f; } }
            float limit = Time.time + 420f; for (int k = 1; k <= 3; k++)
            {
                yield return new WaitForSeconds(k == 1 ? 6f : 2.5f); UIRoot.Toast($"OLEADA {k} DE 3", 2.2f); Sfx.Play("summon", 0.7f); int n = Mathf.Min(11, 3 + k * 2 + S.Threat / 4); for (int i = 0; i < n; i++) { Foe(D.foes[(i + k) % D.foes.Length], Around(gate, 1f, 6f), k == 3 && i == 0 ? EnemyRank.Champion : Random.value < 0.14f ? EnemyRank.Elite : EnemyRank.Normal); yield return new WaitForSeconds(0.15f); }
                while (Standing) { var p = PlayerController.Current; if (p == null || p.health.IsDead || Time.time > limit) { Siege = false; End(); Lost("LA PUERTA HA CEDIDO"); yield break; } yield return new WaitForSeconds(0.4f); }
            }
            Siege = false; R.siegeDay = S.day + 7 + Random.Range(0, 5); R.unrest = Mathf.Max(0, R.unrest - 12); int c = 260 + S.level * 22; S.coins += c; Progression.AddXP(220 + S.level * 28); Realms.Please(D, 14); S.Set("reino_asedio"); Sfx.Jingle("victory"); UIRoot.TitleCard("LA CIUDAD RESISTE", $"{c} MONEDAS Y UNA DEUDA QUE NO SE PAGA"); WorldSim.Tell(D.town, "victoria", $"{D.name} rechaza un asedio con ayuda de {S.DisplayName}."); foreach (var w in RealmFolk.Crowd) if (w) w.Say("¡Victoria!", 2.4f); Quests.Refresh(); GameManager.AutoSave();
        }
        void Lost(string why) { var r = R; r.siegeDay = S.day + 6 + Random.Range(0, 5); r.unrest = Mathf.Min(100, r.unrest + 14); r.army = Mathf.Max(5, r.army - 12); r.treasury = Mathf.Max(0, r.treasury - 10); Realms.Please(D, -4); UIRoot.Toast(why + ": LA CIUDAD PIERDE SOLDADOS Y PACIENCIA", 3.4f); WorldSim.Tell(D.town, "asedio", $"Los asaltantes saquean los arrabales de {D.name}."); }

        // ------------------------------------------------------------ the round of the guard
        void StartRound()
        {
            var kinds = city.areas.Where(a => city.Streets.Contains(a.rect.center) && a.kind != "castle").Select(a => a.kind).Distinct().ToList(); _round = new List<Vector2>(); for (int i = 0; i < kinds.Count && _round.Count < 4; i++) { var q = city.SpotIn(kinds[(i * 2 + S.day) % kinds.Count], S.day + i); if (q != null) _round.Add(q.Value); } _thieves = false; UIRoot.TitleCard("RONDA DE GUARDIA", $"{_round.Count} PUESTOS: SIGUE LA LUZ"); Quests.Refresh();
        }
        void Guard()
        {
            if (_round == null) return; var p = PlayerController.Current; if (p == null) return; if (_round.Count > 0)
            {
                Vector2 at = _round[0]; if (Time.time > _roundFx) { _roundFx = Time.time + 0.4f; Motes.Ring(at + Vector2.up * 0.2f, D.metal, 12, 1.4f); Motes.One(at, new Vector2(0, 2.4f), D.metal, 1.6f, 2f); }
                if (((Vector2)p.transform.position - at).sqrMagnitude > 6f || Interior.Current != null) return; _round.RemoveAt(0); Sfx.Play("select"); if (_round.Count == 1 && !_thieves) { _thieves = true; UIRoot.Toast("¡LADRONES!", 2f); for (int i = 0; i < 3; i++) Foe("GoblinAxe", Around(at, 3f, 5f), EnemyRank.Normal); } else if (_round.Count > 0) UIRoot.Toast($"PUESTO EN ORDEN. QUEDAN {_round.Count}", 1.8f); if (_round.Count > 0) return;
            }
            if (Standing && !Siege && !_busy) return; _round = null; var r = R; r.guard++; r.guardDay = S.day; int c = 70 + S.level * 7 + r.guard * 5; S.coins += c; Progression.AddXP(60 + S.level * 9); r.unrest = Mathf.Max(0, r.unrest - 3); Realms.Please(D, 4); Sfx.Play("coin"); UIRoot.Toast($"RONDA CUMPLIDA: {c} MONEDAS", 2.8f); Quests.Refresh();
        }

        // ------------------------------------------------------------ decisions
        class Choice { public string ask, a, b, c; public Action<RealmState> da, db, dc; public string ra, rb, rc; }
        static Choice C(string ask, string a, Action<RealmState> da, string ra, string b, Action<RealmState> db, string rb) => new Choice { ask = ask, a = a, da = da, ra = ra, b = b, db = db, rb = rb };
        static void Add(RealmState r, int gold, int men, int noise) { r.treasury = Mathf.Clamp(r.treasury + gold, 0, 100); r.army = Mathf.Clamp(r.army + men, 0, 100); r.unrest = Mathf.Clamp(r.unrest + noise, 0, 100); }
        static readonly Choice[] Petitions =
        {
            C("Un campesino pide justicia: el caballo de un noble le ha comido la cosecha. ¿Tú qué harías?", "Que pague el noble", r => { Add(r, 0, 0, -8); r.houses[0] -= 6; }, "Que pague. El caballo no, el noble.", "Que pague la corona", r => Add(r, -6, 0, -4), "La corona paga. El tesorero acaba de sentir un escalofrío."),
            C("Una viuda pide que su hijo vuelva del ejército. Es lo único que tiene.", "Que vuelva a casa", r => Add(r, 0, -4, -6), "Que vuelva. Un soldado menos, una puerta abierta más.", "El deber es de todos", r => Add(r, 0, 4, 5), "Que se quede. Le escribiré yo la carta. Es lo justo."),
            C("Los panaderos quieren subir el precio del pan. Dicen que o eso, o cerrar.", "Que suba un poco", r => Add(r, 6, 0, 6), "Un poco. Siempre es un poco.", "Ni una moneda", r => Add(r, -5, 0, -5), "Ni una. Y la harina, a cuenta del castillo."),
            C("Dos vecinos pelean por un pozo. Los dos traen papeles. Los dos papeles son falsos.", "El pozo, para todos", r => Add(r, 0, 0, -7), "Para todos. Y los papeles, para encender el horno.", "Para quien lo limpie", r => Add(r, 3, 0, -3), "Me gusta. Van a limpiarlo tanto que no quedará agua."),
        };
        static readonly Choice[] Policies =
        {
            C("El consejo discute los impuestos. La mesa está dividida. Tu voz desempata.", "Subirlos", r => Add(r, 16, 0, 12), "Aprobado. Que alguien avise a la guardia antes que al pueblo.", "Bajarlos", r => Add(r, -10, 0, -14), "Aprobado. Hoy se beberá a tu salud."),
            C("El general pide hombres. La tesorería pide que el general no pida.", "Reclutar", r => Add(r, -10, 16, 4), "Reclutaremos. Que las botas sean buenas, esta vez.", "Reparar las calles", r => Add(r, -8, -2, -12), "Calles, entonces. Un ejército también tropieza."),
            C("Hay grano para un invierno y medio. ¿Se guarda o se vende?", "Guardarlo", r => Add(r, -4, 4, -8), "Se guarda. Dormiremos mejor en febrero.", "Venderlo", r => Add(r, 16, 0, 7), "Se vende. Recemos por un invierno corto."),
            C("Una casa noble pide tierras de la corona a cambio de soldados.", "Aceptar", r => { Add(r, -4, 14, 3); r.houses[1] = Mathf.Min(50, r.houses[1] + 12); }, "Sea. Las tierras vuelven; la gratitud, ya veremos.", "Negarse", r => { Add(r, 4, 0, -3); r.houses[1] = Mathf.Max(-50, r.houses[1] - 10); }, "No. Se han levantado de la mesa sin postre. Es grave."),
        };
        static readonly Choice[] Trials =
        {
            C("Acusan a un panadero de vender pan de serrín. Él jura que solo era pan malo. El pan, de prueba, sigue sobre la mesa desde el martes.", "Culpable", r => Add(r, 3, 0, 3), "Culpable. Un año cociendo pan bueno. Gratis.", "Inocente", r => Add(r, 0, 0, -4), "Inocente. Pero que alguien le enseñe."),
            C("Una criada robó una joya de su señora. La vendió para pagar un médico. El niño vive.", "Perdonarla", r => { Add(r, 0, 0, -9); r.houses[2] -= 5; }, "Perdonada. Que la señora mire a otro lado; lo hace bien.", "Que devuelva el valor", r => Add(r, 2, 0, -2), "Trabajará para la corona hasta saldarlo. Con sueldo."),
            C("Un soldado se durmió en la muralla. Dice que llevaba tres turnos seguidos. El capitán no lo niega.", "Castigar al soldado", r => Add(r, 0, 4, 5), "Diez días de calabozo. Al menos dormirá.", "Reprender al capitán", r => Add(r, 0, -3, -6), "El capitán hará los tres turnos siguientes."),
            C("Dos hermanos se acusan de la misma muerte. Los dos se declaran culpables. Los dos mienten por el otro.", "Destierro para ambos", r => Add(r, 0, 0, 2), "Juntos y lejos. No parecen tristes.", "Que se investigue más", r => Add(r, -3, 0, -5), "Se investigará. A veces la justicia es no tener prisa."),
        };
        void Decide(Walker w, string title, Choice[] list, float favor)
        {
            var c = list[(S.day + D.Index) % list.Length]; void Do(Action<RealmState> act, string say) { act(R); for (int i = 0; i < 3; i++) R.houses[i] = Mathf.Clamp(R.houses[i], -50, 50); Mark(); Realms.Please(D, favor); Progression.AddXP(50 + S.level * 8); Sfx.Play("confirm"); if (w) Ask(w, say, Bye); else Note(title, say); Quests.Refresh(); }
            var o = new (string, Action)[] { (c.a, () => Do(c.da, c.ra)), (c.b, () => Do(c.db, c.rb)), ("Prefiero no opinar", WorldUI.CloseAll) }; if (w) Ask(w, c.ask, o); else Note(title, c.ask, o);
        }
        void Petition(Walker w) => Decide(w, "Audiencia pública", Petitions, 5);
        void Council() { if (_now != "consejo") { Note("Mesa del consejo", "Sillas vacías, cera fría y un mapa con migas. Hay sesión cada cuatro días, de tres a seis de la tarde. El tablón lo anuncia."); return; } if (Did) { Note("Mesa del consejo", "Tu voto ya está en el acta. En tinta."); return; } Decide(null, "Consejo real", Policies, 7); }
        void Trial() { if (_now != "juicio") { Note("Estrado", "La justicia descansa. Se la oye roncar. Hay juicio cada cuatro días, de nueve a doce."); return; } if (Did) { Note("Estrado", "Caso cerrado. El siguiente aún no ha ocurrido."); return; } Decide(null, "Juicio real", Trials, 6); }
        void Ambassador(Walker w)
        {
            string n = w.who; Realms.Def o = Realms.All.FirstOrDefault(x => n.IndexOf(x.name, StringComparison.OrdinalIgnoreCase) >= 0) ?? Realms.All[(D.Index + 1) % 6]; if (_now != "embajador" || Did) { Ask(w, One(w.lines), Bye); return; }
            Ask(w, $"{o.name} propone un trato: paso libre para nuestras caravanas, a cambio de no hablar más de lo de la frontera. Dicen que la corona te escucha.", ("Defender el trato", () => { Mark(); Realms.Tie(D, o, 18); Add(R, 5, 0, -2); Realms.Please(D, 6); Ask(w, "Se escribirá así. Y se cumplirá casi así.", Bye); }), ("Pedir mejores condiciones", () => { Mark(); bool ok = Random.value < 0.4f + R.rank * 0.12f; Realms.Tie(D, o, ok ? 8 : -10); Add(R, ok ? 14 : 0, 0, 0); Realms.Please(D, ok ? 8 : 2); Ask(w, ok ? "Negocias como si fuera tuyo el oro. Aceptado." : "Entonces no hay trato. Hoy. Ni probablemente mañana.", Bye); }), ("Romper la conversación", () => { Mark(); Realms.Tie(D, o, -25); Add(R, 0, 6, 0); Realms.Please(D, -2); Ask(w, "Lo diré con otras palabras. Pero lo diré.", Bye); }));
        }
        void Banquet()
        {
            if (_now != "banquete") { Note("Comedor real", "La mesa está puesta. Siempre está puesta. Hay banquete noche sí, noche no, de siete a diez."); return; } if (Did) { Note("Banquete real", "No te cabe ni una aceituna. Ni un brindis."); return; }
            if (R.rank < 1) { Note("Banquete real", $"Tu nombre no está en la lista. Hace falta ser «{Realms.Title(D, 1)}», como mínimo."); return; } void Eat(string say) { Mark(); S.hp = S.maxHP; S.Mana = S.MaxMana; PlayerController.Current.health.Init(S.maxHP, S.hp); Sfx.Play("eat"); Note("Banquete real", say); }
            Note("Banquete real", "Doce platos, tres músicos y un silencio cuando te sientas. Esperan que brindes. ¿Por quién?", ("Por la corona", () => { Realms.Please(D, 6); Eat($"{Realms.RulerName(D)} levanta la copa un dedo más que los demás. Todos lo han visto."); }), ("Por la casa " + D.houses[0], () => { Affinity(0, 12); Realms.Please(D, 2); Eat($"Los {D.houses[0]} aplauden. Los demás miran el pan."); }), ("Por la casa " + D.houses[1], () => { Affinity(1, 12); Realms.Please(D, 2); Eat($"Los {D.houses[1]} golpean la mesa. Es bueno, aquí."); }), ("Por la casa " + D.houses[2], () => { Affinity(2, 12); Realms.Please(D, 2); Eat($"Los {D.houses[2]} te guardan sitio para el próximo."); }), ("Por quien ha cocinado", () => { Add(R, 0, 0, -6); Realms.Please(D, 3); Eat("En la cocina alguien rompe un plato. De alegría, parece."); }));
        }

        IEnumerator Coronation()
        {
            yield return new WaitForSeconds(0.6f); RealmBell.Alarm = Time.time + 10f; UIRoot.TitleCard("LARGA VIDA A " + Realms.RulerName(D).ToUpperInvariant(), "CORONACIÓN EN " + D.name.ToUpperInvariant()); Sfx.Jingle("victory"); var t = city.Get("trono"); for (int i = 0; i < 12 && t != null; i++) { var q = city.SpotIn("trono", 90 + i); if (q == null) continue; var w = RealmFolk.Extra(i % 3 == 0 ? "HeroCrusader" : "", q.Value, "Invitado a la coronación", "fiesta", Silk(i), "¡Larga vida!", "Yo estuve aquí. Lo contaré mal, pero estuve."); if (w) { w.face = Vector2.up; w.Say("¡Larga vida!", 3f); } }
            for (int i = 0; i < 16; i++) { Motes.Burst((Vector2)PlayerController.Current.transform.position + new Vector2(Random.Range(-6f, 6f), Random.Range(1f, 5f)), i % 2 == 0 ? D.metal : D.color, 20, 2.6f); yield return new WaitForSeconds(0.35f); } Quests.Refresh(); GameManager.AutoSave();
        }

        // ------------------------------------------------------------ the days, with the hero or without
        public static void Days()
        {
            var s = S; if (s == null) return; foreach (var d in Realms.All)
            {
                if (!s.Has("reino_" + d.id)) continue; var r = Realms.Of(d.id); if (r.tick == 0) { r.tick = s.day; if (r.siegeDay <= s.day) r.siegeDay = s.day + 4 + d.Index; continue; } int guard = 0; bool here = RealmCity.Here == d; while (r.tick < s.day && guard++ < 30)
                {
                    r.tick++; var rnd = new System.Random(r.tick * 31 + d.Index * 7); r.unrest = Mathf.MoveTowards(r.unrest, r.treasury < 30 ? 55 : 24, 2f); r.treasury = Mathf.Clamp(r.treasury + (r.treasury < 55 ? 2 : -1), 0, 100); r.army = Mathf.Clamp(r.army + (r.army < 50 ? 1 : -1), 0, 100); var o = Realms.All[rnd.Next(6)]; if (o != d) { float t = Realms.Tie(d, o); Realms.Tie(d, o, rnd.Next(-5, 6)); if (t > -45 && Realms.Tie(d, o) <= -45) WorldSim.Tell(d.town, "corona", $"{d.name} y {o.name} retiran a sus embajadores."); }
                    if (r.siegeDay < r.tick) { bool held = rnd.Next(100) < 35 + r.army / 2; r.siegeDay = r.tick + 7 + rnd.Next(5); Add(r, held ? 0 : -8, held ? -2 : -8, held ? -3 : 10); WorldSim.Tell(d.town, held ? "victoria" : "asedio", held ? $"{d.name} rechaza un asalto en su puerta." : $"{d.name} sufre un saqueo en los arrabales."); }
                    if (r.crownDay == 0 && r.unrest >= 78) { r.crownDay = r.tick + 1; WorldSim.Tell(d.town, "corona", $"En {d.name} se habla de abdicación."); }
                    if (r.crownDay > 0 && r.tick > r.crownDay + 3) { r.crownDay = 0; r.reign = r.reign == 1 ? 2 : 1; r.unrest = 30; WorldSim.Tell(d.town, "corona", $"{d.name} corona a {Realms.RulerName(d)}. Nadie te esperó."); }
                }
            }
        }
    }

    public class Banner : MonoBehaviour { void OnDisable() { Destroy(gameObject); } }

    /// <summary>What the crowns ask of you, in the quest tray.</summary>
    public static class RealmQuests
    {
        static int F(PlayerState s, string f) => s.Has(f) ? 1 : 0;
        static Vector2? To(Realms.Def d, Func<RealmCity, Vector2?> inside) => RealmCity.Here == d && RealmCity.I != null ? inside(RealmCity.I) : RealmCity.PlayerInside ? RealmCity.I != null ? RealmCity.I.ExitAt : (Vector2?)null : RealmGate.ArrivalOf(d);
        static Vector2? Throne(RealmCity c) { var u = c.uses.Find(x => x.kind == "audiencia"); return Interior.Current == null ? c.CastleDoor : u != null ? u.at : (Vector2?)null; }
        static Realms.Def Near(Func<Realms.Def, bool> ok) { var p = PlayerController.Current; if (p == null) return null; Vector2 at = p.transform.position; return Realms.All.Where(ok).OrderBy(d => ((Vector2)RealmGate.SpotOf(d) - at).sqrMagnitude).FirstOrDefault(); }
        public static IEnumerable<Quests.Quest> Build()
        {
            int i = 0; Quests.Quest Q(string id, string title, string what, string lore, string end, int goal, Func<PlayerState, int> n, string gift, Action<PlayerState> pay, Func<PlayerState, bool> see, Func<PlayerState, Vector2?> where = null) => new Quests.Quest { id = "rey_" + id, title = title, chain = $"LAS SEIS CORONAS {++i}/8", description = what, lore = lore, epilogue = end, goal = goal, progress = n, rewardText = gift, reward = pay, visible = see, where = where ?? (_ => null) };
            bool Any(PlayerState s) => Realms.All.Any(d => s.Has("reino_" + d.id)); int Count(PlayerState s, string p) => Realms.All.Count(d => s.Has(p + d.id)); Vector2? Next(PlayerState s, string p) { var d = Near(x => !s.Has(p + x.id)); return d == null ? null : To(d, Throne); } int Best(PlayerState s) => s.realms.Count == 0 ? 0 : s.realms.Max(r => r.rank);
            yield return Q("puerta", "UNA PUERTA DEMASIADO GRANDE", "CRUZA LA PUERTA MONUMENTAL DE UN REINO Y ENTRA EN SU CAPITAL.", "Al final de seis caminos hay seis murallas. Detrás de cada una se oyen campanas.", "Una capital entera. Y ni un cartel que diga dónde está el baño.", 1, s => Any(s) ? 1 : 0, "120 MONEDAS", s => s.coins += 120, s => s.level >= 2 || Any(s), s => Next(s, "reino_"));
            yield return Q("audiencia", "TRES PASOS, INCLINACIÓN", "HABLA CON QUIEN SE SIENTA EN UN TRONO: RECIBE DE 9 A 13 Y DE 16 A 19.", "La alfombra es larga a propósito. Da tiempo a arrepentirse.", "Has hablado con la corona y conservas la cabeza. Buen comienzo.", 1, s => Mathf.Min(1, Count(s, "reino_audiencia_")), "200 MONEDAS", s => s.coins += 200, Any, s => Next(s, "reino_audiencia_"));
            yield return Q("seis", "SEIS CORONAS, SEIS ALFOMBRAS", "VISITA LAS SEIS CAPITALES: VALTHERION, AURELITH, NOXHEIM, VALGRIMM, MIRASOL E YTZALÁ.", "Seis reinos creen ser el centro del mapa. Los seis tienen mapas que lo prueban.", "Ninguno es el centro. Pero todos tenían sopa.", 6, s => Count(s, "reino_"), "1 PUNTO DE HABILIDAD Y 600 MONEDAS", s => { s.altarPoints++; s.coins += 600; }, Any, s => Next(s, "reino_"));
            yield return Q("orden", "DE RODILLAS, UN MOMENTO", "GANA EL FAVOR DE UNA CORONA HASTA ENTRAR EN SU ORDEN DE CABALLERÍA.", "Una espada en cada hombro. Se aprende mucho de un reino por el cuidado con que la apoya.", "Ahora tu nombre pesa más que tu bolsa.", 3, Best, "800 MONEDAS", s => s.coins += 800, s => Count(s, "reino_audiencia_") > 0);
            yield return Q("trama", "UN LIBRO SIN POLVO", "ENCUENTRA LA CÁMARA SECRETA DE UN CASTILLO Y DECIDE QUÉ HACER CON LO QUE GUARDA.", "Todas las bibliotecas mienten un poco. Esta, en un estante concreto.", "Hiciste algo con la verdad. No siempre es lo mismo que decirla.", 1, s => Mathf.Min(1, Count(s, "reino_trama_fin_")), "500 MONEDAS", s => s.coins += 500, s => Realms.All.Any(d => s.Has("reino_pista_" + d.id)));
            yield return Q("asedio", "LA PUERTA NO SE ABRE", "DEFIENDE UNA CAPITAL DURANTE UN ASEDIO. LA MESA DE MAPAS DEL CASTILLO DICE CUÁNDO SE ACERCA.", "Los exploradores cuentan hogueras. Cuando dejan de contar, es mala señal.", "Mañana barrerán la calle y nadie sabrá lo cerca que estuvo.", 1, s => F(s, "reino_asedio"), "1 PUNTO DE HABILIDAD", s => s.altarPoints++, Any);
            yield return Q("casa", "LLAVES PROPIAS", "COMPRA UNA CASA EN UNA CAPITAL.", "Una cama, un arcón y vecinos. Lo demás es viaje.", "Cuelga la capa. Has llegado.", 1, s => s.realms.Any(r => r.homes.Count > 0) ? 1 : 0, "TELA Y MADERA PARA ESTRENARLA", s => { s.Give("tela", 6); s.Give("madera", 10); }, Any);
            yield return Q("mano", "LA MANO DEL TRONO", "ALCANZA EL MAYOR TÍTULO QUE CONCEDE UNA CORONA.", "Quien gobierna tiene dos manos. Una firma. La otra eres tú.", "No llevas corona. Te la prestan a veces, para que la sujetes.", 5, Best, "+2 CORAZONES Y 1500 MONEDAS", s => { s.altarHearts += 2; s.coins += 1500; s.RecalcHP(false); }, s => Best(s) >= 3);
            foreach (var d0 in Realms.All)
            {
                var d = d0; Quests.Quest q = null; q = new Quests.Quest { id = "rey_encargo_" + d.id, title = "ENCARGO REAL DE " + d.name.ToUpperInvariant(), chain = "ENCARGO REAL", given = true, description = "", lore = "El lacre todavía está caliente.", goal = 2, rewardText = "MONEDAS, EXPERIENCIA Y FAVOR", reward = _ => { }, progress = s => Realms.Of(d.id).errand != "" && Court.ErrandDone(d) ? 1 : 0, where = s => { var r = Realms.Of(d.id); return r.errand == "carta" && !Court.ErrandDone(d) ? To(Realms.Get(r.dest), Throne) : r.errand == "caza" && !Court.ErrandDone(d) || r.errand == "entrega" && !Court.ErrandDone(d) ? null : To(d, Throne); } };
                q.visible = s => { if (s.realms.Count == 0 || Realms.Of(d.id).errand == "") return false; q.description = (Court.ErrandDone(d) ? "CUMPLIDO: VUELVE AL TRONO DE " + d.name.ToUpperInvariant() + ". " : "") + Court.ErrandText(d).ToUpperInvariant(); return true; }; yield return q;
            }
        }
    }
}
