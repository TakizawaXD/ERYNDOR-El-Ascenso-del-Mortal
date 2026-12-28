using UnityEngine;

namespace WoodsGame
{
    /// <summary>Playing with the mouse (2026-12-27): the hero looks at, strikes at and shoots at the pointer. It is on from the first
    /// click until the fighting keys (J, K, Z, L) are used again, so nobody has to choose.
    /// Left = blow (hold it: he goes on by himself), right = heavy, wheel button = parry and hold to block, side buttons = roll and
    /// parry, wheel = next spell, X = bow or magic (the hand on WASD does not reach L).</summary>
    public class MouseAim : MonoBehaviour
    {
        const string Pref = "gfx_mouse_aim";
        static int _on = -1, _frame = -1; static bool _last; static float _held;
        /// <summary>Opciones > Gráficos (PC).</summary>
        public static bool Enabled { get { if (_on < 0) _on = PlayerPrefs.GetInt(Pref, 1); return _on == 1; } set { _on = value ? 1 : 0; PlayerPrefs.SetInt(Pref, _on); } }

        public static bool Active
        {
            get
            {
                if (GameInput.Source is VirtualInput v) return v.aim.HasValue; if (!(GameInput.Source is KeyboardInput k) || !k.useMouse || !Enabled) return false;
                if (_frame == Time.frameCount) return _last; _frame = Time.frameCount;
                if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.L)) _last = false;
                for (int b = 0; b < 5; b++) if (Input.GetMouseButtonDown(b)) _last = true;
                _held = _last && Input.GetMouseButton(0) ? _held + Time.deltaTime : 0f; return _last;
            }
        }

        /// <summary>The left button kept down: the chain goes on without clicking.</summary>
        public static bool Holding => GameInput.Source is VirtualInput v ? v.attackHeld : GameInput.Source is TouchControls t ? t.AttackHeld : Active && _held > 0.28f && !Hud.OverTray;

        /// <summary>Where the pointer is in the world.</summary>
        public static Vector2 Point { get { if (GameInput.Source is VirtualInput v) return v.aim ?? Vector2.zero; var c = Camera.main; return c ? (Vector2)c.ScreenToWorldPoint(Input.mousePosition) : Vector2.zero; } }

        /// <summary>How far the view leans towards the pointer (nothing near the middle of the screen).</summary>
        public static Vector2 Lean
        {
            get
            {
                if (GameInput.Source is VirtualInput || !Active || GameManager.Paused || GameManager.InputBlocked || Screen.width < 1) return Vector2.zero;
                var m = Input.mousePosition; var v = Vector2.ClampMagnitude(new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f) * 2f, 1f); float n = v.magnitude; return n < 0.25f ? Vector2.zero : v / n * ((n - 0.25f) / 0.75f * 0.9f);
            }
        }

        /// <summary>The keys of a combo as he plays them: with the mouse, I and D are its buttons and R the wheel button.</summary>
        public static string Keys(string keys) => TouchControls.Active ? keys.Replace("ESPACIO", "R").Replace('F', 'P').Replace('K', 'F').Replace('J', 'A') : Active ? keys.Replace("ESPACIO", "ESP").Replace('J', 'I').Replace('K', 'D').Replace('F', 'R') : keys.Replace("ESPACIO", "ESP");

        public static string Legend => TouchControls.Active ? "A ATACAR · F FUERTE · P PARRY · R RODAR" : Active ? "I CLIC IZQ. · D CLIC DER. · R RUEDA" : "";

        /// <summary>On the phone the thumb does not aim: his blows and shots go to the enemy he is heading for (Opciones > Gráficos > Puntería).</summary>
        public static bool Assist { get => PlayerPrefs.GetInt("eryndor_assist", 1) == 1; set => PlayerPrefs.SetInt("eryndor_assist", value ? 1 : 0); }
        public static bool Assisting => Assist && (GameInput.Source is VirtualInput v ? v.assist : TouchControls.Active);

        // ---------------------------------------------------------------- the pointer: a small sight, red upon an enemy
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Application.isMobilePlatform || FindAnyObjectByType<MouseAim>() != null) return; var g = new GameObject("MouseAim"); DontDestroyOnLoad(g); g.AddComponent<MouseAim>(); }

        Texture2D _plain, _red; int _shown;
        void Update()
        {
            bool sight = Active && !(GameInput.Source is VirtualInput) && PlayerController.Current != null && !GameManager.Paused && !GameManager.InputBlocked && !BuildMode.Active; int want = 0;
            if (sight) { want = 1; Vector2 at = Point; foreach (var e in EnemyController.Active) if (e != null && !e.ally && !e.Hidden && e.health != null && !e.health.IsDead && (e.Body - at).sqrMagnitude < 0.5f) { want = 2; break; } }
            if (want == _shown) return; _shown = want; if (want == 0) { Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); return; }
            if (_plain == null) { _plain = Draw(new Color32(0xff, 0xf4, 0xd0, 255)); _red = Draw(new Color32(0xff, 0x5a, 0x4a, 255)); } Cursor.SetCursor(want == 2 ? _red : _plain, new Vector2(16, 16), CursorMode.Auto);
        }

        static Texture2D Draw(Color32 c)
        {
            string[] r = { "......KKKK......", "......KccK......", "......KccK......", "......KccK......", "......KKKK......", "................", "KKKKK......KKKKK", "KcccK..cc..KcccK", "KcccK..cc..KcccK", "KKKKK......KKKKK", "................", "......KKKK......", "......KccK......", "......KccK......", "......KccK......", "......KKKK......" };
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "mira" }; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { char k = r[15 - y / 2][x / 2]; t.SetPixel(x, y, k == 'c' ? c : k == 'K' ? new Color32(0x1f, 0x1a, 0x1a, 255) : new Color32(0, 0, 0, 0)); }
            t.Apply(); return t;
        }
    }

    public partial class PlayerController
    {
        /// <summary>Where his blows, arrows and spells go: at the pointer when he plays with the mouse, else where he looks.</summary>
        public Vector2 AimDir { get { if (MouseAim.Assisting) { var foe = Heading(7.5f); return foe ? (foe.Body - Body).normalized : facing; } if (!MouseAim.Active) return facing; Vector2 d = MouseAim.Point - Body; return d.sqrMagnitude < 0.09f ? facing : d.normalized; } }
        /// <summary>What is thrown falls on the pointer, no farther than it can be thrown.</summary>
        public float AimReach(float most) => MouseAim.Active ? Mathf.Clamp(Vector2.Distance(MouseAim.Point, transform.position), 0.6f, most) : most;

        /// <summary>He turns to the pointer; idle, only when it is clearly on another side, so he does not twitch on the diagonals.</summary>
        void TurnToAim(bool idle = false)
        {
            if (MouseAim.Assisting) { if (idle) return; var foe = Heading(RangerShoots() || S.Class.UsesMagic || GameInput.Special || GameInput.AbilitySlot >= 0 ? 7.5f : S.Weapon.Style.reach + 1.7f); if (foe) Face(foe.Body - Body); return; }
            if (!MouseAim.Active) return; Vector2 d = AimDir, s = Combat.Snap4(d); if (s == facing || (idle && Vector2.Dot(d, s) - Vector2.Dot(d, facing) < 0.18f)) return; Face(d);
        }

        /// <summary>The enemy he is heading for: near, and on the side the thumb pushes (or he looks).</summary>
        EnemyController Heading(float range)
        {
            Vector2 way = GameInput.Move.sqrMagnitude > 0.05f ? GameInput.Move.normalized : facing; EnemyController best = null; float bs = float.MaxValue;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.Hidden || e.health == null || e.health.IsDead) continue; Vector2 to = e.Body - Body; float d = to.magnitude; if (d > range) continue; float side = d < 0.4f ? 1f : Vector2.Dot(to / d, way); if (d > 1.8f && side < -0.2f) continue;
                float score = d - side * 1.6f; if (score < bs) { bs = score; best = e; }
            }
            return best;
        }
        /// <summary>Where a leap or a blink takes him: with the thumb, where it pushes; never into the enemy by itself.</summary>
        public Vector2 DashDir => MouseAim.Assisting ? GameInput.Move.sqrMagnitude > 0.05f ? GameInput.Move.normalized : facing : AimDir;

        /// <summary>K, or J, would finish a combo right now (the phone lights the button).</summary>
        public bool HeavyReady => CombosOn && !_finishing && (Time.time < _punishUntil || Time.time < _followUntil || Time.time < _quakeUntil || (Time.time < _graceUntil && _graceStep <= 2) || (_attacking && LastMove != "SpecialAttack" && ComboStep <= 2 && !_charging));
        public bool LightReady => CombosOn && !_finishing && (Time.time < _followUntil || (_dance == 2 && Time.time < _danceUntil));

        float _stepUntil; Vector2 _stepDir;
        /// <summary>With the mouse, a light blow that would fall short carries him a step towards the enemy he points at.</summary>
        void StepIn()
        {
            _stepUntil = 0f; if (!MouseAim.Assisting && (!MouseAim.Active || GameInput.Move.sqrMagnitude > 0.01f)) return; float reach = S.Weapon.Style.reach; var e = Closest(reach + 1.4f); if (e == null || Vector2.Distance(e.Body, Body) < reach * 0.85f) return; _stepDir = (e.Body - Body).normalized; _stepUntil = Time.time + 0.16f;
        }
        /// <summary>The left button kept down asks for the next blow, unless he is doing something else or is out of breath.</summary>
        bool HoldAttack => MouseAim.Holding && Stamina > AttackCost * 1.2f && !GameInput.Heavy && !GameInput.Roll && !RollAsked && !GameInput.Special && !GameInput.Interact && !GameInput.Potion && !GameInput.Block && !GameInput.Parry && GameInput.AbilitySlot < 0;
    }
}
