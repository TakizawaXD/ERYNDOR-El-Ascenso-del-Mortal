using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The rider sits on the animal, whatever he rode before and however he got off (2026-12-29: from one mount to the next he floated higher each time).</summary>
    public class MountTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Rider_SitsOnEveryMount()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built && Trails.All.Count > 0, 180f, "load"); yield return new WaitForSeconds(0.5f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); S.clock = 12 * 60;
            var wi = WorldInfo.Current; var input = (VirtualInput)GameInput.Source; var bad = new List<string>(); var body = Hero.BodyRenderer.transform; float home = body.localPosition.y;
            // an open field: the spot of the golden plains with the fewest things around
            Vector2 open = Vector2.zero; int least = 999; var things = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Select(r => (Vector2)r.transform.position).ToList();
            foreach (var t in Trails.All) foreach (var p in t.way) if (wi.RegionAt(p) == 'P' && Enumerable.Range(-5, 11).All(x => wi.Walkable(p + Vector2.right * x))) { int n = things.Count(q => (q - p).sqrMagnitude < 25f); if (n < least) { least = n; open = p; } }
            Assert.Less(least, 999, "no hay campo abierto");
            foreach (var d in Mount.All)
            {
                foreach (var e in EnemyController.Active.ToArray()) if (e) Object.Destroy(e.gameObject); WorldTests.Teleport(Hero, open); if (Mount.Riding) Mount.Current.Dismount(); S.mounts.Clear(); S.mounts.Add(d.id); S.mount = d.id; Mount.Toggle(Hero); yield return new WaitForSeconds(0.8f);
                if (!Mount.Riding) { bad.Add(d.id + " no se deja montar"); continue; } float up = body.localPosition.y - home; float seat = (d.seatY - d.hide + Mount.Foot) / 16f; if (Mathf.Abs(up - seat) > 0.08f) bad.Add($"{d.id}: jinete a {up:0.00} (silla {seat:0.00})"); yield return WorldScreenshots.Shot("montado_" + d.id);
                input.move = Vector2.left; yield return new WaitForSeconds(0.45f); yield return WorldScreenshots.Shot("montado_" + d.id + "_corre"); input.move = Vector2.zero; yield return null;
            }
            // off a mushroom he lands on his own feet
            BiomePlay.Launch(Hero, open + Vector2.right * 2f); yield return new WaitForSeconds(1.2f); if (Mount.Riding) bad.Add("vuela montado"); if (Mathf.Abs(body.localPosition.y - home) > 0.02f) bad.Add($"queda flotando a {body.localPosition.y - home:0.00}");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
