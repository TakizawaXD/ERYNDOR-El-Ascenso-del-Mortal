using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The Sacerdotisa's prayers (2026-12-27): on the L key like the Mago's spells. Half of them heal, all the light burns.</summary>
    public partial class PlayerAbilities
    {
        float _faithTick; bool _watching;

        /// <summary>The light bites harder on the dead and the demons.</summary>
        public static float HolyEdge(EnemyController e) => e != null && (EnemyBarks.VoiceOf(e) is EnemyBarks.Voice.Undead or EnemyBarks.Voice.Demon) ? 1.4f : 1f;

        /// <summary>Heals her a part of her life, and the allies beside her.</summary>
        int Mend(SpellDef d, float part, float around = 0f)
        {
            float grow = Scaling.Of(S, d.skill).dmgMul; int n = _p.health.Heal(Mathf.Max(1, Mathf.RoundToInt(_p.health.maxHP * part * Mathf.Min(1.6f, grow)))); if (n > 0) UIRoot.Popup(_p.Body + Vector2.up * 0.6f, "+" + n, new Color32(0x8a, 0xf0, 0x8a, 0xff));
            Fx.Spawn(FxKind.Heal, _p.Body); if (around <= 0f) return n;
            foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (h == _p.health || h.IsDead || h.intercept != null || Vector2.Distance(h.transform.position, transform.position) > around) continue; var e = h.GetComponent<EnemyController>(); if (h.team != Team.Player && (e == null || !e.ally)) continue;
                h.Heal(Mathf.Max(1, Mathf.RoundToInt(h.maxHP * part))); Fx.Spawn(FxKind.Heal, (Vector2)h.transform.position + Vector2.up * 0.4f);
            }
            return n;
        }

        void PrayerTick()
        {
            if (!_watching) { _watching = true; _p.health.beforeDeath = Miracle; }
            if ((Boon("fe") || Boon("w_luna")) && Time.time >= _faithTick) { _faithTick = Time.time + 1.5f; _p.health.Heal(Mathf.Max(1, _p.health.maxHP / 40)); }
        }

        /// <summary>Milagro: death passes her by, once.</summary>
        bool Miracle(DamageInfo hit)
        {
            string key = Boon("milagro") ? "milagro" : Boon("s_ultimo") ? "s_ultimo" : null; if (key == null) return false; _boons[key] = 0f; _p.health.Heal(1); StartCoroutine(Rise(key)); return true;
        }
        IEnumerator Rise(string key)
        {
            _p.health.SetInvulnerable(true); yield return null; _p.health.hp = 1; Mend(Spellbook.Get(key), 0.5f); var c = Spellbook.Get(key).color; bool holy = key == "milagro"; var blow = Spellbook.Get(holy ? "nova_s" : key).skill;
            UIRoot.Popup(_p.Body + Vector2.up, holy ? "¡MILAGRO!" : "¡AÚN NO!", c); WeaponFx.Play("holy", _p.Body, Color.white, 2.6f, 16f, 122); WeaponFx.Play("legend", _p.Body, c, 2.4f, 16f, 121); CameraFollow.Shake(0.3f, 0.2f); Sfx.Play("magic_burst");
            HitArea(blow, _p.Body, 2.4f, Power(blow), holy ? Element.Holy : Element.None, 14f); yield return new WaitForSeconds(1.5f); _p.health.SetInvulnerable(false);
        }

        /// <summary>A shaft of light falls upon somebody.</summary>
        void Shaft(SpellDef d, EnemyController e, float mul = 1f)
        {
            Vector2 at = (Vector2)e.transform.position + Vector2.up * 0.4f; SpellZap.Between(at + new Vector2(0.4f, 5f), at, d.color); SpellZap.Between(at + new Vector2(-0.2f, 5f), at, Color.white);
            Strike(d, e.health, Mathf.Max(1, Mathf.RoundToInt(Power(d.skill) * mul * HolyEdge(e))), 5f); WeaponFx.Play("holy", at, Color.white, 1.5f, 20f, 121); Sfx.PlayAt("magic_burst", at, 0.6f);
        }

        IEnumerator RunPrayer(SpellDef d)
        {
            switch (d.key)
            {
                case "luz":
                    Mend(d, 0.25f, 5f); WeaponFx.Play("holy", _p.Body, Color.white, 1.9f, 18f, 121); WeaponFx.Play("shockwave", transform.position, d.color, 1.8f, 16f, 5); Sfx.Play("magic_burst", 0.6f); break;
                case "castigo_s":
                    { var e = Nearest(_p.Body, 7.5f, null); if (e != null) { Shaft(d, e); CameraFollow.Shake(0.14f, 0.08f); } break; }
                case "nova_s":
                    {
                        float r = d.skill.ability.radius * Wide(d.skill); int n = HitArea(d.skill, _p.Body, r, Power(d.skill), Element.Holy, 9f); WeaponFx.Play("holy", _p.Body, Color.white, 2.6f, 20f, 121); WeaponFx.Play("shockwave", transform.position, d.color, r * 1.1f, 18f, 5);
                        CameraFollow.Shake(0.16f, 0.1f); Sfx.Play("magic_burst"); if (n > 0) Mend(d, Mathf.Min(0.2f, 0.05f * n)); break;
                    }
                case "lanza_s":
                    { var p = Shot(d, _p.AimDir, 13f, 1.8f); if (p) { p.pierce = 6; p.transform.localScale = Vector3.Scale(p.transform.localScale, new Vector3(1.7f, 0.7f, 1f)); } WeaponFx.Play("holy", _p.Body + _p.AimDir * 0.5f, Color.white, 1.1f, 22f, 121); Sfx.Play("magic_burst", 0.8f); break; }
                case "santuario": StartCoroutine(Sanctuary(d)); break;
                case "vida":
                    {
                        var done = new HashSet<Health>(); int got = 0;
                        for (int i = 0; i < 3; i++)
                        {
                            var e = Nearest(_p.Body, 6f, done); if (e == null) break; done.Add(e.health); int hp = e.health.hp; Strike(d, e.health, Mathf.Max(1, Mathf.RoundToInt(Power(d.skill) * HolyEdge(e))), 1f); got += Mathf.Max(0, hp - e.health.hp);
                            SpellZap.Between(e.Body, _p.Body, d.color); WeaponFx.Play("impact", e.Body, d.color, 1.2f, 20f, 121); Sfx.PlayAt("magic_bolt", e.Body, 0.7f); yield return new WaitForSeconds(0.1f);
                        }
                        if (got > 0) Mend(d, Mathf.Clamp(got * 0.4f / Mathf.Max(1, _p.health.maxHP), 0.04f, 0.3f)); break;
                    }
                case "juicio_s":
                    {
                        var done = new HashSet<Health>(); CameraFollow.Shake(0.4f, 0.12f); Sfx.Play("boss_phase", 0.4f);
                        for (int i = 0; i < 10; i++) { var e = Nearest(_p.Body, 8f, done); if (e == null) break; done.Add(e.health); Shaft(d, e); yield return new WaitForSeconds(0.08f); }
                        break;
                    }
            }
        }

        IEnumerator Sanctuary(SpellDef d)
        {
            Vector2 at = transform.position; float r = d.skill.ability.radius * Wide(d.skill), until = Time.time + d.skill.ability.seconds * Long(d.skill); Sfx.Play("summon", 0.6f);
            while (Time.time < until && _p != null && !_p.health.IsDead)
            {
                WeaponFx.Play("runes", at, d.color, r * 1.2f, 12f, 6); WeaponFx.Play("holy", at + Random.insideUnitCircle * r * 0.7f, Color.white, 1f, 18f, 121); HitArea(d.skill, at, r, Power(d.skill), Element.Holy, 2f);
                if (Vector2.Distance(transform.position, at) <= r) Mend(d, 0.04f); yield return new WaitForSeconds(0.75f);
            }
        }
    }
}
