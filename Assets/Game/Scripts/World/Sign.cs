using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    public class Sign : Interactable
    {
        protected override bool Cullable => true;
        [TextArea] public string text = "...";
        public override void Interact(PlayerController p) { UIRoot.ShowDialog(text); }
    }
}
