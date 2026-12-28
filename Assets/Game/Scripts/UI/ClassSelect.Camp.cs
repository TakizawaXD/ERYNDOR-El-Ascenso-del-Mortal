using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The camp of the hero selection: the painted night (Resources/Elegir), the fire, the ten heroes in two rows, what they
    /// say, the light and the air of each one, and the camera that comes close when his pages open.</summary>
    public partial class ClassSelect
    {
        /// <summary>His pages are open (otherwise, the whole camp).</summary>
        public bool Open { get; private set; }

        static readonly Dictionary<string, Texture2D> _art = new Dictionary<string, Texture2D>();
        static Texture2D Art(string name)
        {
            if (_art.TryGetValue(name, out var t) && t) return t; var b = Resources.Load<TextAsset>("Elegir/" + name); if (b == null) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "elegir_" + name }; t.LoadImage(b.bytes, true); return _art[name] = t;
        }
        static Sprite[] Cut(string name, int n)
        {
            var t = Art(name); if (t == null) return new Sprite[0]; var s = new Sprite[n]; float w = (float)t.width / n; for (int i = 0; i < n; i++) s[i] = Sprite.Create(t, new Rect(i * w, 0, w, t.height), new Vector2(0.5f, n > 1 ? 0f : 0.5f), 16f, 0, SpriteMeshType.FullRect); return s;
        }

        enum Air { Ember, Petal, Leaf, Snow, Star, Mote, Coin }
        /// <summary>His colour, what floats around him and what he says when you look at him.</summary>
        static (Color32 c, Air air, string[] say) Mood(string id)
        {
            switch (id)
            {
                case "royal": return (new Color32(0xff, 0xd0, 0x4a, 255), Air.Ember, new[] { "Por la corona, siempre.", "Mi escudo es tu muralla." });
                case "crusader": return (new Color32(0xff, 0xee, 0xb0, 255), Air.Mote, new[] { "Que tiemblen los demonios.", "Mi lanza ya está bendita." });
                case "dark": case "dark_hierro": return (new Color32(0xff, 0x5a, 0x40, 255), Air.Snow, new[] { "¡Brunilda quiere salir!", "¿Hay pelea o hay cena?" });
                case "merc": case "merc_cuero": return (new Color32(0xff, 0xa0, 0x30, 255), Air.Coin, new[] { "Hablemos de mi tarifa.", "Barato no soy. Bueno, sí." });
                case "mage": case "mage_aprendiz": return (new Color32(0x50, 0xb8, 0xff, 255), Air.Star, id == "mage" ? new[] { "¿Eh? Ah, sí. La aventura.", "He leído sobre esto." } : new[] { "¡Hoy no quemo nada!", "Me sé casi tres hechizos." });
                case KnightClass.Maga: return (new Color32(0xc0, 0x80, 0xff, 255), Air.Star, new[] { "¿Travesuras? Me apunto.", "Hoy huele a luna llena." });
                case "blade": return (new Color32(0xff, 0x90, 0xc0, 255), Air.Petal, new[] { "¿Bailamos?", "Parpadea y te lo pierdes." });
                case "paladin": return (new Color32(0xff, 0xf0, 0x90, 255), Air.Mote, new[] { "La luz va contigo.", "Yo te curo. Tú, no mueras." });
                case "ranger": return (new Color32(0x90, 0xe8, 0x70, 255), Air.Leaf, new[] { "Ya te había visto venir.", "Arco de lejos, filo de cerca." });
                case "samurai": return (new Color32(0xff, 0x70, 0x90, 255), Air.Petal, new[] { "Un corte. Nada más.", "El honor no descansa." });
                default: return (new Color32(0xff, 0xb0, 0x50, 255), Air.Ember, new[] { "A tus órdenes.", "Un buen día para el rey." });
            }
        }

        // where they stand, from the middle of the screen; a loose half circle, a gap for the fire
        static readonly Vector2[] Spots = { new Vector2(-133, -36), new Vector2(-107, -10), new Vector2(-82, -41), new Vector2(-57, -14), new Vector2(-29, -7), new Vector2(29, -9), new Vector2(56, -13), new Vector2(84, -42), new Vector2(108, -9), new Vector2(129, -37) };
        static Vector2 Place(int i) => Spots[i % Spots.Length];
        static bool Front(int i) => Place(i).y < -25;
        static readonly Vector2 Forward = new Vector2(-106, -46);                       // where he comes when his pages open (on the screen)

        RectTransform _cam, _far, _info, _panel, _bubble; Text _campName, _campText, _campFigText, _bubbleText; GameObject _campFig; readonly List<Image> _campBars = new List<Image>();
        Material[] _mats = new Material[0]; readonly List<GameObject> _hits = new List<GameObject>(); Vector2[] _at; Image _flame, _wood, _halo, _spot, _veil; Sprite[] _flames, _woods; Color _tint = Color.white;
        float _close, _zoom = 1f, _fade, _picked; bool _shown, _once; int _say;
        class Bit { public Image im; public Vector2 p; public float s, t; } readonly List<Bit> _bits = new List<Bit>(), _stars = new List<Bit>();

        static Image Picture(Transform p, Sprite s, Vector2 at, Vector2 size)
        {
            var im = UIRoot.Img(p, s, false); im.color = Color.white; im.raycastTarget = false; var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = at; r.sizeDelta = size; return im;
        }

        void BuildCamp(RectTransform dim)
        {
            dim.gameObject.AddComponent<RectMask2D>(); _cam = UIRoot.Rect(dim, "Campamento", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 180)); var size = new Vector2(440, 280); var off = new Vector2(0, -14);
            Sprite One(string n) { var s = Cut(n, 1); return s.Length > 0 ? s[0] : null; } var light = One("luz");
            Picture(_cam, One("cielo"), off, size);
            for (int i = 0; i < 9; i++) { var im = Picture(_cam, null, new Vector2(-150 + i * 37, 88 - i * 29 % 31), Vector2.one); _stars.Add(new Bit { im = im, s = 1.3f + i % 4 * 0.5f, t = i }); }
            _far = Picture(_cam, One("lejos"), off, size).rectTransform; Picture(_cam, One("campo"), off, size);
            _halo = Picture(_cam, light, new Vector2(0, -34), new Vector2(330, 130)); _spot = Picture(_cam, light, Vector2.zero, new Vector2(56, 18));
            int n = KnightClass.All.Length; _mats = new Material[n]; _at = new Vector2[n]; var ims = new Image[n];
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < n; i++) if (Front(i) == (row == 1)) { ims[i] = Picture(_cam, null, Place(i), Vector2.zero); ims[i].rectTransform.localScale = Vector3.one * 2f; if (HeroLook.UIMaterial != null) ims[i].material = _mats[i] = new Material(HeroLook.UIMaterial); _at[i] = Place(i); }
            }
            _heads.AddRange(ims); _flames = Cut("llama", 8); _woods = Cut("lena", 8); _wood = Picture(_cam, null, Vector2.zero, Vector2.zero); _flame = Picture(_cam, null, Vector2.zero, Vector2.zero); _wood.rectTransform.localScale = _flame.rectTransform.localScale = Vector3.one * 2f;
            for (int i = 0; i < 26; i++) _bits.Add(new Bit { im = Picture(_cam, null, Vector2.zero, Vector2.one * 2), p = new Vector2(Random.Range(-160f, 160f), Random.Range(-90f, 90f)), s = Random.Range(0.6f, 1.3f), t = Random.value * 9f });
            for (int i = 0; i < n; i++) { int k = i; var r = UIRoot.Rect(_cam, "Heroe" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Place(i) + new Vector2(0, 21), new Vector2(26, 44)); r.gameObject.AddComponent<Image>().color = Color.clear; Tap(r, () => { if (k == Index) Show(Tab); else Select(k); }); _hits.Add(r.gameObject); }
            _bubble = UIRoot.Rect(_cam, "Dice", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 14)); _bubble.gameObject.AddComponent<Image>().color = Ink; _bubble.GetComponent<Image>().raycastTarget = false;
            var tail = Picture(_bubble, null, new Vector2(0, -8), new Vector2(4, 3)); tail.color = Ink; tail.name = "Pico"; _bubbleText = UIRoot.Label(_bubble, "", new Vector2(0.5f, 0.5f), new Vector2(0, 2), TextAnchor.MiddleCenter, Night); var sh = _bubbleText.GetComponent<Shadow>(); if (sh) sh.enabled = false;
            _veil = Picture(dim, null, Vector2.zero, new Vector2(900, 600)); _veil.color = new Color(0.03f, 0.02f, 0.08f, 1f);
        }

        void OnDestroy() { foreach (var m in _mats) if (m) Destroy(m); foreach (var t in _art.Values) if (t) Destroy(t); _art.Clear(); }

        /// <summary>He is the one in hand now: he will speak, and show what he can do.</summary>
        void Greet()
        {
            _picked = Time.unscaledTime; _shown = false; _once = false; _combo = null; if (_bubbleText == null) return; var say = Mood(Id(Index)).say; _bubbleText.text = say[_say++ % say.Length];
            _bubble.sizeDelta = new Vector2(Mathf.Ceil(_bubbleText.preferredWidth) + 10, 14);
        }

        void Camp(KnightClass k, string[] figures, int at)
        {
            _once = false; _info.gameObject.SetActive(!Open); _panel.gameObject.SetActive(Open); foreach (var h in _hits) h.SetActive(!Open); if (Open) { return; }
            _campName.text = UIRoot.Pretty(k.name); _campText.text = UIRoot.Pretty(k.description); _campFig.SetActive(figures.Length > 1);
            if (figures.Length > 1) _campFigText.text = "Variante " + (at + 1) + "/" + figures.Length + "  >"; int[] v = { k.str, k.vit, k.agi, k.dex, k.def }; for (int i = 0; i < 5; i++) _campBars[i].rectTransform.sizeDelta = new Vector2(18f * Mathf.Min(6, v[i]) / 6f, 3);
        }

        void Animate()
        {
            var a = GameAssets.I; if (a == null) return; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), now = Time.unscaledTime; var mood = Mood(Id(Index)); Color col = mood.c;
            if (transform.GetSiblingIndex() != transform.parent.childCount - 1) transform.SetAsLastSibling();      // over the account badge and the version tag
            _fade = Mathf.MoveTowards(_fade, 1f, dt * 2.5f); _veil.color = new Color(0.03f, 0.02f, 0.08f, 1f - _fade); _veil.enabled = _fade < 1f;
            _close = Mathf.MoveTowards(_close, Open ? 1f : 0f, dt * 4f); float near = Mathf.SmoothStep(0, 1, _close); _zoom = Mathf.MoveTowards(_zoom, Open && Tab != Page.Combos ? 1.5f : 1f, dt * 2.2f); _cam.localScale = new Vector3(_zoom, _zoom, 1f);
            _panel.anchoredPosition = new Vector2(Mathf.Round((1f - near) * 90f), 0); _far.anchoredPosition = new Vector2(Mathf.Lerp(_far.anchoredPosition.x, -_at[Index].x * 0.05f, dt * 3f), -14);
            // the light: his colour in the fire, on the ground and under his feet
            _tint = Color.Lerp(_tint, col, dt * 5f); int ff = (int)(_t * 11) % Mathf.Max(1, _flames.Length); if (_flames.Length > 0) { UIRoot.ShowCharacter(_flame, _flames[ff], new Vector2(0, -43)); UIRoot.ShowCharacter(_wood, _woods[ff], new Vector2(0, -43)); }
            _flame.color = _tint; float flick = 0.85f + Mathf.PerlinNoise(_t * 4f, 0) * 0.3f; _halo.color = new Color(_tint.r, _tint.g, _tint.b, 0.26f * flick); _halo.rectTransform.sizeDelta = new Vector2(330, 130) * (0.95f + flick * 0.05f);
            Sing(dt); Stroll(dt); float beat = _songBeat;
            for (int c = 0; c < _heads.Count; c++)
            {
                bool me = c == Index; Vector2 goal = me ? Vector2.Lerp(Place(c), Forward / _zoom, near) : Place(c) + (c == _walker ? _walk : Vector2.zero); bool goes = !me && (_at[c] - goal).sqrMagnitude > 0.2f; _at[c] = me ? goal : Vector2.MoveTowards(_at[c], goal, dt * ((_at[c] - goal).sqrMagnitude > 400f ? 420f : 16f)); var im = _heads[c]; float seen = me ? 1f : 1f - near; im.enabled = seen > 0.02f; if (!im.enabled) continue;
                Color want = me ? Color.white : new Color(0.55f, 0.52f, 0.72f, 1f); want.a = seen; var cc = Color.Lerp(im.color, want, dt * 12f); cc.a = seen; im.color = cc;
                if (me && Act(im, now)) continue;
                Sprite[] f = (goes || me && Open) && Tab != Page.Colors && a.classWalk != null && c < a.classWalk.Length ? HeroSkin.Of(Id(c), a.classWalk[c]?.frames) : null; if (f == null || f.Length == 0) f = a.ClassIdle(Id(c)); if (f.Length == 0) continue;
                float hop = me && !Open ? Mathf.Max(0f, Mathf.Sin(Mathf.Min(1f, (now - _picked) * 4.5f) * Mathf.PI)) * 7f : !me && !goes && (beat + c * 0.5f) % 2f < 0.35f ? 1f : 0f; UIRoot.ShowCharacter(im, f[(int)(_t * (me ? 8 : 5) + c * 1.7f) % f.Length], _at[c] + new Vector2(0, Mathf.Round(hop)));
            }
            _spot.rectTransform.anchoredPosition = _at[Index] + new Vector2(0, 1); _spot.color = new Color(col.r, col.g, col.b, 0.75f);
            // what he says
            float talk = now - _picked; bool talks = !Open && !_naming && talk > 0.12f && talk < 4.5f; if (_bubble.gameObject.activeSelf != talks) _bubble.gameObject.SetActive(talks);
            if (talks) { float half = _bubble.sizeDelta.x * 0.5f, x = Mathf.Clamp(_at[Index].x, -156 + half, 156 - half); _bubble.anchoredPosition = new Vector2(Mathf.Round(x), Place(Index).y + 60); ((RectTransform)_bubble.Find("Pico")).anchoredPosition = new Vector2(_at[Index].x - x, -8); }
            if (!Open && !_naming && !_shown && talk > 0.7f) { _shown = _once = true; _part = 0; Show(Now, ComboDB.Get(Now.UsesMagic ? "torbellino" : "cadena"), Place(Index).x > 0 ? Vector2.left : Vector2.right); }
            Drift(mood.air, col, dt);
        }

        // ---- they live: now and then one of them takes a few steps, and all of them nod with the song
        int _walker = -1; Vector2 _walk; float _walkAt = 2f, _songBeat;
        void Stroll(float dt)
        {
            if ((_walkAt -= dt) > 0f) return; if (_walk != Vector2.zero) { _walk = Vector2.zero; _walkAt = 1.6f; return; }
            _walker = Random.Range(0, _heads.Count); _walk = _walker == Index ? Vector2.zero : new Vector2(Random.Range(-7f, 7f), Random.Range(-3f, 3f)); _walkAt = Random.Range(1.2f, 2.6f);
        }

        // ---- the song (Tools/banda/hoguera.py): the camp plays the ground and each hero sings the tune with his own instrument, in step
        const float Bpm = 84f; AudioSource _voice, _before; string _singing; readonly Dictionary<string, AudioClip> _songs = new Dictionary<string, AudioClip>(); MusicDirector _band;
        /// <summary>Whose voice is heard over the camp (tests).</summary>
        public string Singing => _voice != null && _voice.isPlaying ? _singing : null;
        void Sing(float dt)
        {
            if (_band == null) _band = FindAnyObjectByType<MusicDirector>(); var ground = _band != null && _band.Current == "classselect" ? _band.Playing : null; _songBeat = ground != null ? ground.time * Bpm / 60f : _t * Bpm / 60f;
            if (_voice == null) { _voice = gameObject.AddComponent<AudioSource>(); _before = gameObject.AddComponent<AudioSource>(); foreach (var s in new[] { _voice, _before }) { s.loop = true; s.playOnAwake = false; s.volume = 0f; s.priority = 0; s.ignoreListenerPause = true; } }
            if (ground == null) { _voice.volume = Mathf.MoveTowards(_voice.volume, 0f, dt); _before.volume = 0f; return; }
            string who = Id(Index); int cut = who.IndexOf('_'); if (cut > 0) who = who.Substring(0, cut);
            if (who != _singing && Time.unscaledTime - _picked > 0.18f)
            {
                if (!_songs.TryGetValue(who, out var clip)) _songs[who] = clip = Resources.Load<AudioClip>("Musica/elegir_" + who); if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                if (clip == null || clip.loadState == AudioDataLoadState.Loaded) { var old = _before; _before = _voice; _voice = old; _singing = who; _voice.clip = clip; _voice.volume = 0f; if (clip != null) { _voice.timeSamples = ground.timeSamples % clip.samples; _voice.Play(); } }
            }
            float loud = ground.volume; _voice.volume = Mathf.MoveTowards(_voice.volume, _voice.clip != null ? loud : 0f, dt * 1.6f); _before.volume = Mathf.MoveTowards(_before.volume, 0f, dt * 1.6f); if (_before.volume <= 0f && _before.isPlaying) _before.Stop();
        }
        void Hush() { if (_voice) { _voice.Stop(); _before.Stop(); _voice.clip = _before.clip = null; } _singing = null; foreach (var c in _songs.Values) if (c) Resources.UnloadAsset(c); _songs.Clear(); }

        void Show(KnightClass k, ComboDef c, Vector2 dir) { _combo = ComboArt.Frames(ClassCombos.Knifed(k.id, _part) ? "HeroRangerKnife" : k.Skin, WeaponTypes.SetFor(ItemDB.Get(k.startWeapon)), c, dir, 1f, out _); _until = ComboPose.Times(c, 1.5f); _comboT = 0f; }

        /// <summary>The combo in hand, if there is one: the line of the page again and again, or the greeting once.</summary>
        bool Act(Image im, float now)
        {
            if (_combo == null || _until == null) return false; _comboT += Time.unscaledDeltaTime; int i = 0; while (i < _until.Length && _comboT >= _until[i]) i++;
            if (i >= _until.Length)
            {
                if (_once) { _combo = null; _once = false; return false; } var lg = LongOf(Now, _row);
                if (_part + 1 < (lg != null ? lg.parts.Length : Now.UsesBow ? 2 : 1)) { _part++; Act(Now); i = 0; } else if (_comboT > _until[_until.Length - 1] + 0.6f) { _part = 0; Act(Now); i = 0; } else i = _until.Length - 1;
            }
            if (_combo == null) return false; UIRoot.ShowCharacter(im, _combo[Mathf.Min(i, _combo.Length - 1)], _at[Index]); return true;
        }

        /// <summary>The air of each one: petals, leaves, snow, stars, sparks.</summary>
        void Drift(Air air, Color col, float dt)
        {
            foreach (var s in _stars) s.im.color = new Color(1f, 0.96f, 0.85f, Mathf.Pow(Mathf.Abs(Mathf.Sin(_t * s.s + s.t)), 3f));
            bool up = air is Air.Ember or Air.Mote or Air.Coin or Air.Star; float speed = air == Air.Star ? 5f : air == Air.Mote ? 11f : air == Air.Snow ? 20f : up ? 26f : 16f;
            foreach (var b in _bits)
            {
                b.t += dt; b.p += new Vector2(Mathf.Sin(b.t * 1.7f + b.s * 9f) * (up ? 7f : 15f) - (up ? 0f : 8f), up ? speed * b.s : -speed * b.s) * dt;
                if (b.p.y > 90f || b.p.y < -92f || b.p.x < -170f || b.p.x > 170f) { b.t = 0f; b.p = up && air == Air.Ember ? new Vector2(Random.Range(-9f, 9f), -36f) : new Vector2(Random.Range(-165f, 170f), up ? Random.Range(-70f, 20f) : 89f); b.s = Random.Range(0.6f, 1.3f); }
                float life = up ? Mathf.Clamp01(b.t * 2f) * Mathf.Clamp01(1.3f - b.t * (air == Air.Ember ? 0.35f : 0.18f)) : 0.9f; if (up && life <= 0f) { b.p.y = 999f; } if (air == Air.Star) life *= 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(b.t * 3f));
                var c = air == Air.Snow ? new Color(0.9f, 0.94f, 1f) : Color.Lerp(col, Color.white, air == Air.Petal ? 0.25f : 0.1f); c.a = life; b.im.color = c;
                bool flat = !up && Mathf.Sin(b.t * 5f + b.s * 7f) > 0f; b.im.rectTransform.sizeDelta = air == Air.Petal || air == Air.Leaf ? (flat ? new Vector2(3, 1) : new Vector2(2, 2)) : b.s > 1f ? new Vector2(2, 2) : Vector2.one; b.im.rectTransform.anchoredPosition = new Vector2(Mathf.Round(b.p.x), Mathf.Round(b.p.y));
            }
        }
    }
}
