using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>Living water (2026-12-05): every time a map loads, the painted ground chunks (and the ground tilemaps of
    /// the towns) get the Woods/WaterGround shader, and a small mask texture of the map's water cells (from
    /// <see cref="WorldInfo.terrainRows"/>) is handed to it. The shader animates only the blue pixels inside water cells,
    /// so docks, bridges and boats painted over the sea stay still.</summary>
    public static class WaterFx
    {
        static Material _mat;
        static Texture2D _mask;
        static readonly int MaskId = Shader.PropertyToID("_WaterMask"), SizeId = Shader.PropertyToID("_WaterMaskSize"),
                            OnId = Shader.PropertyToID("_WaterOn");
        const string WaterCells = "wO";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Apply();
        }

        static void OnLoaded(Scene s, LoadSceneMode mode) => Apply();

        /// <summary>Builds the mask of the loaded map and puts the water shader on its ground.</summary>
        public static void Apply()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            var wi = Object.FindAnyObjectByType<WorldInfo>();
            if (wi == null || wi.terrainRows == null || wi.terrainRows.Length == 0) return;
            if (_mat == null)
            {
                var sh = Resources.Load<Shader>("WaterGround");
                if (sh == null || !sh.isSupported) return;
                _mat = new Material(sh) { name = "WaterGround (runtime)" };
            }
            if (!BuildMask(wi)) return;
            Shader.SetGlobalTexture(MaskId, _mask);
            Shader.SetGlobalVector(SizeId, new Vector4(_mask.width, _mask.height, 0, 0));
            Shader.SetGlobalFloat(OnId, 1f);

            var scene = wi.gameObject.scene;
            foreach (var root in scene.GetRootGameObjects())
            {
                var ground = root.name == "Ground" ? root.transform : root.transform.Find("Ground");
                if (ground == null) continue;
                foreach (var sr in ground.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr.sortingOrder <= -50) sr.sharedMaterial = _mat;
            }
            foreach (var tr in Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tr.sortingOrder <= -50 && tr.gameObject.scene.IsValid()) tr.sharedMaterial = _mat;
        }

        /// <summary>One texel per map cell, alpha 1 on water. Bilinear, so the shader can tell how close to the shore it is.</summary>
        static bool BuildMask(WorldInfo wi)
        {
            int h = wi.terrainRows.Length, w = 0;
            foreach (var r in wi.terrainRows) if (r != null && r.Length > w) w = r.Length;
            if (w == 0) return false;
            if (_mask == null || _mask.width != w || _mask.height != h)
            {
                if (_mask != null) Object.Destroy(_mask);
                _mask = new Texture2D(w, h, TextureFormat.Alpha8, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "WaterMask" };
            }
            var px = new Color32[w * h];
            bool any = false;
            for (int row = 0; row < h; row++)
            {
                string line = wi.terrainRows[row];
                if (line == null) continue;
                int ty = h - 1 - row;                                    // rows go top first, textures bottom first
                for (int x = 0; x < line.Length; x++)
                {
                    bool water = WaterCells.IndexOf(line[x]) >= 0;
                    px[ty * w + x] = new Color32(0, 0, 0, water ? (byte)255 : (byte)0);
                    any |= water;
                }
            }
            if (!any) return false;
            _mask.SetPixels32(px);
            _mask.Apply(false);
            return true;
        }
    }
}
