using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    public partial class VideoTrailer
    {
        /// <summary>The left end of a straight open run of that many cells, near the hero.</summary>
        static Vector2 Run(int cells, float from = 12f)
        {
            var wi = WorldInfo.Current; Vector2 s = Hero.transform.position; for (float r = from; r < 170f; r += 2f) for (int k = 0; k < 36; k++) { var q = s + (Vector2)(Quaternion.Euler(0, 0, k * 10f) * Vector2.right) * r; bool ok = true; for (int i = 0; i <= cells && ok; i++) { var p = q + Vector2.right * i; ok = wi.Walkable(p) && Walker.Open(p, 0.4f); } if (ok) return q; } Debug.Log("[Video] sin carrera"); return s;
        }
        static readonly Dictionary<string, Vector2> _runs = new Dictionary<string, Vector2>();
        [UnityTest, Timeout(900000)] public IEnumerator Ma_Monturas()
        {
            yield return Earth("ranger"); Vector2 m = Run(24), n = Run(14); S.level = 40;
            foreach (var d in Mount.All) { S.mounts.Add(d.id); S.mount = d.id; S.clock = d.id == "ciervo" ? 1170 : 600; yield return Go(m); Mount.Toggle(Hero); yield return null; yield return Walked("montura_" + d.id, 0.7f, Vector2.right, 2.6f); if (Mount.Riding) Mount.Toggle(Hero); yield return null; }
            S.clock = 600; foreach (var id in new[] { "zorro", "dragoncito", "hada", "perro" }) { if (!S.pets.Contains(id)) S.pets.Add(id); S.pet = id; yield return Go(n, 3.5f); yield return Walked("mascota_" + id, 0.5f, Vector2.right, 2.4f); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator Mb_Estaciones()
        {
            yield return Earth("knight"); Vector2 n = Run(14); WeatherSystem.AutoCycle = false; foreach (int day in new[] { 1, 3, 5, 7 }) { S.day = day; S.clock = 600; yield return Go(n + new Vector2(3f, 0), 4f); yield return Go(n, 2.5f); yield return Walked("estacion_" + Seasons.Current, 0.95f, Vector2.right, 2.8f); } WeatherSystem.AutoCycle = true;
        }
        [UnityTest, Timeout(900000)] public IEnumerator Mc_Base()
        {
            yield return Earth("dark"); var at = V2Tests.Meadow(Hero); S.level = 12; yield return Go(at + new Vector2(0, -1.6f), 1f); S.clock = 600;
            void Put(string id, float x, float y) { var pc = System.Array.Find(BuildMode.Pieces, q => q.id == id); S.bag.Clear(); foreach (var (mat, n) in pc.cost) S.Give(mat, n); if (!V2Tests.BuildAt(id, at + new Vector2(x, y))) Debug.Log("[Video] no se pudo " + id + " " + x + "," + y); }
            string floor = BuildMode.Pieces.First(q => q.id.StartsWith("suelo")).id, wall = BuildMode.Pieces.First(q => q.id.StartsWith("pared")).id; Debug.Log("[Video] piezas " + string.Join(" ", BuildMode.Pieces.Select(q => q.id))); var f = Film.Roll("base", true, 1.2f); yield return new WaitForSeconds(0.5f); IEnumerator P(string id, float x, float y) { Put(id, x, y); yield return new WaitForSeconds(0.1f); }
            for (int y = 0; y <= 2; y += 2) for (int x = -2; x <= 2; x += 2) yield return P(floor, x, y); for (int x = -3; x <= 3; x++) yield return P(wall, x, 4); yield return P("mueble_bed_single", -2f, 2.4f); yield return P("baul", 2f, 2.5f); yield return P("huerto", -1f, -3.4f); yield return P("huerto", 1.2f, -3.4f); foreach (var b in Object.FindObjectsByType<BuiltSpot>(FindObjectsSortMode.None)) if (b.data.kind == "huerto") { b.data.data = "trigo"; b.data.t = Homestead.Now - 5000; }
            yield return P("torre_flechas", -4.6f, -1f); yield return P("torre_flechas", 4.6f, -1f); yield return P("campana", 3.4f, -3f); for (int i = 0; i < 5; i++) { if (i != 2) yield return P("empalizada", -4 + i * 2, -5.4f); yield return P("empalizada", -4 + i * 2, 6f); } yield return new WaitForSeconds(2f); f.Cut();
            S.clock = 1090; yield return Go(at + new Vector2(0, -1.2f), 1f); Siege.I.Begin(); yield return new WaitForSeconds(5.5f); S.clock = 1090; Hero.health.Init(900, 900); f = Film.Roll("asedio", true, 0.85f); yield return Fight(EnemyController.Active.Where(e => e && e.spawned && !e.isBoss).ToList(), 6f); f.Cut();
        }
    }
}
