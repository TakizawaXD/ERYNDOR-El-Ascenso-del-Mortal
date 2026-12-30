using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The built game checks itself (2026-12-26): "ERYNDOR.exe -comprobar" plays alone for a minute with a hero of its own, and writes to the log how
    /// many animations each character carries, whether their pictures really change, and the frame rate in the busiest places. It never touches the
    /// player's saves (own key, no account). Without that word on the command line it does nothing. A build without animations cannot pass unseen again.</summary>
    public class BuildCheck : MonoBehaviour
    {
        static int _on = -1;
        public static bool On { get { if (_on < 0) _on = !Application.isEditor && System.Environment.GetCommandLineArgs().Contains("-comprobar") ? 1 : 0; return _on == 1; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (!On) return; var go = new GameObject("BuildCheck"); DontDestroyOnLoad(go); go.AddComponent<BuildCheck>(); }

        static void Say(string s) => Debug.Log("[Comprobar] " + s);

        IEnumerator Start()
        {
            SaveSystem.Key = "woods_save_COMPROBAR"; SaveSystem.Delete(); GfxSettings.Adaptive = false; GameManager.State = PlayerState.NewCharacter("knight"); GameManager.State.maxHP = GameManager.State.hp = 9999;
            yield return new WaitForSeconds(2f); GameManager.LoadWorld(); float t0 = Time.realtimeSinceStartup, worst = 0;
            while ((PlayerController.Current == null || !RealmLand.Built) && Time.realtimeSinceStartup - t0 < 180f || LoadingScreen.Visible) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            var hero = PlayerController.Current; if (hero == null) { Say("FALLO: el mundo no carga"); Application.Quit(2); yield break; }
            Say($"jugable en {Time.realtimeSinceStartup - t0:0.0} s; el cuadro más largo {worst:0.0} s"); if (System.Environment.GetCommandLineArgs().Contains("-carga")) { yield return new WaitForSeconds(3f); SaveSystem.Delete(); Application.Quit(0); yield break; }
            hero.health.Init(9999, 9999); DayNight.SkipTo(10); yield return new WaitForSeconds(4f); Say($"mundo cargado en {Time.realtimeSinceStartup - t0:0} s");

            // every animator of the world: does its controller still hold its clips, and do the clips last more than nothing?
            int with = 0, clips = 0; var empty = new HashSet<string>();
            foreach (var a in Resources.FindObjectsOfTypeAll<Animator>())
            {
                var c = a.runtimeAnimatorController; if (c == null) { if (a.gameObject.scene.IsValid() && a.enabled) empty.Add(a.transform.root.name + " (sin controlador)"); continue; }
                int n = 0; foreach (var k in c.animationClips) if (k != null && k.length > 0f) n++; with++; clips += n; if (n == 0 && c.name != "JefeVacio" && c.name != "CuerpoVacio") empty.Add(c.name);          // JefeVacio: bosses that draw themselves
            }
            Say($"animadores {with}, clips {clips}, sin animaciones {empty.Count}: " + string.Join(", ", empty.Take(20)));

            // and those that wait on the disk (BodyLook, JefeLook): every creature, villager, hero and boss is really inside the build, with its pictures
            var lost = new List<string>(); int bodies = 0; var stage = new GameObject("Muestra"); stage.transform.position = new Vector3(0, -9000, 0); var show = stage.AddComponent<SpriteRenderer>(); stage.AddComponent<Animator>();
            var names = new List<string>(); var written = Resources.Load<TextAsset>("Animaciones"); if (written == null) lost.Add("la lista Animaciones.txt"); else foreach (var line in written.text.Split('\n')) if (line.Trim() != "") names.Add(line.Trim());      // written by ReleaseBuilder.AnimationsReady
            foreach (var n in names)
            {
                var q = Resources.LoadAsync<JefeRef>(n); yield return q; var r = q.asset as JefeRef; if (r == null || r.body == null) { lost.Add(n); continue; } bodies++; int good = 0, total = 0;
                foreach (var k in r.body.animationClips.Distinct()) { total++; if (k == null || k.length <= 0f) continue; show.sprite = null; k.SampleAnimation(stage, 0f); if (show.sprite != null && show.sprite.texture != null) good++; }
                clips += good; if (total == 0 || good < total) lost.Add($"{n} ({good} de {total})"); if (bodies % 10 == 0) yield return Resources.UnloadUnusedAssets();
            }
            Destroy(stage); yield return Resources.UnloadUnusedAssets(); Say($"cuerpos guardados {bodies} de {names.Count}, clips en total {clips}, con fallos {lost.Count}: " + string.Join(", ", lost.Take(20))); foreach (var l in lost) empty.Add(l);

            var spots = new List<(string n, Vector2 at)> { ("bosque", new Vector2(187, 239)), ("pueblo", WorldSim.Towns[0].Center) };
            foreach (var r in new[] { "valtherion", "aurelith", "noxheim", "valgrimm", "mirasol", "ytzala" }) { var l = RealmLand.Of(Realms.Get(r)); if (l != null) spots.Add((r, l.gate + Vector2.up * 24f)); }
            int bad = empty.Count, still = 0;
            foreach (var (name, at) in spots)
            {
                var rb = hero.GetComponent<Rigidbody2D>(); rb.position = at; rb.linearVelocity = Vector2.zero; hero.transform.position = at; yield return new WaitForSeconds(3f);
                var seen = new Dictionary<SpriteRenderer, HashSet<Sprite>>(); var ms = new List<float>(); float end = Time.unscaledTime + 5f;
                foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) { var sr = a.GetComponent<SpriteRenderer>(); if (sr != null && sr.isVisible && a.isActiveAndEnabled) seen[sr] = new HashSet<Sprite>(); }
                while (Time.unscaledTime < end) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000f); foreach (var k in seen) if (k.Key != null) k.Value.Add(k.Key.sprite); }
                int moving = seen.Count(k => k.Value.Count > 1); if (seen.Count > 0 && moving == 0) still++;
                ms.Sort(); float sum = ms.Sum(); int slow = ms.Count(m => m > 1000f / 60f * 1.5f);
                Say($"{name}: {ms.Count / (sum / 1000f):0} fps, mediana {ms[ms.Count / 2]:0.0} ms, peor 1% {ms[(int)(ms.Count * 0.99f)]:0.0} ms, tirones {slow} de {ms.Count}; personajes a la vista {seen.Count}, animándose {moving}");
                yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot($"comprobar_{name}.png"); yield return null; yield return null;
            }
            Say(bad == 0 && still == 0 ? "BIEN: todo se anima" : $"FALLO: {bad} sin animaciones, {still} sitios quietos"); SaveSystem.Delete(); Application.Quit(bad == 0 && still == 0 ? 0 : 1);
        }
    }
}
