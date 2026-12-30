using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace WoodsGame.Tests
{
    /// <summary>The ERYNDOR title screen: the picture is the menu, the options are invisible buttons on top of it.</summary>
    public class TitleScreenTests
    {
        VirtualInput _in;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete();
            _in = new VirtualInput(); GameInput.Source = _in;
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
            yield return new WaitForSecondsRealtime(0.6f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2";
            GameInput.Source = new KeyboardInput(); MenuList.Overlay = null;
            yield return null;
        }

        IEnumerator Press(string a) { _in.Press(a); yield return null; yield return null; }
        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        /// <summary>The phone's notice of a new version: the finger on DESCARGAR opens the link of the .apk; AHORA NO lets him play.</summary>
        [UnityTest, Timeout(90000)]
        public IEnumerator NewVersion_GivesTheLinkToThePhone()
        {
            var n = Find<UpdateNotice>(); Assert.IsNotNull(n, "notice"); string got = null; const string url = "https://example.test/ERYNDOR-v9.9.9-Android.apk";
            System.Action<string> tap = word =>
            {
                var t = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).FirstOrDefault(x => x.isActiveAndEnabled && x.GetComponent<UnityEngine.EventSystems.EventTrigger>() && x.text.ToUpperInvariant().Contains(word)); Assert.IsNotNull(t, "no button " + word);
                var p = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, t.rectTransform.TransformPoint(t.rectTransform.rect.center)) };
                UnityEngine.EventSystems.ExecuteEvents.Execute(t.gameObject, p, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            };
            n.Offer("9.9.9", url, u => got = u); yield return new WaitForSecondsRealtime(0.5f); Assert.IsNotNull(MenuList.Overlay, "the notice is over the menu"); yield return WorldScreenshots.Shot("aviso_version", 1600, 720);
            tap("DESCARGAR"); yield return new WaitForSecondsRealtime(0.5f); Assert.AreEqual(url, got, "the link opens"); yield return WorldScreenshots.Shot("aviso_version_bajando", 1600, 720);
            tap("SEGUIR"); yield return new WaitForSecondsRealtime(0.4f); Assert.IsTrue(MenuList.Overlay == null, "the menu is free again");
            got = null; n.Offer("9.9.9", url, u => got = u); yield return new WaitForSecondsRealtime(0.4f); tap("AHORA NO"); yield return new WaitForSecondsRealtime(0.4f); Assert.IsNull(got); Assert.IsTrue(MenuList.Overlay == null, "he can play without it");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Title_FillsTheScreen_WithSixOptions()
        {
            var t = Find<TitleScreen>();
            Assert.IsNotNull(t, "title screen");
            foreach (var im in t.GetComponentsInChildren<Image>().Where(i => new[] { "Art", "Halo", "Windows", "Crystals", "Letters", "Stone", "Frame", "Gem", "Word" }.Contains(i.name)))
                Assert.IsNotNull(im.sprite, im.transform.parent.name + "/" + im.name + ": its layer is missing");
            yield return new WaitForSecondsRealtime(1.2f);
            foreach (var (w, h, n) in new[] { (1280, 720, "00_title_screen"), (1680, 720, "00_title_ancha"), (960, 720, "00_title_cuadrada"), (1280, 720, "00_title_despues") }) yield return WorldScreenshots.Shot(n, w, h);
            Assert.AreEqual("Eryndor/TitleLife", t.GetComponentsInChildren<Image>().First(i => i.name == "Art").material.shader.name, "the picture moves");
            foreach (var win in new[] { new Vector2(1672, 941), new Vector2(2230, 941), new Vector2(1672, 1254) })      // it covers the window, whatever its shape
            { float k = TitleScreen.Cover(win); Assert.GreaterOrEqual(TitleScreen.ImgW * k, win.x - 0.1f); Assert.GreaterOrEqual(TitleScreen.ImgH * k, win.y - 0.1f); }
            var buttons = t.GetComponentsInChildren<Button>();
            Assert.AreEqual(TitleScreen.Count, buttons.Length, "one hitbox per printed option");
            Assert.IsTrue(buttons.All(b => b.GetComponent<Image>().color.a == 0f), "hitboxes are invisible");
            // hitboxes are stacked top to bottom over the menu box in the middle of the picture
            var ys = buttons.Select(b => b.transform.position.y).ToArray();
            for (int i = 1; i < ys.Length; i++) Assert.Less(ys[i], ys[i - 1]);
            Assert.IsFalse(t.IsEnabled(0), "no save: Continuar disabled");
            Assert.AreEqual(1, t.Index, "starts on Nueva Partida");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Title_OptionsCreditsExit_OpenAndClose()
        {
            var t = Find<TitleScreen>();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Down");                          // Cooperativo
            yield return Press("Down");                          // Opciones
            Assert.AreEqual(3, t.Index);
            yield return Press("Confirm");
            var opt = GameObject.Find("Options");
            Assert.IsTrue(opt != null && opt.activeInHierarchy, "options open");
            float v = Sfx.MusicVolume;
            yield return Press("Down");                          // Música
            yield return Press("Left");
            Assert.Less(Sfx.MusicVolume, v + 0.001f, "music volume changes");
            Sfx.MusicVolume = v;
            yield return Shot("00b_title_options");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Pause");
            Assert.IsFalse(opt.activeInHierarchy, "Esc closes options");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Down");                          // Créditos
            yield return Press("Confirm");
            var cred = GameObject.Find("Credits");
            Assert.IsTrue(cred != null && cred.activeInHierarchy, "credits open");
            Assert.IsTrue(cred.GetComponentsInChildren<Text>().Any(x => x.text.Contains("Takizawa")), "creator credited");
            yield return Shot("00c_title_credits");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Pause");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Down");                          // Salir -> confirmation, then No
            yield return Press("Confirm");
            var exit = GameObject.Find("ExitConfirm");
            Assert.IsTrue(exit != null && exit.activeInHierarchy, "exit asks first");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Press("Down");
            yield return Press("Confirm");                       // No
            Assert.IsFalse(exit.activeInHierarchy, "stayed in the game");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AccountPanel_EmailWithAt_FitsInsideItsBox()
        {
            var panel = Find<AccountPanel>();
            Assert.IsNotNull(panel, "account panel built with the menu");
            if (Account.SignedIn) Assert.Ignore("signed in on this PC: the form is not shown");
            panel.Open();
            panel.TypeInto(false, "aventurero@ejemplo.com");
            panel.TypeInto(true, "secreto123");
            yield return new WaitForSecondsRealtime(0.2f);
            var mail = panel.GetComponentsInChildren<Text>().FirstOrDefault(t => t.text.Contains("@"));
            Assert.IsNotNull(mail, "the @ is kept");
            var box = mail.transform.parent.GetComponent<RectTransform>();
            var a = new Vector3[4]; var b = new Vector3[4];
            box.GetWorldCorners(a); mail.rectTransform.GetWorldCorners(b);
            Assert.GreaterOrEqual(b[0].y, a[0].y - 0.01f, "text not below the box");
            Assert.LessOrEqual(b[1].y, a[1].y + 0.01f, "text not above the box");
            yield return Shot("00d_title_account");
            panel.Close();
        }

        static IEnumerator Shot(string name)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Documentation", "Screenshots"));
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            var modes = canvases.Select(c => c.renderMode).ToArray();
            var orders = canvases.Select(c => c.sortingOrder).ToArray();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; c.sortingOrder += 3000; }
            cam.targetTexture = rt;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            for (int i = 0; i < canvases.Length; i++) if (canvases[i]) { canvases[i].renderMode = modes[i]; canvases[i].sortingOrder = orders[i]; }
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
