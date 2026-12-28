using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace WoodsGame.Tests
{
    /// <summary>No word may leave its box (2026-12-26): opens every panel and measures the painted letters against the box that holds them.</summary>
    public class TextFitTests
    {
        static PlayerState S => GameManager.State; bool _tray;
        [UnitySetUp] public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; _tray = Hud.TrayOpen; Hud.TrayOpen = true;
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && PlayerController.Current != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(4f); S.level = 100; S.coins = 1234567; S.maxHP = S.hp = 9999; PlayerController.Current.health.Init(9999);
        }
        [UnityTearDown] public IEnumerator TearDown() { Hud.TrayOpen = _tray; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); GameManager.SetPaused(false); Time.timeScale = 1; yield return null; }

        static Rect Over(RectTransform r, Transform root) { var c = new Vector3[4]; r.GetWorldCorners(c); var a = root.InverseTransformPoint(c[0]); var b = root.InverseTransformPoint(c[2]); return Rect.MinMaxRect(a.x, a.y, b.x, b.y); }
        /// <summary>The letters as painted, in units of the canvas (null: nothing to see).</summary>
        static Rect? Ink(Text t, Transform root)
        {
            var g = t.cachedTextGenerator; if (g == null || g.vertexCount < 8) return null; float k = 1f / t.pixelsPerUnit; Vector2 lo = Vector2.one * 9999, hi = -lo; var v = g.verts; int n = 0;
            for (int i = 0; i + 3 < v.Count; i += 4) { if (v[i].color.a < 20 || Mathf.Abs(v[i].position.x - v[i + 2].position.x) < 0.01f) continue; n++; for (int j = 0; j < 4; j++) { Vector2 p = root.InverseTransformPoint(t.rectTransform.TransformPoint(v[i + j].position * k)); lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } }
            return n == 0 ? (Rect?)null : Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
        static string Cut(string s) { s = s.Replace('\n', ' '); return s.Substring(0, Mathf.Min(26, s.Length)); }
        /// <summary>The panel a text belongs to: only words of the same one can clash.</summary>
        static Transform Top(Transform t) { var root = t.GetComponentInParent<Canvas>().rootCanvas.transform; while (t.parent != null && t.parent != root && t.parent.parent != root && t.parent.name != "UI") t = t.parent; return t; }
        static bool Seen(Component c) { foreach (var g in c.GetComponentsInParent<CanvasGroup>()) if (g.alpha < 0.05f) return false; return true; }
        static void Measure(string panel, SortedSet<string> bad)
        {
            Canvas.ForceUpdateCanvases();
            var inks = new List<(Text t, Rect r)>();
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.1f || !Seen(t)) continue; var cv = t.canvas; if (cv == null || cv.rootCanvas.renderMode == RenderMode.WorldSpace) continue; var root = cv.rootCanvas.transform; var ink = Ink(t, root); if (ink == null) continue;
                Image box = null; for (var p = t.transform.parent; p != null && p != root; p = p.parent) { var im = p.GetComponent<Image>(); if (im == null) foreach (Transform ch in p) { var c = ch.GetComponent<Image>(); if (c != null && ch.GetSiblingIndex() == 0 && ch != t.transform && ((RectTransform)ch).anchorMin == Vector2.zero && ((RectTransform)ch).anchorMax == Vector2.one) { im = c; break; } } if (im != null && im.enabled && im.color.a > 0.3f) { var q = Over(im.rectTransform, root); if (q.height >= 9f && q.width >= 20f) { box = im; break; } } }
                var r = ink.Value; var b = box != null ? Over(box.rectTransform, root) : Over((RectTransform)root, root); var mask = t.GetComponentInParent<RectMask2D>(); if (mask != null && !Over(mask.rectTransform, root).Overlaps(r)) continue;
                if (panel != "globo" && panel != "globo_largo" && panel != "aviso" && t.transform.GetComponentInParent<Hud>() == null) inks.Add((t, r));
                float m = box != null ? 1.2f : 0f; float l = b.xMin + m - r.xMin, d = b.yMin + m - r.yMin, x = r.xMax - b.xMax + m, u = r.yMax - b.yMax + m; float w = Mathf.Max(l, d, x, u); if (w <= 0.6f) continue;
                string way = ""; for (var p = t.transform; p != null && p != root && way.Length < 70; p = p.parent) way = p.name + "/" + way;
                bad.Add($"{panel} | {(w == l ? "izquierda" : w == d ? "abajo" : w == x ? "derecha" : "arriba")} {w:0.0} | «{t.text.Replace('\n', ' ').Substring(0, Mathf.Min(38, t.text.Length))}» | {way}");
            }
            for (int i = 0; i < inks.Count; i++) for (int k = i + 1; k < inks.Count; k++)
            {
                Rect a = inks[i].r, b = inks[k].r; if (Top(inks[i].t.transform) != Top(inks[k].t.transform)) continue; float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                if (ox > 1.5f && oy > 2f) bad.Add($"{panel} | se pisan {ox:0}x{oy:0} | «{Cut(inks[i].t.text)}» y «{Cut(inks[k].t.text)}»");
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryPanel_KeepsItsWordsInside()
        {
            var bad = new SortedSet<string>(); UIRoot.TitleCard("", ""); UIRoot.Toast("", 0); IEnumerator See(string n, Action open, bool photo = false) { WorldUI.CloseAll(); yield return null; open(); yield return new WaitForSecondsRealtime(0.5f); Measure(n, bad); if (photo) yield return WorldScreenshots.Shot("texto_" + n); }
            var hero = PlayerController.Current.transform; UIRoot.Say(hero, "¡AHÍ ESTÁ!", 6); yield return new WaitForSecondsRealtime(0.4f); Measure("globo", bad); yield return WorldScreenshots.Shot("texto_globo");
            UIRoot.Say(hero, "¡Mira por dónde andas, que el pan no se hace solo y hoy hay cola!", 6); yield return new WaitForSecondsRealtime(0.4f); Measure("globo_largo", bad); yield return WorldScreenshots.Shot("texto_globo_largo"); UIRoot.Toast("EL PUEBLO GUARDA ALGO PARA TI: UN AGUJERO MÁS GRANDE QUE LA BOLSA Y MUY QUEJICA", 4); yield return new WaitForSecondsRealtime(0.4f); Measure("aviso", bad); yield return new WaitForSecondsRealtime(4f);
            foreach (var line in new[] { "APRENDIZ: ¿Ves esa abolladura? Es mía.", "UN ALTAR DE OBSIDIANA. EN SU CENTRO ARDE UN CÍRCULO DE RUNAS QUE PIDE ALMAS." }) { UIRoot.ShowDialog(line); yield return new WaitForSecondsRealtime(3f); Measure("cartel", bad); yield return WorldScreenshots.Shot("texto_cartel"); ((VirtualInput)GameInput.Source).Press("Interact"); yield return new WaitForSecondsRealtime(0.3f); }
            yield return See("charla", () => WorldUI.Talk(null, "Reina Samira", "Señora de Mirasol", "Un buen trato deja a los dos un poco molestos.", new[] { "¿En qué puedo servir?", "Hablar del reino", "Rendir homenaje (100 monedas)", "Con vuestro permiso" }, new Action[] { WorldUI.CloseAll, WorldUI.CloseAll, WorldUI.CloseAll, WorldUI.CloseAll }), true);
            yield return See("mapa", WorldUI.ToggleMap, true); yield return See("ficha", WorldUI.ToggleCharacter, true); yield return See("bolsa", WorldUI.ToggleInventory, true); yield return See("diario", WorldUI.ToggleJournal, true); yield return See("arbol", WorldUI.ToggleSkills, true); yield return See("logros", WorldUI.OpenAchievements, true); yield return See("album", () => WorldUI.OpenAlbum(0), true); yield return See("barra", WorldUI.OpenLoadout, true);
            yield return See("tienda", () => WorldUI.OpenShop("general", ""), true); yield return See("exotica", () => WorldUI.OpenShop("exotic", "")); yield return See("remedios", () => WorldUI.OpenShop("healer", "")); foreach (WorldUI.TradeMode m in Enum.GetValues(typeof(WorldUI.TradeMode))) yield return See("trato_" + m, () => WorldUI.OpenTrade(m, ""), m == WorldUI.TradeMode.Upgrade); yield return See("almacen", WorldUI.OpenStash, true); yield return See("fabricar", () => WorldUI.OpenCraft(true), true);
            WorldUI.CloseAll(); yield return null; GameManager.SetPaused(true); yield return new WaitForSecondsRealtime(0.3f); Measure("pausa", bad); UIRoot.ShowControls(true); yield return new WaitForSecondsRealtime(0.3f); Measure("controles", bad); yield return WorldScreenshots.Shot("texto_controles"); UIRoot.ShowControls(false); GameManager.SetPaused(false);
            foreach (var b in bad) Debug.Log("TEXTO " + b); Assert.IsEmpty(bad, string.Join("\n", bad.Take(12)));
        }
    }
}
