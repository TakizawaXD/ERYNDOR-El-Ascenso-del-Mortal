using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Main-menu side of the auto-updater: shows the game version in a corner and, when GitHub has a newer
    /// release, a dialog that announces it ("Nueva versión disponible") and installs it on its own with a progress
    /// bar; the game then restarts in the new version. On a phone it gives the link to the new .apk (Offer).</summary>
    public class UpdateNotice : MonoBehaviour
    {
        /// <summary>It asks again when the menu comes back after this long: on a phone the game stays open for days.</summary>
        const float AskAgain = 3 * 3600f;
        static float _askedAt = -AskAgain;

        GameObject _dim;
        Text _line1, _line2, _status;
        RectTransform _barFill;
        const float BarW = 150;

        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Accent = new Color32(0xd9, 0xa8, 0xff, 0xff),
                              Gold = new Color32(0xff, 0xc8, 0x5a, 0xff);

        public static UpdateNotice Create(RectTransform root)
        {
            var n = root.gameObject.AddComponent<UpdateNotice>();
            n.Build(root);
            return n;
        }

        void Build(RectTransform root)
        {
            // version tag, bottom-right of the title screen
            UIRoot.Label(root, "v" + GameUpdater.CurrentVersion, new Vector2(1, 0), new Vector2(-4, 3), TextAnchor.LowerRight, Soft);

            var dim = UIRoot.Rect(root, "UpdateNotice", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.85f);
            var size = new Vector2(220, 90);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var bg = UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = size;
            if (!GameAssets.I || !GameAssets.I.panel) bg.color = new Color(0.08f, 0.05f, 0.14f, 0.95f);
            UIRoot.Label(box, "¡Nueva versión disponible!", new Vector2(0.5f, 1), new Vector2(0, -8), TextAnchor.UpperCenter, Accent);
            _line1 = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -24), TextAnchor.UpperCenter, UIRoot.Cream);
            _line2 = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -36), TextAnchor.UpperCenter, Soft);

            var bar = UIRoot.Rect(box, "Bar", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(BarW + 4, 6));
            bar.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.06f, 0.9f);
            _barFill = UIRoot.Rect(bar, "Fill", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2(0, 2));
            _barFill.gameObject.AddComponent<Image>().color = Gold;

            _status = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -66), TextAnchor.UpperCenter, Gold);
            dim.gameObject.SetActive(false);
            _dim = dim.gameObject;
        }

        void Start()
        {
            Ask();
        }
        void OnApplicationPause(bool paused) { if (!paused) Ask(); }
        void Ask()
        {
            if (!GameUpdater.Supported || Time.realtimeSinceStartup - _askedAt < AskAgain || _dim == null || _dim.activeSelf || _sheet) return;
            _askedAt = Time.realtimeSinceStartup; StartCoroutine(Run());
        }

        GameObject _sheet;
        /// <summary>The phone's notice (user, 2026-12-29): two buttons for the finger. The link is the .apk itself, so the download starts by itself;
        /// then the same sheet says how to install it.</summary>
        public void Offer(string version, string url, System.Action<string> open)
        {
            if (string.IsNullOrEmpty(url)) return;
            Sheet("¡HAY UNA ACTUALIZACIÓN!", $"Tienes la {GameUpdater.CurrentVersion} y ya salió la {version}.\nSe instala encima: tus partidas se conservan.", "DESCARGAR", "AHORA NO", () =>
            {
                open(url);
                Sheet("SE ESTÁ DESCARGANDO", "Mira las descargas de tu teléfono. Cuando termine, toca el archivo ERYNDOR y elige Instalar.", "DESCARGAR OTRA VEZ", "SEGUIR JUGANDO", () => open(url));
            });
            Sfx.Play("select", 0.8f);
        }
        void Sheet(string title, string body, string yes, string no, System.Action onYes)
        {
            const float W = 250, H = 124; CloseSheet();
            var dim = UIRoot.Rect(transform, "UpdateSheet", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.82f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H)); UIRoot.Backing(box, new Vector2(W, H)); UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true).rectTransform.sizeDelta = new Vector2(W, H);
            UIRoot.Label(box, title, new Vector2(0.5f, 1), new Vector2(0, -9), TextAnchor.UpperCenter, UIRoot.Gold);
            var t = UIRoot.Label(box, body, new Vector2(0.5f, 1), new Vector2(0, -27), TextAnchor.UpperCenter, UIRoot.Cream); t.rectTransform.sizeDelta = new Vector2(W - 24, 40); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            MenuList.Create(box, new[] { yes, no }, new System.Action[] { onYes, CloseSheet }, new Vector2(0, -H / 2f + 34), Soft, UIRoot.Gold, 14, 150);
            _sheet = dim.gameObject; dim.SetAsLastSibling(); MenuList.Overlay = _sheet;
        }
        void CloseSheet() { if (!_sheet) return; if (MenuList.Overlay == _sheet) MenuList.Overlay = null; Destroy(_sheet); _sheet = null; }

        IEnumerator Run()
        {
            yield return GameUpdater.Check();
            if (GameUpdater.State != GameUpdater.Phase.Available) yield break;    // up to date or offline: play as usual

            // a phone cannot replace itself: offer the new .apk (it installs over this one and keeps the saves)
            if (!GameUpdater.CanSelfInstall) { Offer(GameUpdater.LatestVersion, GameUpdater.DownloadUrl, Application.OpenURL); yield break; }

            // announce it and update right away
            _line1.text = $"v{GameUpdater.CurrentVersion}  >  v{GameUpdater.LatestVersion}";
            _line2.text = "El juego se actualizará y se reiniciará solo.";
            MenuList.Overlay = _dim;
            _dim.SetActive(true);
            Sfx.Play("select", 0.8f);
            yield return new WaitForSecondsRealtime(1.2f);

            var job = StartCoroutine(GameUpdater.DownloadAndInstall());
            while (GameUpdater.State == GameUpdater.Phase.Available || GameUpdater.State == GameUpdater.Phase.Downloading)
            {
                _status.text = $"Descargando...  {Mathf.RoundToInt(GameUpdater.Progress * 100)}%";
                _barFill.sizeDelta = new Vector2(Mathf.Round(BarW * GameUpdater.Progress), 2);
                yield return null;
            }
            yield return job;

            if (GameUpdater.State == GameUpdater.Phase.Installing)
            {
                _barFill.sizeDelta = new Vector2(BarW, 2);
                _status.text = "Instalando... el juego se reiniciará";
                yield break;                                                    // the game quits; the installer relaunches it
            }

            // failed: say why and let the player continue with the current version
            _line2.text = GameUpdater.Error ?? "No se pudo actualizar.";
            _line2.horizontalOverflow = HorizontalWrapMode.Wrap;
            _line2.verticalOverflow = VerticalWrapMode.Truncate;                 // at most two lines, never over the prompt
            _line2.rectTransform.sizeDelta = new Vector2(200, 26);
            _barFill.parent.gameObject.SetActive(false);                       // no progress bar when it failed
            _status.rectTransform.anchoredPosition = new Vector2(0, -70);
            _status.text = "Enter para jugar con esta versión";
            yield return new WaitForSecondsRealtime(0.3f);
            while (!(GameInput.Confirm || GameInput.Pause || GameInput.Interact)) yield return null;
            _dim.SetActive(false);
            if (MenuList.Overlay == _dim) MenuList.Overlay = null;
        }
    }
}
