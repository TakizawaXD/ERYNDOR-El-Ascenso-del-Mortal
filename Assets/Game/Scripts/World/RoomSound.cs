using UnityEngine;

namespace WoodsGame
{
    /// <summary>The life of a room: the fire crackles, the cauldron bubbles, the smith's hammer rings, heard only inside
    /// that house (2026-12-07).</summary>
    public class RoomSound : MonoBehaviour
    {
        public string sound = "crackle";
        public float every = 2.5f, volume = 0.5f;
        Interior _room;
        float _next;

        void Start() { _room = GetComponentInParent<Interior>(); _next = Time.time + Random.Range(0f, every); }

        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + every * Random.Range(0.75f, 1.3f);
            if (_room == null || Interior.Current != _room) return;
            Sfx.PlayAt(sound, transform.position, volume);
        }
    }
}
