using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The techniques of the Samurái, the Espadachina and the Caballero, and the witchcraft of the Maga (2026-12-27): on the L key
    /// like the other books. The three of steel pay with stamina; the Maga with mana.</summary>
    public partial class PlayerAbilities
    {
        /// <summary>The blows that need somebody near, and how near.</summary>
        static float NeedsFoe(string key) => key switch { "rayo" => 6.5f, "castigo_s" or "juicio_s" or "s_cien" or "w_lluvia" or "w_estrella" or "c_lluvia" or "w_eclipse" => 7.5f, "vida" or "m_espalda" or "b_sombras" or "w_sapo" or "s_petalos" => 6f, "m_soborno" or "b_final" => 5f, "c_desafio" => 5f, _ => 0f };

        static bool Guarding => Boon("s_junco") || Boon("b_guardia") || Boon("c_escudo") || Boon("w_reflejos");
        float _answerAt;
        /// <summary>A blow stopped by one of those guards is paid back to whoever is near.</summary>
        void Answer()
        {
            if (!Guarding || Time.time < _answerAt) return; _answerAt = Time.time + 0.15f; var e = Nearest(_p.Body, 2.4f, null); if (e == null) return;
            var d = Spellbook.Get(Boon("s_junco") ? "s_junco" : Boon("b_guardia") ? "b_guardia" : Boon("c_escudo") ? "c_escudo" : "w_reflejos"); BladeCut.Across(e.Body, (e.Body - _p.Body).normalized, 1.6f, d.color); Strike(d, e.health, Power(d.skill), 6f); e.Stagger(0.6f); Sfx.Play("riposte", 0.7f);
        }

        // ---------------------------------------------------------------- moving like steel
        /// <summary>He crosses the line in a blink, cutting everybody on it; his after-images fade behind.</summary>
        int DashCut(SpellDef d, Vector2 dir, float dist, float width, HashSet<Health> done = null, float mul = 1f)
        {
            Vector2 a = transform.position, b = FreePoint(a, dir, dist); done ??= new HashSet<Health>(); int n = 0, steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.6f)); int dmg = Mathf.Max(1, Mathf.RoundToInt(Power(d.skill) * mul));
            for (int i = 0; i <= steps; i++) { Vector2 at = Vector2.Lerp(a, b, i / (float)steps); if (i < steps) AfterImage.Leave(_p.BodyRenderer, at, d.color, 0.16f + 0.05f * i); n += HitArea(d.skill, at + Vector2.up * 0.4f, width, dmg, Element.None, 4f, done); }
            MoveTo(b); BladeCut.Between(a + Vector2.up * 0.45f, b + Vector2.up * 0.45f + dir * 0.6f, d.color, 0.2f); Sfx.Play("wpn_whiff"); CameraFollow.Shake(0.14f, 0.1f); return n;
        }

        void Cone(SpellDef d, float reach, float radius, float mul, HashSet<Health> done)
        {
            Vector2 at = _p.Body + _p.AimDir * reach; HitArea(d.skill, at, radius, Mathf.Max(1, Mathf.RoundToInt(Power(d.skill) * mul)), Element.None, 7f, done);
        }

        Projectile Crescent(SpellDef d, Vector2 dir, float size, float speed, int pierce)
        {
            var p = Shot(d, dir, speed, 1f); if (p == null) return null; p.pierce = pierce; p.life = 1.1f; foreach (var a in p.GetComponentsInChildren<Animator>()) a.enabled = false; foreach (var a in p.GetComponentsInChildren<SpriteAnim>()) a.enabled = false;
            var r = p.GetComponentInChildren<SpriteRenderer>(); if (r) { r.sprite = MoonSprite(); r.color = d.color; } p.transform.localScale = Vector3.one * size; return p;
        }

        static Sprite _moon;
        static Sprite MoonSprite()
        {
            if (_moon) return _moon; const int N = 24; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "luna_filo" };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float px = x - 10.5f, py = y - 11.5f, outer = Mathf.Sqrt(px * px + py * py), qx = px + 4.5f, inner = Mathf.Sqrt(qx * qx + py * py); bool on = outer <= 11.2f && inner > 10.6f && px > -4f;
                    t.SetPixel(x, y, !on ? Color.clear : outer > 10.2f ? new Color(0.75f, 0.75f, 0.75f) : Color.white);
                }
            t.Apply(); return _moon = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 16f);
        }

        static void Petals(Vector2 at, float r, Color c, int n) { for (int i = 0; i < n; i++) Petal.Drop(at + Random.insideUnitCircle * r, c); }

        IEnumerator Wounds(SpellDef d, Health h, float part)
        {
            int dmg = Mathf.Max(1, Mathf.RoundToInt(Power(d.skill) * part));
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.6f); if (h == null || h.IsDead) yield break; h.Damage(new DamageInfo { amount = dmg, source = Team.Player, dot = true, sure = true, attacker = transform }); Fx.Spawn(FxKind.Hit, (Vector2)h.transform.position + Vector2.up * 0.4f, 120); }
        }

        List<EnemyController> Around(float range, int most) { var done = new HashSet<Health>(); var l = new List<EnemyController>(); while (l.Count < most) { var e = Nearest(_p.Body, range, done); if (e == null) break; done.Add(e.health); l.Add(e); } return l; }

        IEnumerator RunTechnique(SpellDef d)
        {
            Vector2 dir = _p.AimDir; float r = d.skill.ability.radius * Wide(d.skill); var done = new HashSet<Health>();
            switch (d.key)
            {
                // ------------------------------------------------ Samurái
                case "s_iai": WeaponFx.Play("impact", _p.Body + dir * 0.4f, Color.white, 0.8f, 24f, 122); yield return new WaitForSeconds(0.08f); DashCut(d, dir, _p.AimReach(4.2f), 0.85f); Sfx.Play("riposte", 0.8f); break;
                case "s_luna": Crescent(d, dir, 1.35f, 12f, 8); BladeCut.Across(_p.Body + dir * 0.7f, Vector2.Perpendicular(dir), 1.8f, d.color); Sfx.Play("wpn_whiff"); break;
                case "s_kiai":
                    {
                        UIRoot.Popup(_p.Body + Vector2.up * 1.4f, "¡KIAAAI!", d.color); WeaponFx.Play("shockwave", transform.position, d.color, r * 1.2f, 16f, 5); WeaponFx.Play("legend", _p.Body, d.color, 1.8f, 18f, 121); CameraFollow.Shake(0.3f, 0.16f); Sfx.Play("boss_roar", 0.35f); Sfx.Play("quake", 0.5f);
                        HitArea(d.skill, _p.Body, r, Power(d.skill), Element.None, 10f, done); foreach (var e in Around(r, 12)) { if (e.isBoss) e.Stagger(0.2f); else e.Stun(1.8f); e.Bog(4f); } break;
                    }
                case "s_tifon":
                    for (int i = 0; i < 4; i++)
                    {
                        HitArea(d.skill, _p.Body, r, Power(d.skill), Element.None, 5f); _p.Face(Quaternion.Euler(0, 0, 90f * (i + 1)) * dir); if (i % 2 == 0) ComboArt.Effect(ComboDB.Get("torbellino"), _p.Body, dir, 0.95f);
                        WeaponFx.Play("shockwave", transform.position, d.color, r * 1.1f, 22f, 5); Sfx.Play("wpn_whiff", 0.8f); yield return new WaitForSeconds(0.13f);
                    }
                    _p.Face(dir); break;
                case "s_petalos": { var e = Nearest(_p.Body, 6f, null); if (e != null) StartCoroutine(PetalStorm(d, e.transform, r)); break; }
                case "s_cien":
                    {
                        // everybody he sees is cut first; the wounds open all at once when he sheathes
                        var l = Around(7.5f, 12); _p.health.SetInvulnerable(true); Vector2 home = transform.position; foreach (var e in l) if (!e.isBoss) e.Stagger(1.2f);
                        for (int i = 0; i < 12; i++) { var e = l[i % l.Count]; if (e == null || e.health.IsDead) continue; Vector2 s = Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Vector2.right; BladeCut.Across(e.Body, s, 2.2f, i % 3 == 0 ? Color.white : d.color); AfterImage.Leave(_p.BodyRenderer, (Vector2)e.transform.position + s * 0.8f, d.color, 0.25f); Sfx.Play("wpn_whiff", 0.5f); yield return new WaitForSeconds(0.045f); }
                        MoveTo(home); _p.health.SetInvulnerable(false); yield return new WaitForSeconds(0.18f); Sfx.Play("equip"); Sfx.Play("riposte"); CameraFollow.Shake(0.35f, 0.18f);
                        foreach (var e in l) if (e != null && !e.health.IsDead) { Strike(d, e.health, Power(d.skill), 7f); WeaponFx.Play("impact", e.Body, d.color, 1.9f, 20f, 122); Petals(e.Body, 0.5f, d.color, 4); } break;
                    }

                // ------------------------------------------------ Espadachina
                case "b_estocada": DashCut(d, dir, _p.AimReach(3.4f), 0.7f); WeaponFx.Play("impact", _p.Body + dir * 0.8f, d.color, 1.4f, 24f, 122); Sfx.Play("riposte", 0.6f); break;
                case "b_punzadas":
                    for (int i = 0; i < 8; i++)
                    {
                        dir = _p.AimDir; Vector2 off = Vector2.Perpendicular(dir) * Random.Range(-0.35f, 0.35f), a = _p.Body + off + dir * 0.3f; BladeCut.Between(a, a + dir * 1.7f, i % 2 == 0 ? Color.white : d.color, 0.1f); Cone(d, 1f, 0.85f, i == 7 ? 2.4f : 1f, new HashSet<Health>());
                        Sfx.Play("wpn_whiff", 0.45f); yield return new WaitForSeconds(0.055f);
                    }
                    CameraFollow.Shake(0.14f, 0.1f); break;
                case "b_rosa":
                    {
                        Petals(_p.Body, r, d.color, 22); ComboArt.Effect(ComboDB.Get("danza"), _p.Body, dir, 1f); HitArea(d.skill, _p.Body, r, Power(d.skill), Element.None, 6f, done); foreach (var h in done) StartCoroutine(Wounds(d, h, 0.25f));
                        WeaponFx.Play("shockwave", transform.position, d.color, r, 18f, 5); Sfx.Play("wpn_whiff"); Sfx.Play("magic_burst", 0.4f); break;
                    }
                case "b_finta":
                    {
                        Vector2 was = transform.position; AfterImage.Leave(_p.BodyRenderer, was, d.color, 0.9f); foreach (var e in Around(2.6f, 8)) { if (e.isBoss) e.Stagger(0.2f); else e.Stun(1.6f); e.Bog(3f); } MoveTo(FreePoint(was, -dir, 2.6f)); _p.Face(dir); HitArea(d.skill, was + Vector2.up * 0.4f, r, Power(d.skill), Element.None, 3f); Petals(was + Vector2.up * 0.4f, 0.7f, d.color, 8); Sfx.Play("roll"); break;
                    }
                case "b_viento": for (int i = 0; i < 3; i++) { Crescent(d, Quaternion.Euler(0, 0, (i - 1) * 16f) * _p.AimDir, 0.95f, 13f, 4); Sfx.Play("wpn_whiff", 0.7f); yield return new WaitForSeconds(0.09f); } break;
                case "b_sombras":
                    {
                        _p.health.SetInvulnerable(true); Vector2 home = transform.position; var l = Around(6f, 6);
                        foreach (var e in l)
                        {
                            if (e == null || e.health.IsDead) continue; Vector2 foe = e.transform.position, side = (foe - (Vector2)transform.position).normalized; if (side == Vector2.zero) side = dir; AfterImage.Leave(_p.BodyRenderer, transform.position, d.color, 0.35f); MoveTo(FreePoint(foe, side, 0.8f)); _p.Face(-side);
                            BladeCut.Across(e.Body, side, 2f, d.color); Strike(d, e.health, Power(d.skill), 4f); e.Stagger(0.6f); Sfx.Play("wpn_whiff"); yield return new WaitForSeconds(0.11f);
                        }
                        MoveTo(home); _p.health.SetInvulnerable(false); CameraFollow.Shake(0.16f, 0.1f); break;
                    }
                case "b_final":
                    {
                        var e = Nearest(_p.Body, 5f, null); if (e == null) break; Vector2 side = ((Vector2)e.transform.position - (Vector2)transform.position).normalized; if (side == Vector2.zero) side = dir; _p.Face(side); e.Stagger(0.8f); WeaponFx.Play("impact", _p.Body + side * 0.5f, Color.white, 1.2f, 20f, 122); yield return new WaitForSeconds(0.22f);
                        if (e == null || e.health.IsDead) break; AfterImage.Leave(_p.BodyRenderer, transform.position, d.color, 0.5f); Vector2 from = _p.Body; MoveTo(FreePoint(e.transform.position, side, 0.9f)); BladeCut.Between(from, _p.Body + side * 0.8f, d.color, 0.32f); bool low = e.health.hp <= e.health.maxHP * 0.4f;
                        Strike(d, e.health, Mathf.RoundToInt(Power(d.skill) * (low ? 1.6f : 1f)), 9f); Petals(e.Body, 0.9f, d.color, 26); WeaponFx.Play("legend", e.Body, d.color, 2.2f, 18f, 122); CameraFollow.Shake(0.34f, 0.18f); Sfx.Play("riposte"); if (low) UIRoot.Popup(e.Body + Vector2.up * 1.2f, "¡TELÓN!", d.color); break;
                    }

                // ------------------------------------------------ Caballero
                case "c_carga":
                    { int n = DashCut(d, dir, _p.AimReach(3.6f), 0.95f, done); foreach (var h in done) { var e = h ? h.GetComponent<EnemyController>() : null; if (e) e.Stagger(0.9f); } WeaponFx.Play("shockwave", transform.position, d.color, 1.5f, 18f, 5); if (n > 0) { CameraFollow.Shake(0.22f, 0.12f); Sfx.Play("guard_break", 0.7f); } break; }
                case "c_tajo":
                    { ComboArt.Effect(ComboDB.Get("cadena"), _p.Body + dir * r * 0.7f, dir, 1.25f); Cone(d, r * 0.7f, r, 1f, done); foreach (var h in done) { var e = h ? h.GetComponent<EnemyController>() : null; if (e) { e.shielded = false; e.Stagger(0.6f); } } CameraFollow.Shake(0.2f, 0.12f); Sfx.Play("wpn_whiff"); break; }
                case "c_desafio":
                    {
                        UIRoot.Popup(_p.Body + Vector2.up * 1.4f, "¡A MÍ!", d.color); Sfx.Play("boss_roar", 0.3f); WeaponFx.Play("shockwave", transform.position, d.color, 2.6f, 16f, 5); var l = Around(5f, 8);
                        for (float t = 0; t < 0.3f; t += Time.deltaTime) { foreach (var e in l) { if (e == null || e.isBoss || e.health.IsDead) continue; Vector2 pos = e.transform.position, to = Vector2.MoveTowards(pos, transform.position, 9f * Time.deltaTime); if (Vector2.Distance(pos, transform.position) < 1.1f || (WorldInfo.Current != null && !WorldInfo.Current.Walkable(to))) continue; e.Stagger(0.2f); var rb = e.GetComponent<Rigidbody2D>(); if (rb) rb.position = to; e.transform.position = to; } yield return null; }
                        foreach (var e in l) if (e != null && !e.health.IsDead) { Strike(d, e.health, Power(d.skill), 1f); if (!e.isBoss) e.Stun(1.4f); } break;
                    }
                case "c_onda": Crescent(d, dir, 1.6f, 11f, 10); Sfx.Play("wpn_whiff"); Sfx.Play("magic_burst", 0.4f); CameraFollow.Shake(0.12f, 0.08f); break;
                case "c_aire": Mend(d, 0.3f); _p.RestoreStamina(); WeaponFx.Play("holy", _p.Body, Color.white, 1.6f, 18f, 121); Sfx.Play("magic_burst", 0.5f); break;
                case "c_clavada": StartCoroutine(PlantedSword(d, FreePoint(transform.position, dir, 0.8f), r)); break;
                case "c_lluvia": foreach (var e in Around(7.5f, 10)) { StartCoroutine(FallingSword(d, e)); yield return new WaitForSeconds(0.09f); } break;

                // ------------------------------------------------ Maga
                case "w_estrella": { var e = Nearest(_p.Body, 7.5f, null); if (e != null) StartCoroutine(Star(d, e.transform.position, r)); break; }
                case "w_mariposas":
                    for (int i = 0; i < 5; i++) { var p = Shot(d, Quaternion.Euler(0, 0, (i - 2) * 40f) * _p.AimDir, 4.5f, 0.9f); if (p) { p.life = 4f; p.gameObject.AddComponent<SpellSeeker>(); Flutter.On(p); } Sfx.Play("magic_bolt", 0.35f); yield return new WaitForSeconds(0.05f); }
                    break;
                case "w_beso": Mend(d, 0.22f, 4f); S.Mana += 4; WeaponFx.Play("legend", _p.Body, d.color, 1.6f, 18f, 121); Petals(_p.Body, 0.8f, d.color, 14); Sfx.Play("magic_burst", 0.5f); break;
                case "w_sueno":
                    {
                        Vector2 at = FreePoint(transform.position, dir, _p.AimReach(2.4f)); Petals(at, r, d.color, 26); WeaponFx.Play("runes", at, d.color, r * 1.2f, 12f, 6); HitArea(d.skill, at, r, Power(d.skill), Element.None, 0f, done); Sfx.Play("magic_charge", 0.7f);
                        foreach (var h in done) { var e = h ? h.GetComponent<EnemyController>() : null; if (e && !h.IsDead) { e.Stun(e.isBoss ? 0.8f : 3.2f); e.Bog(5f); UIRoot.Popup(e.Body + Vector2.up, "Zzz", d.color); } } break;
                    }
                case "w_rosas": StartCoroutine(Garden(d, FreePoint(transform.position, dir, _p.AimReach(2.6f)), r)); break;
                case "w_sapo": { var e = Nearest(_p.Body, 6f, null); if (e != null) { SpellZap.Between(_p.Body, e.Body, d.color); StartCoroutine(Toad(d, e)); } break; }
                case "w_lluvia": for (int i = 0; i < 12; i++) { var l = Around(7.5f, 12); if (l.Count == 0) break; StartCoroutine(Star(d, (Vector2)l[i % l.Count].transform.position + Random.insideUnitCircle * 0.3f, r)); yield return new WaitForSeconds(0.09f); } break;
                case "w_eclipse": yield return Eclipse(d); break;
            }
        }

        IEnumerator PetalStorm(SpellDef d, Transform foe, float r)
        {
            Vector2 at = foe.position; float until = Time.time + d.skill.ability.seconds * Long(d.skill);
            while (Time.time < until && _p != null) { if (foe) at = Vector2.MoveTowards(at, foe.position, 0.7f); Petals(at + Vector2.up * 0.4f, r, d.color, 9); for (int k = 0; k < 2; k++) BladeCut.Across(at + Vector2.up * 0.4f + Random.insideUnitCircle * r * 0.5f, Random.insideUnitCircle.normalized, 1.5f, d.color); HitArea(d.skill, at, r, Power(d.skill), Element.None, 1f); Sfx.PlayAt("wpn_whiff", at, 0.5f); yield return new WaitForSeconds(0.4f); }
        }

        static readonly string[] SwordArt = { "...KKK...", "...KYK...", "...KBK...", "...KBK...", ".KKKBKKK.", "KYYYYYYYK", ".KKKKKKK.", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWSK..", "...KWK...", "....K...." };

        IEnumerator PlantedSword(SpellDef d, Vector2 at, float r)
        {
            var go = Leave(Prop("espada", SwordArt), at, 121); go.transform.localScale = Vector3.one * 1.4f; Sfx.Play("guard_break", 0.7f);
            for (int i = 0; i < 4; i++) { HitArea(d.skill, at, r, Power(d.skill), Element.None, 6f); WeaponFx.Play("shockwave", at, d.color, r * 1.2f, 16f, 5); for (int k = 0; k < 4; k++) Fx.Spawn(FxKind.Dust, at + Random.insideUnitCircle * r * 0.7f, 5); CameraFollow.Shake(0.16f, 0.1f); Sfx.PlayAt("quake", at, 0.5f); yield return new WaitForSeconds(0.6f); }
            Destroy(go);
        }

        IEnumerator FallingSword(SpellDef d, EnemyController e)
        {
            Vector2 at = e.transform.position; var go = Leave(Prop("espada", SwordArt), at + Vector2.up * 6f, 122); go.transform.localScale = Vector3.one * 1.3f; WeaponFx.Play("runes", at, d.color, 1f, 16f, 6);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.28f) { if (e != null && !e.health.IsDead) at = e.transform.position; go.transform.position = at + Vector2.up * 6f * (1f - t * t); yield return null; }
            go.transform.position = at; go.GetComponent<SpriteRenderer>().sortingOrder = 7; HitArea(d.skill, at + Vector2.up * 0.3f, 0.75f, Power(d.skill), Element.None, 5f); WeaponFx.Play("shockwave", at, d.color, 1.1f, 18f, 5); WeaponFx.Play("impact", at + Vector2.up * 0.4f, d.color, 1.4f, 20f, 122); CameraFollow.Shake(0.14f, 0.1f); Sfx.PlayAt("block", at, 0.8f); yield return new WaitForSeconds(0.8f); Destroy(go);
        }

        static readonly string[] StarArt = { "....K....", "...KYK...", "KKKKWKKKK", "KYYWWWYYK", ".KYWWWYK.", "..KWWWK..", ".KYYKYYK.", ".KYK.KYK.", ".KK...KK." };
        IEnumerator Star(SpellDef d, Vector2 at, float r)
        {
            Vector2 from = at + new Vector2(-2.6f, 6f); var go = Leave(Prop("estrella", StarArt), from, 122); go.transform.localScale = Vector3.one * 1.2f; WeaponFx.Trail(go, d.color, 0.3f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.38f) { go.transform.position = Vector2.Lerp(from, at, t * t); go.transform.Rotate(0, 0, 540f * Time.deltaTime); yield return null; }
            Destroy(go); HitArea(d.skill, at + Vector2.up * 0.3f, r, Power(d.skill), Element.None, 6f); WeaponFx.Play("legend", at + Vector2.up * 0.3f, d.color, r * 1.6f, 20f, 122); WeaponFx.Play("shockwave", at, d.color, r * 1.2f, 18f, 5); CameraFollow.Shake(0.12f, 0.08f); Sfx.PlayAt("magic_burst", at, 0.7f);
        }

        static readonly string[] RoseArt = { "..KKKK..", ".KRRRRK.", "KRRYYRRK", "KRYRRYRK", ".KRRRRK.", "..KKKK..", "...Kg...", ".gKKg...", "..gKgg..", "...Kg..." };
        IEnumerator Garden(SpellDef d, Vector2 at, float r)
        {
            var l = new List<GameObject>(); for (int i = 0; i < 9; i++) { float a = i * 2.4f, q = r * Mathf.Sqrt((i + 0.5f) / 9f); l.Add(Leave(Prop("rosa", RoseArt), at + new Vector2(Mathf.Cos(a) * q, Mathf.Sin(a) * q * 0.7f), 6)); } Sfx.Play("summon", 0.6f);
            float until = Time.time + d.skill.ability.seconds * Long(d.skill); var done = new HashSet<Health>();
            while (Time.time < until && _p != null) { done.Clear(); HitArea(d.skill, at, r, Power(d.skill), Element.Venom, 0f, done); foreach (var h in done) { var e = h ? h.GetComponent<EnemyController>() : null; if (e) e.Bog(1.2f); } Petals(at, r, d.color, 5); yield return new WaitForSeconds(0.6f); }
            foreach (var g in l) Destroy(g);
        }

        static readonly string[] ToadArt = { "..KK...KK..", ".KWKK.KWKK.", ".KTTKKKTTK.", "KTTTTTTTTTK", "KTKTTTTTKTK", "KTTKKKKKTTK", ".KTTTTTTTK.", "KtKTTTTTKtK", "KttKKKKKttK", ".KK.....KK." };
        /// <summary>She turns him into a toad for a while: he only hops. The great ones just feel ill.</summary>
        IEnumerator Toad(SpellDef d, EnemyController e)
        {
            WeaponFx.Play("legend", e.Body, d.color, 1.8f, 18f, 122); Sfx.Play("summon", 0.7f); Strike(d, e.health, Power(d.skill), 0f); if (e.isBoss) { e.Stagger(0.2f); e.Bog(6f); yield break; }
            float time = 4.5f; e.Stun(time); e.Bog(time + 2f); var sr = e.GetComponentInChildren<SpriteRenderer>(); if (sr == null) yield break; var go = Leave(Prop("sapo", ToadArt), e.transform.position, sr.sortingOrder); UIRoot.Say(go.transform, "¿Croac?", 1.8f); float until = Time.time + time;
            while (Time.time < until && e != null && !e.health.IsDead) { sr.enabled = false; go.transform.position = (Vector2)e.transform.position + Vector2.up * Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.25f; yield return null; }
            if (sr != null) sr.enabled = true; if (go) { WeaponFx.Play("impact", go.transform.position, d.color, 1.2f, 20f, 122); Destroy(go); }
        }

        IEnumerator Eclipse(SpellDef d)
        {
            var l = Around(7.5f, 14); Vector2 up = _p.Body + Vector2.up * 2.6f; Sfx.Play("boss_phase", 0.5f); foreach (var e in l) { e.Bog(4f); if (!e.isBoss) e.Stagger(1f); }
            for (int i = 0; i < 4; i++) { WeaponFx.Play("arcane", up, d.color, 1.6f + i * 0.5f, 18f, 122); foreach (var e in l) if (e != null) SpellZap.Between(e.Body, up, d.color); yield return new WaitForSeconds(0.16f); }
            int n = 0; foreach (var e in l) if (e != null && !e.health.IsDead) { SpellZap.Between(up, e.Body, Color.white); Strike(d, e.health, Power(d.skill), 8f); WeaponFx.Play("legend", e.Body, d.color, 1.8f, 18f, 122); n++; }
            WeaponFx.Play("shockwave", transform.position, d.color, 4f, 14f, 5); CameraFollow.Shake(0.4f, 0.18f); Sfx.Play("quake"); if (n > 0) Mend(d, Mathf.Min(0.3f, 0.05f * n));
        }
    }

    /// <summary>A straight, clean cut in the air that thins out and is gone.</summary>
    public class BladeCut : MonoBehaviour
    {
        static Material _mat; LineRenderer _l; float _t, _w; Color _c;
        public static void Across(Vector2 at, Vector2 dir, float length, Color c) => Between(at - dir * length * 0.5f, at + dir * length * 0.5f, c, 0.13f);
        public static void Between(Vector2 a, Vector2 b, Color c, float width)
        {
            if (_mat == null) { var sh = Shader.Find("Sprites/Default"); if (sh == null) return; _mat = new Material(sh); }
            var z = new GameObject("corte").AddComponent<BladeCut>(); z._c = c; z._w = width; z._l = z.gameObject.AddComponent<LineRenderer>(); z._l.sharedMaterial = _mat; z._l.sortingOrder = 122; z._l.positionCount = 3; z._l.SetPosition(0, a); z._l.SetPosition(1, (a + b) * 0.5f); z._l.SetPosition(2, b); z.Draw();
        }
        void Draw() { float k = 1f - _t / 0.2f; _l.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.6f, _w * k), new Keyframe(1, 0)); var w = Color.Lerp(Color.white, _c, 1f - k * 0.6f); w.a = k; _l.startColor = _l.endColor = w; }
        void Update() { _t += Time.deltaTime; if (_t >= 0.2f) { Destroy(gameObject); return; } Draw(); }
    }

    /// <summary>What the eye keeps of somebody who is no longer there.</summary>
    public class AfterImage : MonoBehaviour
    {
        SpriteRenderer _r; float _t, _life; Color _c;
        public static void Leave(SpriteRenderer of, Vector2 feet, Color c, float life)
        {
            if (of == null || of.sprite == null) return; var a = new GameObject("reflejo").AddComponent<AfterImage>(); a._r = a.gameObject.AddComponent<SpriteRenderer>(); a._r.sprite = of.sprite; a._r.flipX = of.flipX; a._r.sortingOrder = of.sortingOrder - 1; a._life = life; a._c = c;
            a.transform.localScale = of.transform.lossyScale; a.transform.position = feet + ((Vector2)of.transform.position - (Vector2)of.transform.root.position); a.Update();
        }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { Destroy(gameObject); return; } _c.a = 0.6f * (1f - _t / _life); _r.color = _c; }
    }

    /// <summary>A petal that swings as it falls.</summary>
    public class Petal : MonoBehaviour
    {
        static Sprite _s; SpriteRenderer _r; float _t, _life, _seed; Vector3 _at; Color _c;
        public static void Drop(Vector2 at, Color c)
        {
            if (_s == null) { var t = new Texture2D(3, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < 2; y++) for (int x = 0; x < 3; x++) t.SetPixel(x, y, (x == 0 && y == 0) || (x == 2 && y == 1) ? Color.clear : Color.white); t.Apply(); _s = Sprite.Create(t, new Rect(0, 0, 3, 2), new Vector2(0.5f, 0.5f), 16f); }
            var p = new GameObject("petalo").AddComponent<Petal>(); p._r = p.gameObject.AddComponent<SpriteRenderer>(); p._r.sprite = _s; p._r.sortingOrder = 121; p._at = at; p._c = Color.Lerp(c, Color.white, Random.value * 0.4f); p._life = Random.Range(0.6f, 1.1f); p._seed = Random.value * 9f; p.Update();
        }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { Destroy(gameObject); return; } transform.position = _at + new Vector3(Mathf.Sin(_t * 6f + _seed) * 0.25f, 0.5f - _t * 0.9f, 0f); transform.rotation = Quaternion.Euler(0, 0, _t * 260f + _seed * 40f); _c.a = Mathf.Clamp01((_life - _t) * 4f); _r.color = _c; }
    }

    /// <summary>A butterfly instead of a ball of light: two wings that beat.</summary>
    public class Flutter : MonoBehaviour
    {
        static Sprite _open, _shut; SpriteRenderer _r;
        static Sprite Make(params string[] rows) { int w = rows[0].Length, h = rows.Length; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { char c = rows[h - 1 - y][x]; t.SetPixel(x, y, c == 'W' ? Color.white : c == 's' ? new Color(0.7f, 0.7f, 0.7f) : c == 'K' ? new Color(0.15f, 0.1f, 0.15f) : Color.clear); } t.Apply(); return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f); }
        public static void On(Projectile p)
        {
            if (_open == null) { _open = Make("WW...WW", "WsW.WsW", "WWWKWWW", ".WsKsW.", ".WW.WW."); _shut = Make("..W.W..", "..WKW..", "..WKW..", "..sKs..", "..W.W.."); }
            foreach (var a in p.GetComponentsInChildren<Animator>()) a.enabled = false; foreach (var a in p.GetComponentsInChildren<SpriteAnim>()) a.enabled = false; var f = p.gameObject.AddComponent<Flutter>(); f._r = p.GetComponentInChildren<SpriteRenderer>();
        }
        void LateUpdate() { if (_r) { _r.sprite = Mathf.Repeat(Time.time * 9f, 2f) < 1f ? _open : _shut; _r.transform.rotation = Quaternion.identity; } }
    }
}
