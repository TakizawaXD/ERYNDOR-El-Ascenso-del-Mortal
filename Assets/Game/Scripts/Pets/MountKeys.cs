using UnityEngine;

namespace WoodsGame
{
    /// <summary>Listens for the mount key all the time.</summary>
    public class MountKeys : MonoBehaviour
    {
        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || GameManager.State == null || GameManager.Paused || GameManager.InputBlocked) return;
            if (GameInput.Mount) Mount.Toggle(p);
        }
    }
}
