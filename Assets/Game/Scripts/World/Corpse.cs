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

        public const float Lifetime = 120f;
        public string title = "Cadáver";
        public readonly List<Loot> loot = new List<Loot>();
        float _until;
        bool _fading;
        SpriteRenderer _body;

        public override bool CanInteract => !_fading && loot.Count > 0;

        /// <summary>Lays the enemy's last frame on the ground as a separate object (the enemy itself can respawn).</summary>
        public static Corpse Leave(Actor from, SpriteRenderer look, string name, List<Loot> items)
        {
            if (items == null || items.Count == 0 || look == null || !look.enabled || look.sprite == null) return null;
            var go = new GameObject("Corpse " + name);
            go.transform.position = from.transform.position;
            var c = go.AddComponent<Corpse>();
            c.title = name;
            c.loot.AddRange(items);
            c._until = Time.time + Lifetime;
            c.promptHeight = 0.9f;

            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.position = look.transform.position;
            body.transform.rotation = look.transform.rotation;
            body.transform.localScale = look.transform.lossyScale;
            c._body = body.AddComponent<SpriteRenderer>();
            c._body.sprite = look.sprite;
            c._body.flipX = look.flipX; c._body.flipY = look.flipY;
            c._body.color = new Color(look.color.r * 0.8f, look.color.g * 0.8f, look.color.b * 0.8f, 1f);
            c._body.sortingLayerID = look.sortingLayerID;
            c._body.sortingOrder = look.sortingOrder - 1;             // under the living
            c._body.sharedMaterial = look.sharedMaterial;

            // a faint glint so a full body is easy to spot in the grass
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
