using UnityEngine;

namespace WoodsGame
{
    /// <summary>The gate of a capital, out in the world: where its road ends and its walls open (2026-12-26: the cities stand in the world itself).</summary>
    public static class RealmGate
    {
        /// <summary>In front of the city's gate, on its road.</summary>
        public static Vector2 SpotOf(Realms.Def d) { var l = RealmLand.Of(d); return l != null ? l.gate + Vector2.down * 2.5f : d.near; }
        public static Vector2 ArrivalOf(Realms.Def d) => SpotOf(d);
    }

    /// <summary>Watches over the kingdoms: builds a capital when the hero comes near its walls, and knows when they walk in and out.</summary>
    public class RealmWatch : MonoBehaviour
    {
        const float Build = 46f; float _dayAt; int _in = -2; WorldInfo _of;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (FindAnyObjectByType<RealmWatch>() != null) return; var g = new GameObject("RealmWatch"); DontDestroyOnLoad(g); g.AddComponent<RealmWatch>(); }
        void Update()
        {
            var wi = WorldInfo.Current; if (wi == null || !wi.IsWorld || GameManager.State == null) { _of = null; return; } if (_of != wi) { _of = wi; _in = -2; }
            if (Time.time > _dayAt) { _dayAt = Time.time + 2f; Court.Days(); }
            var p = PlayerController.Current; if (p == null || GameManager.Transitioning || !RealmLand.Built) return; Vector2 at = p.transform.position; int i = RealmCity.IndexAt(at);
            if (i >= 0) { if (RealmCity.I == null || RealmCity.I.def.Index != i) { RealmCity.Resume(at); return; } }
            else if (at.x < 720f) for (int k = 0; k < Realms.All.Length; k++) if (RealmCity.Gap(k, at) < Build && (RealmCity.I == null || RealmCity.I.def.Index != k)) { RealmCity.Ready(Realms.All[k]); break; }
            if (i == _in) return; int was = _in; _in = i; if (was >= 0) Court.LeftCity(); if (i >= 0) RealmCity.Visit(Realms.All[i]);
        }
    }
}
