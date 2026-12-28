using UnityEngine;

namespace WoodsGame
{
    /// <summary>If the Devil fell and the story has no ending yet (the choice was closed, or the game is from before the
    /// endings) it is offered once more when you come back to the world. The album always offers it too.</summary>
    public class EndingKeeper : MonoBehaviour
    {
        PlayerState _told; float _since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<EndingKeeper>() == null) { var go = new GameObject("EndingKeeper"); DontDestroyOnLoad(go); go.AddComponent<EndingKeeper>(); } }

        void Update()
        {
            var s = GameManager.State; var p = PlayerController.Current;
            if (_told == s || p == null || LevelInfo.Current == null || !Endings.Pending(s) || GameManager.Paused || GameManager.InputBlocked || p.health.IsDead) { _since = 0; return; }
            if ((_since += Time.deltaTime) < 6f) return;
            _told = s; Endings.Offer(GameManager.Victory);
        }
    }
}
