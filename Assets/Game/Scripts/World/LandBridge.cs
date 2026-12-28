using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>The land bridge (2026-12-07): a narrow isthmus of sand and grass across the Southern Sea, from the sandy
    /// coast of the old world (south of the dunes, x ~280) to the green slopes of Brumagris in the Southern Lands. You
    /// can walk from one continent to the other without the ferries. It is laid over the sea when the world loads: the
    /// cells become land (the map, the spawns and the water foam see it), the sea's collision opens along it, and a
    /// picture of the isthmus is drawn over the painted water of both lands (and on the map).</summary>
    public class LandBridge : MonoBehaviour
    {
        // the centre line: (x, row of the joined map: the old world is rows 0..479, the south 480 on)
        static readonly Vector2[] Path =
        {
            new Vector2(279, 456), new Vector2(280, 470), new Vector2(284, 486),
            new Vector2(281, 502), new Vector2(276, 512), new Vector2(275, 524),
        };
        const int Row0 = 456, Row1 = 524;
        const int Px = 8;                         // picture pixels per cell
        const char Grass = '.', Sand = 'd', Road = '_';

        WorldInfo _wi;
        static int _x0, _x1;
        static bool _on;
        static readonly HashSet<Vector2Int> _made = new HashSet<Vector2Int>();   // cells that were sea (x, row)

        static float CentreX(float row)
        {
            if (row <= Path[0].y) return Path[0].x;
            for (int i = 0; i < Path.Length - 1; i++)
                if (row <= Path[i + 1].y)
                {
                    float t = Mathf.InverseLerp(Path[i].y, Path[i + 1].y, row);
                    return Mathf.Lerp(Path[i].x, Path[i + 1].x, Mathf.SmoothStep(0f, 1f, t));
                }
            return Path[Path.Length - 1].x;
        }
        static float HalfWidth(float row) => 3.6f + Mathf.PerlinNoise(row * 0.09f, 3.7f) * 1.8f;
        static float RoadX(float row) => CentreX(row) + (Mathf.PerlinNoise(row * 0.07f, 9.1f) - 0.5f) * 1.6f;

        /// <summary>What a point of the bridge is: 0 sea, 1 wet sand, 2 sand, 3 grass, 4 road (x, row as floats).</summary>
        static int Kind(float x, float row, out float inside)
        {
            inside = HalfWidth(row) - Mathf.Abs(x - CentreX(row));
            if (row < Row0 - 2 || row > Row1 + 2 || inside < 0f) return 0;
            if (Mathf.Abs(x - RoadX(row)) < 0.85f) return 4;
            if (inside < 0.55f) return 1;
            return inside < 1.7f ? 2 : 3;
        }

        /// <summary>A point near the bridge: the camera may show both lands there.</summary>
        public static bool Near(Vector2 world)
        {
            if (!_on || WorldInfo.Current == null) return false;
            float row = WorldInfo.Current.height - 1 - world.y;
            return world.x > _x0 - 40 && world.x < _x1 + 40 && row > Row0 - 50 && row < Row1 + 70;
        }

        public static void Apply(WorldInfo wi)
        {
            _on = false; _made.Clear();
            if (wi.southRows <= 0 || wi.terrainRows == null || wi.terrainRows.Length <= Row1) return;
            int baseRow = wi.terrainRows.Length - wi.southRows;
            _x0 = int.MaxValue; _x1 = int.MinValue;
            foreach (var p in Path) { _x0 = Mathf.Min(_x0, (int)p.x - 8); _x1 = Mathf.Max(_x1, (int)p.x + 8); }
            char oldRegion = RegionNear(wi, Row0, true), newRegion = RegionNear(wi, Row1, false);
            for (int row = Row0 - 2; row <= Row1 + 2; row++)
            {
                char[] t = wi.terrainRows[row].ToCharArray(), g = wi.regionRows[row].ToCharArray();
                bool ch = false;
                for (int x = _x0; x <= _x1 && x < t.Length; x++)
                {
                    if (t[x] != 'O') continue;
                    int k = Kind(x + 0.5f, row + 0.5f, out _);
                    if (k == 0) continue;
                    char c = k == 4 ? Road : k == 3 ? Grass : Sand;
                    char rg = row < baseRow ? oldRegion : newRegion;
                    t[x] = c; g[x] = rg; ch = true;
                    _made.Add(new Vector2Int(x, row));
                    if (row >= baseRow) SouthLands.SetCell(x, row - baseRow, c, rg);
                }
                if (ch) { wi.terrainRows[row] = new string(t); wi.regionRows[row] = new string(g); }
            }
            if (_made.Count == 0) return;
            _on = true;
            PaintMap(wi);
            var go = new GameObject("LandBridge");
            go.transform.SetParent(wi.transform, false);
            go.AddComponent<LandBridge>()._wi = wi;
        }

        /// <summary>The region of the land the bridge leaves from (the first land cell up or down the centre line).</summary>
        static char RegionNear(WorldInfo wi, int row, bool up)
        {
            for (int i = 0; i < 40; i++)
            {
                int r = up ? row - i : row + i;
                if (r < 0 || r >= wi.terrainRows.Length) break;
                int x = Mathf.RoundToInt(CentreX(row));
                if (x < wi.terrainRows[r].Length && wi.terrainRows[r][x] != 'O') return wi.regionRows[r][x];
            }
            return wi.regionRows[row][Mathf.RoundToInt(CentreX(row))];
        }

        static Color32 ColorOf(int kind, float x, float row, float inside)
        {
            uint h = (uint)(Mathf.FloorToInt(x * Px) * 73856093 ^ Mathf.FloorToInt(row * Px) * 19349663);
            h = (h ^ (h >> 13)) * 1274126177u;
            float n = ((h & 255) / 255f - 0.5f) * 0.07f;
            float blot = Mathf.PerlinNoise(x * 0.35f, row * 0.35f) - 0.5f;
            Color c;
            Color sand = new Color(0.8f, 0.72f, 0.5f), wet = new Color(0.55f, 0.52f, 0.42f);
            Color grass = new Color(0.27f, 0.42f, 0.2f), dark = new Color(0.19f, 0.32f, 0.16f);
            Color road = new Color(0.55f, 0.45f, 0.31f);
            switch (kind)
            {
                case 1: c = Color.Lerp(wet, sand, inside / 0.55f); break;
                case 2: c = Color.Lerp(sand, new Color(0.74f, 0.66f, 0.45f), Mathf.Clamp01(blot + 0.5f) * 0.5f); break;
                case 4:
                    float e = Mathf.Abs(x - RoadX(row)) / 0.85f;
                    c = Color.Lerp(road, inside < 1.7f ? sand : grass, Mathf.SmoothStep(0.55f, 1f, e));
                    break;
                default:
                    c = Color.Lerp(grass, dark, Mathf.Clamp01(blot * 1.6f + 0.4f));
                    c = Color.Lerp(sand, c, Mathf.Clamp01((inside - 1.7f) / 0.5f));      // grass fades into the beach
                    if ((h >> 8 & 63) == 0) c = Color.Lerp(c, new Color(0.42f, 0.58f, 0.27f), 0.6f);   // tufts
                    break;
            }
            return new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
        }

        /// <summary>The cell was sea before the bridge (where the picture is drawn; the coasts keep their painting).</summary>
        static bool WasSea(int x, int row) => _made.Contains(new Vector2Int(x, row));

        /// <summary>The isthmus on the world map (one pixel per cell or so).</summary>
        static void PaintMap(WorldInfo wi)
        {
            var sp = wi.mapSprite;
            if (sp == null || !sp.texture.isReadable) return;
            var tex = sp.texture;
            int rows = wi.terrainRows.Length, sw = Mathf.Max(1, wi.surfaceWidth);
            float sx = tex.width / (float)sw, sy = tex.height / (float)rows;
            try
            {
                foreach (var c in _made)
                {
                    int k = Kind(c.x + 0.5f, c.y + 0.5f, out float ins);
                    var col = ColorOf(k, c.x + 0.5f, c.y + 0.5f, ins);
                    int px0 = Mathf.FloorToInt(c.x * sx), px1 = Mathf.Max(px0 + 1, Mathf.FloorToInt((c.x + 1) * sx));
                    int py1 = tex.height - Mathf.FloorToInt(c.y * sy), py0 = Mathf.Min(py1 - 1, tex.height - Mathf.FloorToInt((c.y + 1) * sy));
                    for (int py = Mathf.Max(0, py0); py < Mathf.Min(tex.height, py1); py++)
                        for (int px = px0; px < Mathf.Min(tex.width, px1); px++) tex.SetPixel(px, py, col);
                }
                tex.Apply(false);
            }
            catch (System.Exception e) { Debug.LogWarning("LandBridge map: " + e.Message); }
        }

        void Start()
        {
            OpenCollision();
            DrawPicture();
        }

        /// <summary>The sea of the old world has collision tiles: none on the bridge, and the sea beside it gets its own.</summary>
        void OpenCollision()
        {
            Tilemap col = null;
            foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision" && tm.GetComponent<TilemapCollider2D>() != null)
                {
                    // the world's own one: the biggest (castles and caves may have collision layers of the same name)
                    var b = tm.cellBounds;
                    if (col == null || b.size.x * (long)b.size.y > col.cellBounds.size.x * (long)col.cellBounds.size.y) col = tm;
                }
            if (col == null) return;
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            int baseRow = _wi.terrainRows.Length - _wi.southRows;
            // the builder walled the old map in with 4 rows of solid cells below its last row (y -1..-4): those rows are
            // the first rows of the south, so the wall cut the bridge (and any land up there). It opens wherever the south
            // has open ground (2026-12-07).
            int opened = 0;
            for (int k = 0; k < 6 && baseRow + k < _wi.terrainRows.Length; k++)
            {
                string tr = _wi.terrainRows[baseRow + k];
                for (int x = 0; x < tr.Length; x++)
                {
                    if (WorldInfo.SolidTerrain.IndexOf(tr[x]) >= 0) continue;
                    var cell = new Vector3Int(x, -1 - k, 0);
                    if (col.HasTile(cell)) { col.SetTile(cell, null); opened++; }
                }
            }
            if (opened > 0) Debug.Log($"LandBridge: {opened} cells of the old map's southern wall opened");
            foreach (var c in _made)
            {
                if (c.y >= baseRow) continue;                         // the south makes its collision from its own cells
                var cell = new Vector3Int(c.x, _wi.height - 1 - c.y, 0);
                if (col.HasTile(cell)) col.SetTile(cell, null);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = c.x + dx, nr = c.y + dy;
                        if (nr < 0 || nr >= baseRow || nx < 0 || nx >= _wi.terrainRows[nr].Length) continue;
                        if (WorldInfo.SolidTerrain.IndexOf(_wi.terrainRows[nr][nx]) < 0) continue;
                        var nc = new Vector3Int(nx, _wi.height - 1 - nr, 0);
                        if (!col.HasTile(nc)) col.SetTile(nc, tile);
                    }
            }
        }

        /// <summary>The picture of the isthmus, over the painted sea of both lands, with soft wet edges.</summary>
        void DrawPicture()
        {
            int rx0 = _x0, rx1 = _x1 + 1, r0 = Row0 - 2, r1 = Row1 + 3;
            int w = (rx1 - rx0) * Px, h = (r1 - r0) * Px;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "LandBridge" };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                float row = r1 - (j + 0.5f) / Px;                      // texture rows go bottom first
                int cr = Mathf.FloorToInt(row);
                for (int i = 0; i < w; i++)
                {
                    float x = rx0 + (i + 0.5f) / Px;
                    int cx = Mathf.FloorToInt(x);
                    int k = Kind(x, row, out float ins);
                    if (k == 0) continue;
                    // only over what was sea: the coasts keep their own painting (a soft seam over a third of a cell)
                    float a = WasSea(cx, cr) ? 1f : 0f;
                    if (a <= 0f)
                    {
                        float fy = row - cr, fx = x - cx;
                        if (fy < 0.34f && WasSea(cx, cr - 1)) a = 1f - fy / 0.34f;
                        else if (fy > 0.66f && WasSea(cx, cr + 1)) a = (fy - 0.66f) / 0.34f;
                        else if (fx < 0.34f && WasSea(cx - 1, cr)) a = 1f - fx / 0.34f;
                        else if (fx > 0.66f && WasSea(cx + 1, cr)) a = (fx - 0.66f) / 0.34f;
                        if (a <= 0f) continue;
                    }
                    if (k == 1) a *= Mathf.Clamp01(0.35f + ins / 0.55f);   // the wet edge melts into the water
                    var c = ColorOf(k, x, row, ins);
                    c.a = (byte)(a * 255);
                    px[j * w + i] = c;
                }
            }
            tex.SetPixels32(px); tex.Apply(false);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Px);
            var go = new GameObject("isthmus");
            go.transform.SetParent(transform, false);
            float bottomY = _wi.height - r1;                          // world y of the lowest row's bottom edge
            go.transform.position = new Vector3(rx0, bottomY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = -89;
            WorldPictures.AddGround(sp, new Rect(rx0, bottomY, rx1 - rx0, r1 - r0));
        }
    }
}
