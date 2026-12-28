using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The ground remembers (v2.0). Fire lights trees, bushes and plants, leaps to the next ones and dies out by itself
    /// (rain puts it out); lightning splits and lights; frost, venom, holy light and great blows leave their mark for a while.
    /// Never in towns, never on what the player built.</summary>
    public class TerrainFx : MonoBehaviour
    {
        const int MaxMarks = 48, MaxFires = 16;
        static TerrainFx _i;
        readonly Queue<GroundMark> _marks = new Queue<GroundMark>();
        public static int Fires;
        static readonly Collider2D[] Buf = new Collider2D[48];
        static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<string, AudioClip> _snd = new Dictionary<string, AudioClip>();

        static TerrainFx I { get { if (_i == null) { _i = new GameObject("TerrainFx").AddComponent<TerrainFx>(); Fires = 0; } return _i; } }

        public static Sprite[] Art(string name)
        {
            if (!_art.TryGetValue(name, out var s) || s.Length > 0 && s[0] == null) _art[name] = s = SouthLands.Art("Fx2/" + name) ?? new Sprite[0];
            return s;
        }

        /// <summary>The v2 sheet of an effect name, or null.</summary>
        public static Sprite[] Sheet(string fx) { var s = Art(fx + "_anim_48x48"); return s.Length > 1 ? s : null; }

        public static void Sound(string name, Vector2 at, float vol = 0.8f)
        {
            if (!_snd.TryGetValue(name, out var c)) _snd[name] = c = Resources.Load<AudioClip>("Fx2/snd_" + name);
            var cam = Camera.main; if (c == null || cam == null) return;
            float d = Vector2.Distance(at, cam.transform.position); if (d > 18f) return;
            var go = new GameObject("snd"); var a = go.AddComponent<AudioSource>();
            a.clip = c; a.spatialBlend = 0; a.pitch = Random.Range(0.92f, 1.08f); a.volume = vol * Sfx.SfxVolume * (1f - d / 18f); a.panStereo = Mathf.Clamp((at.x - cam.transform.position.x) / 14f, -0.7f, 0.7f);
            a.Play(); Destroy(go, c.length + 0.3f);
        }

        static float _lastSound;
        /// <summary>A blow or a spell of that element landed here.</summary>
        public static void Hit(Vector2 at, Element e, float power = 1f, bool burnTrees = true)
        {
            if (e == Element.None) return; LiveGround.Touch(at, e, 0.4f + 0.4f * power);
            Vector2 foot = at + Vector2.down * 0.3f;
            bool talk = Time.time - _lastSound > 0.12f; if (talk) _lastSound = Time.time;
            switch (e)
            {
                case Element.Fire: if (talk) Sound("blaze", at, 0.55f); Mark("scorch", foot, power, 38f); if (burnTrees) Ignite(foot, 0.7f + 0.5f * power, 0); break;
                case Element.Frost: if (talk) Sound("shatter", at, 0.5f); Mark("ice", foot, power, 14f); break;
                case Element.Venom: if (talk) Sound("acid", at, 0.5f); Mark("acid", foot, power, 18f); break;
                case Element.Holy: if (talk) Sound("holy", at, 0.45f); Mark("holy", foot, power, 10f); break;
            }
        }

        /// <summary>A great blow cracks the ground.</summary>
        public static void Crack(Vector2 at, float power) { Mark("crack", at, power * 0.8f, 26f); Sound("quake2", at, 0.5f); }

        /// <summary>A bolt from the sky: it hurts whoever is under it, scorches and lights what burns.</summary>
        public static void Lightning(Vector2 at, int damage, Team source)
        {
            var fr = Art("lightning_anim_48x112"); if (fr.Length == 0) return;
            var go = new GameObject("lightning"); go.transform.position = at + Vector2.up * 3.1f;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = fr[0]; sr.sortingOrder = DayNightLighting.OverlayOrder + 3;
            var an = go.AddComponent<SpriteAnim>(); an.frames = fr; an.fps = 15f;
            Sound("thunder", at, 1f); CameraFollow.Shake(0.25f, 0.1f);
            Mark("scorch", at, 1.3f, 45f); Ignite(at, 1.6f, 0);
            int n = Physics2D.OverlapCircle(at, 1.3f, ContactFilter2D.noFilter, Buf);
            for (int i = 0; i < n; i++)
            {
                var h = Buf[i] != null ? Buf[i].GetComponentInParent<Health>() : null;
                if (h != null && !h.IsDead) h.Damage(new DamageInfo { amount = damage, source = source, element = Element.Holy, proc = true, direction = ((Vector2)h.transform.position - at).normalized, knockback = 3f });
            }
        }

        static bool Allowed(Vector2 at)
        {
            var wi = WorldInfo.Current;
            return wi != null && wi.IsWorld && Interior.Current == null && !wi.Underground(at) && wi.TownAt(at) == null && !Beyond.Contains(at);
        }

        static void Mark(string kind, Vector2 at, float size, float life)
        {
            var wi = WorldInfo.Current;
            if (Interior.Current != null || wi != null && (!wi.Walkable(at) || Fishing.Water(at))) return;
            var q = I._marks;
            foreach (var m in q) if (m != null && m.kind == kind && ((Vector2)m.transform.position - at).sqrMagnitude < 0.5f) { m.Renew(life); return; }
            GroundMark g = null;
            while (q.Count >= MaxMarks) { g = q.Dequeue(); if (g != null) break; }
            if (g == null) { g = new GameObject("mark").AddComponent<GroundMark>(); g.transform.SetParent(I.transform, false); }
            var a = Art("mark_" + kind); if (a.Length == 0) return;
            g.Set(kind, a[0], at, Mathf.Clamp(size, 0.6f, 1.8f), life); q.Enqueue(g);
        }

        /// <summary>Lights what burns around a point. gen: how many leaps from the first flame (each one leaps less).</summary>
        public static void Ignite(Vector2 at, float radius, int gen)
        {
            if (Fires >= MaxFires || !Allowed(at)) return;
            int n = Physics2D.OverlapCircle(at, radius, ContactFilter2D.noFilter, Buf);
            var found = new List<GameObject>();
            for (int i = 0; i < n; i++)
            {
                if (Buf[i] == null) continue;
                var ch = Buf[i].GetComponentInParent<Choppable>();
                if (ch != null && ch.kind == Choppable.Kind.Tree && !ch.Down && !found.Contains(ch.gameObject)) found.Add(ch.gameObject);
            }
            foreach (var g in found) if (Fires < MaxFires && g.GetComponent<TreeFire>() == null && Allowed(g.transform.position)) g.AddComponent<TreeFire>().gen = gen;
        }
    }
}
