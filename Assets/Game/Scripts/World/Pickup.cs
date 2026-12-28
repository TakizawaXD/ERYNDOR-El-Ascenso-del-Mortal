using UnityEngine;

namespace WoodsGame
{
    public enum PickupKind { Coin, Potion, Arrows, Heart, Item, Material }

    /// <summary>Collectable: bobs, is pulled toward the nearby player, applies itself on touch.</summary>
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind = PickupKind.Coin;
        public int amount = 1;
        public float magnetRadius = 1.4f;
        public string itemId;
        Transform _gfx;
        float _t0;
        Vector2 _scatter;
        float _scatterUntil;
        Vector2 _origin;
        Vector2 _anchor;               // a spot the hero can surely reach: where the hero stood when it fell
        bool _settled;
        static readonly Collider2D[] Hits = new Collider2D[8];
        static readonly RaycastHit2D[] Rays = new RaycastHit2D[8];

        public static Pickup Drop(GameObject prefab, Vector2 at)
        {
            if (prefab == null) return null;
            var p = Instantiate(prefab, at, Quaternion.identity).GetComponent<Pickup>();
            p._scatter = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f);
            p._scatterUntil = Time.time + 0.25f;
            p._origin = at;
            p._settled = false;                    // only dropped loot gets checked for reach (map-placed items stay put)
            var hero = PlayerController.Current;
            p._anchor = hero != null && Vector2.Distance(hero.transform.position, at) < 8f ? (Vector2)hero.transform.position : at;
            return p;
        }

        /// <summary>Drops a weapon or armour (uses the coin prefab with the item icon and a rarity glow).</summary>
        public static Pickup DropItem(ItemDef item, Vector2 at)
        {
            var a = GameAssets.I;
            var p = Drop(a.coinPrefab, at);
            if (p == null) return null;
            p.kind = PickupKind.Item; p.itemId = item.id; p.amount = 1; p.magnetRadius = 1.0f;
            var sr = p.GetComponentInChildren<SpriteRenderer>();
            if (sr) sr.sprite = a.ItemIcon(item.icon);
            LightGlow.Attach(p.transform, new Vector2(0, 0.3f), item.rarity >= Rarity.Epic ? 1.6f : 1.1f, item.RarityColor, 0.7f, true);
            if (item.rarity >= Rarity.Epic) LootBeam.Attach(p.transform, item.RarityColor, item.rarity == Rarity.Legendary);
            return p;
        }

        /// <summary>Drops a crafting material or consumable (coin prefab with the material icon).</summary>
        public static Pickup DropMat(string id, Vector2 at, int amount = 1)
        {
            var m = CraftDB.Get(id); var a = GameAssets.I;
            if (m == null || a == null) return null;
            var p = Drop(a.coinPrefab, at);
            if (p == null) return null;
            p.kind = PickupKind.Material; p.itemId = id; p.amount = amount; p.magnetRadius = 1.6f;
            var sr = p.GetComponentInChildren<SpriteRenderer>();
            if (sr) sr.sprite = a.MatIcon(m.icon);
            return p;
        }

        /// <summary>Landed and lying still (CreatureSleep may switch it off when far).</summary>
        public bool Settled => _settled && Time.time > _scatterUntil;

        void Awake()
        {
            _settled = true;                       // placed on the map by hand: already where it belongs
            CreatureSleep.Add(this);
            _gfx = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _t0 = Random.value * 6f;
        }

        void Update()
        {
            if (Time.time < _scatterUntil)
            {
                // the scatter stops at walls, furniture and room edges (2026-11-30: coins ended inside walls, out of reach)
                Vector2 next = (Vector2)transform.position + _scatter * Time.deltaTime;
                if (Blocked(next) || WallBetween(transform.position, next, out _)) _scatterUntil = 0; else transform.position = next;
            }
            else if (!_settled)
            {
                _settled = true;
                Settle();
            }
            if (_gfx != transform) _gfx.localPosition = new Vector3(0, Mathf.Round((Mathf.Sin((Time.time + _t0) * 4f) * 0.5f + 0.5f) * 2f) / 16f, 0);
            var p = PlayerController.Current;
            if (p != null && !p.health.IsDead && Time.time > _scatterUntil)
            {
                float d = Vector2.Distance(p.transform.position, transform.position);
                if (d < magnetRadius && (kind != PickupKind.Material || GameManager.State.Room(itemId) > 0)) transform.position = Vector2.MoveTowards(transform.position, p.transform.position, (5f - d * 2f) * Time.deltaTime);
                if (d < 0.35f) Collect(p);
            }
        }

        /// <summary>2026-11-30: loot still ended behind walls, counters and room edges, out of reach. Now it must be
        /// in plain sight of where the hero stood: if a wall is in the way, it slides back along that line to just
        /// before the wall; if that spot is bad too, it lands at the hero's feet.</summary>
        void Settle()
        {
            Vector2 at = transform.position;
            if (!Blocked(at) && !WallBetween(_anchor, at, out _)) return;
            Vector2 d = at - _anchor; float len = d.magnitude;
            if (len > 0.01f)
            {
                WallBetween(_anchor, at, out float hit);
                float safe = Mathf.Min(len, hit) - 0.3f;
                for (; safe > 0.2f; safe -= 0.2f)
                {
                    Vector2 q = _anchor + d / len * safe;
                    if (!Blocked(q)) { transform.position = q; return; }
                }
            }
            transform.position = _anchor + Random.insideUnitCircle * 0.25f;   // at the hero's feet: always reachable
        }

        /// <summary>Is something solid between a and b? hitDist = distance to the first wall (or the full length).</summary>
        bool WallBetween(Vector2 a, Vector2 b, out float hitDist)
        {
            Vector2 d = b - a; float len = d.magnitude; hitDist = len;
            if (len < 0.01f) return false;
            int n = Physics2D.CircleCast(a, 0.08f, d / len, ContactFilter2D.noFilter, Rays, len);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var c = Rays[i].collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<Actor>() != null || c.GetComponentInParent<Pickup>() != null) continue;
                if (c.OverlapPoint(a)) continue;                              // the thing it was thrown from (a chest, a dead foe)
                if (Rays[i].distance < hitDist) hitDist = Rays[i].distance;
                any = true;
            }
            return any;
        }

        /// <summary>A spot the knight cannot reach: inside something solid, outside the room it fell in, or in lava.</summary>
        bool Blocked(Vector2 p)
        {
            var room = Interior.At(_origin);
            if (room != null && !room.bounds.Contains(p)) return true;
            if (Beyond.NoFloor(p)) return true;
            int n = Physics2D.OverlapCircle(p, 0.12f, ContactFilter2D.noFilter, Hits);
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i];
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<Actor>() != null || c.GetComponentInParent<Pickup>() != null) continue;
                return true;
            }
            return false;
        }

        static void Give(PlayerState s, string id, int n)
        {
            var m = CraftDB.Get(id); if (m == null) return;
            int stored = s.Give(id, n);
            Sfx.Play("gather", 0.7f);
            UIRoot.MatToast(m, n, stored);
        }

        static float _fullSaid;
        public static void SayFull()
        {
            if (Time.unscaledTime < _fullSaid) return;
            _fullSaid = Time.unscaledTime + 4f;
            UIRoot.Toast(GameManager.State.StoreSlots > 0 ? "BOLSA LLENA · GUARDA COSAS EN TU BAÚL" : "BOLSA LLENA · CONSTRUYE UN BAÚL (B) PARA GUARDAR COSAS", 2.6f);
        }

        /// <summary>Into the bag what fits; the rest falls to the ground, waiting for you.</summary>
        public static void GrantOrDrop(string id, int n, Vector2 at)
        {
            var m = CraftDB.Get(id); if (m == null || n <= 0) return;
            int k = GameManager.State.Take(id, n);
            if (k > 0) { Sfx.Play("gather", 0.7f); UIRoot.MatToast(m, k, 0); }
            if (k < n) { DropMat(id, at, n - k); SayFull(); }
        }

        /// <summary>Gives loot to the hero: used by pickups on the ground and by looted corpses.</summary>
        public static void Grant(PickupKind kind, string itemId, int amount, PlayerController p)
        {
            var s = GameManager.State;
            switch (kind)
            {
                case PickupKind.Coin: s.coins += CoinValue(amount); Sfx.Play("coin", 0.7f); break;
                case PickupKind.Potion: Give(s, "medicina", amount); break;      // old map potions are now medicine
                case PickupKind.Material: Give(s, itemId, amount); break;
                case PickupKind.Arrows: s.arrows += amount; Sfx.Play("coin", 0.7f); UIRoot.Toast("+" + amount + " FLECHAS"); break;
                case PickupKind.Heart: if (p != null) p.Heal(amount); break;
                case PickupKind.Item:
                {
                    var it = ItemDB.Get(itemId);
                    if (it == null) break;
                    if (!s.AddItem(it.id)) { s.coins += it.price / 4 + 5; UIRoot.Toast($"{it.name} (repetido): +{it.price / 4 + 5} monedas"); }
                    else UIRoot.ItemToast(it);
                    Sfx.Play("chest", 0.8f);
                    break;
                }
            }
        }

        /// <summary>Coins really gained from a pile of n (Mercenario: codicia, and the coin bonus of the gear).</summary>
        public static int CoinValue(int n)
        {
            var s = GameManager.State;
            return Mathf.RoundToInt((s.classId == "merc" ? n + (n + 1) / 2 : n) * (1f + s.Mods.coinPct) * ExoticPets.CoinMul * WorldEvents.CoinMul);
        }

        void Collect(PlayerController p)
        {
            if (kind == PickupKind.Material)
            {
                int k = GameManager.State.Take(itemId, amount);
                if (k <= 0) { SayFull(); return; }
                Sfx.Play("gather", 0.7f); UIRoot.MatToast(CraftDB.Get(itemId), k, 0);
                amount -= k;
                if (amount > 0) return;
            }
            else Grant(kind, itemId, amount, p);
            Fx.Spawn(FxKind.Sparkle, transform.position + Vector3.up * 0.3f);
            Destroy(gameObject);
        }
    }
}
