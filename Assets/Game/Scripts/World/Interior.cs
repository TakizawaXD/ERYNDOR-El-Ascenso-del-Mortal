using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A house interior. Interiors live in the World scene, far outside the map, so the world keeps running
    /// while you are inside; the camera is clamped to the room and the night tint becomes warm indoor light.</summary>
    public class Interior : MonoBehaviour
    {
        public static Interior Current { get; set; }
        public static readonly List<Interior> All = new List<Interior>();
        public static float EnteredAt;

        public string title = "CASA";
        public string template = "casa";
        public Rect bounds;            // world rect of the room (camera clamp)
        public Vector2 entry;          // where you appear, just above the exit mat
        public Vector2 outside;        // in front of the house door in the world

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); if (Current == this) Current = null; }

        void Start()
        {
            ClearDoorway();
            // continuing a game saved in a bed: you wake up inside
            var p = PlayerController.Current;
            if (p != null && bounds.Contains(p.transform.position)) { Current = this; EnteredAt = Time.time; }
        }

        /// <summary>The inns (2026-12-07): their round table and its two chairs stood right on top of the door mat, in the
        /// way of whoever came in or went out. They go to the free corner right of the door (between the long table and
        /// the candle).</summary>
        void ClearDoorway()
        {
            if (!name.StartsWith("Interior_posada")) return;
            var exit = transform.Find("Exit");
            if (exit == null) return;
            Vector2 door = exit.position;
            foreach (Transform t in transform)
            {
                if (t.name != "table_round" && t.name != "chair") continue;
                Vector2 d = (Vector2)t.position - door;
                if (Mathf.Abs(d.x) < 2f && d.y > 0f && d.y < 1.6f) t.position += new Vector3(3.3f, 0.5f, 0f);
            }
        }

        /// <summary>Safety net (2026-12-05): if the hero is ever outside the room he is in (the doorway, a gap in a wall), he
        /// is taken out of the house properly instead of wandering in the void around it.</summary>
        void Update()
        {
            if (Current != this || GameManager.Transitioning || Time.time - EnteredAt < 0.8f) return;
            var p = PlayerController.Current;
            if (p == null || p.health.IsDead) return;
            var r = new Rect(bounds.xMin - 0.25f, bounds.yMin - 0.25f, bounds.width + 0.5f, bounds.height + 0.5f);
            if (!r.Contains(p.transform.position)) GameManager.ExitInterior();
        }

        public static Interior At(Vector2 pos)
        {
            foreach (var i in All) if (i.bounds.Contains(pos)) return i;
            return null;
        }
    }
}
