using UnityEngine;

namespace WoodsGame
{
    /// <summary>A tree you can fell or a rock you can break with your weapon (2026-11-28). A few blows (fewer with an axe or a
    /// hammer) and it gives firewood (leña) or stone (piedra); the tree leaves a stump, the rock rubble, and both grow back
    /// after a while. No Update: it only reacts to hits (WeaponHitboxController).</summary>
    public class Choppable : MonoBehaviour
    {
        public enum Kind { Tree, Rock }
        public Kind kind = Kind.Tree;
        public int toughness = 4;            // blows with a plain weapon
        public Sprite stump;                 // what is left (null = the sprite fades to a dark husk)
        const float RegrowSeconds = 600f;

        int _hits;
        bool _down;
        Sprite _full;
        SpriteRenderer _sr;
        Collider2D[] _cols;

        void Awake() { _sr = GetComponent<SpriteRenderer>(); _cols = GetComponents<Collider2D>(); }

        public bool Down => _down; public bool Touched => _down || _hits > 0;

        /// <summary>One blow. Axes and hammers count double on trees, hammers and picks double on rocks.</summary>
        public void Chop(PlayerController p)
        {
            if (_down) return;
            var w = GameManager.State.Weapon;
            bool strong = w != null && (kind == Kind.Tree ? w.kind == WeaponKind.Axe || w.kind == WeaponKind.HeavyAxe || w.kind == WeaponKind.Hammer : w.kind == WeaponKind.Hammer);
            _hits += strong ? 2 : 1;
            if (p != null) p.WearWeapon(kind == Kind.Rock ? 2 : 1);   // wood and stone blunt the edge
            Sfx.PlayAt(kind == Kind.Tree ? "hit_blunt" : "anvil", transform.position, 0.7f);
            Fx.Spawn(FxKind.Dust, (Vector2)transform.position + Vector2.up * 0.4f, 110, 18f);
            StopAllCoroutines(); StartCoroutine(Shake());
            if (_hits < toughness) return;
            Fell(p);
        }

        void Fell(PlayerController p)
        {
            _down = true;
            var s = GameManager.State;
            string id = kind == Kind.Tree ? "lena" : "piedra";
            int n = kind == Kind.Tree ? Random.Range(2, 4) : Random.Range(1, 3);
            Pickup.GrantOrDrop(id, n, (Vector2)transform.position + Vector2.down * 0.3f);
            if (kind == Kind.Tree)
            {
                string wood = Homestead.WoodOf(_sr && _sr.sprite ? _sr.sprite.name : name);          // every tree has its own wood
                Pickup.GrantOrDrop(wood, Random.Range(1, 4), (Vector2)transform.position + Vector2.down * 0.3f);
                if (wood == "madera_roble" && Random.value < 0.45f) Pickup.GrantOrDrop("manzana", Random.Range(1, 3), transform.position);
            }
            if (kind == Kind.Tree) s.treesCut++;
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.2f, $"+{n} {CraftDB.Get(id)?.name}", new Color(0.9f, 0.8f, 0.55f));
            Sfx.PlayAt(kind == Kind.Tree ? "break" : "break", transform.position, 0.9f);
            Fx.Spawn(FxKind.Poof, (Vector2)transform.position + Vector2.up * 0.5f);
            _full = _sr ? _sr.sprite : null;
            if (_sr) { if (stump) _sr.sprite = stump; else _sr.color = new Color(0.35f, 0.3f, 0.28f, 0.6f); }
            foreach (var c in _cols) if (c) c.enabled = false;
            Quests.Refresh();
            Invoke(nameof(Regrow), RegrowSeconds * Random.Range(0.8f, 1.2f));
        }

        /// <summary>Fire took it (TreeFire): a charred stump and nothing to gather; it grows back all the same.</summary>
        public void BurnDown()
        {
            if (_down) return;
            _down = true; _full = _sr ? _sr.sprite : null;
            if (_sr) { if (stump) _sr.sprite = stump; _sr.color = new Color(0.3f, 0.26f, 0.26f, stump ? 1f : 0.7f); }
            foreach (var c in _cols) if (c) c.enabled = false;
            Fx.Spawn(FxKind.Poof, (Vector2)transform.position + Vector2.up * 0.5f);
            Invoke(nameof(Regrow), RegrowSeconds * Random.Range(0.8f, 1.2f));
        }

        void Regrow()
        {
            var pl = PlayerController.Current;
            if (pl != null && Vector2.Distance(pl.transform.position, transform.position) < 2.5f) { Invoke(nameof(Regrow), 20f); return; }
            _down = false; _hits = 0;
            if (_sr) { if (_full) _sr.sprite = _full; _sr.color = Color.white; }
            foreach (var c in _cols) if (c) c.enabled = true;
        }

        System.Collections.IEnumerator Shake()
        {
            var t = transform; var home = t.position;
            for (int i = 0; i < 6; i++) { t.position = home + new Vector3(((i & 1) == 0 ? 1 : -1) / 32f, 0, 0); yield return new WaitForSeconds(0.03f); }
            t.position = home;
        }
    }
}
