using UnityEngine;

namespace WoodsGame
{
    /// <summary>The door mat inside a house: walk onto it (or press E) to go back outside.
    /// Fix 2026-12-05: it only worked when you stepped onto the mat already facing down; arriving from the side, or
    /// stopping on it and then pressing down, did nothing and the doorway let you walk out of the room into the void.
    /// Now standing on the mat while walking downwards takes you out, and leaving the room's rectangle any other way
    /// (through the doorway, a gap in a wall) takes you out too (see Interior.Update).</summary>
    public class InteriorExit : Interactable
    {
        protected override bool Cullable => true;
        public Interior interior;
        public override bool CanInteract => Interior.Current == interior;
        public override void Interact(PlayerController p) { GameManager.ExitInterior(); }

        void OnTriggerEnter2D(Collider2D other) => Check(other);
        void OnTriggerStay2D(Collider2D other) => Check(other);

        void Check(Collider2D other)
        {
            if (Interior.Current != interior || Time.time - Interior.EnteredAt < 0.8f || GameManager.Transitioning) return;
            var p = other.GetComponentInParent<PlayerController>();
            if (p == null) return;
            if (GameInput.Move.y < -0.3f || p.facing.y < -0.5f && GameInput.Move.sqrMagnitude > 0.01f) GameManager.ExitInterior();
        }
    }
}
