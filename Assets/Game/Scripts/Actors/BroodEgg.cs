using UnityEngine;

namespace WoodsGame
{
    /// <summary>Something about to be born (2026-12-26): an egg, a sprout, a cell of the hive, a grave that opens or a circle on the ground. Break it in time and nothing comes out; otherwise a small one of its kind joins the fight.</summary>
    public class BroodEgg : MonoBehaviour
    {
        public System.Action<EnemyController> hatched; string _type; float _at; EnemyController _mother; Color _c; bool _done; public const float Small = 0.62f;
        public static BroodEgg Lay(EnemyController mother, string type, Vector2 at, float secs, string art, Color c)
        {
            var g = new GameObject("BroodEgg"); g.transform.position = at; var b = g.AddComponent<BroodEgg>(); b._type = type; b._at = Time.time + secs; b._mother = mother; b._c = c; if (art == "") return b;
            var f = StripArt.Get("Suelo/" + art, 24, 5); var sr = g.AddComponent<SpriteRenderer>(); if (f.Length > 0) sr.sprite = f[Random.Range(0, f.Length)]; sr.spriteSortPoint = SpriteSortPoint.Pivot; if (art == "circulo") { sr.sortingOrder = -26; return b; }
            var col = g.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.5f; col.offset = Vector2.up * 0.35f; var k = g.AddComponent<Breakable>(); k.coinChance = 0f; k.potionChance = 0f; k.OnBreak = () => { b._done = true; Motes.Burst(at, c, 18, 3f, false); }; return b;
        }
        void Update()
        {
            if (_done || GameManager.Paused) return; float left = _at - Time.time; if (left < 0.8f && Random.value < 0.3f) Motes.One((Vector2)transform.position + Random.insideUnitCircle * 0.4f, Vector2.up * 0.8f, _c, 0.4f, 2f); if (left > 0f) return; _done = true;
            if (_mother == null || _mother.health.IsDead) { Destroy(gameObject); return; } var y = Born(_mother, _type, transform.position); if (y != null) hatched?.Invoke(y); Motes.Burst(transform.position, _c, 18, 3f); Destroy(gameObject);
        }
        /// <summary>A small one: less life, softer blows, nothing in its pockets.</summary>
        public static EnemyController Born(EnemyController mother, string type, Vector2 at)
        {
            var prefab = GameAssets.I ? GameAssets.I.EnemyPrefab(type) ?? GameAssets.I.EnemyPrefab(CaveForms.Base(type)) : null; if (prefab == null) return null; var e = Instantiate(prefab, at, Quaternion.identity, mother.transform.parent).GetComponent<EnemyController>(); e.spawned = true; e.noLoot = true; e.young = true;
            e.maxHP = Mathf.Max(1, e.maxHP * 2 / 5); e.damage = Mathf.Max(1, e.damage / 2); e.rangedDamage = Mathf.Max(1, e.rangedDamage / 2); e.xpReward = Mathf.Max(1, e.xpReward / 4); e.health.Init(e.maxHP); e.transform.localScale *= Small; if (mother.Engaged) e.Alert(); return e;
        }
    }
}
