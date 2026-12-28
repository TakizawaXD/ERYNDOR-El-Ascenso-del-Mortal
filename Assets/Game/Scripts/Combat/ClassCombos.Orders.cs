using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What the finishers of three classes add (2026-12-27): the Guerrero del Hacha bleeds them and drinks it, the Cruzado
    /// burns them with holy light, the Caballero Real holds the line behind his shield.</summary>
    public partial class PlayerController
    {
        static float _frenzy, _faithUntil, _wallUntil, _bannerUntil; static Vector2 _bannerAt; static readonly Dictionary<Health, float> _bleeding = new Dictionary<Health, float>();
        static readonly Color BloodRed = new Color32(0xc4, 0x1c, 0x24, 0xff), HolyGold = new Color32(0xff, 0xe0, 0x80, 0xff), RoyalBlue = new Color32(0x8a, 0xb8, 0xff, 0xff);

        /// <summary>Is he bleeding from one of your cuts?</summary>
        public static bool Bleeding(Health h) => h != null && _bleeding.TryGetValue(h, out var t) && Time.time < t;
        public static float FrenzyLeft => _frenzy - Time.time;
        public static float FaithLeft => _faithUntil - Time.time;
        public static float WallLeft => _wallUntil - Time.time;
        public static float BannerLeft => _bannerUntil - Time.time;
        static bool ByBanner => Time.time < _bannerUntil && Current != null && Vector2.Distance(Current.transform.position, _bannerAt) < 3f;
        /// <summary>What the finishers of his order give his blows, and take from the ones he gets.</summary>
        public static float OrderDamage => (Time.time < _frenzy ? 1.3f : 1f) * (ByBanner ? 1.2f : 1f);
        public static float OrderTaken => (Time.time < _faithUntil ? 0.7f : 1f) * (Time.time < _wallUntil ? 0.5f : 1f);
        static void ForgetOrders() { _frenzy = _faithUntil = _wallUntil = _bannerUntil = 0f; _bleeding.Clear(); }

        /// <summary>Before the blow: how much more it takes.</summary>
        static float OrderMul(ComboDef c, EnemyController t)
        {
            if (t == null) return 1f; bool low = t.health.hp <= t.health.maxHP * 0.35f;
            switch (c.trick)
            {
                case "decapita": return low ? 1.8f : 1f;
                case "sed": return Bleeding(t.health) ? 1.5f : 1f;
                case "sentencia": return t.Stunned ? 1.6f : 1f;
                case "hereje": return PlayerAbilities.HolyEdge(t) > 1f ? 1.4f : 1f;
                default: return 1f;
            }
        }

        void Drink(float share, Vector2 from)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(health.maxHP * share)); if (health.hp >= health.maxHP) return; health.Heal(n); UIRoot.Popup(Body + Vector2.up * 0.8f, "+" + n, new Color(0.55f, 0.95f, 0.45f)); SpellZap.Between(from, Body, BloodRed);
        }

        void Open(Health h, int seconds, float share)
        {
            if (h == null || h.IsDead) return; bool fresh = !Bleeding(h); _bleeding[h] = Time.time + seconds; Blood.Splat(h.transform.position, BloodRed, 1.3f); if (fresh) StartCoroutine(BleedOut(h, Mathf.Max(1, Mathf.RoundToInt(S.SwordDamage * share))));
        }

        IEnumerator BleedOut(Health h, int dmg)
        {
            while (Bleeding(h) && !h.IsDead)
            {
                yield return new WaitForSeconds(0.6f); if (h == null || h.IsDead) yield break; Vector2 at = h.transform.position;
                h.Damage(new DamageInfo { amount = dmg, source = Team.Player, dot = true, sure = true, attacker = transform }); Blood.Spray(at + Vector2.up * 0.5f, at.y, Random.insideUnitCircle.normalized, 5, BloodRed); Blood.Splat(at, BloodRed, 0.8f);
            }
        }

        int _sips;
        /// <summary>Each enemy the blow touches.</summary>
        void OrderHit(ComboDef c, Health h, EnemyController e)
        {
            Vector2 at = e.Body;
            switch (c.trick)
            {
                // ---- blood
                case "sorbo": Gore(at, h, 10); if (_sips++ < 3) Drink(0.03f, at); break;
                case "molino": Gore(at, h, 12); Open(h, 4, 0.2f); if (_sips++ < 4) Drink(0.02f, at); break;
                case "raja": case "sed": Gore(at, h, 16); Open(h, 5, 0.25f); break;
                case "ojo": Gore(at, h, 18); Open(h, 5, 0.25f); if (_sips++ < 1) Drink(0.06f, at); break;
                case "rojo": Gore(at, h, 10); Open(h, 4, 0.2f); break;
                case "decapita":
                    Gore(at, h, 24); if (!h.IsDead) { Open(h, 5, 0.25f); break; }
                    Drink(0.12f, at); UIRoot.Popup(at + Vector2.up * 0.9f, "¡DECAPITADO!", BloodRed); HeroVoice.Tell(HeroVoice.Say.Streak, 0.8f);
                    foreach (var o in new List<EnemyController>(EnemyController.Active)) if (o != null && o != e && !o.ally && !o.isBoss && !o.health.IsDead && Vector2.Distance(o.Body, at) < 3.5f) { o.Stagger(1.2f); o.Bog(3f); }
                    break;
                // ---- light
                case "luz": case "hereje": WeaponFx.Play("holy", at, Color.white, 1f, 18f, 121); break;
                case "llama": WeaponFx.Play("holy", at, Color.white, 1f, 18f, 121); StartCoroutine(HolyBurn(h)); break;
                // ---- shield
                case "escudazo": e.Stun(e.isBoss ? 0.5f : 2.5f); WeaponFx.Play("impact", at, RoyalBlue, 1.8f, 20f, 122); break;
            }
        }

        void Gore(Vector2 at, Health h, int n) { float y = h.transform.position.y; Blood.Spray(at, y, facing, n, BloodRed); Blood.Splat(new Vector2(at.x, y) + facing * 0.3f, BloodRed, 1.5f); }

        IEnumerator HolyBurn(Health h)
        {
            int dmg = Mathf.Max(1, Mathf.RoundToInt(S.SwordDamage * 0.22f)); for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.55f); if (h == null || h.IsDead) yield break; h.Damage(new DamageInfo { amount = dmg, source = Team.Player, dot = true, sure = true, attacker = transform }); WeaponFx.Play("holy", (Vector2)h.transform.position + Vector2.up * 0.4f, Color.white, 0.7f, 18f, 121); }
        }

        int Share(float mul, float k) => Mathf.Max(1, Mathf.RoundToInt(S.SwordDamage * mul * k * PlayerAbilities.DamageMul));

        /// <summary>Once, when the blow falls.</summary>
        void OrderStrike(ComboDef c, float mul, bool first, bool lastCut)
        {
            if (first) _sips = 0; Vector2 feet = transform.position;
            switch (c.trick)
            {
                case "molino": if (first) for (int i = 0; i < 10; i++) Blood.Spray(Body, feet.y, Turn(Vector2.right, i * 36f), 3, BloodRed); break;
                case "rojo": if (first) { WeaponFx.Play("shockwave", feet, BloodRed, 2.2f, 16f, 5); for (int i = 0; i < 9; i++) Blood.Splat(feet + Random.insideUnitCircle * 1.4f, BloodRed, 1.6f); } break;
                case "frenesi":
                    if (!lastCut) break; _frenzy = Time.time + 8f; int own = Mathf.Min(health.hp - 1, Mathf.RoundToInt(health.maxHP * 0.05f)); if (own > 0) health.hp -= own;   // his own blood, never the last of it
                    Blood.Spray(Body, feet.y, Vector2.up, 14, BloodRed); WeaponFx.Play("runes", Body, BloodRed, 1.6f, 14f, 121); UIRoot.Popup(Body + Vector2.up * 1.3f, "FRENESÍ +30%", BloodRed); HeroVoice.Tell(HeroVoice.Say.Low, 0.6f); break;

                case "pilar": if (first) StartCoroutine(Pillar(AttackPoint(1.1f), 1.2f, Share(mul, 0.45f), 0.12f)); break;
                case "arcangel": if (first) for (int i = 0; i < 3; i++) StartCoroutine(Pillar(feet + Turn(facing, (i - 1) * 60f) * 1.6f, 1f, Share(mul, 0.4f), 0.12f + i * 0.12f)); break;
                case "lanza": if (first) StartCoroutine(LightLane(feet, facing, Share(mul, 0.4f))); break;
                case "consagra": if (first) StartCoroutine(HolyGround(feet, Share(mul, 0.16f))); break;
                case "fe": if (lastCut) { _faithUntil = Time.time + 7f; WeaponFx.Play("holy", Body, Color.white, 1.8f, 14f, 121); UIRoot.Popup(Body + Vector2.up * 1.3f, "FE: -30% DE DAÑO", HolyGold); Sfx.Play("summon", 0.5f); } break;

                case "firme": if (first) { ClassPassives.ReadyGuard(); WeaponFx.Play("runes", Body, RoyalBlue, 1.3f, 16f, 121); UIRoot.Popup(Body + Vector2.up * 1.3f, "ESCUDO REAL LISTO", RoyalBlue); Sfx.Play("block", 0.6f); } break;
                case "circulo": if (first) WeaponFx.Play("shockwave", feet, RoyalBlue, 2.1f, 16f, 5); break;
                case "muralla": if (first) { _wallUntil = Time.time + 6f; WeaponFx.Play("shockwave", feet, RoyalBlue, 2.2f, 14f, 5); WeaponFx.Play("runes", Body, RoyalBlue, 1.8f, 12f, 121); UIRoot.Popup(Body + Vector2.up * 1.3f, "MURALLA: MITAD DE DAÑO", RoyalBlue); } break;
                case "aliento": if (lastCut) { Stamina = Mathf.Min(MaxStamina, Stamina + MaxStamina * 0.4f); WeaponFx.Play("legend", Body, RoyalBlue, 1f, 18f, 121); } break;
                case "estandarte": if (first) StartCoroutine(Banner(feet + facing * 0.7f)); break;
            }
        }

        IEnumerator Pillar(Vector2 at, float r, int dmg, float wait)
        {
            WeaponFx.Play("runes", at, HolyGold, r, 14f, 6); yield return new WaitForSeconds(wait); var go = Beam(at, 0.55f * r); HurtAround(at + Vector2.up * 0.2f, r, dmg, Element.Holy, 4f, new HashSet<Health>()); WeaponFx.Play("holy", at + Vector2.up * 0.4f, Color.white, 2f * r, 16f, 122); CameraFollow.Shake(0.12f, 0.1f); Sfx.PlayAt("magic_burst", at, 0.6f);
            var sr = go.GetComponent<SpriteRenderer>(); for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f) { sr.color = new Color(1f, 0.93f, 0.65f, 0.8f * (1f - t)); go.transform.localScale = new Vector3(0.55f * r * (1f - t * 0.7f) * 16f, 96f, 1f); yield return null; } Destroy(go);
        }

        static Sprite _px;
        static GameObject Beam(Vector2 at, float w)
        {
            if (!_px) { var t = new Texture2D(1, 1) { filterMode = FilterMode.Point, name = "rayo_de_luz" }; t.SetPixel(0, 0, Color.white); t.Apply(); _px = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0f), 16f); }
            var go = new GameObject("RayoDeLuz"); go.transform.position = at; go.transform.localScale = new Vector3(w * 16f, 96f, 1f); var r = go.AddComponent<SpriteRenderer>(); r.sprite = _px; r.sortingOrder = 122; r.color = new Color(1f, 0.93f, 0.65f, 0.8f); return go;
        }

        IEnumerator LightLane(Vector2 from, Vector2 dir, int dmg)
        {
            var done = new HashSet<Health>(); for (int i = 1; i <= 5; i++) { Vector2 at = from + dir * (i * 0.8f); WeaponFx.Play("holy", at + Vector2.up * 0.3f, Color.white, 1.3f, 18f, 121); HurtAround(at + Vector2.up * 0.3f, 0.65f, dmg, Element.Holy, 2f, done); yield return new WaitForSeconds(0.05f); }
        }

        IEnumerator HolyGround(Vector2 at, int dmg)
        {
            for (int i = 0; i < 6; i++) { WeaponFx.Play("runes", at, HolyGold, 2f, 12f, 6); WeaponFx.Play("holy", at + Random.insideUnitCircle * 1.2f, Color.white, 1f, 18f, 121); HurtAround(at + Vector2.up * 0.2f, 1.7f, dmg, Element.Holy, 0f, null); yield return new WaitForSeconds(0.65f); }
        }

        static Sprite _flag;
        IEnumerator Banner(Vector2 at)
        {
            if (!_flag)
            {
                string[] rows = { "..Y.........", ".KKKKKKKKKK.", ".KBBBBBBBBK.", ".KBBBYYBBBK.", ".KBBYYYYBBK.", ".KBYYBBYYBK.", ".KBBYYYYBBK.", ".KBBBYYBBBK.", ".KBBBBBBBBK.", ".KWWWWWWWWK.", ".KBBK..KBBK.", ".KBK....KBK.", ".KK......KK.", ".Kw.........", ".Kw.........", ".Kw.........", ".Kw.........", ".Kw.........", ".KK........." };
                var t = new Texture2D(12, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "estandarte" };
                for (int y = 0; y < rows.Length; y++) for (int x = 0; x < 12; x++) { char k = rows[rows.Length - 1 - y][x]; t.SetPixel(x, y, k == 'K' ? new Color32(0x1f, 0x1a, 0x1a, 255) : k == 'B' ? new Color32(0x2f, 0x55, 0xb0, 255) : k == 'Y' ? new Color32(0xf0, 0xc0, 0x50, 255) : k == 'W' ? new Color32(0xe8, 0xe4, 0xd8, 255) : k == 'w' ? new Color32(0x8d, 0x65, 0x34, 255) : new Color32(0, 0, 0, 0)); }
                t.Apply(); _flag = Sprite.Create(t, new Rect(0, 0, 12, rows.Length), new Vector2(0.15f, 0f), 16f);
            }
            float until = _bannerUntil = Time.time + 10f; _bannerAt = at; var go = new GameObject("Estandarte"); go.transform.position = at; var r = go.AddComponent<SpriteRenderer>(); r.sprite = _flag; r.sortingOrder = 7; UIRoot.Popup(Body + Vector2.up * 1.3f, "ESTANDARTE: +20% DE DAÑO", RoyalBlue); Sfx.Play("equip", 0.7f);
            while (Time.time < until && _bannerUntil == until && !health.IsDead) { WeaponFx.Play("runes", at, RoyalBlue, 1.8f, 10f, 5); yield return new WaitForSeconds(1f); } Destroy(go);
        }
    }
}
