using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Fishing (v2.0): use the rod facing water. The float lands; when it sinks (a splash and "¡PICA!") press E or
    /// attack at once. What bites depends on the land and on the hour. Moving, or a blow, pulls the line in.</summary>
    public class Fishing : MonoBehaviour
    {
        public static bool Active { get; private set; }
        /// <summary>Tests: the next bite comes at once.</summary>
        public static float BiteDelay = -1f;

        public static bool TryStart(PlayerController p)
        {
            if (Active) return false;
            Vector2 f = p.facing.sqrMagnitude > 0.01f ? p.facing.normalized : Vector2.down;
            for (float d = 1f; d <= 3.6f; d += 0.4f)
            {
                Vector2 at = (Vector2)p.transform.position + f * d;
                if (!Water(at)) continue;
                new GameObject("Fishing").AddComponent<Fishing>().Begin(p, at + f * 0.5f);
                return true;
            }
            UIRoot.Toast("PONTE FRENTE AL AGUA PARA PESCAR", 1.8f); Sfx.Play("error", 0.6f);
            return false;
        }

        public static bool Water(Vector2 at)
        {
            var wi = WorldInfo.Current; if (wi == null || wi.terrainRows == null || Interior.Current != null) return false;
            int x = Mathf.FloorToInt(at.x), r = wi.height - 1 - Mathf.FloorToInt(at.y);
            return wi.Cell(x, r) is char t && t != '\0' && "wOs".IndexOf(t) >= 0;
        }

        void Begin(PlayerController p, Vector2 at) { Active = true; StartCoroutine(Run(p, at)); }
        void OnDestroy() { Active = false; }

        IEnumerator Run(PlayerController p, Vector2 at)
        {
            var bob = new GameObject("float").AddComponent<SpriteRenderer>();
            bob.transform.SetParent(transform, false); bob.transform.position = at; bob.sprite = HomeArt.One("corcho"); bob.sortingOrder = 40;
            var line = gameObject.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default")); line.startWidth = line.endWidth = 0.04f; line.positionCount = 9; line.sortingOrder = 41;
            line.startColor = line.endColor = new Color(0.95f, 0.95f, 1f, 0.75f);
            Sfx.Play("swing_light", 0.6f); Fx.Spawn(FxKind.Splash, at); Sfx.Play("splash", 0.5f);
            Vector2 stand = p.transform.position; int hp = p.health.hp;
            float bite = Time.time + (BiteDelay >= 0 ? BiteDelay : Random.Range(2.2f, 6.5f) * WorldEvents.FishMul), t0 = Time.time;
            bool biting = false;
            while (true)
            {
                if (p == null || p.health.IsDead || p.health.hp < hp || Vector2.Distance(p.transform.position, stand) > 0.35f) { UIRoot.Toast("RECOGES EL SEDAL", 1.1f); break; }
                if (!biting && Time.time >= bite)
                {
                    biting = true; t0 = Time.time;
                    UIRoot.Popup(at + Vector2.up * 0.8f, "¡PICA!", new Color(1f, 0.9f, 0.4f)); Fx.Spawn(FxKind.Splash, at); Sfx.Play("splash", 0.9f);
                }
                bob.transform.position = at + Vector2.up * (biting ? -0.12f + Mathf.Sin(Time.time * 30f) * 0.06f : Mathf.Sin(Time.time * 2.4f) * 0.04f);
                Vector2 tip = (Vector2)p.transform.position + new Vector2(Mathf.Sign(p.facing.x == 0 ? 1 : p.facing.x) * 0.4f, 1.1f);
                for (int i = 0; i < 9; i++) { float k = i / 8f; line.SetPosition(i, Vector2.Lerp(tip, bob.transform.position, k) + Vector2.down * Mathf.Sin(k * Mathf.PI) * (biting ? 0.05f : 0.35f)); }
                if (GameInput.Interact || GameInput.Attack)
                {
                    if (biting) Catch(p, at); else if (Time.time - t0 > 0.4f) { UIRoot.Toast("DEMASIADO PRONTO", 1.2f); Sfx.Play("cancel", 0.6f); }
                    if (biting || Time.time - t0 > 0.4f) break;
                }
                if (biting && Time.time - t0 > 1.1f) { UIRoot.Toast("SE HA ESCAPADO", 1.4f); Sfx.Play("cancel", 0.6f); break; }
                yield return null;
            }
            Destroy(gameObject);
        }

        static void Catch(PlayerController p, Vector2 at)
        {
            var wi = WorldInfo.Current; var s = GameManager.State;
            string id = Homestead.FishFor(wi != null ? wi.RegionAt(p.transform.position) : 'a', DayNight.IsNight, new System.Random(Random.Range(0, 1 << 30)));
            s.fishCaught++; Album.Note("pez", id);
            Fx.Spawn(FxKind.Splash, at); Sfx.Play("wade", 0.8f);
            Pickup.GrantOrDrop(id, 1, p.transform.position);
            s.AddXpSafe(4 + (id == "pez_dorado" ? 30 : 0));
        }
    }
}
