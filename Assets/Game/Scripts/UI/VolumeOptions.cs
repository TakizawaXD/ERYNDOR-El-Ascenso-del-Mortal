using UnityEngine;

namespace WoodsGame
{
    /// <summary>Music and effects volume rows of the pause menu: ← → change them in steps of 10 %, Enter cycles them
    /// (100 % wraps to 0 %). The values are saved and apply at once.</summary>
    public class VolumeOptions : MonoBehaviour
    {
        public MenuList menu;
        public const int MusicRow = 1, SfxRow = 2;

        /// <summary>Pause menu rows (2026-11-30): the volume rows are plain words, their bars are drawn beside them
        /// (VolumeBars: the pixel font has no '|', the old text bars showed only dots).</summary>
        public static string[] PauseLabels() => new[] { "CONTINUAR", "MÚSICA", "EFECTOS", "PERSONALIZAR HÉROE", "LOGROS", "CUENTA", "CONTROLES", "REPORTAR UN ERROR", "DONAR", "MENÚ PRINCIPAL" };
        public static string MusicLabel => "MÚSICA  " + Bar(Sfx.MusicVolume);
        public static string SfxLabel => "EFECTOS  " + Bar(Sfx.SfxVolume);

        static string Bar(float v)
        {
            int n = Mathf.RoundToInt(v * 10);
            return new string('|', n) + new string('.', 10 - n) + " " + Mathf.RoundToInt(v * 100) + "%";
        }

        void OnEnable() { Refresh(); }

        void Update()
        {
            if (menu == null || !menu.isActiveAndEnabled) return;
            if (MenuList.Overlay != null && MenuList.Overlay.activeInHierarchy) return;
            int i = menu.Index;
            if (i != MusicRow && i != SfxRow) return;
            if (GameInput.Left) Change(i, -1, false);
            else if (GameInput.Right) Change(i, +1, false);
        }

        public void Change(int row, int dir, bool wrap)
        {
            float v = row == MusicRow ? Sfx.MusicVolume : Sfx.SfxVolume;
            int step = Mathf.RoundToInt(v * 10) + dir;
            if (wrap && step > 10) step = 0;
            step = Mathf.Clamp(step, 0, 10);
            if (row == MusicRow) Sfx.MusicVolume = step / 10f; else Sfx.SfxVolume = step / 10f;
            Sfx.ApplyVolumes();
            Refresh();
            if (row == SfxRow) Sfx.Play("select", 1f);
        }

        public void Refresh()
        {
            if (menu != null) menu.SetLabels(PauseLabels());
        }
    }

    /// <summary>Ten-step volume bars drawn beside the Música / Efectos rows of a menu, with the percentage.</summary>
    public class VolumeBars : MonoBehaviour
    {
        readonly UnityEngine.UI.Image[] _music = new UnityEngine.UI.Image[10], _sfx = new UnityEngine.UI.Image[10];
        UnityEngine.UI.Text _mPct, _sPct;
        MenuList _menu;
        int _mRow, _sRow;

        public void Build(Transform box, MenuList menu, int musicRow, int sfxRow)
        {
            _menu = menu; _mRow = musicRow; _sRow = sfxRow;
            Row(box, menu.Item(musicRow).rectTransform, _music, out _mPct);
            Row(box, menu.Item(sfxRow).rectTransform, _sfx, out _sPct);
        }

        static void Row(Transform box, RectTransform item, UnityEngine.UI.Image[] cells, out UnityEngine.UI.Text pct)
        {
            var row = UIRoot.Rect(item, "Bar", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(2, 0), new Vector2(60, 6));
            row.pivot = new Vector2(0, 0.5f);
            for (int i = 0; i < 10; i++)
            {
                var c = UIRoot.Img(row, null, false);
                var r = c.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 0.5f); r.pivot = new Vector2(0, 0.5f);
                r.anchoredPosition = new Vector2(i * 5, 0); r.sizeDelta = new Vector2(4, 5);
                cells[i] = c;
            }
            pct = UIRoot.Label(row, "", new Vector2(0, 0.5f), new Vector2(52, 5), TextAnchor.MiddleLeft, new Color32(0xa9, 0xa3, 0xb8, 0xff));
        }

        void Update()
        {
            Paint(_music, _mPct, Sfx.MusicVolume, _menu != null && _menu.Index == _mRow);
            Paint(_sfx, _sPct, Sfx.SfxVolume, _menu != null && _menu.Index == _sRow);
        }

        static void Paint(UnityEngine.UI.Image[] cells, UnityEngine.UI.Text pct, float v, bool on)
        {
            int n = Mathf.RoundToInt(v * 10);
            var full = on ? new Color32(0xff, 0xc8, 0x5a, 0xff) : new Color32(0xc9, 0xc2, 0xd6, 0xff);
            for (int i = 0; i < cells.Length; i++) if (cells[i]) cells[i].color = i < n ? (Color)full : new Color(1f, 1f, 1f, 0.12f);
            if (pct) pct.text = Mathf.RoundToInt(v * 100) + "%";
        }
    }
}
