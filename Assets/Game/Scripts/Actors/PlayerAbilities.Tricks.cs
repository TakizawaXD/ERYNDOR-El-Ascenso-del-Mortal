using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The Mercenario's tricks (2026-12-27): on the L key like the other books, but paid with stamina (and one with coins).</summary>
    public partial class PlayerAbilities
    {
        /// <summary>A bribe costs more the better you are.</summary>
        public static int BribeOf(PlayerState s) => 5 + s.level;

        IEnumerator RunTrick(SpellDef d)
        {
            var dir = _p.AimDir; float r = d.skill.ability.radius * Wide(d.skill);
            switch (d.key)
            {
                case "m_dagas":
                    for (int i = 0; i < 7; i++) { var p = Knife(Quaternion.Euler(0, 0, (i - 3) * 11f) * dir, Power(d.skill)); if (p) p.life = 0.8f; if (i % 2 == 0) Sfx.Play("wpn_whiff", 0.6f); yield return new WaitForSeconds(0.02f); }
                    break;
                case "m_veneno": yield return Toss(d, 3f); { Vector2 at = _tossed; StartCoroutine(Cloud(d, at, r)); } break;
                case "m_bomba":
                    yield return Toss(d, 3.4f); Fx.Spawn(FxKind.Explosion, _tossed, 120); WeaponFx.Play("fire", _tossed, Color.white, 2.2f, 18f, 122); WeaponFx.Play("shockwave", _tossed, d.color, 2f, 18f, 5); HitArea(d.skill, _tossed, r, Power(d.skill), Element.Fire, 9f); CameraFollow.Shake(0.22f, 0.12f); Sfx.Play("quake", 0.7f); break;
                case "m_trampa": StartCoroutine(BearTrap(d, FreePoint(transform.position, dir, 1.1f))); break;
                case "m_barril": StartCoroutine(Barrel(d, FreePoint(transform.position, dir, 1.2f), r)); break;
                case "m_espalda":
                    {
                        var e = Nearest(_p.Body, 6f, null); if (e == null) break; Vector2 foe = e.transform.position, side = (foe - (Vector2)transform.position).normalized, at = FreePoint(foe, side, 0.9f); for (int i = 0; i < 5; i++) Fx.Spawn(FxKind.Dust, _p.Body + Random.insideUnitCircle * 0.5f, 121);
                        var rb = _p.GetComponent<Rigidbody2D>(); if (rb) rb.position = at; _p.transform.position = at; _p.Face(((Vector2)e.transform.position - at).normalized); WeaponFx.Play("impact", e.Body, d.color, 1.8f, 20f, 122); Strike(d, e.health, Power(d.skill), 4f); e.Stagger(0.8f); Sfx.Play("wpn_whiff"); CameraFollow.Shake(0.12f, 0.08f); break;
                    }
                case "m_soborno":
                    {
                        var e = Nearest(_p.Body, 5f, null); if (e == null) break; int pay = BribeOf(S); if (S.coins < pay) { UIRoot.Popup(_p.Body + Vector2.up, $"FALTAN {pay - S.coins} MONEDAS", UIRoot.Red); break; }
                        S.coins -= pay; e.Stun(e.isBoss ? 1.2f : 4.5f); e.Bog(8f); UIRoot.Popup(e.Body + Vector2.up * 0.8f, "-" + pay + " MONEDAS", UIRoot.Gold); UIRoot.Say(e.transform, e.isBoss ? "¿Solo eso?" : "Bueno... no he visto nada.", 2.2f); Sfx.Play("coin"); break;
                    }
            }
        }

        Projectile Knife(Vector2 dir, int dmg)
        {
            var a = GameAssets.I; if (a == null) return null; var p = Projectile.Fire(a.arrowPrefab, _p.Body + dir * 0.4f, dir, 11f, dmg, Team.Player, transform); if (p == null) return null;
            var sr = p.GetComponentInChildren<SpriteRenderer>(); if (sr) sr.sprite = PlayerController.Dagger(); p.arrow = false; WeaponFx.Trail(p.gameObject, new Color(0.8f, 0.9f, 1f), 0.08f); return p;
        }

        // ---- things thrown and left behind, drawn with a few pixels
        static readonly Dictionary<string, Sprite> _props = new Dictionary<string, Sprite>();
        static Sprite Prop(string key, params string[] rows)
        {
            if (_props.TryGetValue(key, out var s) && s) return s; int w = rows[0].Length, h = rows.Length; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "prop_" + key };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    char c = rows[h - 1 - y][x]; t.SetPixel(x, y, c == 'K' ? new Color32(0x1f, 0x1a, 0x1a, 255) : c == 'W' ? new Color32(0xc5, 0xd0, 0xd5, 255) : c == 'S' ? new Color32(0x7f, 0x90, 0x9a, 255) : c == 'B' ? new Color32(0x8d, 0x65, 0x34, 255) : c == 'b' ? new Color32(0x5a, 0x3a, 0x22, 255)
                        : c == 'T' ? new Color32(0x4a, 0xb8, 0xa4, 255) : c == 't' ? new Color32(0x2c, 0x78, 0x74, 255) : c == 'G' ? new Color32(0x8c, 0xd8, 0x4a, 255) : c == 'g' ? new Color32(0x4c, 0x8a, 0x30, 255) : c == 'R' ? new Color32(0xd8, 0x48, 0x30, 255) : c == 'Y' ? new Color32(0xff, 0xd0, 0x5a, 255) : new Color32(0, 0, 0, 0));
                }
            t.Apply(); return _props[key] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 16f);
        }
        static readonly string[] FlaskArt = { "..KK..", "..BK..", ".KGGK.", "KGGGgK", "KGGggK", ".KKKK." }, BombArt = { "....Y.", "...K..", ".KKSK.", "KSWKKK", "KKKKKK", ".KKKK." };
        static readonly string[] TrapOpen = { "K.K.K.K.K", "WKWKWKWKW", "KSSSSSSSK", ".KKKKKKK." }, TrapShut = { "..KWWK...", ".KWKKWK..", ".KSWWSK..", ".KKKKKK.." };
        static readonly string[] BarrelArt = { "....YR...", "...K.....", ".KKKKKKK.", "KBBBBBBbK", "KSSSSSSSK", "KBBRRBBbK", "KBBRRBBbK", "KSSSSSSSK", "KBBBBBBbK", ".KKKKKKK." };

        static GameObject Leave(Sprite s, Vector2 at, int order) { var go = new GameObject(s.texture.name); go.transform.position = at; var r = go.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; return go; }

        Vector2 _tossed;
        IEnumerator Toss(SpellDef d, float dist)
        {
            var e = Nearest(_p.Body, dist + 1.5f, null); Vector2 a = _p.Body, b = e != null && Vector2.Dot(((Vector2)e.transform.position - a).normalized, _p.AimDir) > 0.3f ? (Vector2)e.transform.position : FreePoint(transform.position, _p.AimDir, _p.AimReach(dist));
            var go = Leave(d.key == "m_bomba" ? Prop("bomba", BombArt) : Prop("frasco", FlaskArt), a, 121); Sfx.Play("wpn_whiff", 0.7f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.32f) { go.transform.position = Vector2.Lerp(a, b, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 1.1f); go.transform.Rotate(0, 0, -720f * Time.deltaTime); yield return null; }
            Destroy(go); _tossed = b;
        }

        IEnumerator Cloud(SpellDef d, Vector2 at, float r)
        {
            float until = Time.time + d.skill.ability.seconds; Sfx.PlayAt("hit", at, 0.6f);
            while (Time.time < until && _p != null) { for (int i = 0; i < 4; i++) Burst(at + Random.insideUnitCircle * r * 0.8f, Element.Venom, 0.8f); WeaponFx.Play("runes", at, d.color, r, 10f, 6); HitArea(d.skill, at, r, Power(d.skill), Element.Venom, 0f); yield return new WaitForSeconds(0.6f); }
        }

        IEnumerator BearTrap(SpellDef d, Vector2 at)
        {
            var go = Leave(Prop("cepo", TrapOpen), at, 5); Sfx.Play("equip", 0.6f); float until = Time.time + 25f; EnemyController e = null;
            while (Time.time < until && e == null) { yield return new WaitForSeconds(0.08f); foreach (var x in EnemyController.Active) if (x != null && !x.ally && x.health != null && !x.health.IsDead && Vector2.Distance(x.transform.position, at) < 0.75f) { e = x; break; } }
            if (e != null)
            {
                go.GetComponent<SpriteRenderer>().sprite = Prop("cepo_cerrado", TrapShut); go.transform.position = e.transform.position; go.GetComponent<SpriteRenderer>().sortingOrder = 121; Strike(d, e.health, Power(d.skill), 0f); e.Stun(e.isBoss ? 1f : 3f); WeaponFx.Play("impact", at, d.color, 1.6f, 20f, 122); Sfx.PlayAt("block", at, 1f); UIRoot.Popup(e.Body + Vector2.up * 0.7f, "¡ATRAPADO!", d.color); yield return new WaitForSeconds(2.5f);
            }
            Destroy(go);
        }

        IEnumerator Barrel(SpellDef d, Vector2 at, float r)
        {
            var go = Leave(Prop("barril", BarrelArt), at, 7); var sr = go.GetComponent<SpriteRenderer>(); Sfx.Play("equip", 0.7f);
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { sr.color = Mathf.Repeat(t, 0.3f - t * 0.13f) < 0.07f ? new Color(1f, 0.55f, 0.45f) : Color.white; yield return null; }
            Destroy(go); HitArea(d.skill, at, r, Power(d.skill), Element.Fire, 14f); for (int i = 0; i < 5; i++) { Vector2 p = at + (i == 0 ? Vector2.zero : Random.insideUnitCircle * r * 0.6f); Fx.Spawn(FxKind.Explosion, p, 120); WeaponFx.Play("fire", p, Color.white, 2f, 16f, 122); }
            WeaponFx.Play("shockwave", at, d.color, r * 1.2f, 15f, 5); CameraFollow.Shake(0.35f, 0.2f); Sfx.Play("quake");
        }

        /// <summary>A contract pays each head twice.</summary>
        void ContractKill(EnemyController e)
        {
            if (!Boon("m_contrato") || e == null || e.coins <= 0) return; S.coins += e.coins; UIRoot.Popup(e.Body + Vector2.up * 1.2f, "CONTRATO +" + e.coins, UIRoot.Gold); Sfx.Play("coin", 0.8f);
        }
    }
}
