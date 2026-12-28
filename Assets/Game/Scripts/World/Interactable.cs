using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Things the player can use with E. Shows the "E" prompt when close.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> All = new List<Interactable>();
        public float promptHeight = 1.2f;
        SpriteRenderer _prompt; static int _frame = -1; static Vector2 _hero;

        public virtual bool CanInteract => true;
        /// <summary>Extra distance when choosing what E uses: your own cat (always at your feet) yields to anything else close.</summary>
        public virtual float NearBias => 0f;
        public abstract void Interact(PlayerController p);

        /// <summary>Static kinds (chests, signs, doors, herbs...) let the PerfCuller put them to sleep off screen.</summary>
        protected virtual bool Cullable => false;
        bool _cullAsked;

        protected virtual void OnEnable() { All.Add(this); if (Cullable && !_cullAsked) { _cullAsked = true; PerfCuller.Register(this); } }
        protected virtual void OnDisable() { All.Remove(this); }

        public static Interactable Nearest(Vector2 at, float radius)
        {
            Interactable best = null; float bd = float.MaxValue;
            foreach (var i in All)
            {
                if (!i.CanInteract) continue;
                float d = Vector2.Distance(at, i.transform.position);
                if (d > radius) continue;
                d += i.NearBias;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        protected virtual void Update()
        {
            // where the hero is, asked once a frame for all of them; the far ones end here (2026-12-26)
            if (_frame != Time.frameCount) { _frame = Time.frameCount; var h = PlayerController.Current; _hero = h != null ? (Vector2)h.transform.position : new Vector2(1e7f, 1e7f); }
            bool show = (_hero - (Vector2)transform.position).sqrMagnitude < 1.96f && CanInteract; if (!show && _prompt == null) return;
            if (show && _prompt == null)
            {
                var go = new GameObject("prompt");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, promptHeight, 0);
                _prompt = go.AddComponent<SpriteRenderer>();
                _prompt.sortingOrder = 200;
            }
            if (_prompt != null)
            {
                _prompt.enabled = show;
                var a = GameAssets.I;
                if (show && a) _prompt.sprite = (Time.time % 0.8f) < 0.4f ? a.promptE0 : a.promptE1;
            }
        }
    }
}
