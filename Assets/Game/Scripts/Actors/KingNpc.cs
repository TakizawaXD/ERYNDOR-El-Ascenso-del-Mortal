using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The King of Valtherion (2026-12-06; on his throne since 2026-12-07, see SeatOnThrone): Su Majestad el Rey Aldric walks the plaza of the Ciudadela in a golden
    /// mantle and a crown, slowly, with two royal guards at his back. The townsfolk treat him as a king: those near bow and
    /// greet him as he passes ("¡Larga vida al Rey!"), the guards say "Majestad", the chamberlain and the herald speak of him.
    /// He is put in the world at runtime by TownLife (a copy of the chamberlain's body, dressed as a king), so the scene
    /// does not change. Talk to him with E: his words follow how far your hero has gone.</summary>
    public class KingNpc : Interactable
    {
        public const string Name = "REY ALDRIC";
        public static KingNpc Current { get; private set; }

        Animator _anim;
        bool _hasMove, _hasSpeed;
        Vector2 _home, _target;
        bool _seated;                                  // on his throne in the throne room (2026-12-07): he does not wander
        Vector2 _escortOffset = new Vector2(1.2f, 0.8f);
        /// <summary>The throne room he sits in, if any (the King's barracks of the Ciudadela).</summary>
        public static Interior ThroneRoom { get; private set; }
        float _nextMove, _nextGreet, _side = 1f;
        int _line;
        readonly List<Transform> _escort = new List<Transform>();
        readonly List<Animator> _escortAnim = new List<Animator>();

        static readonly string[] Greets = { "¡LARGA VIDA AL REY!", "MAJESTAD...", "¡SALVE, REY ALDRIC!", "¡DIOS GUARDE AL REY!", "SU MAJESTAD...", "*SE INCLINA*" };

        /// <summary>Puts the King in the Ciudadela if he is not there yet. `chamberlain` is the NPC copied for his body.</summary>
        public static void Spawn(GameObject chamberlain, GameObject guardBody)
        {
            if (Current != null || chamberlain == null) return;
            Vector2 at = (Vector2)chamberlain.transform.position + new Vector2(0f, -2.5f);
            var king = Body(chamberlain, at, "REY_Aldric");
            king.transform.localScale = Vector3.one * 1.12f;
            var k = king.AddComponent<KingNpc>();
            k.promptHeight = 1.8f;
            foreach (var sr in king.GetComponentsInChildren<SpriteRenderer>())
                if (sr.gameObject.name == "Sprite") sr.color = new Color(1f, 0.9f, 0.62f);
            // the crown
            var crown = new GameObject("Crown");
            crown.transform.SetParent(king.transform, false);
            crown.transform.localPosition = new Vector3(0f, 1.42f, 0f);
            var csr = crown.AddComponent<SpriteRenderer>();
            csr.sprite = TownLife.Pixels(new[] { "#.#.#", "#####", "#####" }, new Color32(255, 214, 80, 255));
            csr.sortingOrder = 210;
            LightGlow.Attach(king.transform, new Vector2(0, 1f), 2.2f, new Color(1f, 0.85f, 0.45f), 0.35f, true);
            // the royal guard
            for (int i = 0; i < 2 && guardBody != null; i++)
            {
                var g = Body(guardBody, at + new Vector2(i == 0 ? -1.2f : 1.2f, 0.9f), "REY_Guardia" + i);
                k._escort.Add(g.transform);
                k._escortAnim.Add(g.GetComponentInChildren<Animator>());
            }
            k.SeatOnThrone(chamberlain.transform.position);
        }

        /// <summary>The King no longer walks the plaza: he sits on a gilded throne at the head of a red carpet, in the hall of
        /// the King's barracks (the "cuartel" interior whose door is in the Ciudadela), with a guard on each side.</summary>
        void SeatOnThrone(Vector2 town)
        {
            Interior room = null; float bd = 60f;
            foreach (var i in FindObjectsByType<Interior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (i == null || i.template != "cuartel") continue;
                float d = Vector2.Distance(i.outside, town);
                if (d < bd) { bd = d; room = i; }
            }
            if (room == null) return;
            ThroneRoom = room;
            room.title = "SALÓN DEL TRONO";
            var b = room.bounds;
            float cx = b.center.x, top = b.yMax - 2f;             // two rows of wall at the top
            float daisY = top - 2.4f, carpetFrom = b.yMin + 0.6f;
            // make room: the racks, stands and candles on the way to the throne go
            var clear1 = new Rect(cx - 3.6f, daisY - 0.5f, 7.2f, top + 1.6f - (daisY - 0.5f));
            var clear2 = new Rect(cx - 1.3f, b.yMin, 2.6f, daisY - b.yMin);
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr == null || sr.bounds.size.x > 4f) continue;
                Vector2 at = sr.transform.position;
                if (!b.Contains(at) || !(clear1.Contains(at) || clear2.Contains(at))) continue;
                if (sr.GetComponentInParent<PlayerController>() != null || sr.GetComponentInParent<Interactable>() is InteriorExit) continue;
                var go = sr.gameObject;
                if (go.GetComponentInParent<KingNpc>() != null) continue;
                go.SetActive(false);
            }
            int floorOrder = int.MaxValue;
            foreach (var sr in room.GetComponentsInChildren<SpriteRenderer>(true)) floorOrder = Mathf.Min(floorOrder, sr.sortingOrder);
            if (floorOrder == int.MaxValue) floorOrder = -100;
            Prop(room.transform, "royal_carpet", new Vector2(cx, carpetFrom), floorOrder + 2, Vector2.zero);
            Prop(room.transform, "royal_dais", new Vector2(cx, daisY), floorOrder + 3, Vector2.zero);
            Prop(room.transform, "royal_throne", new Vector2(cx, daisY + 0.55f), 0, new Vector2(1.6f, 0.5f));
            transform.SetParent(room.transform, true);
            transform.position = new Vector2(cx, daisY + 0.5f);
            _home = _target = transform.position;
            _seated = true;
            _escortOffset = new Vector2(2.3f, -0.6f);
            for (int i = 0; i < _escort.Count; i++)
                if (_escort[i]) { _escort[i].SetParent(room.transform, true); _escort[i].position = (Vector2)transform.position + new Vector2(i == 0 ? -2.3f : 2.3f, -0.6f); }
            LightGlow.Attach(room.transform, new Vector2(cx, top) - (Vector2)room.transform.position, 4.5f, new Color(1f, 0.82f, 0.5f), 0.45f, true);
        }

        static void Prop(Transform parent, string art, Vector2 at, int order, Vector2 collider)
        {
            var sp = Resources.Load<Sprite>("South/Art/" + art);
            if (sp == null) return;
            var go = new GameObject("Royal_" + art);
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (collider != Vector2.zero) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = collider; bc.offset = new Vector2(0, collider.y * 0.5f); }
        }

        /// <summary>A copy of an NPC's body: sprite, animator, shadow and collider, without its routine or its talk.</summary>
        static GameObject Body(GameObject src, Vector2 at, string name)
        {
            bool was = src.activeSelf;
            src.SetActive(false);                    // so the copy wakes up without the old routine
            var go = Instantiate(src, at, Quaternion.identity, src.transform.parent);
            src.SetActive(was);
            go.name = name;
            foreach (var b in go.GetComponents<MonoBehaviour>()) DestroyImmediate(b);
            var p = go.transform.Find("prompt");
            if (p) DestroyImmediate(p.gameObject);
            go.SetActive(true);
            return go;
        }

        void Start()
        {
            Current = this;
            _anim = GetComponentInChildren<Animator>();
            if (_anim != null)
                foreach (var p in _anim.parameters)
                {
                    if (p.name == "IsMoving") _hasMove = true;
                    if (p.name == "Speed") _hasSpeed = true;
                }
            _home = _target = transform.position;
            _nextMove = Time.time + 3f;
            Face(_anim, Vector2.down);
        }

        void OnDestroy() { if (Current == this) Current = null; foreach (var t in _escort) if (t) Destroy(t.gameObject); }

        public override void Interact(PlayerController p)
        {
            Face(_anim, p.transform.position - transform.position);
            var s = GameManager.State;
            string text;
            if (s != null && s.Has(Souls.HellOpenFlag))
                text = "Has traído la paz a Valtherion. Mientras yo viva, estas puertas serán tuyas, campeón.";
            else
            {
                string[] lines =
                {
                    "Así que tú eres el héroe del que hablan. Levántate: en mi reino nadie se arrodilla ante quien lucha por él.",
                    "Los demonios cercan mis murallas cada noche. Mis caballeros resisten, pero no por mucho.",
                    "El sello del Monte Ceniza lo guardan el Jefe Orco y la Madre de Sangre. Rómpelo y llega al Señor Demonio.",
                    "Desde este trono he visto caer a tres reyes. No dejaré que mi pueblo vea caer al cuarto.",
                    "Vuelve con la cabeza del Señor Demonio y Valtherion cantará tu nombre."
                };
                text = lines[_line % lines.Length];
                _line++;
            }
            UIRoot.ShowDialog("SU MAJESTAD EL " + Name + ": " + text);
        }

        protected override void Update()
        {
            base.Update();
            if (GameManager.Paused) return;
            Stroll();
            Escort();
            Subjects();
        }

        /// <summary>A slow royal walk around the plaza.</summary>
        void Stroll()
        {
            var p = PlayerController.Current;
            bool listening = p != null && Vector2.Distance(p.transform.position, transform.position) < (_seated ? 3f : 1.8f);
            if (_seated)                                                     // on the throne: he only turns to whoever speaks to him
            {
                Move(_anim, _hasMove, _hasSpeed, 0f);
                Face(_anim, listening ? (Vector2)p.transform.position - (Vector2)transform.position : Vector2.down);
                return;
            }
            Vector2 to = _target - (Vector2)transform.position;
            if (listening || to.magnitude < 0.08f)
            {
                Move(_anim, _hasMove, _hasSpeed, 0f);
                if (listening) Face(_anim, (Vector2)p.transform.position - (Vector2)transform.position);
                if (!listening && Time.time > _nextMove)
                {
                    _nextMove = Time.time + Random.Range(4f, 8f);
                    _target = _home + new Vector2(Random.Range(-4f, 4f), Random.Range(-2.5f, 1.5f));
                    var wi = WorldInfo.Current;
                    if (wi != null && !wi.Walkable(_target)) _target = _home;
                }
                return;
            }
            Vector2 next = (Vector2)transform.position + to.normalized * 0.9f * Time.deltaTime;
            var w = WorldInfo.Current;
            if (w == null || w.Walkable(next)) transform.position = next; else _target = transform.position;
            Face(_anim, to); Move(_anim, _hasMove, _hasSpeed, 0.9f);
        }

        /// <summary>The two guards keep a step behind him, one on each side.</summary>
        void Escort()
        {
            for (int i = 0; i < _escort.Count; i++)
            {
                var t = _escort[i]; if (!t) continue;
                Vector2 spot = (Vector2)transform.position + new Vector2(i == 0 ? -_escortOffset.x : _escortOffset.x, _escortOffset.y);
                Vector2 to = spot - (Vector2)t.position;
                var an = _escortAnim[i];
                if (to.magnitude > 0.15f)
                {
                    t.position = (Vector2)t.position + to.normalized * Mathf.Min(to.magnitude, 1.4f * Time.deltaTime);
                    Face(an, to); Move(an, Has(an, "IsMoving"), Has(an, "Speed"), 0.9f);
                }
                else { Move(an, Has(an, "IsMoving"), Has(an, "Speed"), 0f); Face(an, Vector2.down); }
            }
        }

        /// <summary>Townsfolk near him greet him and turn to him.</summary>
        void Subjects()
        {
            if (Time.time < _nextGreet) return;
            _nextGreet = Time.time + Random.Range(3.5f, 6f);
            var p = PlayerController.Current;
            if (p == null || Vector2.Distance(p.transform.position, transform.position) > 14f) return;
            Vector2 me = transform.position;
            Component best = null; float bd = 6f;
            foreach (var n in FindObjectsByType<NpcIdle>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(n.transform.position, me);
                if (d < bd && d > 1.5f) { bd = d; best = n; }
            }
            foreach (var v in Villager.All)
            {
                if (v == null || v.Sleeping) continue;
                float d = Vector2.Distance(v.transform.position, me);
                if (d < bd && d > 1.5f) { bd = d; best = v; }
            }
            if (best == null) return;
            var a = best.GetComponentInChildren<Animator>();
            Face(a, me - (Vector2)best.transform.position);
            UIRoot.Popup((Vector2)best.transform.position + Vector2.up * 1.7f, Greets[Random.Range(0, Greets.Length)], new Color(1f, 0.88f, 0.5f));
        }

        static readonly Dictionary<(Animator, string), bool> _params = new Dictionary<(Animator, string), bool>();
        static bool Has(Animator a, string param)
        {
            if (a == null) return false;
            var key = (a, param);
            if (_params.TryGetValue(key, out var h)) return h;
            h = false;
            foreach (var p in a.parameters) if (p.name == param) { h = true; break; }
            _params[key] = h;
            return h;
        }

        static void Move(Animator a, bool hasMove, bool hasSpeed, float spd)
        {
            if (a == null) return;
            if (hasMove) a.SetBool("IsMoving", spd > 0.01f);
            if (hasSpeed) a.SetFloat("Speed", spd > 0.01f ? 0.3f : 0f);
        }

        void Face(Animator a, Vector2 d)
        {
            if (a == null || d.sqrMagnitude < 0.0001f) return;
            var f = Combat.Snap4(d);
            if (f.x != 0f) _side = Mathf.Sign(f.x);
            a.SetFloat("MoveX", Combat.AnimX(f, _side)); a.SetFloat("MoveY", f.y);
        }
    }
}
