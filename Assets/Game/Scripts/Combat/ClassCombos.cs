using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The same nine key sequences mean something of their own for some classes (2026-12-27): the Mercenario fights dirty and
    /// for coin, the Arquera shoots nine different ways and uses her knife when they are upon her.</summary>
    public static class ClassCombos
    {
        static readonly Dictionary<string, ComboDef> _made = new Dictionary<string, ComboDef>();

        /// <summary>The combo as this class does it. near = the Arquera with the knife out.</summary>
        public static ComboDef Of(string cls, string id, bool near = false)
        {
            var c = ComboDB.Get(id); if (c == null || (cls != "merc" && cls != "ranger" && cls != "dark" && cls != "crusader" && cls != "royal")) return c;
            string key = cls + (near && cls == "ranger" ? "*" : "") + ":" + id; if (_made.TryGetValue(key, out var d)) return d;
            d = c.Copy(); Dress(key, d); return _made[key] = d;
        }

        /// <summary>In a demonstration the Arquera does it with the bow, then with the knife (the parts of a long one, by turns).</summary>
        public static bool Knifed(string cls, int part) => cls == "ranger" && part % 2 == 1;
        /// <summary>What it does; for the Arquera, from afar and up close.</summary>
        public static string Both(string cls, string id) { if (cls != "ranger") return Of(cls, id).what; var k = Of(cls, id, true); return "LEJOS: " + Of(cls, id).what + ". CERCA, " + k.name + ": " + k.what.Replace("CON LA CUCHILLA: ", ""); }

        static void Dress(string key, ComboDef d)
        {
            void Is(string name, string what, string trick = "") { d.name = name; d.what = what; d.trick = trick; }
            switch (key)
            {
                case "merc:cadena": Is("PAGO POR ADELANTADO", "CADA GOLPEADO SUELTA MONEDAS", "bolsa"); break;
                case "merc:rompeguardias": Is("PATADA SUCIA", "ROMPE LA GUARDIA Y LO MANDA LEJOS"); d.stagger = 1.3f; d.push = 3.2f; break;
                case "merc:torbellino": Is("ARENA A LOS OJOS", "CIEGA Y FRENA A LOS QUE TE RODEAN", "arena"); d.stagger = 0.9f; d.slow = 3f; break;
                case "merc:ejecucion": Is("CONTRATO CUMPLIDO", "REMATA AL QUE TIENE POCA VIDA Y COBRA", "contrato"); break;
                case "merc:terremoto": Is("BOMBA DE HUMO", "LOS ATURDE Y NADIE TE TOCA UN MOMENTO", "humo"); d.stagger = 1.2f; break;
                case "merc:embestida": Is("TAJO Y BOLSA", "PASAS POR EN MEDIO Y LES ROBAS", "bolsa"); break;
                case "merc:verdugo": Is("EMBOSCADA", "CAES ENCIMA Y LOS DEJAS SANGRANDO", "sangre"); break;
                case "merc:danza": Is("DAGAS VOLADORAS", "LANZAS TRES DAGAS AL TERMINAR", "dagas"); break;
                case "merc:castigo": Is("PUÑALADA TRAPERA", "DESVÍAS Y LE ABRES UNA HERIDA", "sangre"); break;

                case "dark:cadena": Is("CARNICERO", "CADA GOLPEADO TE DEVUELVE VIDA", "sorbo"); break;
                case "dark:rompeguardias": Is("PARTECRÁNEOS", "ROMPE LA GUARDIA Y ABRE UNA HERIDA", "raja"); d.stagger = 1.1f; break;
                case "dark:torbellino": Is("MOLINO DE SANGRE", "TODOS SANGRAN Y TÚ BEBES", "molino"); break;
                case "dark:ejecucion": Is("DECAPITAR", "REMATA AL HERIDO; LOS DEMÁS SE ASUSTAN", "decapita"); break;
                case "dark:terremoto": Is("MAREA ROJA", "DERRIBA Y DEJA A TODOS SANGRANDO", "rojo"); break;
                case "dark:embestida": Is("EMBESTIDA DEL CARNICERO", "LOS ATRAVIESAS BEBIENDO SU VIDA", "sorbo"); break;
                case "dark:verdugo": Is("SED DE SANGRE", "+50% DE DAÑO AL QUE YA SANGRA", "sed"); break;
                case "dark:danza": Is("FRENESÍ", "PIERDES 5% DE VIDA: +30% DE DAÑO", "frenesi"); break;
                case "dark:castigo": Is("OJO POR OJO", "DESVÍAS, LO ABRES Y TE CURAS", "ojo"); break;
                case "crusader:cadena": Is("LETANÍA", "CADA GOLPE LLEVA LUZ SAGRADA", "luz"); break;
                case "crusader:rompeguardias": Is("ROMPEHEREJES", "+40% CONTRA DEMONIOS Y MUERTOS", "hereje"); d.stagger = 1f; break;
                case "crusader:torbellino": Is("ANILLO SAGRADO", "LA LUZ LOS QUEMA A TODOS", "llama"); break;
                case "crusader:ejecucion": Is("PILAR DE LUZ", "UN RAYO DEL CIELO CAE CON TU GOLPE", "pilar"); break;
                case "crusader:terremoto": Is("TIERRA CONSAGRADA", "EL SUELO SIGUE HIRIENDO 4 SEGUNDOS", "consagra"); break;
                case "crusader:embestida": Is("CARGA DE LA FE", "LA LUZ SIGUE RECTO Y LOS ATRAVIESA", "lanza"); break;
                case "crusader:verdugo": Is("CAÍDA DEL ARCÁNGEL", "TRES RAYOS CAEN A TU ALREDEDOR", "arcangel"); break;
                case "crusader:danza": Is("VOTO DE FE", "7 S RECIBIENDO 30% MENOS DE DAÑO", "fe"); break;
                case "crusader:castigo": Is("JUICIO DIVINO", "DESVÍAS Y EL CIELO RESPONDE", "pilar"); break;
                case "royal:cadena": Is("GUARDIA FIRME", "DEJA LISTO TU ESCUDO REAL", "firme"); break;
                case "royal:rompeguardias": Is("GOLPE DE ESCUDO", "LO DEJA ATURDIDO Y LO EMPUJA", "escudazo"); d.push = 2.4f; break;
                case "royal:torbellino": Is("CÍRCULO REAL", "LOS APARTA A TODOS DE TI", "circulo"); d.push = 3.4f; d.stagger = 0.7f; break;
                case "royal:ejecucion": Is("SENTENCIA REAL", "+60% SI EL ENEMIGO ESTÁ ATURDIDO", "sentencia"); d.stagger = 0f; break;
                case "royal:terremoto": Is("MURALLA", "6 S RECIBIENDO LA MITAD DE DAÑO", "muralla"); break;
                case "royal:embestida": Is("CARGA DE ESCUDO", "ATROPELLA Y ATURDE A LA FILA", "escudazo"); d.push = 1.4f; break;
                case "royal:verdugo": Is("ESTANDARTE DEL REY", "CLAVAS LA BANDERA: +20% DE DAÑO CERCA", "estandarte"); break;
                case "royal:danza": Is("PASO DE LA CORTE", "RECUPERAS EL ALIENTO AL TERMINAR", "aliento"); break;
                case "royal:castigo": Is("LA LEY DEL REY", "DESVÍAS, Y TU ESCUDO VUELVE", "firme"); break;

                case "ranger:cadena": Is("ABANICO", "CINCO FLECHAS A LA VEZ", "abanico"); d.bolts = 5; break;
                case "ranger:rompeguardias": Is("FLECHA PERFORANTE", "ATRAVIESA ESCUDOS Y A TODA LA FILA", "perforante"); break;
                case "ranger:torbellino": Is("ROSA DE FLECHAS", "DIEZ FLECHAS EN REDONDO", "rosa"); d.bolts = 10; break;
                case "ranger:ejecucion": Is("TIRO DE GRACIA", "UNA SOLA FLECHA, LA MÁS FUERTE", "gracia"); break;
                case "ranger:terremoto": Is("LLUVIA DE FLECHAS", "CAEN DEL CIELO SOBRE EL ENEMIGO", "lluvia"); break;
                case "ranger:embestida": Is("TIRO EN RETIRADA", "SALTAS ATRÁS Y SUELTAS TRES", "retirada"); d.bolts = 3; break;
                case "ranger:verdugo": Is("FLECHA EXPLOSIVA", "ESTALLA DONDE CAE", "explosiva"); break;
                case "ranger:danza": Is("RÁFAGA", "SEIS FLECHAS SEGUIDAS", "rafaga"); break;
                case "ranger:castigo": Is("FLECHA CEPO", "LO CLAVA EN EL SITIO", "cepo"); break;

                case "ranger*:cadena": Is("CUATRO TAJOS", "CON LA CUCHILLA: EL CUARTO EMPUJA"); break;
                case "ranger*:rompeguardias": Is("CORTE BAJO", "CON LA CUCHILLA: ROMPE LA GUARDIA"); break;
                case "ranger*:torbellino": Is("GIRO DE CUCHILLA", "CON LA CUCHILLA: A TODOS ALREDEDOR"); break;
                case "ranger*:ejecucion": Is("DEGÜELLO", "CON LA CUCHILLA: LO DEJA SANGRANDO", "sangre"); break;
                case "ranger*:terremoto": Is("TALÓN Y FILO", "CON LA CUCHILLA: DERRIBA Y FRENA"); break;
                case "ranger*:embestida": Is("ZARPAZO", "CON LA CUCHILLA: LOS ATRAVIESA"); break;
                case "ranger*:verdugo": Is("SALTO DE HALCÓN", "CON LA CUCHILLA: CAE SOBRE ELLOS"); break;
                case "ranger*:danza": Is("DANZA DEL BOSQUE", "CON LA CUCHILLA: TRES CORTES"); break;
                case "ranger*:castigo": Is("ESPINA", "CON LA CUCHILLA: DESVÍA Y HIERE", "sangre"); break;
            }
        }
    }

    public partial class PlayerController
    {
        // ---------------------------------------------------------------- the Arquera's knife
        bool _knife; float _knifeUntil; int _knifeFrame = -1;
        const float KnifeIn = 1.25f, KnifeOff = 1.9f;                       // out when they are this near, away again when they are this far

        /// <summary>The Arquera has somebody upon her (or no arrow left): she fights with the knife.</summary>
        public bool KnifeOut
        {
            get
            {
                if (!S.Class.UsesBow) return false; if (_knifeFrame == Time.frameCount || _finishing) return _knife; _knifeFrame = Time.frameCount;
                bool special = !string.IsNullOrEmpty(S.ammo) && S.InBag(S.ammo) > 0; if (!special && S.arrows <= 0) return _knife = true;
                float r = _knife ? KnifeOff : KnifeIn; bool near = false; Vector2 me = Body;
                foreach (var e in EnemyController.Active) if (e != null && !e.ally && e.health != null && !e.health.IsDead && (e.Body - me).sqrMagnitude < r * r) { near = true; break; }
                if (near) _knifeUntil = Time.time + 0.35f; return _knife = near || (_knife && Time.time < _knifeUntil);
            }
        }

        bool _sheathed;
        /// <summary>His weapon and his shield are on his back: he fishes and walks with his hands free. The first blow, guard or ability takes it out.</summary>
        public bool Sheathed => _sheathed;
        public void Sheathe(bool rod = false) { if (_attacking || _blocking) return; if (!HeroSkin.Bare(sr, S.Look, rod)) { Unsheathe(); return; } if (_sheathed) return; _sheathed = true; _knifeShown = false; Sfx.Play("select", 0.3f); }
        public void Unsheathe() { if (!_sheathed) return; _sheathed = false; HeroSkin.Wear(sr, S.Look); }

        bool _knifeShown;
        void KnifeTick()
        {
            if (_sheathed && (_attacking || _blocking)) Unsheathe(); bool k = KnifeOut; if (k && _sheathed) Unsheathe(); if (k == _knifeShown || (_attacking && !k)) return; _knifeShown = k;
            if (k) { HeroSkin.Hold(sr, "HeroRangerKnife", "HeroRanger"); Sfx.Play("select", 0.4f); } else HeroSkin.Wear(sr, S.Look);
        }

        /// <summary>The Arquera fights with both: the second part of her long combos is the knife's, the third the bow's again. The rest, by how near they are.</summary>
        ComboDef Mine(string id) { bool near = KnifeOut; if (S.Class.UsesBow && !_finishing && Next(id) is int part && part > 0) { near = _knife = part % 2 == 1 || S.arrows <= 0; _knifeFrame = Time.frameCount; _closing = near; } return ClassCombos.Of(S.classId, id, near); }
        bool _closing;
        /// <summary>Which part of one of his long combos this finisher would be (0 = the first, or none).</summary>
        int Next(string id)
        {
            if (Time.time > _linkUntil || _links.Count == 0) return 0; int best = 0;
            foreach (var l in ComboDB.LongOf(S.classId)) { int n = _links.Count; if (l.parts.Length <= n || l.parts[n] != id) continue; bool ok = true; for (int i = 0; i < n; i++) ok &= l.parts[i] == _links[i]; if (ok) best = n; }
            return best;
        }

        // ---------------------------------------------------------------- what the finishers of a class add
        /// <summary>Before the blow: how much more it takes.</summary>
        float TrickMul(ComboDef c, EnemyController target)
            => c.trick == "contrato" && target != null && target.health.hp <= target.health.maxHP * 0.35f ? 1.6f : c.trick == "gracia" && target != null && target.health.hp <= target.health.maxHP * 0.35f ? 1.5f : OrderMul(c, target);

        /// <summary>Each enemy the blow touches.</summary>
        void TrickHit(ComboDef c, Health h)
        {
            if (h == null || string.IsNullOrEmpty(c.trick)) return; var e = h.GetComponent<EnemyController>(); if (e == null || e.ally) return;
            OrderHit(c, h, e); if (c.trick == "bolsa" || (c.trick == "contrato" && h.IsDead)) Purse(e, c.trick == "contrato" ? 3 : 1);
            if (c.trick == "sangre" && !h.IsDead) StartCoroutine(Bleed(h, Mathf.Max(1, Mathf.RoundToInt(S.SwordDamage * 0.25f))));
        }

        /// <summary>The coins come out of what that enemy carried, so nobody pays twice.</summary>
        void Purse(EnemyController e, int times)
        {
            int n = Mathf.Min(e.coins, (1 + S.level / 8) * times); if (n <= 0) return; e.coins -= n; S.coins += n;
            UIRoot.Popup(e.Body + Vector2.up * 0.7f, "+" + n + (n == 1 ? " MONEDA" : " MONEDAS"), UIRoot.Gold); Sfx.Play("coin", 0.6f);
        }

        System.Collections.IEnumerator Bleed(Health h, int dmg)
        {
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.6f); if (h == null || h.IsDead) yield break;
                h.Damage(new DamageInfo { amount = dmg, source = Team.Player, dot = true, sure = true, attacker = transform }); Fx.Spawn(FxKind.Hit, (Vector2)h.transform.position + Vector2.up * 0.4f, 120);
            }
        }

        /// <summary>Once, when the blow of the finisher falls (lastCut: the last of several).</summary>
        void TrickStrike(ComboDef c, float mul, bool first, bool lastCut)
        {
            switch (c.trick)
            {
                case "arena": if (first) { for (int i = 0; i < 9; i++) Fx.Spawn(FxKind.Dust, Body + Turn(Vector2.right, i * 40f) * 1.1f, 121); WeaponFx.Play("shockwave", transform.position, new Color(0.93f, 0.8f, 0.5f), 1.7f, 18f, 5); } break;
                case "humo":
                    if (first) { _safeUntil = Time.time + 0.9f; health.SetInvulnerable(true); StartCoroutine(SmokeOff()); for (int i = 0; i < 14; i++) Fx.Spawn(FxKind.Dust, Body + UnityEngine.Random.insideUnitCircle * 1.2f, 121); WeaponFx.Play("shockwave", transform.position, new Color(0.7f, 0.7f, 0.75f), 2f, 14f, 121); }
                    break;
                case "dagas": if (lastCut) StartCoroutine(ThrowKnives(mul)); break;
                default: OrderStrike(c, mul, first, lastCut); break;
            }
        }

        float _safeUntil;
        System.Collections.IEnumerator SmokeOff() { while (Time.time < _safeUntil) { if (sr) { var k = sr.color; k.a = 0.55f; sr.color = k; } yield return null; } if (sr) { var k = sr.color; k.a = 1f; sr.color = k; } if (!_leaping) health.SetInvulnerable(false); }

        static Sprite _dagger;
        public static Sprite Dagger()
        {
            if (_dagger) return _dagger; string[] rows = { "..KKKKKKKK..", "KBBGWWWWWWK.", "KBBGSSSSSSSK", "..KKKKKKKKK." }; var t = new Texture2D(12, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "daga" };
            for (int y = 0; y < 4; y++) for (int x = 0; x < 12; x++) { char ch = rows[3 - y][x]; t.SetPixel(x, y, ch == 'K' ? new Color32(0x1f, 0x1a, 0x1a, 255) : ch == 'B' ? new Color32(0x7b, 0x4e, 0x16, 255) : ch == 'G' ? new Color32(0xe8, 0xc0, 0x60, 255) : ch == 'W' ? new Color32(255, 255, 255, 255) : ch == 'S' ? new Color32(0x9b, 0xad, 0xb7, 255) : new Color32(0, 0, 0, 0)); }
            t.Apply(); return _dagger = Sprite.Create(t, new Rect(0, 0, 12, 4), new Vector2(0.5f, 0.5f), 16f);
        }

        System.Collections.IEnumerator ThrowKnives(float mul)
        {
            Vector2 dir = AimDir; var a = GameAssets.I; if (a == null) yield break;
            for (int i = 0; i < 3; i++)
            {
                Vector2 d = Turn(dir, (i - 1) * 14f); var p = Projectile.Fire(a.arrowPrefab, Body + d * 0.4f, d, 11f, Mathf.Max(1, Mathf.RoundToInt(S.SwordDamage * 0.7f * PlayerAbilities.DamageMul)), Team.Player, transform);
                if (p) { var r = p.GetComponentInChildren<SpriteRenderer>(); if (r) r.sprite = Dagger(); p.life = 0.7f; WeaponFx.Trail(p.gameObject, new Color(0.8f, 0.9f, 1f), 0.08f); }
                Sfx.Play("wpn_whiff", 0.6f); yield return new WaitForSeconds(0.06f);
            }
        }

        // ---------------------------------------------------------------- nine ways of shooting
        /// <summary>The arrows fired by finishers (tests).</summary>
        public int ArrowsLoosed { get; private set; }

        EnemyController Aim(float range)
        {
            EnemyController best = null; float bd = range;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.Hidden || e.health == null || e.health.IsDead) continue; Vector2 to = e.Body - Body; float d = to.magnitude; if (d < bd && (d < 0.5f || Vector2.Dot(to / d, AimDir) > (MouseAim.Active ? 0.9f : 0.6f))) { bd = d; best = e; }
            }
            return best;
        }

        Element Tip(string ammo) { var el = ammo == "flecha_fuego" ? Element.Fire : ammo == "flecha_veneno" ? Element.Venom : S.Bow.element; return el == Element.None && S.Skill("arrow_fire") ? Element.Fire : el; }

        Projectile Loose(ComboDef c, Vector2 dir, float mul, Element el, int pierce, float speed = 1f, float size = 1f)
        {
            var a = GameAssets.I; if (a == null) return null; bool crit = UnityEngine.Random.value < S.BowCritChance; int dmg = Mathf.Max(1, Mathf.RoundToInt(S.ArrowDamage * mul * PlayerAbilities.DamageMul));
            var p = Projectile.Fire(a.arrowPrefab, Body + dir * 0.4f, dir, S.Bow.Style.ArrowSpeed * speed, crit ? dmg * 2 : dmg, Team.Player, transform); if (!p) return null; ArrowsLoosed++;
            p.crit = crit; p.element = el; p.impactFx = WeaponFx.ImpactOf(el); p.pierce = S.Bow.pierce + pierce + (S.Skill("arrow_pierce") ? 2 : 0); if (size != 1f) p.transform.localScale *= size;
            WeaponFx.Trail(p.gameObject, el == Element.None ? c.color : WeaponFx.ElementColor(el), 0.1f * size); return p;
        }

        /// <summary>One finisher of the bow spends one arrow, however many she looses.</summary>
        void BowTrick(ComboDef c, float mul, bool first, bool lastCut)
        {
            var b = S.Bow; bool special = !string.IsNullOrEmpty(S.ammo) && S.InBag(S.ammo) > 0; string ammo = special ? S.ammo : ""; var el = Tip(ammo);
            if (!first) return; if (special) { S.Consume(ammo, 1, false); if (S.InBag(ammo) == 0) S.ammo = ""; } else if (S.arrows > 0) S.arrows--;
            Wear(S.bow, 1); Sfx.Play(b.kind == WeaponKind.Crossbow ? "crossbow_shot" : "bow_release"); var foe = Aim(8f); Vector2 dir = MouseAim.Active || MouseAim.Assisting ? AimDir : foe ? (foe.Body - Body).normalized : facing;
            switch (c.trick)
            {
                case "abanico": for (int i = 0; i < 5; i++) Loose(c, Turn(dir, (i - 2) * 11f), mul * 0.6f, el, 1); break;
                case "perforante": { var p = Loose(c, dir, mul, el, 9, 1.4f, 1.6f); if (p) { p.push = 9f; p.reel = 0.8f; } break; }
                case "rosa": for (int i = 0; i < 10; i++) Loose(c, Turn(dir, i * 36f), mul * 0.7f, el, 1); break;
                case "gracia": { var p = Loose(c, dir, mul * TrickMul(c, foe), el, 1, 1.6f, 1.9f); if (p) { p.push = 8f; p.reel = 1.2f; } WeaponFx.Play("impact", Body + dir * 0.7f, c.color, 1.6f, 20f, 121); break; }
                case "retirada": for (int i = 0; i < 3; i++) Loose(c, Turn(dir, (i - 1) * 7f), mul * 0.65f, el, 2, 1.2f); break;
                case "cepo": { var p = Loose(c, dir, mul, el, 0, 1.3f, 1.4f); if (p) { p.push = 0f; p.reel = 2.5f; } if (foe) foe.Bog(4f); break; }
                case "rafaga": StartCoroutine(Burst(c, dir, mul, el)); break;
                case "lluvia": StartCoroutine(RainOfArrows(c, foe ? (Vector2)foe.transform.position : (Vector2)transform.position + AimDir * AimReach(MouseAim.Active ? 6f : 3f), mul, el)); break;
                case "explosiva": StartCoroutine(Blast(c, foe, dir, mul, el)); break;
                default: Loose(c, dir, mul, el, 1); break;
            }
        }

        System.Collections.IEnumerator Burst(ComboDef c, Vector2 dir, float mul, Element el)
        {
            for (int i = 0; i < 6; i++) { Loose(c, Turn(dir, UnityEngine.Random.Range(-4f, 4f)), mul * 0.5f, el, 1, 1.25f); Sfx.Play("bow_release", 0.6f); yield return new WaitForSeconds(0.07f); }
        }

        void HurtAround(Vector2 at, float r, int dmg, Element el, float knock, HashSet<Health> done)
        {
            foreach (var col in Physics2D.OverlapCircleAll(at, r))
            {
                var h = col.GetComponentInParent<Health>(); if (h == null || h.IsDead || h.team == Team.Player || (done != null && !done.Add(h))) continue; var e = h.GetComponent<EnemyController>(); if (e != null && e.ally) continue;
                h.Damage(new DamageInfo { amount = dmg, direction = ((Vector2)h.transform.position - at).normalized, knockback = knock, source = Team.Player, heavy = true, element = el, attacker = transform, ranged = true });
            }
        }

        System.Collections.IEnumerator RainOfArrows(ComboDef c, Vector2 at, float mul, Element el)
        {
            var a = GameAssets.I; int dmg = Mathf.Max(1, Mathf.RoundToInt(S.ArrowDamage * mul * 0.45f * PlayerAbilities.DamageMul)); WeaponFx.Play("runes", at, c.color, 1.8f, 14f, 6);
            yield return new WaitForSeconds(0.25f);
            for (int i = 0; i < 14; i++) { StartCoroutine(Drop(a, i % 4 == 0 ? at : at + UnityEngine.Random.insideUnitCircle * 1.5f, dmg, el)); ArrowsLoosed++; yield return new WaitForSeconds(0.06f); }
        }

        System.Collections.IEnumerator Drop(GameAssets a, Vector2 at, int dmg, Element el)
        {
            var src = a != null && a.arrowPrefab ? a.arrowPrefab.GetComponentInChildren<SpriteRenderer>() : null; var go = new GameObject("flecha_lluvia"); var r = go.AddComponent<SpriteRenderer>(); if (src) { r.sprite = src.sprite; r.sharedMaterial = src.sharedMaterial; } r.sortingOrder = 122;
            go.transform.rotation = Quaternion.Euler(0, 0, -100f); for (float t = 0; t < 0.22f; t += Time.deltaTime) { go.transform.position = at + new Vector2(0.17f, 1f) * (6f * (1f - t / 0.22f)); yield return null; }
            go.transform.position = at + Vector2.up * 0.25f; r.sortingOrder = 6; HurtAround(at + Vector2.up * 0.2f, 0.6f, dmg, el, 2f, null); Fx.Spawn(FxKind.Dust, at, 5); Sfx.PlayAt("hit", at, 0.35f); yield return new WaitForSeconds(0.7f); Destroy(go);
        }

        System.Collections.IEnumerator Blast(ComboDef c, EnemyController foe, Vector2 dir, float mul, Element el)
        {
            var p = Loose(c, dir, mul * 0.3f, el == Element.None ? Element.Fire : el, 0, 1.1f, 1.5f); Vector2 last = Body + dir; float t0 = Time.time;
            while (p != null && Time.time - t0 < 0.8f) { last = p.transform.position; if (foe != null && Vector2.Distance(last, foe.Body) < 0.6f) break; yield return null; }
            if (p != null) Destroy(p.gameObject); HurtAround(last, 1.7f, Mathf.Max(1, Mathf.RoundToInt(S.ArrowDamage * mul * 0.9f * PlayerAbilities.DamageMul)), Element.Fire, 9f, new HashSet<Health>());
            Fx.Spawn(FxKind.Explosion, last, 120); WeaponFx.Play("fire", last, Color.white, 2.4f, 18f, 122); WeaponFx.Play("shockwave", last, c.color, 2f, 18f, 5); CameraFollow.Shake(0.22f, 0.14f); Sfx.Play("quake", 0.7f);
        }
    }
}
