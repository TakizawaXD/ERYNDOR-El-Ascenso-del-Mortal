using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The portcullis of an ambush room: hidden in the vault while the room sleeps, it drops when the trap springs.</summary>
    public class AmbushBars : MonoBehaviour
    {
        public Sprite[] frames;                            // closed .. raised
        SpriteRenderer _sr; Collider2D _col;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>(); _col = GetComponent<Collider2D>();
            if (_sr) _sr.enabled = false;
            if (_col) _col.enabled = false;
        }

        public void Close() { if (_col) _col.enabled = true; if (_sr) _sr.enabled = true; StopAllCoroutines(); StartCoroutine(Run(false)); }
        public void Open() { StopAllCoroutines(); StartCoroutine(Run(true)); }

        IEnumerator Run(bool open)
        {
            if (frames == null || frames.Length == 0) { Done(open); yield break; }
            for (int k = 0; k < frames.Length; k++)
            {
                _sr.sprite = frames[open ? k : frames.Length - 1 - k];
                yield return new WaitForSeconds(0.06f);
            }
            Done(open);
        }

        void Done(bool open)
        {
            if (_col) _col.enabled = !open;
            if (_sr) _sr.enabled = !open;
        }
    }
}
