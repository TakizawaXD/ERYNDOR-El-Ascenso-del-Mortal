using UnityEngine;

namespace WoodsGame
{
    /// <summary>The phone's on-screen keyboard for the game's own text fields (2026-12-05). The fields read the physical
    /// keyboard (Input.inputString), which a phone doesn't have: tapping a field opens the system keyboard instead, and the
    /// field copies its text every frame until the player presses Done (or Back).
    /// One keyboard at a time; <c>owner</c> is the field it belongs to.</summary>
    public static class MobileKeyboard
    {
        static TouchScreenKeyboard _kb;
        static object _owner;
        static float _closedAt = -10f;

        /// <summary>Phones and tablets (where the system keyboard exists).</summary>
        public static bool Needed => Application.isMobilePlatform && TouchScreenKeyboard.isSupported;

        /// <summary>True for a moment after the keyboard closed: Android's Back that hides the keyboard also arrives as
        /// Escape, and must not close the panel behind it.</summary>
        public static bool JustClosed => Time.unscaledTime - _closedAt < 0.35f;

        public static bool OpenFor(object owner) => _kb != null && _owner == owner;

        public static void Open(object owner, string text, TouchScreenKeyboardType type, bool secret, string placeholder, int limit = 64)
        {
            if (!Needed) return;
            Close();
            _owner = owner;
            _kb = TouchScreenKeyboard.Open(text ?? "", type, false, false, secret, false, placeholder ?? "", limit);
        }

        /// <summary>Reads the keyboard of this field. Returns false when it isn't open for it. <paramref name="done"/>:
        /// the player finished (Done) - <paramref name="cancelled"/> when it was dismissed with Back.</summary>
        public static bool Poll(object owner, out string text, out bool done, out bool cancelled)
        {
            text = null; done = cancelled = false;
            if (_kb == null || _owner != owner) return false;
            text = _kb.text ?? "";
            switch (_kb.status)
            {
                case TouchScreenKeyboard.Status.Visible: break;
                case TouchScreenKeyboard.Status.Done: done = true; Forget(); break;
                default: done = cancelled = true; Forget(); break;          // Canceled / LostFocus
            }
            return true;
        }

        public static void Close()
        {
            if (_kb != null) { try { _kb.active = false; } catch { /* already gone */ } }
            Forget();
        }

        static void Forget() { if (_kb != null) _closedAt = Time.unscaledTime; _kb = null; _owner = null; }
    }
}
