using UnityEngine;

namespace WoodsGame
{
    /// <summary>Stairs out of the way (2026-12-07): in the ten castles the stairs of a room were put in the middle of its top
    /// wall, and when a corridor came in right there the stairs (and their gate) stood in the corridor's mouth: walking into
    /// the room took you to another floor. At load, every castle stairs that has open ground above it slides along the wall
    /// to the nearest spot with solid wall above and floor below; its gate and its arrival point go with it.</summary>
    public class StairsFix : MonoBehaviour
    {
        public static void Schedule()
        {
            if (FindAnyObjectByType<StairsFix>() != null) return;
            new GameObject("StairsFix").AddComponent<StairsFix>();
        }

        void Start() => WorldPrep.Run("Colocando las escaleras", this, Make);
        void Make()
        {
            var wi = WorldInfo.Current;
            if (wi != null) { Run(wi); Catacombs(); }
            Destroy(gameObject);
        }

        /// <summary>The caves (2026-12-25): the arch over the stairs had a solid block right in front of its gate, so in the
        /// Catacombs of the Forgotten King, entered from below, nobody could leave; and their spikes were only a picture.</summary>
        static void Catacombs()
        {
            int open = 0, spikes = 0;
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr.name == "stairs_arch") { foreach (var c in sr.GetComponents<Collider2D>()) { c.enabled = false; open++; } }
                else if (sr.name == "spike_anim_14x14" && sr.TryGetComponent<SpriteAnim>(out var an) && an.frames != null && an.frames.Length >= 5)
                {
                    var f = an.frames; an.enabled = false; Destroy(an);
                    var t = sr.gameObject.AddComponent<SpikeTrap>();
                    t.frames = new[] { f[0], f[1], f[2], f[4] }; t.period = 2.4f; sr.sprite = f[0]; sr.sortingOrder = -50; spikes++;
                }
            }
            Debug.Log($"StairsFix: {open} cave exits opened, {spikes} spikes that bite");
        }

        static void Run(WorldInfo wi)
        {
            var stairs = new System.Collections.Generic.List<Transform>(); var decor = new System.Collections.Generic.List<Transform>();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "StairsUp" || t.name == "StairsDown") stairs.Add(t); else if (t.name == "CastleDeco") decor.Add(t);
            int moved = 0, cleared = 0;
            foreach (var g in FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (g == null || string.IsNullOrEmpty(g.id) || !g.id.StartsWith("Castle_") || g.id.EndsWith(":IN")) continue;
                Vector2 p = g.transform.position;
                float row = Mathf.Floor(p.y) + 0.5f;               // the top floor row of the room
                if (!Blocked(wi, p.x, row)) continue;
                float best = float.NaN;
                for (int d = 1; d <= 12 && float.IsNaN(best); d++)
                    foreach (int sgn in new[] { 1, -1 })
                    {
                        float x = p.x + d * sgn;
                        if (Good(wi, x, row, g.arrival.y)) { best = x; break; }
                    }
                if (float.IsNaN(best)) continue;
                float dx = best - p.x;
                foreach (var s in stairs)
                    if (s && Mathf.Abs(s.position.x - p.x) < 1.6f && Mathf.Abs(s.position.y - p.y) < 2.2f) s.position += new Vector3(dx, 0, 0);
                g.transform.position += new Vector3(dx, 0, 0);
                g.arrival += new Vector2(dx, 0);
                moved++;
            }
            // nothing stands between the arrival and the steps: a barrel moved in front of four stairs closed them (2026-12-29)
            foreach (var g in FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (g == null || string.IsNullOrEmpty(g.id) || !g.id.StartsWith("Castle_") || g.id.EndsWith(":IN")) continue; Vector2 p = g.transform.position; float lo = Mathf.Min(p.y, g.arrival.y) - 0.6f, hi = Mathf.Max(p.y, g.arrival.y) + 0.4f;
                foreach (var d in decor) if (d && d.gameObject.activeSelf && Mathf.Abs(d.position.x - p.x) < 1.2f && d.position.y > lo && d.position.y < hi) { d.gameObject.SetActive(false); cleared++; }
            }
            if (cleared > 0) Debug.Log($"StairsFix: {cleared} pieces of furniture taken away from the stairs");
            if (moved > 0) Debug.Log($"StairsFix: {moved} castle stairs moved out of a corridor mouth");
        }

        /// <summary>Open ground right above the stairs: a corridor comes in there.</summary>
        static bool Blocked(WorldInfo wi, float x, float row)
        {
            for (int i = -1; i <= 1; i++) if (wi.Walkable(new Vector2(x + i, row + 1f))) return true;
            return false;
        }

        /// <summary>Solid wall above three cells of floor, and the arrival spot open.</summary>
        static bool Good(WorldInfo wi, float x, float row, float arrivalY)
        {
            for (int i = -1; i <= 1; i++)
            {
                if (wi.Walkable(new Vector2(x + i, row + 1f))) return false;
                if (!wi.Walkable(new Vector2(x + i, row))) return false;
                if (!wi.Walkable(new Vector2(x + i, row - 1f))) return false;
            }
            return wi.Walkable(new Vector2(x, arrivalY));
        }
    }
}
