using System;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>"Reportar un error" (2026-11-30): opens the player's mail app with a message to the authors already started -
    /// the game version, the computer, and where the hero is - so the report arrives with what is needed to find the bug.
    /// From the pause menu. The same address is on the web page.</summary>
    public static class BugReport
    {
        public const string Email = "andresmontalvo2222@gmail.com";

        public static string Subject => "Error en ERYNDOR v" + Application.version;

        /// <summary>The prefilled body: what to tell, then the details the game knows.</summary>
        public static string Body()
        {
            var s = GameManager.State;
            string hero = s != null ? $"{s.DisplayName} ({s.Class.name}, nivel {s.level})" : "-";
            string where = s != null ? $"{GameManager.CurrentMap}  ({s.autoX:0}, {s.autoY:0}), día {s.day}" : "-";
            return "Hola, encontré un error en ERYNDOR.\n\n" +
                   "¿Qué pasó?\n\n\n" +
                   "¿Qué estabas haciendo justo antes?\n\n\n" +
                   "¿Pasa siempre o solo a veces?\n\n\n" +
                   "---- datos del juego (no los borres) ----\n" +
                   $"Versión: {Application.version}\n" +
                   $"Sistema: {SystemInfo.operatingSystem}\n" +
                   $"Gráficos: {SystemInfo.graphicsDeviceName}\n" +
                   $"Héroe: {hero}\n" +
                   $"Lugar: {where}\n";
        }

        public static string MailtoUrl() =>
            "mailto:" + Email + "?subject=" + Uri.EscapeDataString(Subject) + "&body=" + Uri.EscapeDataString(Body());

        public static void Open()
        {
            Application.OpenURL(MailtoUrl());
            UIRoot.Toast("SE ABRE TU CORREO · ESCRIBE A " + Email.ToUpperInvariant(), 3.2f);
        }
    }
}
