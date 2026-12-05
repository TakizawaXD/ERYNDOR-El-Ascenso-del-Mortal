using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Crates, barrels, pots: break on hit, maybe drop something.</summary>
    public class Breakable : MonoBehaviour
    {
        public Sprite broken;
        public float coinChance = 0.4f;
        public float potionChance = 0.05f;
        [Tooltip("a material it may leave (bushes: herbs, hay: wood...)")]
        public string matDrop;
        [Range(0, 1)] public float matChance;
        bool _done;

        public bool Broken => _done;
        /// <summary>Called once when it breaks (a castle's secret wall remembers it).</summary>
        public System.Action OnBreak;

        public void Break()
        {
            if (_done) return;
            _done = true;
            OnBreak?.Invoke();
            Sfx.PlayAt("break", transform.position);
            Fx.Spawn(FxKind.Poof, transform.position + Vector3.up * 0.3f);
            var a = GameAssets.I;
            if (Random.value < coinChance) Pickup.Drop(a.coinPrefab, transform.position);
            if (Random.value < potionChance) Pickup.Drop(a.potionPrefab, transform.position);
            if (!string.IsNullOrEmpty(matDrop) && Random.value < matChance) Pickup.DropMat(matDrop, transform.position);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            var sr = GetComponent<SpriteRenderer>();
            if (broken && sr) { sr.sprite = broken; sr.sortingOrder = -1; }
            else Destroy(gameObject);
        }
    }
}
