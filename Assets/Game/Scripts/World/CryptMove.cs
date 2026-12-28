using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>La Cripta del Espectro Fatuo, hidden away (2026-12-07): it stood by the road right between the Fortress of
    /// Valgrimm and the Citadel, two kingdoms. At load its gate, its sign and its door move to the far north-east corner of
    /// Valgrimm: a pine grove on the shore, behind a rocky outcrop, far from every town and road. The trees where the castle
    /// now stands are cleared, and a pack of the crypt's servants keeps watch around it.</summary>
    public class CryptMove : MonoBehaviour
    {
        static readonly Vector2 OldFoot = new Vector2(125.5f, 386f);        // COBJ entrance 125 94 (World2.txt)
        static readonly Vector2 NewFoot = new Vector2(390.5f, 447f);        // cell (390, row 33): the north-east grove
        const string Gate = "Castle_e:IN";

        static readonly (string type, Vector2 off)[] Guards =
        {
            ("SkeletonWarrior", new Vector2(-2.5f, -4f)), ("SkeletonWarrior", new Vector2(2.5f, -4.5f)),
            ("Reaper", new Vector2(0f, -7f)), ("LichFrost", new Vector2(-5f, -8f)),
            ("Werewolf", new Vector2(-7f, -3f)), ("OrcFrost", new Vector2(-6f, -11f)),
            ("WolfWarrior", new Vector2(-9f, -7f)), ("SkeletonWarrior", new Vector2(2f, -10f)),
        };

        public static void Schedule()
        {
            if (FindAnyObjectByType<CryptMove>() != null) return;
            new GameObject("CryptMove").AddComponent<CryptMove>();
        }

        void Start()
        {
            var wi = WorldInfo.Current;
            if (wi != null) Run(wi);
            Destroy(gameObject);
        }

        static void Run(WorldInfo wi)
        {
            Vector2 delta = NewFoot - OldFoot;
            var castle = FindByName("CastleGate_e");
            if (castle == null) { Debug.LogWarning("CryptMove: no CastleGate_e"); return; }
            if (((Vector2)castle.position - OldFoot).sqrMagnitude > 4f) return;        // already elsewhere (a rebuilt world)

            // the trees and rocks where the crypt will stand (its walls are ~16 cells wide, ~14 tall)
            var clear = new Rect(NewFoot.x - 9f, NewFoot.y - 1.5f, 18f, 15f);
            int cleared = 0;
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null) continue;
                var t = sr.transform;
                if (!clear.Contains((Vector2)t.position) || !UnderDecor(t)) continue;
                Destroy(t.gameObject); cleared++;
            }

            // the old sign by the road goes with it
            foreach (var s in FindObjectsByType<Sign>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s != null && s.transform != castle && !s.transform.IsChildOf(castle) && s.text != null && s.text.Contains("FATUO")
                    && ((Vector2)s.transform.position - OldFoot).sqrMagnitude < 8f * 8f)
                    s.transform.position += (Vector3)delta;

            castle.position += (Vector3)delta;
            var g = MapGate.Find(Gate);
            if (g != null) { g.transform.position += (Vector3)delta; g.arrival += delta; }

            // its servants keep watch around the door
            int n = 0;
            var a = GameAssets.I;
            foreach (var (type, off) in Guards)
            {
                var prefab = a != null ? a.EnemyPrefab(type) : null;
                if (prefab == null) continue;
                Vector2 at = NewFoot + off;
                if (!wi.Walkable(at)) continue;
                Instantiate(prefab, at, Quaternion.identity);
                n++;
            }
            Debug.Log($"CryptMove: crypt moved to {NewFoot}, {cleared} decor cleared, {n} guards");
        }

        static Transform FindByName(string name)
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) return t;
            return null;
        }

        static bool UnderDecor(Transform t)
        {
            for (var p = t; p != null; p = p.parent) if (p.name == "Decor") return true;
            return false;
        }
    }
}
