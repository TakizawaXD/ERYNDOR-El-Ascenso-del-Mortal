using UnityEngine;

namespace WoodsGame
{
    /// <summary>Something to use with E in a castle's trial: a brazier, a rune, a valve, a lever, the horn, the shut gate.</summary>
    public class TrialNode : Interactable
    {
        protected override bool Cullable => true;
        public System.Action<TrialNode> use;
        public bool done; public int index;
        public override bool CanInteract => !done && use != null;
        public override void Interact(PlayerController p) => use?.Invoke(this);
    }
}
