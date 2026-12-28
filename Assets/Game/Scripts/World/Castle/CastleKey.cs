using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A key of a castle: pick it up and the door that wants it will open (LockedGate keyFlag).</summary>
    public class CastleKey : MonoBehaviour
    {
        public string id, keyName = "LLAVE", line = "ABRE UNA PUERTA DE ESTE PISO";

        void Start() { if (GameManager.State.Has(id)) Destroy(gameObject); else PerfCuller.Register(this); }

        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude > 0.8f) return;
            GameManager.State.Set(id); KeyItems.NameKey(id, keyName);
            Sfx.Play("chest");
            Fx.Spawn(FxKind.Sparkle, transform.position);
            UIRoot.TitleCard(keyName, line);
            Destroy(gameObject);
        }
    }
}
