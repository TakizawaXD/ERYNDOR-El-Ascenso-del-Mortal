using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodsGame
{
    /// <summary>Dresses the rooms of the dark castles (2026-12-06) the first time the hero walks in: torches on the north
    /// wall and candles on the floor (so the rooms are well lit, in warm, sickly light), cobwebs in the upper corners, blood,
    /// bones and trails on the flagstones, and one grim piece per room (a coffin, a cage, a skeleton, a pike, an altar...).
    /// Every room gets the same dressing each time (seeded by its id). Nothing blocks the way: no colliders, and a spot is
    /// only used when the floor is walkable and nothing (a door, a trap, a chest) is already there.</summary>
    public class CastleDecor : MonoBehaviour
    {
        const string Dir = "CastleDecor/";
        static readonly Dictionary<string, Sprite[]> _frames = new Dictionary<string, Sprite[]>();
        static readonly HashSet<AmbushRoom> _done = new HashSet<AmbushRoom>();
        static Scene _scene;

        Sprite[] _anim;
        float _fps, _t;
        SpriteRenderer _sr;

        static Sprite[] Fr(string name)
        {
            if (_frames.TryGetValue(name, out var f)) return f;
            var all = Resources.LoadAll<Sprite>(Dir + name);
            System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name.PadLeft(40), b.name.PadLeft(40)));
            _frames[name] = all;
            return all;
        }

        /// <summary>Called while the hero is inside a castle: dresses the rooms near it that are still bare.</summary>
        public static void DressNear(Vector2 at)
        {
            var sc = SceneManager.GetActiveScene();
            if (sc != _scene) { _scene = sc; _done.Clear(); }
            foreach (var room in AmbushRoom.All)
            {
                if (room == null) continue;
                if (_done.Contains(room)) continue;
                if ((room.area.center - at).sqrMagnitude > 40f * 40f) continue;
                _done.Add(room);
                Dress(room);
            }
        }

        static void Dress(AmbushRoom room)
        {
            var a = room.area;
            if (a.width < 3f || a.height < 3f) return;
            var old = Random.state;
            Random.InitState((room.id ?? room.name).GetHashCode());
            var root = new GameObject("Decor_" + room.id).transform;
            root.position = a.center;

            // light: a torch every ~5 units of the north wall, candles in the corners
            int torches = Mathf.Clamp(Mathf.RoundToInt(a.width / 5f), 1, 4);
            for (int i = 0; i < torches; i++)
            {
                float x = Mathf.Lerp(a.xMin + 1f, a.xMax - 1f, torches == 1 ? 0.5f : i / (float)(torches - 1));
                var at = new Vector2(x, a.yMax - 0.6f);
                if (!Free(at, 0.35f)) continue;
                var go = Put(root, "castle_torch_anim_16x32", at, -8, 8f);
                if (go) LightGlow.Attach(go.transform, new Vector2(0, 1.2f), 3.4f, new Color(1f, 0.5f, 0.22f), 0.75f, true);
            }
            Vector2[] corners = { new Vector2(a.xMin + 0.8f, a.yMin + 0.8f), new Vector2(a.xMax - 0.8f, a.yMin + 0.8f), new Vector2(a.xMin + 0.8f, a.yMax - 1.6f), new Vector2(a.xMax - 0.8f, a.yMax - 1.6f) };
            foreach (var c in corners)
            {
                if (Random.value < 0.35f || !Free(c, 0.45f)) continue;
                var go = Put(root, "castle_candles_anim_18x20", c, 0, 6f);
                if (go) LightGlow.Attach(go.transform, new Vector2(0, 0.6f), 2.4f, Random.value < 0.5f ? new Color(1f, 0.35f, 0.25f) : new Color(0.55f, 1f, 0.55f), 0.6f, true);
            }
            // cobwebs in the upper corners
            if (Random.value < 0.8f) Put(root, "castle_cobweb_l", new Vector2(a.xMin + 0.5f, a.yMax - 0.4f), -8, 0, true);
            if (Random.value < 0.8f) Put(root, "castle_cobweb_r", new Vector2(a.xMax - 0.5f, a.yMax - 0.4f), -8, 0, true);
            // the floor: blood, trails, bones
            string[] decals = { "castle_blood_0", "castle_blood_1", "castle_blood_2", "castle_bloodtrail", "castle_bones", "castle_bones" };
            int nd = Mathf.Clamp(Mathf.RoundToInt(a.width * a.height / 14f), 2, 6);
            for (int i = 0; i < nd; i++)
            {
                var at = new Vector2(Random.Range(a.xMin + 1f, a.xMax - 1f), Random.Range(a.yMin + 1f, a.yMax - 1.5f));
                if (Free(at, 0.3f)) Put(root, decals[Random.Range(0, decals.Length)], at, -50, 0);
            }
            // one or two grim pieces along the walls
            string[] grim = { "castle_coffin", "castle_cage", "castle_skeleton", "castle_pike", "castle_skullpile", "castle_armor", "castle_chains", "castle_altar" };
            int ng = a.width * a.height > 60f ? 2 : 1;
            for (int i = 0; i < ng; i++)
            {
                bool west = Random.value < 0.5f;
                var at = new Vector2(west ? a.xMin + 1.1f : a.xMax - 1.1f, Random.Range(a.yMin + 1.5f, a.yMax - 2f));
                if (!Free(at, 0.6f)) continue;
                string g = grim[Random.Range(0, grim.Length)];
                Put(root, g, at, g == "castle_chains" ? -8 : 0, 0);
            }
            // a painting or vines on the north wall
            if (Random.value < 0.45f) Put(root, Random.value < 0.5f ? "castle_painting" : (Random.value < 0.5f ? "castle_vine_0" : "castle_vine_2"),
                                          new Vector2(Random.Range(a.xMin + 2f, a.xMax - 2f), a.yMax - 0.3f), -9, 0, true);
            Random.state = old;
        }

        /// <summary>Walkable floor with nothing (door, trap, chest, wall) on it.</summary>
        static bool Free(Vector2 at, float r)
        {
            var wi = WorldInfo.Current;
            if (wi != null && !wi.Walkable(at)) return false;
            return Physics2D.OverlapCircle(at, r) == null;
        }

        static GameObject Put(Transform root, string sprite, Vector2 at, int order, float fps, bool onWall = false)
        {
            var fr = Fr(sprite);
            if (fr == null || fr.Length == 0) return null;
            var go = new GameObject(sprite);
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fr[0];
            sr.sortingOrder = order;
            if (order == -50) { sr.color = new Color(1f, 1f, 1f, 0.85f); go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 4) * 90f * (sprite.Contains("trail") ? 0f : 1f)); }
            if (Random.value < 0.5f && !onWall && order != -50) sr.flipX = true;
            if (fr.Length > 1)
            {
                var d = go.AddComponent<CastleDecor>();
                d._anim = fr; d._fps = fps > 0 ? fps : 6f; d._sr = sr; d._t = Random.value * fr.Length;
            }
            PerfCuller.Register(go.GetComponent<CastleDecor>());
            return go;
        }

        void Update()
        {
            if (_anim == null || _sr == null) return;
            _t += Time.deltaTime * _fps;
            _sr.sprite = _anim[(int)_t % _anim.Length];
        }
    }
}
