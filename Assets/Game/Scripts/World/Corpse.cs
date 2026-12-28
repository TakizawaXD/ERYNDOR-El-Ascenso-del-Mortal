using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a fallen enemy leaves behind: its body stays on the ground with the loot inside.
    /// Walk up and press E to open the list of what it carried; take one thing or everything.
    /// The body fades once emptied, or after a couple of minutes if nobody loots it.</summary>
    public class Corpse : Interactable
    {
        public class Loot
        {
            public PickupKind kind; public string id; public int n;
            public string Name
            {
                get
                {
                    switch (kind)
                    {
                        case PickupKind.Coin: return "Monedas";
                        case PickupKind.Arrows: return "Flechas";
                        case PickupKind.Item: return ItemDB.Get(id)?.name ?? id;
                        default: return CraftDB.Get(id)?.name ?? id;
                    }
                }
            }
        }

        public const float Lifetime = 120f, EmptyLifetime = 25f;
        public string title = "Cadáver";
        public readonly List<Loot> loot = new List<Loot>();
        float _until;
        bool _fading;
        /// <summary>Some beast has already fed on it (what it carried is still there).</summary>
        [System.NonSerialized] public bool eaten;
        static readonly List<Corpse> Lying = new List<Corpse>();
        protected override void OnEnable() { base.OnEnable(); Lying.Add(this); }     // base: without it E never finds the body
        protected override void OnDisable() { base.OnDisable(); Lying.Remove(this); }
        /// <summary>The nearest body within reach, or null.</summary>
        public static Corpse Near(Vector2 at, float r, bool fresh)
        {
            Corpse best = null; float bd = r * r; foreach (var c in Lying) { if (c == null || c._fading || fresh && c.eaten) continue; float d = ((Vector2)c.transform.position - at).sqrMagnitude; if (d < bd) { bd = d; best = c; } } return best;
        }
        SpriteRenderer _body;

        public override bool CanInteract => !_fading && loot.Count > 0;

        /// <summary>Lays the enemy's body on the ground as a separate object (the enemy itself can respawn).
        /// <paramref name="body"/>: the frame to show (the last visible one of the death animation, since many end on an
        /// empty frame); null = what the renderer shows now. With nothing to loot the body just lies there a while.</summary>
        public static Corpse Leave(Component from, SpriteRenderer look, string name, List<Loot> items, Sprite body = null, bool flip = false, bool upsideDown = false)
        {
            if (look == null) return null;
            var sprite = body ? body : look.enabled ? look.sprite : null;
            if (sprite == null) return null;
            if (!body) flip = look.flipX;
            items = items ?? new List<Loot>();
            var go = new GameObject("Corpse " + name);
            go.transform.position = from.transform.position;
            var c = go.AddComponent<Corpse>();
            c.title = name;
            c.loot.AddRange(items);
            c._until = Time.time + (items.Count > 0 ? Lifetime : EmptyLifetime);
            c.promptHeight = 0.9f;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.transform.position = look.transform.position;
            bodyGo.transform.rotation = look.transform.rotation;
            bodyGo.transform.localScale = look.transform.lossyScale;
            c._body = bodyGo.AddComponent<SpriteRenderer>();
            c._body.sprite = sprite;
            c._body.flipX = flip; c._body.flipY = look.flipY;
            if (upsideDown)
            {
                // animals have no death animation: they lie legs up. Flipping turns the sprite over its pivot (the feet),
                // so it is lifted back by its own height to stay on the same spot of the ground.
                c._body.flipY = true;
                var b = sprite.bounds;
                bodyGo.transform.position += Vector3.up * (b.max.y + b.min.y) * bodyGo.transform.lossyScale.y;
            }
            c._body.color = new Color(look.color.r * 0.8f, look.color.g * 0.8f, look.color.b * 0.8f, 1f);
            c._body.sortingLayerID = look.sortingLayerID;
            c._body.sortingOrder = look.sortingOrder - 1;             // under the living
            c._body.sharedMaterial = look.sharedMaterial;

            // a faint glint so a full body is easy to spot in the grass (an empty one has none)
            if (items.Count == 0) return c;
            bool rich = items.Exists(l => l.kind == PickupKind.Item);
            LightGlow.Attach(go.transform, new Vector2(0, 0.25f), rich ? 1.1f : 0.7f, rich ? new Color(1f, 0.8f, 0.4f) : new Color(0.8f, 0.75f, 1f), 0.45f, true);
            return c;
        }

        public override void Interact(PlayerController p)
        {
            if (!CanInteract) return;
            Sfx.Play("chest", 0.5f);
            WorldUI.OpenLoot(this);
        }

        /// <summary>Gives one entry to the hero and removes it from the body.</summary>
        public void Take(Loot l, PlayerController p)
        {
            if (l == null || !loot.Contains(l)) return;
            if (l.kind == PickupKind.Coin)
            {
                int got = Pickup.CoinValue(1) * l.n;                   // same as picking up the coins one by one
                GameManager.State.coins += got;
                Sfx.Play("coin", 0.7f);
                UIRoot.Toast("+" + got + " MONEDAS");
            }
            else if (l.kind == PickupKind.Material)
            {
                int k = GameManager.State.Take(l.id, l.n);             // what does not fit stays in the body
                if (k <= 0) { Pickup.SayFull(); return; }
                Sfx.Play("gather", 0.7f); UIRoot.MatToast(CraftDB.Get(l.id), k, 0);
                if (k < l.n) { l.n -= k; Pickup.SayFull(); return; }
            }
            else Pickup.Grant(l.kind, l.id, l.n, p);
            loot.Remove(l);
            if (loot.Count == 0) Emptied();
        }

        public void TakeAll(PlayerController p)
        {
            foreach (var l in loot.ToArray()) Take(l, p);
        }

        void Emptied()
        {
            if (_fading) return;
            _until = Mathf.Min(_until, Time.time + 6f);                // an empty body lingers a moment, then goes
        }

        protected override void Update()
        {
            base.Update();
            if (!_fading && Time.time >= _until) StartCoroutine(FadeAway());
        }

        IEnumerator FadeAway()
        {
            _fading = true;
            float t = 0; var c0 = _body ? _body.color : Color.white;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.8f;
                if (_body) _body.color = new Color(c0.r, c0.g, c0.b, 1f - t);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
