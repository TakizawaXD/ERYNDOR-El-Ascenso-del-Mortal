using UnityEngine;

namespace WoodsGame
{
    /// <summary>Mounts (v2.0): bought at the pet stall, called with N (on a phone, the summon button). Much faster than
    /// running and it costs no stamina, but you cannot fight from the saddle: a blow, given or taken, sets you on foot.</summary>
    public class Mount : MonoBehaviour
    {
        public class Def { public string id, name, gift; public int price, level; public float speed; public int seatX, seatY, hide = 2; }
        public static readonly Def[] All =
        {
            new Def { id = "caballo", name = "Caballo pardo", price = 3000, level = 4, speed = 7f, seatX = -5, seatY = 14, gift = "Fiel y rápido. El primer amigo de todo viajero" },
            new Def { id = "jabali", name = "Jabalí de guerra", price = 6500, level = 12, speed = 6.8f, seatX = -4, seatY = 14, hide = 0, gift = "Embiste: hiere a los enemigos que se cruzan" },
            new Def { id = "lobo_terrible", name = "Lobo terrible", price = 12000, level = 22, speed = 8f, seatX = -6, seatY = 15, gift = "Veloz y temido: los enemigos te ven más tarde" },
            new Def { id = "ciervo", name = "Ciervo de luna", price = 20000, level = 32, speed = 9f, seatX = -7, seatY = 15, gift = "El más rápido. Brilla en la noche y te cura al andar" },
        };
        public static Def Get(string id) { foreach (var d in All) if (d.id == id) return d; return null; }

        public static Mount Current { get; private set; }
        public static bool Riding => Current != null;
        /// <summary>How far they see you coming: the dire wolf runs without a sound.</summary>
        public static float Stealth => Current != null && Current._d.id == "lobo_terrible" ? 0.6f : 1f;
        public static float Speed => Current._d.speed;

        Def _d; PlayerController _p; SpriteRenderer _sr; Sprite[] _art; Transform _body; Vector3 _home; float _anim, _side = 1f, _next; Vector2 _was;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<MountKeys>() == null) { var go = new GameObject("MountKeys"); DontDestroyOnLoad(go); go.AddComponent<MountKeys>(); } }

        /// <summary>Why you cannot ride here (null: you can).</summary>
        static string Why(PlayerController p)
        {
            if (Interior.Current != null || WorldInfo.PlayerUnderground) return "AQUÍ DENTRO NO CABE TU MONTURA";
            if (Beyond.Inside) return VoidDimension.PlayerInside ? "NINGÚN ANIMAL ENTRARÍA EN EL VACÍO" : "NINGÚN ANIMAL ENTRARÍA EN EL INFIERNO";
            if (BossArena.Fighting != null) return "TU MONTURA HUYE DE ESTE COMBATE";
            return null;
        }

        public static void Toggle(PlayerController p)
        {
            var s = GameManager.State;
            if (Riding) { Current.Dismount(); return; }
            var d = Get(s.mount);
            if (d == null) { UIRoot.Toast(s.mounts.Count > 0 ? "ELIGE TU MONTURA EN EL PUESTO DE MASCOTAS" : "NO TIENES MONTURA · SE VENDEN EN EL PUESTO DE MASCOTAS", 2.2f); return; }
            if (p.Locked || p.health.IsDead || BuildMode.Active) return;
            var why = Why(p); if (why != null) { Sfx.Play("error", 0.6f); UIRoot.Toast(why, 1.8f); return; }
            var go = new GameObject("Mount_" + d.id); go.transform.SetParent(p.transform, false);
            var m = go.AddComponent<Mount>(); m._d = d; m._p = p; m.Build(); Current = m;
            Fx.Spawn(FxKind.Dust, p.transform.position); Sfx.Play("select", 0.7f);
        }

        void Build()
        {
            _art = SouthLands.Art("Pets/" + _d.id + "_mount_anim_48x40");
            _sr = gameObject.AddComponent<SpriteRenderer>(); var hero = _hero = _p.BodyRenderer;
            _sr.sortingLayerID = hero.sortingLayerID; _sr.sortingOrder = hero.sortingOrder; _sr.spriteSortPoint = SpriteSortPoint.Pivot;
            transform.localPosition = Vector3.zero;
            _body = hero.transform; _home = _body.localPosition; _was = _p.transform.position;
            _p.health.Damaged += Hit;
            if (_d.id == "ciervo") LightGlow.Attach(transform, new Vector2(0, 0.2f), 3.6f, new Color(0.65f, 0.95f, 1f), 0.7f);
            _side = _p.facing.x < 0 ? -1f : 1f; _p.Face(new Vector2(_side, 0)); Sit(); _sr.flipX = _side < 0; if (_art != null && _art.Length > 0) _sr.sprite = _art[0]; Place(0);
        }

        // Tools/ArtGen2/jinetes.py (2026-12-29): the animal is drawn over the rider, whose legs stay behind its saddle; only a few pixels of trousers and boot
        // show over the blanket, in the colours of the hero. Seat: pixels from the middle and from the ground; the body goes up with the gallop.
        static readonly int[] Gait = { 0, -1, 1, 0, 1, 0 };
        static readonly string[] Riders = { "HeroKnight", "HeroSoldier", "HeroRanger", "HeroWizard", "HeroPriestess", "HeroAxeKnight", "HeroCrusader", "HeroSwordswoman", "HeroArchmage", "HeroBerserker", "HeroMercenary", "HeroMercenaryLeather", "HeroSorceress" };
        SpriteRenderer _leg, _hero;
        const float P = 1f / 16f; public const int Foot = 3;                 // the hooves stand three pixels over the pivot of the sheets

        void Sit()
        {
            var legs = SouthLands.Art("Pets/jinete_pierna_anim_8x4"); int who = System.Array.IndexOf(Riders, GameManager.State.Class.Skin); if (who < 0) who = 0;
            if (legs != null && legs.Length > who)
            {
                _leg = new GameObject("leg").AddComponent<SpriteRenderer>(); _leg.transform.SetParent(transform, false); var a = legs[who];
                _leg.sprite = Sprite.Create(a.texture, a.rect, new Vector2(0.5f, (-Foot + 3f - _d.seatY) / 4f), 16, 0, SpriteMeshType.FullRect);    // its pivot lies just under the feet of the animal: it is drawn last
                _leg.sortingLayerID = _hero.sortingLayerID; _leg.sortingOrder = _hero.sortingOrder; _leg.spriteSortPoint = SpriteSortPoint.Pivot; _leg.sharedMaterial = _hero.sharedMaterial; HeroLook.ApplyTo(_leg, GameManager.State.Class.Skin, HeroLook.Saved(GameManager.State, GameManager.State.Class.Skin), _leg.sharedMaterial);
            }
        }

        void Place(int frame)
        {
            float up = Gait[frame] * P;
            _body.localPosition = _home + new Vector3(_d.seatX * P * _side, (_d.seatY - _d.hide + Foot) * P + up, 0);
            if (_leg) { _leg.transform.localPosition = new Vector3((_d.seatX + 1) * P * _side, -2f * P + up, 0); _leg.flipX = _side < 0; _leg.color = _sr.color = _hero.color; }
        }

        void Hit(DamageInfo d) { if (d.amount > 0) Dismount(); }

        /// <summary>The rider looks where the animal goes: left or right.</summary>
        public static Vector2 Look(Vector2 input)
        {
            if (Mathf.Abs(input.x) > 0.05f) Current._side = Mathf.Sign(input.x);
            return new Vector2(Current._side, 0);
        }

        public void Dismount()
        {
            if (Current == this) Current = null; Down();
            Fx.Spawn(FxKind.Dust, transform.position); Destroy(gameObject);
        }

        /// <summary>His feet on the ground at once, not when the animal is swept away at the end of the frame: whoever lifts him next (another mount, a mushroom) measures from here.</summary>
        void Down() { if (_body) _body.localPosition = _home; _body = null; }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Down();
            if (_p && _p.health) _p.health.Damaged -= Hit;
        }

        void LateUpdate()
        {
            if (_body == null) return; if (_p == null || _p.health.IsDead || _p.Locked || BuildMode.Active || Why(_p) != null) { Dismount(); return; }
            Vector2 at = _p.transform.position; bool moving = (at - _was).sqrMagnitude > 0.00001f || GameInput.Move.sqrMagnitude > 0.01f; _was = at;
            _anim += Time.deltaTime * (moving ? 12f : 1.6f); int f = moving ? 2 + (int)_anim % 4 : (int)_anim % 2;
            if (_art != null && _art.Length > f) _sr.sprite = _art[f];
            _sr.flipX = _side < 0;
            Place(f);
            if (Time.time < _next) return;
            _next = Time.time + 0.3f;
            var s = GameManager.State;
            if (_d.id == "jabali" && moving)
                foreach (var e in EnemyController.Active.ToArray())
                    if (e != null && !e.ally && !e.health.IsDead && ((Vector2)e.transform.position - at).sqrMagnitude < 1.6f)
                        e.health.Damage(new DamageInfo { amount = 3 + s.level / 3, direction = ((Vector2)e.transform.position - at).normalized, knockback = 9f, source = Team.Player, attacker = _p.transform, proc = true });
            if (_d.id == "ciervo" && moving && Random.value < 0.04f && s.hp < s.maxHP) { _p.Heal(1); Fx.Spawn(FxKind.Sparkle, _p.Body); }
        }

        // ------------------------------------------------------------ the stable (from the pet stall)
        public static void OpenShop()
        {
            var s = GameManager.State; var opts = new string[All.Length + 1]; var acts = new System.Action[All.Length + 1];
            for (int i = 0; i < All.Length; i++)
            {
                var d = All[i]; opts[i] = d.name + (s.mounts.Contains(d.id) ? s.mount == d.id ? " · ensillada" : " · tuya" : " · " + d.price + " monedas"); acts[i] = () => Detail(d);
            }
            opts[All.Length] = "Volver"; acts[All.Length] = ExoticPets.OpenShop;
            WorldUI.Choice("Monturas", $"Pulsa N para subir o bajar. En la silla no se pelea.\nTienes {s.coins} monedas.", opts, acts);
        }

        static void Detail(Def d)
        {
            var s = GameManager.State; bool own = s.mounts.Contains(d.id); var art = SouthLands.Art("Pets/" + d.id + "_mount_anim_48x40");
            WorldUI.Choice(d.name, d.gift + (own ? "." : $".\nPrecio: {d.price} monedas (tienes {s.coins}). Pide nivel {d.level}."), new[] { own ? "Ensillar" : "Comprar por " + d.price, "Volver" }, new System.Action[]
            {
                () =>
                {
                    if (!own)
                    {
                        if (s.level < d.level) { Sfx.Play("cancel", 0.6f); UIRoot.Toast("NECESITAS NIVEL " + d.level + " PARA MONTARLA", 2f); return; }
                        if (s.coins < d.price) { Sfx.Play("cancel", 0.6f); UIRoot.Toast("TE FALTAN " + (d.price - s.coins) + " MONEDAS", 2f); return; }
                        s.coins -= d.price; s.mounts.Add(d.id); Sfx.Play("victory", 0.6f); UIRoot.TitleCard(d.name.ToUpperInvariant(), "PULSA N PARA MONTAR");
                    }
                    if (Riding) Current.Dismount();
                    s.mount = d.id; GameManager.AutoSave(false, true); WorldUI.CloseAll();
                },
                OpenShop,
            }, art.Length > 0 ? art[0] : null);
        }
    }
}
