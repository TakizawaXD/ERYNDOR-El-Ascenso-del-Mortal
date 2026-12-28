using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodsGame
{
    /// <summary>The caves of the world no longer look like a tent with a wooden frame (2026-12-07): when a map loads, every
    /// cave entrance becomes a natural rock arch, ringed with boulders, moss and roots, stalactites in its mouth (snow and
    /// icicles on the frozen caves, poisoned moss and drips in the swamps). The entrance keeps its place, its door and its
    /// collider; only its picture and its light change.</summary>
    public static class CaveMouths
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Dress();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Dress();

        static void Dress()
        {
            var rock = Resources.Load<Sprite>("CaveMouth/cave_mouth_rock");
            var ice = Resources.Load<Sprite>("CaveMouth/cave_mouth_ice");
            var toxic = Resources.Load<Sprite>("CaveMouth/cave_mouth_toxic");
            if (rock == null) return;
            var wi = WorldInfo.Current;
            foreach (var de in Object.FindObjectsByType<DungeonEntrance>(FindObjectsInactive.Include))
            {
                var sr = de.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite == null || !sr.sprite.name.StartsWith("entrance_cave")) continue;
                char region = wi != null ? wi.RegionAt(de.transform.position) : '\0';
                var pick = sr.sprite.name.Contains("ice") ? ice : region == PoisonSwamp.Region ? toxic : rock;
                if (pick == null) continue;
                sr.sprite = pick;
                // the boulders at its foot are scenery: keep the old collider in the middle, add the shoulders of rock
                if (de.transform.Find("RockShoulders") == null)
                {
                    var sh = new GameObject("RockShoulders");
                    sh.transform.SetParent(de.transform, false);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var bc = sh.AddComponent<BoxCollider2D>();
                        bc.size = new Vector2(1.4f, 1.6f);
                        bc.offset = new Vector2(side * 2.1f, 0.9f);
                    }
                }
            }
        }
    }
}
