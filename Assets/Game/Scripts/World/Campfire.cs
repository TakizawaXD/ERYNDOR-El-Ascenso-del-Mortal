using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Bonfire (dark-fantasy rest point, replaces the camps). The first time you reach one you kindle it (ignition
    /// flash); from then on: rest = full life and stamina, respawn point and saved game, and normal enemies of this map
    /// come back. Its menu keeps the camp's services: crafting, storage and sleeping until dawn/dusk.</summary>
    public class Campfire : Interactable
    {
        public static readonly List<Campfire> All = new List<Campfire>();
        /// <summary>The bonfire the player is using right now (crafting here may use the storage).</summary>
        public static Campfire Current { get; private set; }

        public string campName = "HOGUERA";
        [Tooltip("frame 0 = cold ash with the planted sword, 1.. = fire loop")]
        public Sprite[] frames;

        SpriteRenderer _sr; SpriteAnim _anim; LightGlow _glow;

        protected override void OnEnable() { base.OnEnable(); All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); if (Current == this) Current = null; }

        /// <summary>Seen at least once (it shows on the map).</summary>
        public bool Discovered => GameManager.State.Has(Id);
        /// <summary>Kindled by the player: a rest point.</summary>
        public bool Lit => GameManager.State.Has("lit_" + Id);
        string _id; Vector3 _idAt;
        public string Id { get { var at = transform.position; if (_id == null || at != _idAt) { _idAt = at; _id = MapDB.Key("fire", at, gameObject.scene.name); } return _id; } }
        public Vector2 Spot => (Vector2)transform.position + Vector2.down * 1.1f;

        /// <summary>The player is close to some bonfire (crafting and storage need one).</summary>
        public static Campfire Near(Vector2 at, float radius = 4.5f)
        {
            foreach (var c in All) if (Vector2.Distance(c.transform.position, at) < radius) return c;
            return null;
        }

        void Start()
        {
            _sr = GetComponent<SpriteRenderer>(); _anim = GetComponent<SpriteAnim>(); _glow = GetComponentInChildren<LightGlow>(true);
            ShowLit(Lit);
        }

        void ShowLit(bool lit)
        {
            if (frames != null && frames.Length > 1 && _anim != null)
            {
                _anim.enabled = lit;
                if (lit) { var f = new Sprite[frames.Length - 1]; System.Array.Copy(frames, 1, f, 0, f.Length); _anim.frames = f; }
                else if (_sr) _sr.sprite = frames[0];
            }
            if (_glow) _glow.gameObject.SetActive(lit);
        }

        protected override void Update()
        {
            base.Update();
            var p = PlayerController.Current;
            if (p == null) return;
            float d = Vector2.Distance(p.transform.position, transform.position);
            if (d < 6f && !Discovered) GameManager.State.Set(Id);            // shows up on the map once seen
            if (Current == this && d > 6f) Current = null;
        }

        public override void Interact(PlayerController p)
        {
            if (!Lit) { StartCoroutine(Kindle(p)); return; }
            Rest(p);
            OpenMenu();
        }

        IEnumerator Kindle(PlayerController p)
        {
            GameManager.State.Set("lit_" + Id);
            Sfx.Play("fire_ignite", 1f);
            Fx.Spawn(FxKind.Explosion, (Vector2)transform.position + Vector2.up * 0.6f);
            CameraFollow.Shake(0.12f, 0.06f);
            ShowLit(true);
            UIRoot.TitleCard("HOGUERA ENCENDIDA", campName);
            yield return new WaitForSeconds(0.6f);
            Rest(p);
            OpenMenu();
        }

        /// <summary>Sit by the fire: full life and stamina, the bonfire becomes the respawn point, the game is saved and the
        /// ordinary enemies of this map return (bosses and their arenas never do).</summary>
        public void Rest(PlayerController p)
        {
            Current = this;
            var s = GameManager.State;
            s.Set(Id); s.Set("lit_" + Id);
            s.hp = s.maxHP; s.Mana = s.MaxMana;
            p.health.Init(s.maxHP, s.hp);
            p.RestoreStamina();
            GameManager.SetRestPoint(Spot, gameObject.scene.name);
            ResetEnemies();
            SaveSystem.Save(s);
            Fx.Spawn(FxKind.Heal, p.Body);
            Sfx.Play("heal"); Sfx.Play("fire_ignite", 0.5f);
        }

        /// <summary>Resting at a bonfire resets the world's enemies: every ordinary creature lives again at its home with full
        /// life, the roaming ones vanish. Bosses never come back; creatures asleep for the night stay asleep.</summary>
        public static void ResetEnemies()
        {
            string map = GameManager.CurrentMap;
            GameManager.State.defeated.RemoveAll(k => k.StartsWith(map + "|"));
            foreach (var e in Resources.FindObjectsOfTypeAll<EnemyController>())
            {
                if (e == null || e.isBoss || !e.gameObject.scene.IsValid()) continue;
                if (e.spawned) { if (e.gameObject.activeSelf) Object.Destroy(e.gameObject); continue; }
                if (!e.gameObject.activeSelf && !e.health.IsDead) continue;      // asleep for the night: wakes at dawn as usual
                e.Respawn();
            }
            UIRoot.Toast("LOS ENEMIGOS HAN REGRESADO", 2f);
        }

        static void RespawnResidents(Vector2 player)
        {
            string map = GameManager.CurrentMap;
            GameManager.State.defeated.RemoveAll(k => k.StartsWith(map + "|"));
            foreach (var e in Resources.FindObjectsOfTypeAll<EnemyController>())
            {
                if (e == null || e.isBoss || e.spawned || !e.gameObject.scene.IsValid() || e.gameObject.activeSelf) continue;
                if (Vector2.Distance(e.Home, player) < 12f) continue;              // never pop up in front of you
                e.Respawn();
            }
        }

        public void OpenMenu()
        {
            Current = this;
            bool night = DayNight.IsNight;
            int dests = Destinations(Id).Count;
            WorldUI.Choice(PlaceName(transform.position, gameObject.scene.name, campName),
                "Descansas junto al fuego. Vida y aguante restaurados · partida guardada · los enemigos regresan.",
                new[] { "FABRICAR", "ALMACÉN", night ? "DORMIR HASTA EL AMANECER" : "DORMIR HASTA EL ANOCHECER",
                        dests > 0 ? $"VIAJAR A OTRA HOGUERA ({dests})" : "VIAJAR (ENCIENDE OTRAS HOGUERAS)", "SEGUIR EL CAMINO" },
                new System.Action[] { () => WorldUI.OpenCraft(false), WorldUI.OpenStash, () => { WorldUI.CloseAll(); GameManager.Sleep(Spot); },
                                      () => { if (dests > 0) OpenTravel(0); else OpenMenu(); }, WorldUI.CloseAll },
                GameAssets.I ? GameAssets.I.MatIcon(24) : null);
        }

        // ------------------------------------------------------------ travelling between bonfires (2026-12-05)
        public class Dest { public string key, map, name; public Vector2 spot; public float dist; }

        /// <summary>Every bonfire you have kindled, except <paramref name="except"/> (its key), nearest first. Their flags
        /// ("lit_fire_[map_]x_y") say where they are, so the ones of other maps are listed too.</summary>
        public static List<Dest> Destinations(string except)
        {
            var list = new List<Dest>();
            var s = GameManager.State;
            var here = PlayerController.Current ? (Vector2)PlayerController.Current.transform.position : Vector2.zero;
            Campfire[] loaded = null;
            foreach (var f in s.flags)
            {
                if (!f.StartsWith("lit_fire_")) continue;
                string key = f.Substring(4);
                if (key == except) continue;
                var parts = key.Substring(5).Split('_');
                if (parts.Length < 2 || !int.TryParse(parts[parts.Length - 2], out int x) || !int.TryParse(parts[parts.Length - 1], out int y)) continue;
                string map = parts.Length > 2 ? string.Join("_", parts, 0, parts.Length - 2) : MapDB.World;
                var pos = new Vector2(x, y);
                var d = new Dest { key = key, map = map, spot = pos + Vector2.down * 1.1f };
                if (map == GameManager.CurrentMap)
                {
                    loaded ??= Object.FindObjectsByType<Campfire>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var c in loaded)
                        if (c && c.gameObject.scene.IsValid() && c.Id == key) { d.spot = c.Spot; pos = c.transform.position; d.name = c.campName; break; }
                    d.spot = GameManager.DryGround(d.spot);
                    d.dist = Vector2.Distance(here, d.spot);
                }
                else d.dist = 100000f;
                d.name = PlaceName(pos, map, d.name);
                list.Add(d);
            }
            list.Sort((a, b) => a.dist.CompareTo(b.dist));
            return list;
        }

        /// <summary>A readable name for a bonfire: its cave, its town, or the region it burns in.</summary>
        public static string PlaceName(Vector2 pos, string map, string fallback)
        {
            var wi = WorldInfo.Current;
            if (wi != null && (wi.mapId == map || (string.IsNullOrEmpty(map) && wi.IsWorld)))
            {
                var cave = wi.CaveAt(pos);
                if (cave != null) return "HOGUERA · " + cave.title;
                var town = wi.TownAt(pos);
                if (town != null) return "HOGUERA · " + town.title;
                string region = wi.NameOf(wi.RegionAt(pos));
                if (!string.IsNullOrEmpty(region)) return "HOGUERA · " + region;
            }
            var m = MapDB.Get(map);
            if (m != null && !m.IsWorld) return "HOGUERA · " + m.title;
            return string.IsNullOrEmpty(fallback) ? "HOGUERA" : fallback;
        }

        const int PerPage = 7;

        void OpenTravel(int page)
        {
            var list = Destinations(Id);
            if (list.Count == 0) { OpenMenu(); return; }
            int pages = (list.Count + PerPage - 1) / PerPage;
            page = (page % pages + pages) % pages;
            var labels = new List<string>(); var acts = new List<System.Action>();
            for (int i = page * PerPage; i < Mathf.Min(list.Count, (page + 1) * PerPage); i++)
            {
                var d = list[i];
                string far = d.dist < 99999f ? $" · {Mathf.RoundToInt(d.dist)} m" : "";
                labels.Add(d.name.Replace("HOGUERA · ", "") + far);
                acts.Add(() => TravelTo(d));
            }
            if (pages > 1) { labels.Add($"MÁS HOGUERAS ({page + 1}/{pages})"); acts.Add(() => OpenTravel(page + 1)); }
            labels.Add("VOLVER"); acts.Add(OpenMenu);
            WorldUI.Choice("VIAJAR ENTRE HOGUERAS", "El fuego recuerda a los otros fuegos. Elige a cuál quieres ir: allí descansarás.",
                labels.ToArray(), acts.ToArray(), GameAssets.I ? GameAssets.I.MatIcon(24) : null);
        }

        /// <summary>Walk into the flames and step out at another bonfire: it becomes your rest point.</summary>
        static void TravelTo(Dest d)
        {
            WorldUI.CloseAll();
            var p = PlayerController.Current;
            if (p != null) Fx.Spawn(FxKind.Heal, p.Body);
            Sfx.Play("fire_ignite", 0.8f);
            GameManager.SetRestPoint(d.spot, d.map);
            SaveSystem.Save(GameManager.State);
            GameManager.ReturnToRest(d.name);
        }
    }
}
