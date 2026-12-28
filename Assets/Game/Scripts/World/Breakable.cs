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
        [Tooltip("blows it takes (a mountain boulder takes several)")]
        public int hits = 1;
        [Tooltip("if set, broken for good in this save (the boulders on the mountain paths)")]
        public string onceKey;
        bool _done;
        float _lastHit;

        void Start()
        {
            if (!string.IsNullOrEmpty(onceKey) && GameManager.State != null && GameManager.State.Has(onceKey)) Destroy(gameObject);
        }

        /// <summary>Bushes, flowers, mushrooms, logs: the bow leaves them alone.</summary>
        public bool Plant => matDrop == "hierba" || matDrop == "seta_roja" || matDrop == "raiz" || matDrop == "lena";
        public bool Broken => _done;
        /// <summary>Called once when it breaks (a castle's secret wall remembers it).</summary>
        public System.Action OnBreak;

        public void Break()
        {
            if (_done) return;
            if (hits > 1)
            {
                if (Time.time - _lastHit < 0.2f) return;          // one swing counts once
                _lastHit = Time.time;
                hits--;
                Sfx.PlayAt("hit", transform.position, 0.7f);
                Fx.Spawn(FxKind.Dust, transform.position + Vector3.up * 0.5f);
                StartCoroutine(Shake());
                if (hits == 1) UIRoot.Toast("LA ROCA SE AGRIETA...");
                return;
            }
            _done = true;
            if (!string.IsNullOrEmpty(onceKey)) GameManager.State?.Set(onceKey);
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

        IEnumerator Shake()
        {
            var home = transform.position;
            for (int i = 0; i < 6; i++) { transform.position = home + (Vector3)(Random.insideUnitCircle * 0.06f); yield return null; }
            transform.position = home;
        }
    }
}
