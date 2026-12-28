using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Sieges (v2.0): every fourth night, from the fourth on, raiders come to your base in three waves, but only if you
    /// are there; the bell calls them whenever you want. What you built can never be destroyed: you play for the reward.</summary>
    public class Siege : MonoBehaviour
    {
        public static Siege I { get; private set; }
        public static bool On => I != null && I._wave > 0;
        public int Wave => _wave;
        int _wave, _told; float _tick, _end; bool _coming; readonly List<EnemyController> _foes = new List<EnemyController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I == null) { var go = new GameObject("Siege"); DontDestroyOnLoad(go); I = go.AddComponent<Siege>(); } }

        public static bool Due(int day) => day >= 4 && day % 4 == 0;

        void Update()
        {
            if (Time.time < _tick) return;
            _tick = Time.time + 0.5f;
            var s = GameManager.State; var p = PlayerController.Current; var wi = WorldInfo.Current;
            if (s == null || p == null || wi == null || LevelInfo.Current == null || !wi.IsWorld) { Clear(); return; }
            if (_wave == 0)
            {
                if (!SpawnDirector.Enabled || !Due(s.day) || !HomeBase.Exists) return;
                bool home = HomeBase.Near(p.transform.position, 26f) && Interior.Current == null && !WorldInfo.PlayerUnderground;
                if (_told != s.day && !DayNight.IsNight && DayNight.Hour >= 14) { _told = s.day; UIRoot.Toast("HAY SAQUEADORES CERCA: ESTA NOCHE ATACARÁN TU BASE", 4f); }
                if (home && DayNight.IsNight && s.siegeDay != s.day) Begin();
                return;
            }
            if (p.health.IsDead) { Clear(); return; }
            if (!HomeBase.Near(p.transform.position, 45f)) { UIRoot.Toast("ABANDONAS LA DEFENSA: LOS SAQUEADORES SE VAN CON LAS MANOS VACÍAS", 3f); Clear(); return; }
            _foes.RemoveAll(e => e == null || e.health.IsDead);
            if (_coming) return;
            if (_foes.Count > 0 && Time.time < _end) return;
            foreach (var e in _foes) Destroy(e.gameObject);              // whoever never found a way in gives up
            _foes.Clear();
            if (_wave == 3) { Win(s, p); return; }
            StartCoroutine(Next(s, wi));
        }

        public void Begin()
        {
            var s = GameManager.State; if (_wave > 0 || s == null || !HomeBase.Exists) return;
            s.siegeDay = s.day; UIRoot.TitleCard("¡ASEDIO!", "DEFIENDE TU BASE DE TRES OLEADAS"); Sfx.Play("boss_roar"); CameraFollow.Shake(0.3f, 0.1f);
            StartCoroutine(Next(s, WorldInfo.Current));
        }

        System.Collections.IEnumerator Next(PlayerState s, WorldInfo wi)
        {
            _coming = true; _wave++; _end = Time.time + 110f;
            yield return new WaitForSeconds(2.5f);
            UIRoot.Toast($"OLEADA {_wave} DE 3", 2f); Sfx.Play("summon", 0.7f);
            string[] kinds = { "GoblinAxe", "Orc", "GoblinShaman", "GoblinRider" };
            if (SpawnDirector.Table.TryGetValue(wi.RegionAt(HomeBase.Center), out var t) && t.night.Length > 0) kinds = t.night;
            int n = Mathf.Min(12, 3 + _wave * 2 + s.Threat / 3);
            for (int i = 0; i < n; i++)
            {
                var at = HomeBase.Spot(11f, 15f, 0.5f); var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(kinds[Random.Range(0, kinds.Length)]) : null;
                if (at == null || pf == null) continue;
                var e = Instantiate(pf, at.Value, Quaternion.identity).GetComponent<EnemyController>();
                e.spawned = true; e.activeAt = ActiveTime.Always; e.Setup(_wave == 3 && i == 0 ? EnemyRank.Champion : Random.value < 0.15f ? EnemyRank.Elite : EnemyRank.Normal, s.Threat, true);
                e.aggroRange = 30f; Fx.Spawn(FxKind.Poof, at.Value); _foes.Add(e);
                yield return new WaitForSeconds(0.2f);
            }
            _coming = false;
        }

        void Win(PlayerState s, PlayerController p)
        {
            _wave = 0; s.siegesWon++; s.eventsWon++;
            int coins = 100 + 6 * s.level + 40 * Mathf.Min(8, s.siegesWon) + 20 * s.settlers.Count; s.coins += coins; Progression.AddXP(150 + s.level * 14);
            Pickup.GrantOrDrop("hierro", 5, p.transform.position); Pickup.GrantOrDrop("plata", 2, p.transform.position);
            UIRoot.TitleCard("LA BASE RESISTE", $"+{coins} MONEDAS · HIERRO X5 · PLATA X2"); Sfx.Play("victory", 0.8f); GameManager.AutoSave(false, true);
        }

        void Clear()
        {
            if (_wave == 0) return;
            StopAllCoroutines(); _wave = 0; _coming = false;
            foreach (var e in _foes) if (e != null) Destroy(e.gameObject);
            _foes.Clear();
        }
    }
}
