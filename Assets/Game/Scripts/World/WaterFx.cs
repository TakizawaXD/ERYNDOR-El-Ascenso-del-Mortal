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
                            OnId = Shader.PropertyToID("_WaterOn"), OriginId = Shader.PropertyToID("_WaterMaskOrigin");
        static int _south, _west, _north;
        /// <summary>The material of living water for ground that arrives later (the streamed chunks of the south). Null without a mask.</summary>
        public static Material Ground => _mat != null && Shader.GetGlobalFloat(OnId) > 0.5f ? _mat : null;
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
            Shader.SetGlobalVector(OriginId, new Vector4(-_west, -_south, 0, 0));
            Shader.SetGlobalFloat(OnId, 1f);
            SeaLife.Ensure(wi);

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

        /// <summary>One texel per map cell, the south included: alpha 1 on water, green 1 on the open sea, red how far the shore is (0..1 in eight
        /// cells). Bilinear, so the shader can tell how close to the shore it is.</summary>
        static bool BuildMask(WorldInfo wi)
        {
            _south = wi.southRows; int h = wi.terrainRows.Length, w = 0; if (h <= _south) return false;
            for (int i = 0; i < h; i++) { var r = wi.terrainRows[i]; if (r != null && r.Length > w) w = r.Length; }
            if (w == 0) return false; _west = RealmLand.On ? RealmLand.West : 0; _north = RealmLand.On ? RealmLand.North : 0; w += _west; h += _north;      // the lands of the kingdoms, beyond the old edges
            if (_mask == null || _mask.width != w || _mask.height != h)
            {
                if (_mask != null) Object.Destroy(_mask);
                _mask = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "WaterMask" };
            }
            var d = new byte[w * h]; var px = new Color32[w * h]; bool any = false;
            for (int row = 0; row < h; row++)
            {
                if (_west > 0 && row < wi.surfaceHeight + _south + _north) { int o2 = (h - 1 - row) * w, end = row < _north ? _west + wi.surfaceWidth : _west; for (int x = 0; x < end; x++) if (RealmLand.Terrain(x - _west, row - _north) == 'O') { any = true; d[o2 + x] = 96; px[o2 + x] = new Color32(0, 255, 0, 255); } }
                string line = row >= _north ? wi.terrainRows[row - _north] : null; if (line == null) continue; int o = (h - 1 - row) * w + _west;        // rows go top first, textures bottom first
                for (int x = 0; x < line.Length; x++) { bool sea = line[x] == 'O'; if (!sea && WaterCells.IndexOf(line[x]) < 0) continue; any = true; d[o + x] = (byte)(sea ? 96 : 0); px[o + x] = new Color32(0, sea ? (byte)255 : (byte)0, 0, 255); }
            }
            if (!any) return false;
            // distance to the shore in twelfths of a cell (straight 12, diagonal 17), up to eight cells: two sweeps
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x, v = d[i]; if (v == 0) continue; if (x > 0) v = Mathf.Min(v, d[i - 1] + 12); if (y > 0) { v = Mathf.Min(v, d[i - w] + 12); if (x > 0) v = Mathf.Min(v, d[i - w - 1] + 17); if (x < w - 1) v = Mathf.Min(v, d[i - w + 1] + 17); } d[i] = (byte)v; }
            for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { int i = y * w + x, v = d[i]; if (v == 0) continue; if (x < w - 1) v = Mathf.Min(v, d[i + 1] + 12); if (y < h - 1) { v = Mathf.Min(v, d[i + w] + 12); if (x < w - 1) v = Mathf.Min(v, d[i + w + 1] + 17); if (x > 0) v = Mathf.Min(v, d[i + w - 1] + 17); } d[i] = (byte)v; px[i].r = (byte)(v * 255 / 96); }
            _mask.SetPixels32(px); _mask.Apply(false); return true;
        }
    }
}
