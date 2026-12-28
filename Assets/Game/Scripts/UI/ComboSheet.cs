using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>"COMBOS" in the pause menu: the nine combos and the two long ones of your class with their keys, and your own hero doing them one after another.</summary>
    public class ComboSheet : MonoBehaviour
    {
        static ComboSheet _i;
        Text[] _names, _keys; Text _what, _legend; Image _hero; int _row = -1, _part; float _t; Sprite[] _f; float[] _until; bool _byHand;

        public static bool IsOpen => _i != null && _i.gameObject.activeInHierarchy;
        public static void Hide() { if (_i != null) _i.gameObject.SetActive(false); }

        public static void Show(RectTransform root)
        {
            if (_i == null) _i = Build(root);
            _i.transform.SetAsLastSibling(); MenuList.Overlay = _i.gameObject; _i.gameObject.SetActive(true); _i._byHand = false; _i.Fill(); _i.Pick(0); Sfx.Play("select", 0.5f);
        }

        static ComboSheet Build(RectTransform root)
        {
            const float W = 300, H = 176; var soft = new Color32(0xa9, 0xa3, 0xb8, 0xff); var cream = new Color32(0xf4, 0xed, 0xea, 0xff);
            var dim = UIRoot.Rect(root, "Combos", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.85f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H)); UIRoot.Backing(box, new Vector2(W, H));
            UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true).rectTransform.sizeDelta = new Vector2(W, H);
            UIRoot.Label(box, "COMBOS", new Vector2(0.5f, 1), new Vector2(0, -7), TextAnchor.UpperCenter, UIRoot.Gold);
            var legend = UIRoot.Label(box, "J GOLPE · K FUERTE · F DESVÍO · ESPACIO RODAR", new Vector2(0.5f, 1), new Vector2(0, -19), TextAnchor.UpperCenter, soft);
            var s = dim.gameObject.AddComponent<ComboSheet>(); int n = ComboDB.All.Length + 2; s._legend = legend; s._names = new Text[n]; s._keys = new Text[n];
            for (int i = 0; i < n; i++)
            {
                float y = -30 - i * 10f - (i >= ComboDB.All.Length ? 3 : 0); int row = i;
                s._names[i] = UIRoot.Label(box, "", new Vector2(0, 1), new Vector2(12, y), TextAnchor.UpperLeft, cream); s._keys[i] = UIRoot.Label(box, "", new Vector2(0, 1), new Vector2(110, y), TextAnchor.UpperLeft, soft);
                var hit = UIRoot.Rect(box, "Fila" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, y), new Vector2(208, 10)); var im = hit.gameObject.AddComponent<Image>(); im.color = Color.clear;
                hit.gameObject.AddComponent<Button>().onClick.AddListener(() => { s._byHand = true; s.Pick(row); });
            }
            var stage = UIRoot.Rect(box, "Escena", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -36), new Vector2(66, 100)); stage.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.17f, 1f); stage.gameObject.AddComponent<RectMask2D>();
            s._hero = UIRoot.Img(stage, null, false);
            s._what = UIRoot.Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 21), TextAnchor.LowerCenter, cream);
            UIRoot.BackButton(box, H, Hide).gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject; dim.gameObject.AddComponent<EscCloses>().onClose = Hide; dim.gameObject.SetActive(false); return s;
        }

        static ComboDef Of(int row) => ClassCombos.Of(GameManager.State.classId, ComboDB.All[row].id);
        static LongCombo Long(int row) => row < ComboDB.All.Length ? null : ComboDB.LongOf(GameManager.State.classId)[row - ComboDB.All.Length];
        void Fill() { for (int i = 0; i < _names.Length; i++) { var l = Long(i); _names[i].text = l != null ? l.name : Of(i).name; _keys[i].text = MouseAim.Keys(l != null ? l.Keys : ComboDB.All[i].keys); } _legend.text = UIRoot.Pretty(MouseAim.Legend != "" ? MouseAim.Legend : "J GOLPE · K FUERTE · F DESVÍO · ESPACIO RODAR"); }

        /// <summary>part = which of the simple ones of a long combo he is doing.</summary>
        void Pick(int row, int part = 0)
        {
            var l = Long(row); _row = row; _part = part; _t = 0f; var c = ComboDB.Get(l != null ? l.parts[part] : ComboDB.All[row].id); for (int i = 0; i < _names.Length; i++) { _names[i].color = i == row ? c.color : (Color)new Color32(0xf4, 0xed, 0xea, 0xff); _keys[i].color = i == row ? c.color : (Color)new Color32(0xa9, 0xa3, 0xb8, 0xff); }
            _what.text = l != null ? l.What : ClassCombos.Both(GameManager.State.classId, ComboDB.All[row].id); var p = PlayerController.Current; var k = GameManager.State.Class;
            _f = ComboArt.Frames(ClassCombos.Knifed(GameManager.State.classId, part) ? "HeroRangerKnife" : k != null ? k.Skin : "Soldier", p != null && p.Weapons ? p.Weapons.CurrentSet : WeaponTypes.SetFor(GameManager.State.Weapon), c, Vector2.right, 1f, out _); _until = ComboPose.Times(c, 1.5f); _hero.enabled = _f != null;
        }

        void Update()
        {
            if (_f == null) { if (!_byHand && (_t += Time.unscaledDeltaTime) > 1.6f) Pick((_row + 1) % _names.Length); return; }
            _t += Time.unscaledDeltaTime; int i = 0; while (i < _until.Length && _t >= _until[i]) i++;
            if (i >= _until.Length && _part + 1 < (Long(_row) is LongCombo l ? l.parts.Length : GameManager.State.Class.UsesBow ? 2 : 1)) { Pick(_row, _part + 1); i = 0; }
            if (i >= _until.Length) { if (_t > _until[_until.Length - 1] + 0.5f) Pick(_byHand ? _row : (_row + 1) % _names.Length); i = _until.Length - 1; }
            UIRoot.ShowCharacter(_hero, _f[i], new Vector2(-6, -22));
        }
    }
}
