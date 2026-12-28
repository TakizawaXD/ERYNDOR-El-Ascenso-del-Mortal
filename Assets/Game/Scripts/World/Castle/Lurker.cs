using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Things that wait in the dark (a dark room, a door of a corridor): get close and they come out of the walls.</summary>
    public class Lurker : MonoBehaviour
    {
        public string types = "Skeleton";
        public Vector2[] spots;
        public float radius = 4.5f;
        bool _done;

        void OnEnable() => PerfCuller.Register(this);

        void Update()
        {
            if (_done) return;
            var p = PlayerController.Current;
            if (p == null || ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude > radius * radius) return;
            _done = true;
            StartCoroutine(Emerge());
        }

        IEnumerator Emerge()
        {
            var list = types.Split(',');
            Sfx.PlayAt("summon", transform.position, 0.6f);
            for (int i = 0; i < list.Length; i++)
            {
                Vector2 at = spots != null && spots.Length > 0 ? spots[i % spots.Length] : (Vector2)transform.position + Random.insideUnitCircle * 2f;
                Castle.SpawnEnemy(list[i], at);
                yield return new WaitForSeconds(0.3f);
            }
            Destroy(gameObject, 2f);
        }
    }
}
