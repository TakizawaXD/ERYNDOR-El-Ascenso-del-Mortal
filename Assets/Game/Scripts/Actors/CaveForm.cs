using UnityEngine;

namespace WoodsGame
{
    /// <summary>On the cave form: its light takes the colour of the lair it was born in, so a lord's kin wear the lord's colour.</summary>
    public class CaveForm : MonoBehaviour
    {
        void Start()
        {
            var w = WorldInfo.Current; if (w == null || !TryGetComponent<EnemyAura>(out var a)) return; char r = w.RegionAt(transform.position); if (LairLook.ThemeOf(r) != "") a.color = Color.Lerp(a.color, LairLook.LightOf(r), 0.75f);
        }
    }
}
