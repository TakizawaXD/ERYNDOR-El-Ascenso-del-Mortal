using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The caves stand far from people (2026-12-26): six of them opened a stroll away from a town or a capital. Where each one is now is
    /// written in Maps.txt (Resources/MapsCatalog); the built scene still has the old mouths, so when the world loads every entrance whose
    /// door is not where the catalogue says moves there, with its door and its arrival, and the trees on the new spot go. A rebuilt world
    /// already has them in place and nothing happens. The caves of the south are placed by south.txt, the Ciénaga by SunkenCave.</summary>
    public class CaveSites : MonoBehaviour
    {
        /// <summary>No cave is nearer than this to the edge of a town or a capital, in cells.</summary>
        public const float Clear = 70f;
        static readonly List<Vector2> _new = new List<Vector2>();

        /// <summary>Before Plateaus, StairsFix and CaveMouths look at the entrances.</summary>
        public static void Apply(WorldInfo wi)
        {
            _new.Clear(); var gates = new Dictionary<string, MapGate>(); foreach (var g in FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.id != null) gates[g.id] = g;
            foreach (var de in FindObjectsByType<DungeonEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var def = MapDB.Gate("World", de.toMap + ":IN"); if (def == null || !gates.TryGetValue(de.toMap + ":IN", out var gate)) continue;
                Vector2 by = def.center - (Vector2)gate.transform.position; if (by.sqrMagnitude < 4f) continue;
                de.transform.position += (Vector3)by; gate.transform.position += (Vector3)by; gate.arrival += by; _new.Add(de.transform.position);
            }
            if (_new.Count == 0) return; Physics2D.SyncTransforms(); var go = new GameObject("CaveSites"); go.transform.SetParent(wi.transform, false); go.AddComponent<CaveSites>();
        }

        void Start() => WorldPrep.Run("Abriendo las cuevas", this, Make);
        void Make()
        {
            int n = SceneryStore.Clear(p => { foreach (var m in _new) if (Mathf.Abs(p.x - m.x) <= 3.6f && p.y >= m.y - 4.5f && p.y <= m.y + 3.2f) return true; return false; });
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null) continue; var t = sr.transform; Vector2 p = t.position;
                foreach (var m in _new) { if (Mathf.Abs(p.x - m.x) > 3.6f || p.y < m.y - 4.5f || p.y > m.y + 3.2f) continue; if (CastleKeeps.Scenery(t)) { t.gameObject.SetActive(false); Destroy(t.gameObject); n++; } break; }
            }
            Debug.Log($"[Cuevas] {_new.Count} bocas alejadas de las ciudades, {n} adornos quitados"); Destroy(gameObject);
        }
    }
}
