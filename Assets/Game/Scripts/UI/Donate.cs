using System;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>"Donar" (2026-12-05): from the pause menu, a small sheet that tells the player, with warmth and no
    /// pressure, why a donation matters - two people make the game, it is free, and the money keeps the servers alive
    /// (cloud saves, online play) and buys the time for new kingdoms - then opens PayPal in the browser. A donation
    /// unlocks nothing: the game is the same for everyone. The same link is on the web page.</summary>
    public static class Donate
    {
        public const string Url = "https://paypal.me/takizawa23";

        const string Title = "¿NOS INVITAS UNA POCIÓN?";

        const string Body =
            "ERYNDOR lo hacemos solo dos personas, AndresTaki y Etho, a base de café, " +
            "noches largas y muchas ganas. Es gratis y así seguirá.\n\n" +
            "Tu donación mantiene encendidos los servidores (tu partida en la nube y el juego " +
            "en línea), paga arte y música, y nos regala tiempo para forjar nuevos reinos, " +
            "castillos y jefes.\n\n" +
            "No desbloquea nada: el juego es igual para todos. Pero cada moneda nos grita " +
            "\"¡sigan!\", y eso vale más que todo el oro de Eryndor.";

        static GameObject _panel;

        public static bool IsOpen => _panel != null && _panel.activeInHierarchy;

        /// <summary>Shows the sheet over whatever is open (built once, under the given canvas).</summary>
        public static void Show(RectTransform root)
        {
            if (_panel == null) _panel = Build(root);
            _panel.transform.SetAsLastSibling();
            MenuList.Overlay = _panel;
            _panel.SetActive(true);
            Sfx.Play("select", 0.5f);
        }

        public static void Hide()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        /// <summary>Opens PayPal in the browser and thanks the player.</summary>
        public static void OpenPayPal()
        {
            Application.OpenURL(Url);
            UIRoot.Toast("¡GRACIAS, HÉROE! · SE ABRE PAYPAL EN TU NAVEGADOR", 3.2f);
            Hide();
        }

        static GameObject Build(RectTransform root)
        {
            const float W = 280, H = 176;
            var cream = new Color32(0xf4, 0xed, 0xea, 0xff); var soft = new Color32(0xa9, 0xa3, 0xb8, 0xff);
            var dim2 = new Color32(0x6f, 0x68, 0x80, 0xff);

            var dim = UIRoot.Rect(root, "Donate", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.82f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            UIRoot.Backing(box, new Vector2(W, H));
            UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true).rectTransform.sizeDelta = new Vector2(W, H);

            UIRoot.Label(box, Title, new Vector2(0.5f, 1), new Vector2(0, -8), TextAnchor.UpperCenter, UIRoot.Gold);
            var rule = UIRoot.Img(box, null, false); rule.color = new Color(1f, 0.78f, 0.35f, 0.35f);
            var rr = rule.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1); rr.anchoredPosition = new Vector2(0, -21); rr.sizeDelta = new Vector2(W - 24, 1);

            var body = UIRoot.Label(box, Body, new Vector2(0.5f, 1), new Vector2(0, -26), TextAnchor.UpperCenter, cream);
            body.rectTransform.sizeDelta = new Vector2(W - 22, 104);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;

            var menu = MenuList.Create(box, new[] { "DONAR CON PAYPAL", "QUIZÁ MÁS TARDE" },
                new Action[] { OpenPayPal, Hide }, new Vector2(0, -H / 2f + 30), soft, UIRoot.Gold, 11, 140);
            menu.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;

            UIRoot.Label(box, "paypal.me/takizawa23 · cualquier cantidad ayuda", new Vector2(0.5f, 0), new Vector2(0, 5), TextAnchor.LowerCenter, dim2);

            dim.gameObject.AddComponent<EscCloses>().onClose = Hide;
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }
    }
}
