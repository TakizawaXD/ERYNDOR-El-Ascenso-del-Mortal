using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The fights of the six lords of the Void (2026-12-25; bodies: Tools/CharAnim/vacio.py, effects: Resources/VoidFx). They never say what comes:
    /// the ground shows where. Each one has an idea of his own:
    ///   arbol        his roots chase you and close around you; at the end the canopy falls everywhere but beside his trunk
    ///   eco          she strikes where you were: your last steps, in the same order; later four of her sing at once
    ///   sepulturero  he digs your grave under you, drops dead worlds and pulls you to him before the blow
    ///   carcelero    bars that cross the room, chains, a cell with one way out and the sentence that turns
    ///   leviatan     he dives and comes out under you; tides with one gap; a whirlpool
    ///   nadie        a bit of every one of them, and what only he can do: he erases half of the room, then the other half</summary>
    public partial class BossBrain
    {
        const string V = "VoidFx/"; readonly Queue<Vector2> _steps = new Queue<Vector2>(); float _stepAt;
        public bool Void => _kind == "vacio";
        /// <summary>The names of the moves of a lord, for the tests and the captures.</summary>
        public static string[] VoidMovesOf(string look) => look == "arbol" ? new[] { "roots", "grove", "fruit", "canopy" } : look == "eco" ? new[] { "steps", "chorus", "mirror", "choir" } : look == "sepulturero" ? new[] { "graves", "worlds", "pullslam", "furrow" }
            : look == "carcelero" ? new[] { "bars", "chains", "cell", "sentence" } : look == "leviatan" ? new[] { "dive", "tide", "spit", "whirlpool" } : new[] { "erase", "spiral", "steps", "sentence", "worlds", "nothing" };

        void VoidMoves(PlayerController p, List<System.Func<IEnumerator>> m)
        {
            var l = VoidMovesOf(_look); int n = _look == "nadie" ? 2 + Phase + (Phase == 3 ? 1 : 0) : 1 + Phase; for (int i = 0; i < Mathf.Min(n, l.Length); i++) { string k = l[i]; m.Add(() => VoidMove(k, p)); } if (Phase >= 2) m.Add(() => Summon(2));
        }
        IEnumerator VoidMove(string k, PlayerController p) => k == "roots" ? Roots(p) : k == "grove" ? Grove(p) : k == "fruit" ? Fruit(p) : k == "canopy" ? Canopy(p) : k == "steps" ? Steps(p) : k == "chorus" ? Chorus(p) : k == "mirror" ? Mirror(p) : k == "choir" ? Choir(p)
            : k == "graves" ? Graves(p) : k == "worlds" ? Worlds(p) : k == "pullslam" ? PullSlam(p) : k == "furrow" ? Furrow(p) : k == "bars" ? Bars(p) : k == "chains" ? Chains(p) : k == "cell" ? CellOf(p) : k == "sentence" ? Sentence(p)
            : k == "dive" ? Dive(p) : k == "tide" ? Tide(p) : k == "spit" ? Spit(p) : k == "whirlpool" ? Whirlpool(p) : k == "erase" ? Erase(p) : k == "spiral" ? DarkSpiral(p) : k == "nothing" ? Nothing(p) : null;

        /// <summary>She remembers where you have been.</summary>
        void VoidRemember() { if (!Void || Time.time < _stepAt) return; _stepAt = Time.time + 0.22f; var p = PlayerController.Current; if (p == null) return; _steps.Enqueue(Feet(p)); while (_steps.Count > 14) _steps.Dequeue(); }

        void VMark(Vector2 at, float r, float delay, int dmg, string fx, float scale = 1f) { if (!VoidDimension.NoFloor(at) || !VoidDimension.Contains(at)) SkillMark.Spawn(at, r, delay, Dmg(dmg), _e, fx == "" ? "" : V + fx, fxColor, Color.white, Element.None, scale).transform.SetParent(Groot, true); }
        GameObject VPut(string fx, Vector2 at, float scale, float fps, int order, bool loop) { var go = PackFx.Play(V + fx, at, Color.white, scale, fps, order); if (go == null) return null; go.transform.SetParent(Groot, true); if (loop) { var an = go.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; } return go; }
        void VShot(Vector2 from, Vector2 dir, float speed, float scale = 1f)
        {
            var s = Projectile.Fire(GameAssets.I.fireballPrefab, from, dir, speed, Dmg(2), _e.health.team, transform); if (s == null) return; s.element = Element.None; s.life = 3.4f; s.impactFx = FxKind.Hit; s.transform.SetParent(Groot, true); var f = PackFx.Frames(V + "esfera"); var sr = s.GetComponentInChildren<SpriteRenderer>(); if (sr == null || f.Length == 0) return;
            sr.sprite = f[0]; sr.color = Color.Lerp(Color.white, fxColor, 0.4f); var an = sr.GetComponent<SpriteAnim>(); if (an == null) an = sr.gameObject.AddComponent<SpriteAnim>(); an.frames = f; an.fps = 12f; an.loop = true; an.destroyAtEnd = false; s.transform.localScale *= scale; s.gameObject.AddComponent<MoteTrail>().color = fxColor;
        }
        void Act(string move, float hold, PlayerController p, string anim = "CastSpell") { Say("", move, hold, p); _e.PlayAnim(anim); }
        bool Gone(PlayerController p) => p == null || p.health.IsDead || _e.health.IsDead;

        IEnumerator VoidRage(int to)
        {
            Phase = to; _e.Hold(2.2f); _e.PlayAnim("CastSpell"); Sfx.Play("boss_phase"); Sfx.Play("void_boss"); CameraFollow.Shake(0.8f, 0.2f); BossHud.Phase(to);
            UIRoot.Toast(_look == "arbol" ? (to == 2 ? "LAS HOJAS EMPIEZAN A SUSURRAR TU NOMBRE" : "ENCUENTRA LA HOJA EN BLANCO") : _look == "eco" ? (to == 2 ? "«...Y AHORA LO HAGO YO»" : "«YO LLEGUÉ PRIMERO. TÚ ERES EL ECO»") : _look == "sepulturero" ? (to == 2 ? "SE QUITA EL SOMBRERO. ES UNA CORTESÍA" : "LA FOSA YA TIENE TU NOMBRE") : _look == "carcelero" ? (to == 2 ? "LOS BARROTES TE RECONOCEN" : "SENTENCIA: SIEMPRE") : _look == "leviatan" ? (to == 2 ? "LA MAREA SUBE" : "EL MAR ENTERO SE DA LA VUELTA") : to == 2 ? "NADIE ESTÁ ENFADADO" : "NADIE TIENE MIEDO", 2.6f);
            for (int ring = 1; ring <= to; ring++) { int n = 8 + ring * 4; for (int i = 0; i < n; i++) VMark((Vector2)transform.position + Rot(Vector2.right, i * 360f / n) * (1.6f + ring * 1.5f), 0.7f, 0.6f + ring * 0.25f, 2, "columna_vacio", 0.8f); } yield return new WaitForSeconds(1.8f);
        }

        // ------------------------------------------------------------ the tree
        IEnumerator Roots(PlayerController p)
        {
            Act("roots", 1.8f, p, "HeavyAttack"); yield return new WaitForSeconds(0.45f); CameraFollow.Shake(0.4f, 0.1f); Sfx.Play("quake", 0.7f);
            for (int l = 0; l < Phase + 1 && !Gone(p); l++) { Vector2 at = transform.position, aim = Rot(To(p), (l - Phase * 0.5f) * 26f); for (int i = 0; i < 11; i++) { at += aim; aim = Vector3.RotateTowards(aim, (Feet(p) - at).normalized, 0.24f, 0f); VMark(at, 0.68f, 0.4f + i * 0.09f, 2, "puas_vacio", 0.85f); } yield return new WaitForSeconds(0.28f); } yield return new WaitForSeconds(0.7f);
        }
        IEnumerator Grove(PlayerController p)
        {
            Act("grove", 2.4f, p); yield return new WaitForSeconds(0.4f); for (int k = 0; k < Phase && !Gone(p); k++) { Vector2 c = Feet(p); float open = Random.Range(0f, 360f); for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 12; i++) { float a = open + 45f + i * 25f; VMark(c + Rot(Vector2.right, a) * (2.9f - ring * 1.2f), 0.72f, 0.75f + ring * 0.4f, 2, "puas_vacio", 0.9f); } VMark(c, 0.95f, 1.5f, 3, "puas_vacio", 1.4f); yield return new WaitForSeconds(1.5f); }
        }
        IEnumerator Fruit(PlayerController p)
        {
            Act("fruit", 1.6f, p); for (int i = 0; i < 6 + Phase * 3 && !Gone(p); i++) { _e.Hold(0.3f); VMark(i % 3 == 0 ? Lead(p, 0.6f) : Feet(p) + Random.insideUnitCircle * 4.6f, 1f, 1f, 2, "estallido", 1f); yield return new WaitForSeconds(0.17f); } yield return Kneel(1.6f, "");
        }
        /// <summary>The whole canopy comes down. Only the trunk shelters.</summary>
        IEnumerator Canopy(PlayerController p)
        {
            Act("canopy", 4.4f, p); Sfx.Play("void_omen"); Vector2 c = transform.position; var safe = new GameObject("Safe"); safe.transform.SetParent(Groot, true); safe.transform.position = c; LightGlow.Attach(safe.transform, Vector2.zero, 3f, new Color(0.85f, 0.95f, 1f), 1f, true); LightGlow.Attach(safe.transform, Vector2.zero, 2f, new Color(0.85f, 0.95f, 1f), 1f, true); Motes.Ring(c, Color.white, 40, 2f); yield return new WaitForSeconds(0.5f);      // light is shelter here: beside the trunk nothing falls
            for (float r = 9.6f; r > 2.6f; r -= 1.35f) { int n = Mathf.RoundToInt(r * 4.4f); for (int i = 0; i < n; i++) VMark(c + Rot(Vector2.right, i * 360f / n) * r, 0.85f, 1.7f, 3, i % 2 == 0 ? "columna_vacio" : "", 0.8f); yield return null; }
            yield return new WaitForSeconds(2f); if (safe) Destroy(safe); CameraFollow.Shake(0.8f, 0.2f); yield return Kneel(3f, "");
        }

        // ------------------------------------------------------------ the echo
        IEnumerator Steps(PlayerController p)
        {
            Act("steps", 2.2f, p); Sfx.Play("void_whisper", 0.8f); yield return new WaitForSeconds(0.35f); var l = _steps.ToArray(); for (int i = 0; i < l.Length && !Gone(p); i++) { VMark(l[i], 0.8f, 0.55f, 2, "estallido", 0.8f); yield return new WaitForSeconds(0.09f); }
            if (Phase >= 2) { yield return new WaitForSeconds(0.25f); l = _steps.ToArray(); for (int i = l.Length - 1; i >= 0 && !Gone(p); i--) { VMark(l[i], 0.8f, 0.5f, 2, "estallido", 0.8f); yield return new WaitForSeconds(0.07f); } } yield return Kneel(1.4f, "");
        }
        IEnumerator Chorus(PlayerController p)
        {
            Act("chorus", 1.2f + Phase * 0.7f, p); for (int k = 0; k < Phase + 1 && !Gone(p); k++) { BossWave.Spawn(transform.position, fxColor, 6.2f, 10f, Dmg(2), transform); Sfx.Play("void_shard", 0.7f); yield return new WaitForSeconds(0.75f); }
        }
        IEnumerator Mirror(PlayerController p)
        {
            Act("mirror", 1f, p); for (int k = 0; k < Phase && !Gone(p); k++)
            {
                Vector2 me = transform.position, to = Feet(p) * 2f - me; if (!Room(to) || (to - Feet(p)).sqrMagnitude < 6f) to = Feet(p) + To(p) * 3.4f; if (!Room(to)) to = me; Motes.Burst(_e.Body, fxColor, 24, 4f); VPut("estallido", me + Vector2.up, 1f, 14f, 90, false); _e.PlaceAt(to); VPut("estallido", to + Vector2.up, 1f, 14f, 90, false); Sfx.Play("void_rift", 0.6f);
                yield return new WaitForSeconds(0.45f); if (Gone(p)) yield break; Vector2 aim = To(p); _e.Face(aim); _e.PlayAnim("Attack"); for (int i = -2; i <= 2; i++) VShot(_e.Body + aim, Rot(aim, i * 17f), 6.6f); yield return new WaitForSeconds(0.6f);
            }
        }
        /// <summary>Four of her around you, all of them sing; only one bleeds.</summary>
        IEnumerator Choir(PlayerController p)
        {
            Act("choir", 4.2f, p); Vector2 c = Feet(p); int real = Random.Range(0, 4); var fake = new List<SpriteRenderer>(); var mine = _art ? _art.GetComponent<SpriteRenderer>() : null;
            for (int i = 0; i < 4; i++) { Vector2 at = c + Rot(new Vector2(4.4f, 0), 45 + i * 90); if (i == real) { if (Room(at)) _e.PlaceAt(at); continue; } if (mine == null || VoidDimension.NoFloor(at)) continue; var g = new GameObject("Choir").AddComponent<SpriteRenderer>(); g.transform.SetParent(Groot, true); g.transform.position = at; g.transform.localScale = transform.lossyScale; g.sprite = mine.sprite; g.spriteSortPoint = SpriteSortPoint.Pivot; g.sharedMaterial = mine.sharedMaterial; g.color = new Color(0.8f, 0.9f, 1f, 0.75f); fake.Add(g); } Sfx.Play("void_whisper"); yield return new WaitForSeconds(0.7f);
            for (int k = 0; k < 4 && !Gone(p); k++) { _e.Hold(0.8f); VShot(_e.Body, To(p), 6.4f); foreach (var g in fake) if (g) { Vector2 at = (Vector2)g.transform.position + Vector2.up; VShot(at, (Feet(p) - at).normalized, 6.4f, 0.9f); g.sprite = mine.sprite; } yield return new WaitForSeconds(0.75f); }
            foreach (var g in fake) if (g) { Motes.Burst((Vector2)g.transform.position + Vector2.up, fxColor, 20, 4f); Destroy(g.gameObject); } yield return Kneel(2.6f, "");
        }

        // ------------------------------------------------------------ the gravedigger
        IEnumerator Graves(PlayerController p)
        {
            Act("graves", 1.6f, p, "HeavyAttack"); yield return new WaitForSeconds(0.35f); for (int k = 0; k < 3 + Phase * 2 && !Gone(p); k++) { _e.Hold(0.3f); Vector2 c = k % 2 == 0 ? Feet(p) : Lead(p, 0.7f); for (int i = -1; i <= 1; i++) VMark(c + Vector2.up * i * 0.95f, 0.72f, 0.85f, 2, i == 0 ? "puas_vacio" : "", 1f); Sfx.PlayAt("dig", c, 0.6f); yield return new WaitForSeconds(0.34f); }
        }
        IEnumerator Worlds(PlayerController p)
        {
            Act("worlds", 2f, p); for (int i = 0; i < 4 + Phase * 2 && !Gone(p); i++) { _e.Hold(0.4f); StartCoroutine(WorldFall(i % 2 == 0 ? Lead(p, 0.8f) : Feet(p) + Random.insideUnitCircle * 5f)); yield return new WaitForSeconds(0.3f); } yield return new WaitForSeconds(0.9f);
        }
        IEnumerator WorldFall(Vector2 at)
        {
            VMark(at, 1.45f, 1.25f, 3, "estallido", 1.5f); var g = VPut("gota_meteoro", at + Vector2.up * 11f, 1.5f, 10f, 120, true); for (float t = 0; t < 1.25f && g; t += Time.deltaTime) { float k = t / 1.25f; g.transform.position = at + Vector2.up * 11f * (1f - k * k); yield return null; } if (g) Destroy(g); CameraFollow.Shake(0.25f, 0.1f);
        }
        IEnumerator PullSlam(PlayerController p)
        {
            Act("pullslam", 2.4f, p); Sfx.Play("void_hum"); for (float t = 0; t < 1.5f && !Gone(p); t += 0.15f) { VoidDimension.Pull(-To(p) * (2.4f + Phase * 0.3f), 0.2f); Motes.Gather(_e.Body, fxColor, 8, 5f, 0.5f); yield return new WaitForSeconds(0.15f); } if (Gone(p)) yield break;
            VMark(transform.position, 3.1f, 0.65f, 4, "estallido", 2.2f); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.7f); CameraFollow.Shake(0.6f, 0.25f); Sfx.Play("hammer_slam"); yield return Kneel(2.2f, "");
        }
        IEnumerator Furrow(PlayerController p)
        {
            Act("furrow", 2.6f, p, "HeavyAttack"); yield return new WaitForSeconds(0.3f); for (int k = 0; k < 3 && !Gone(p); k++) { Vector2 aim = To(p), n = new Vector2(-aim.y, aim.x); for (int l = -2; l <= 2; l++) for (int i = 1; i < 11; i++) VMark((Vector2)transform.position + aim * i * 1.05f + n * l * 2.1f, 0.66f, 0.7f + i * 0.05f, 2, i % 2 == 0 ? "puas_vacio" : "", 0.8f); yield return new WaitForSeconds(0.85f); }
        }

        // ------------------------------------------------------------ the jailer
        IEnumerator Bars(PlayerController p)
        {
            Act("bars", 1.4f + Phase * 0.8f, p); for (int k = 0; k < Phase + 1 && !Gone(p); k++) { bool up = k % 2 == 0; Vector2 c = Feet(p); float off = Random.Range(-0.7f, 0.7f); for (int l = -3; l <= 3; l++) for (int i = -6; i <= 6; i++) { var d = new Vector2(l * 2.5f + off, i * 1.05f); VMark(c + (up ? d : new Vector2(d.y, d.x)), 0.62f, 0.95f, 2, i % 2 == 0 ? "columna_vacio" : "", 0.7f); } Sfx.Play("chain", 0.6f); yield return new WaitForSeconds(1.05f); }
        }
        IEnumerator Chains(PlayerController p)
        {
            Act("chains", 1.8f, p, "Attack"); for (int k = 0; k < 2 + Phase && !Gone(p); k++) { Vector2 a = _e.Body, aim = (Lead(p, 0.25f) - a).normalized; _e.Face(aim); for (int i = 1; i < 12; i++) VMark(a + aim * i, 0.58f, 0.42f + i * 0.02f, 2, i % 3 == 0 ? "estallido" : "", 0.55f); Sfx.Play("chain", 0.7f); yield return new WaitForSeconds(0.42f); } yield return Kneel(1.5f, "");
        }
        IEnumerator CellOf(PlayerController p)
        {
            Act("cell", 2.6f, p); Vector2 c = Feet(p); float door = Random.Range(0, 4) * 90f; Sfx.Play("void_omen", 0.8f); for (int ring = 0; ring < 4 && !Gone(p); ring++) { float r = 3.8f - ring * 1.05f; int n = 20 - ring * 4; for (int i = 0; i < n; i++) { float a = i * 360f / n; if (Mathf.Abs(Mathf.DeltaAngle(a, door)) < 34f) continue; VMark(c + Rot(Vector2.right, a) * r, 0.66f, 0.9f, 3, i % 2 == 0 ? "columna_vacio" : "", 0.7f); } yield return new WaitForSeconds(0.48f); } yield return new WaitForSeconds(0.6f);
        }
        /// <summary>A cross that turns around him: walk with it.</summary>
        IEnumerator Sentence(PlayerController p)
        {
            Act("sentence", 5.4f, p); Vector2 c = transform.position; float a = Random.Range(0f, 90f), dir = Random.value < 0.5f ? 1f : -1f; for (int k = 0; k < 20 && !Gone(p); k++) { _e.Hold(0.5f); for (int arm = 0; arm < 4; arm++) for (int i = 1; i < 10; i++) VMark(c + Rot(Vector2.right, a + arm * 90f) * (0.6f + i * 1.05f), 0.55f, 0.55f, 2, i % 3 == 1 ? "columna_vacio" : "", 0.6f); a += dir * 11f; yield return new WaitForSeconds(0.24f); } yield return Kneel(2.8f, "");
        }

        // ------------------------------------------------------------ the leviathan
        IEnumerator Dive(PlayerController p)
        {
            Act("dive", 1.5f * (Phase + 1) + 1f, p); yield return new WaitForSeconds(0.35f); var c = GetComponent<Collider2D>(); var sr = _art ? _art.GetComponent<SpriteRenderer>() : null; _e.health.SetInvulnerable(true); if (c) c.enabled = false; Vector2 home = transform.position;
            for (int k = 0; k <= Phase && !Gone(p); k++)
            {
                Sfx.Play("sea_splash"); Motes.Burst(transform.position, fxColor, 30, 4f); if (sr) sr.enabled = false; for (float t = 0; t < 0.7f; t += 0.1f) { _e.Hold(0.4f); if (p != null) Motes.One(Vector2.Lerp(transform.position, Feet(p), t / 0.7f) + Random.insideUnitCircle * 0.5f, Vector2.up, fxColor, 0.6f, 2f); yield return new WaitForSeconds(0.1f); } if (Gone(p)) break;
                Vector2 at = Feet(p); if (!Room(at)) at = home; VMark(at, 2.1f, 0.7f, 3, "estallido", 1.9f); yield return new WaitForSeconds(0.7f); _e.PlaceAt(at); if (sr) sr.enabled = true; _e.PlayAnim("HeavyAttack"); CameraFollow.Shake(0.5f, 0.2f); Sfx.Play("void_bolt"); for (int i = 0; i < 6 + Phase * 2; i++) VShot(at + Vector2.up, Rot(Vector2.right, i * 360f / (6 + Phase * 2)), 5.6f, 0.9f); yield return new WaitForSeconds(0.55f);
            }
            if (sr) sr.enabled = true; if (c && !_e.health.IsDead) c.enabled = true; _e.health.SetInvulnerable(false); yield return Kneel(2.4f, "");
        }
        IEnumerator Tide(PlayerController p)
        {
            Act("tide", 3f, p); Sfx.Play("sea_wave"); for (int k = 0; k < Phase && !Gone(p); k++) { Vector2 c = Feet(p); float gap = Random.Range(-3f, 3f), dir = k % 2 == 0 ? 1f : -1f; for (int row = -6; row <= 6; row++) { for (int i = -6; i <= 6; i++) { float x = i * 1.3f; if (Mathf.Abs(x - gap) < 1.6f) continue; VMark(c + (k == 1 ? new Vector2(row * dir * 1.2f, x) : new Vector2(x, row * dir * 1.2f)), 0.74f, 0.9f, 2, i % 2 == 0 ? "estallido" : "", 0.7f); } yield return new WaitForSeconds(0.17f); } }
        }
        IEnumerator Spit(PlayerController p)
        {
            Act("spit", 1.6f, p, "Attack"); for (int k = 0; k < Phase + 1 && !Gone(p); k++) { Vector2 aim = To(p); int n = 2 + Phase; for (int i = -n; i <= n; i++) VShot(_e.Body + aim * 1.4f, Rot(aim, i * 12f + (k % 2) * 6f), 6.2f, 1.1f); Sfx.Play("spit", 0.8f); yield return new WaitForSeconds(0.5f); }
        }
        IEnumerator Whirlpool(PlayerController p)
        {
            Act("whirlpool", 4.6f, p); Sfx.Play("void_hum"); Vector2 c = transform.position; for (int k = 0; k < 18 && !Gone(p); k++) { _e.Hold(0.5f); var d = (c - Feet(p)); VoidDimension.Pull(d.normalized * 2.2f + new Vector2(-d.y, d.x).normalized * 1.3f, 0.3f); for (int i = 0; i < 4; i++) VMark(c + Rot(Vector2.right, k * 24f + i * 90f) * (2f + (k % 5) * 1.5f), 0.8f, 0.7f, 2, "columna_vacio", 0.75f); yield return new WaitForSeconds(0.24f); } yield return Kneel(2.8f, "");
        }

        // ------------------------------------------------------------ nobody
        /// <summary>He erases one half of the room, then the other.</summary>
        IEnumerator Erase(PlayerController p)
        {
            Act("erase", 1.6f * (Phase + 1), p); Vector2 c = transform.position; float side = Random.value < 0.5f ? 1f : -1f; for (int k = 0; k <= Phase && !Gone(p); k++) { bool wide = k % 2 == 0; Sfx.Play("void_omen", 0.7f); for (float x = 0.9f; x < 10f; x += 1.5f) for (float y = -8f; y <= 8f; y += 1.5f) VMark(c + (wide ? new Vector2(x * side, y) : new Vector2(y, x * side)), 0.95f, 1.15f, 3, Mathf.RoundToInt(x + y) % 3 == 0 ? "columna_vacio" : "", 0.9f); if (k % 2 == 1) side = -side; yield return new WaitForSeconds(1.35f); } yield return Kneel(1.6f, "");
        }
        IEnumerator DarkSpiral(PlayerController p)
        {
            Act("spiral", 3f, p); float a = 0f; int arms = 2 + Phase; for (int k = 0; k < 16 && !Gone(p); k++) { _e.Hold(0.4f); for (int i = 0; i < arms; i++) VShot(_e.Body, Rot(Vector2.right, a + i * 360f / arms), 5.2f, 0.9f); a += 15f; Sfx.PlayAt("void_shard", transform.position, 0.3f); yield return new WaitForSeconds(0.17f); }
        }
        /// <summary>His last word: everything at once, and then he has nothing left.</summary>
        IEnumerator Nothing(PlayerController p)
        {
            Act("nothing", 7f, p); Sfx.Play("void_boss"); CameraFollow.Shake(1.4f, 0.14f); Vector2 c = transform.position; yield return new WaitForSeconds(0.6f);
            for (int k = 0; k < 5 && !Gone(p); k++) { _e.Hold(1.4f); bool even = k % 2 == 0; for (int ring = 0; ring < 6; ring++) { if ((ring % 2 == 0) != even) continue; float r = 1.6f + ring * 1.5f; int n = Mathf.RoundToInt(r * 4.6f); for (int i = 0; i < n; i++) VMark(c + Rot(Vector2.right, i * 360f / n) * r, 0.8f, 1.05f, 3, i % 3 == 0 ? "columna_vacio" : "", 0.85f); } StartCoroutine(WorldFall(Lead(p, 0.8f))); yield return new WaitForSeconds(1.15f); } yield return Kneel(4f, "");
        }
    }
}
