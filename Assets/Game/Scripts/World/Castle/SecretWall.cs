using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A cracked wall that sounds hollow: break it (a blow, a bomb) and the passage behind stays open for good.</summary>
    public class SecretWall : MonoBehaviour
    {
        public string id;

        void Start()
        {
            if (GameManager.State.Has(id)) { Destroy(gameObject); return; }
            var bk = GetComponent<Breakable>();
            if (bk) bk.OnBreak += () =>
            {
                GameManager.State.Set(id);
                Sfx.Play("gate");
                CameraFollow.Shake(0.2f, 0.07f);
                UIRoot.TitleCard("¡UN PASO SECRETO!", "ESTE MURO ESTABA HUECO");
            };
        }
    }
}
