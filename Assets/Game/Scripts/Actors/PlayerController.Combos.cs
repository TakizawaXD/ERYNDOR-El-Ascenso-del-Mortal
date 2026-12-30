using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The button combos (ComboDB): which keys lead to which finisher and what the finisher does.
    /// The swings before it are the ordinary ones of the weapon in hand (AttackChain, HeavyOrCharged, Riposte, Roll).</summary>
    public partial class PlayerController
    {
        ComboPose _pose; string _poseFor;
        bool _heavyQueued, _finishing, _leaping;
        int _graceStep, _dance;                                    // the step the chain stopped at; 1 = rolled in the middle of J J, 2 = one blow after it
        float _graceUntil, _rollUntil, _followUntil, _quakeUntil, _punishUntil, _danceUntil, _parryLock;
        string _buffer = ""; float _bufferUntil;                          // a key pressed while rolling or parrying, played as soon as he can

        // long combos: the finishers done without a pause, and the one they are completing with this blow
        readonly System.Collections.Generic.List<string> _links = new System.Collections.Generic.List<string>(); float _linkUntil; LongCombo _finale;
        /// <summary>The last long combo completed, and how many (tests).</summary>
        public string LastLong { get; private set; } = "";
        public int LongDone { get; private set; }

        /// <summary>One more finisher: does it carry on one of his class's long combos, or begin one?</summary>
        void Link(ComboDef c)
        {
            if (Time.time > _linkUntil) _links.Clear(); _links.Add(c.id); _finale = null; var mine = ComboDB.LongOf(S.classId);
            while (_links.Count > 0 && !Begins(mine)) _links.RemoveAt(0);                       // what came before was no part of it: what is left may be
            foreach (var l in mine) if (l.parts.Length == _links.Count) _finale = l;
            if (_finale != null) _links.Clear();
        }
        bool Begins(LongCombo[] mine) { foreach (var l in mine) { if (l.parts.Length < _links.Count) continue; bool ok = true; for (int i = 0; i < _links.Count; i++) ok &= l.parts[i] == _links[i]; if (ok) return true; } return false; }

        /// <summary>The last finisher that landed its blow, and how many (tests).</summary>
        public string LastCombo { get; private set; } = "";
        public int CombosDone { get; private set; }
        public ComboPose Pose => _pose;

        string Character => KnifeOut ? "HeroRangerKnife" : S.Class?.Skin ?? "Soldier";
        string WeaponSet => Weapons ? Weapons.CurrentSet : WeaponTypes.SetFor(S.Weapon);
        bool CombosOn => !Mount.Riding && ComboArt.Has(Character, WeaponSet);

        /// <summary>The drawings are read when the hero appears or changes weapon, never in the middle of a fight.</summary>
        void WarmCombos() { string k = Character + WeaponSet; if (_poseFor == k) return; _poseFor = k; ComboArt.Has(Character, WeaponSet); ComboArt.WarmFx(); }

        void ForgetCombo() { _graceUntil = _followUntil = _quakeUntil = _punishUntil = _danceUntil = 0f; _dance = 0; _heavyQueued = false; }

        void StopCombo()
        {
            if (_pose) _pose.Stop(); if (_finishing) _rollVel = Vector2.zero; _finishing = false;
            if (_leaping) { _leaping = false; health.SetInvulnerable(false); }
        }

        /// <summary>Remembers the keys that arrive a little early.</summary>
        void BufferKeys()
        {
            if (_links.Count > 0 && (_attacking || Time.time < _rollUntil)) _linkUntil = Time.time + 0.7f;       // still at it
            if (_finishing)                                                                                 // the keys of the next part
            {
                if (RollAsked) _rollAsked = Mathf.Max(_rollAsked, Time.time + 0.4f); if (_buffer.Length > 0 && Time.time < _bufferUntil) _bufferUntil = Mathf.Max(_bufferUntil, Time.time + (RollAsked ? 1.1f : 0.7f));      // a long finisher does not make him forget them
                if (GameInput.Roll) { _rollAsked = Time.time + 0.8f; _buffer = ""; }
                else if (GameInput.Attack || GameInput.Heavy) Remember(GameInput.Attack ? 'J' : 'K', RollAsked ? 1.5f : 1.2f);
                return;
            }
            // Espacio in the middle of a blow: he rolls as soon as the blow lets him, and the key after it waits for the roll
            if (_attacking && !_finishing && !_charging && GameInput.Roll && Time.time >= _rollUntil) { _rollAsked = Time.time + 0.95f; _comboQueued = _heavyQueued = false; return; }
            if (RollAsked && (GameInput.Attack || GameInput.Heavy)) { Remember(GameInput.Attack ? 'J' : 'K', 1.1f); return; }
            if (_attacking && RollAsked) { _rollAsked = Mathf.Max(_rollAsked, Time.time + 0.4f); if (Pending) _bufferUntil = Mathf.Max(_bufferUntil, Time.time + 1.1f); }      // a slow blow does not make him forget the roll
            if (_attacking && !RollAsked && Time.time - _attackStarted > 0.08f && (Pending || _comboQueued || _heavyQueued) && (GameInput.Attack || GameInput.Heavy))
            {
                // one key already waits: the new one goes behind it, never before it (J J K is J J K however fast he types); tapping J without end keeps one spare blow at most
                if (GameInput.Heavy) { if (!Pending || _buffer[_buffer.Length - 1] != 'K') Remember('K', 1.2f); }
                else if (!Pending) Remember('J', 0.9f);
                if (_comboQueued || _heavyQueued) return;
            }
            if (_attacking && !RollAsked && Time.time - _attackStarted > 0.08f)      // while a roll waits, the keys wait for it too
            {
                if (_keptAt != Time.frameCount) { if (GameInput.Attack) { _comboQueued = true; _heavyQueued = false; } if (GameInput.Heavy) { _heavyQueued = true; _comboQueued = false; } }
                if (!_comboQueued && !_heavyQueued && !_charging && _buffer.Length == 0 && LastMove != "HeavyAttack" && LastMove != "ChargedAttack_Release" && HoldAttack) _comboQueued = true;
                // what he typed during the last finisher goes on in order, a key per blow
                if (!_comboQueued && !_heavyQueued && !_charging && _buffer.Length > 0 && Time.time < _bufferUntil) { bool j = _buffer[0] == 'J'; _buffer = _buffer.Substring(1); _bufferUntil = Time.time + 1.2f; if (j) _comboQueued = true; else _heavyQueued = true; }
            }
            if (Time.time < _rollUntil || Time.time < _parryLock)
            {
                if (GameInput.Attack) Remember('J', 0.5f);
                if (GameInput.Heavy) Remember('K', 0.5f);
            }
            else if (Locked && !_attacking && Time.time - LastSwing < 1.5f) { if (GameInput.Attack) Remember('J', 0.6f); if (GameInput.Heavy) Remember('K', 0.6f); }      // the last instant of a blow, when his hands are not free yet
            else if (!_attacking && Pending && _keptAt != Time.frameCount && (GameInput.Attack || GameInput.Heavy)) Remember(GameInput.Attack ? 'J' : 'K', 1.2f);             // behind the ones that already wait
        }

        /// <summary>What the combo machine thinks right now (tests).</summary>
        public string ComboState => $"{LastMove}/{ComboStep} buf={_buffer} dance={_dance}{(_danceNext ? "+" : "")} roll={_rollUntil - Time.time:0.00} asked={_rollAsked - Time.time:0.00} follow={_followUntil - Time.time:0.00} grace={_graceUntil - Time.time:0.00} st={Stamina:0} att={_attacking} fin={_finishing} lock={Locked} queued={_comboQueued} phase={(AnimCtrl ? AnimCtrl.Phase.ToString() : "")}";
        float _rollAsked; bool RollAsked => Time.time < _rollAsked;
        /// <summary>The blow left early for the next one, or ended with that key already pressed.</summary>
        bool Chained(bool pressed) => (AnimCtrl && AnimCtrl.LastChained) || (pressed && !RollAsked && Stamina > 0.5f);

        /// <summary>Up to four keys (the longest part) wait their turn, in the order he pressed them.</summary>
        bool Pending => _buffer.Length > 0 && Time.time <= _bufferUntil; int _keptAt = -1;
        void Remember(char k, float seconds) { _keptAt = Time.frameCount; if (Time.time > _bufferUntil) _buffer = ""; if (_buffer.Length < 4) _buffer += k; _bufferUntil = Time.time + seconds; }
        bool Buffered(char k) { if (_buffer.Length == 0 || Time.time > _bufferUntil || _buffer[0] != k) return false; _buffer = _buffer.Substring(1); if (_buffer.Length > 0) _bufferUntil = Time.time + 1.2f; return true; }

        /// <summary>A roll begins: the next blow comes out of it. In the middle of J J it is the step of the dance.</summary>
        void OnRollStarted(float seconds)
        {
            _dance = _danceNext ? 1 : 0; _danceNext = false; if (!RollAsked) _buffer = ""; _rollAsked = 0f;
            _rollUntil = Time.time + seconds; _followUntil = _rollUntil + ComboDB.Grace; _graceUntil = _quakeUntil = _punishUntil = 0f;
        }
        bool _danceNext;
        /// <summary>Called just before a roll starts: is he two blows into the chain?</summary>
        void NoteRoll() { _danceNext = CombosOn && ComboStep == 1 && ((_attacking && !_finishing && LastMove != "HeavyAttack") || Time.time < _graceUntil); }

        /// <summary>J with his hands free. True when the key was taken.</summary>
        bool LightFollow()
        {
            if (!CombosOn) return false;
            if (_dance == 2 && Time.time < _danceUntil) return Finish("danza");
            if (Time.time < _followUntil) { if (_dance == 1) { _followUntil = 0f; if (Spend(AttackCost)) Run(DanceStep()); return true; } return Finish("embestida"); }
            return false;
        }

        /// <summary>K with his hands free: the finisher that fits what he just did. True when the key was taken.</summary>
        bool HeavyFollow()
        {
            if (!CombosOn) return false;
            if (Time.time < _punishUntil) return Finish("castigo");
            if (Time.time < _followUntil) return Finish("verdugo");
            if (Time.time < _quakeUntil) return Finish("terremoto");
            if (Time.time < _graceUntil && _graceStep <= 2) return Finish(ByStep(_graceStep));
            return false;
        }

        static string ByStep(int step) => step == 0 ? "rompeguardias" : step == 1 ? "torbellino" : "ejecucion";

        bool Finish(string id)
        {
            var c = Mine(id); ForgetCombo(); if (!Spend(AttackCost * c.cost)) return true;
            Run(FinishAlone(c)); return true;
        }

        IEnumerator FinishAlone(ComboDef c) { _attacking = true; _attackStarted = Time.time; yield return Finisher(c); EndAttack(); }

        /// <summary>The first blow after the roll of the dance (x1.3); another J ends it.</summary>
        IEnumerator DanceStep()
        {
            _attacking = true; _comboQueued = _heavyQueued = false; _attackStarted = Time.time; ComboStep = 2; _dance = 0;
            yield return Swing("Attack2", 1.3f, false, 1f, true, () => _comboQueued && Stamina > 0.5f);
            if (Chained(_comboQueued)) { var c = Mine("danza"); if (Spend(AttackCost * c.cost)) yield return Finisher(c); }
            else { _dance = 2; _danceUntil = Time.time + ComboDB.Grace; }
            EndAttack();
        }

        /// <summary>One step of the light chain: a swing of the weapon, or an arrow when the Arquera has room to shoot.</summary>
        IEnumerator Swing(string move, float mul, bool last, float push, bool chained, System.Func<bool> chainNow)
        {
            var st = S.Weapon.Style; TurnToAim();
            if (RangerShoots()) { yield return BowShot(mul, chainNow); yield break; }
            StepIn(); var d = Weapons ? Weapons.Data(move, st) : AttackAnimationData.Make("Sword", move, st.windup, st.windup + 0.1f, st.windup + st.recover, st.reach, st.radius);
            yield return Move(move, d, st.windup * (last ? 1.25f : 1f), Mathf.RoundToInt(S.SwordDamage * (mul - 1f)), st.knockback * push, last, chained, chainNow);
        }

        // ------------------------------------------------------------ the finisher
        AttackAnimationData _comboData;

        IEnumerator Finisher(ComboDef c)
        {
            var w = S.Weapon; var st = w.Style; string set = WeaponSet; bool staff = WeaponTypes.IsMagic(set), bow = S.Class.UsesBow && !KnifeOut;
            float pace = Mathf.Clamp(0.72f + st.windup * 1.3f, 0.8f, 1.25f);           // dagger 0.82 .. heavy axe 1.25
            var time = ComboPose.Times(c, pace); float hitAt = time[c.hit - 1], offAt = time[c.last], end = time[c.frames - 1];
            TurnToAim(); Link(c); var finale = _finale; ForgetCombo(); _finishing = true; _attacking = true; LastMove = c.id == "cadena" ? "ComboAttack" : c.id; LastSwing = Time.time; moveVel = Vector2.zero; Lock(end + 0.02f);
            if (AnimCtrl) AnimCtrl.SetSpeed(1f); SetLocomotion(0f);
            float side = anim ? anim.GetFloat("MoveX") : 1f; _pose = ComboPose.On(gameObject, sr);
            _pose.Play(c, ComboArt.Frames(Character, set, c, facing, side, out bool flip), flip, pace);
            Sfx.Play(WeaponTypes.SwingSfx(set, true), 0.7f);
            if (c.leap > 0f) { _leaping = true; health.SetInvulnerable(true); Sfx.Play("roll", 0.5f); Fx.Spawn(FxKind.Dust, transform.position, 5); }

            bool closing = _closing && !bow; _closing = false; var prey = closing ? Aim(5f) : null;      // the Arquera leaps in with the knife
            float t0 = Time.time, dashFrom = c.leap > 0f ? time[0] : hitAt; int hits = 0, dealt = 0; bool open = false; Vector2 dir = facing;
            bool dance = c.id == "danza"; float share = dance ? 0.5f : 1f; float next = hitAt;    // the dance cuts three times: x0.5, x0.5 and x0.9
            while (true)
            {
                float t = Time.time - t0;
                _rollVel = c.dash > 0f && t >= dashFrom && t < (c.leap > 0f ? hitAt : offAt) ? dir * c.dash * (bow && c.leap <= 0f ? -0.35f : 1f) : Vector2.zero;    // the Arquera shoots stepping back
                if (prey != null && t < hitAt) { Vector2 to = prey.Body - Body; float gap = to.magnitude - 0.85f; if (gap > 0.05f) { _rollVel = to.normalized * Mathf.Min(14f, gap / Mathf.Max(0.03f, hitAt - t)); dir = to.normalized; } }
                if (_leaping && t >= c.leap * pace) { _leaping = false; health.SetInvulnerable(false); }
                if (t >= next && (dance ? dealt < 3 : dealt < 1))
                {
                    if (open) { hits += Hitbox.Close(); open = false; }
                    bool lastCut = !dance || dealt == 2; if (dance && dealt == 2) share = 0.9f;
                    open = Strike(c, (dance ? share : c.mul) * (finale != null ? ComboDB.Finale : 1f), dealt == 0, lastCut, staff, bow, set); if (!open) hits++; dealt++;
                    next = dance ? (dealt == 1 ? time[2] : time[5]) : float.MaxValue;
                }
                if (open && t >= offAt) { hits += Hitbox.Close(); open = false; }
                if (t >= end) break;
                yield return null;
            }
            if (open) hits += Hitbox.Close();
            if (_links.Count > 0) { Stamina = Mathf.Min(MaxStamina, Stamina + MaxStamina * (hits > 0 ? 0.6f : 0.4f)); }    // a link well done gives the breath for the next one
            if (hits > 0) { UseOil(); Wear(S.weapon, 2 + (hits >= 3 ? 1 : 0)); } else if (!staff && !bow) Sfx.Play("wpn_whiff", 0.45f);
            StopCombo();
        }

        /// <summary>The blow itself: hitbox, shots, effect, name. False when it went straight to one enemy (no hitbox to close).</summary>
        bool Strike(ComboDef c, float mul, bool first, bool lastCut, bool staff, bool bow, string set)
        {
            var w = S.Weapon; var st = w.Style; float reach = Mathf.Max(0.6f, st.reach + c.reach), radius = Mathf.Max(0.35f, st.radius) + c.radius;
            if (c.shape == HitShape.Circle) { radius = Mathf.Max(radius, c.id == "torbellino" ? st.reach + 0.55f : 1.3f); if (c.id != "verdugo") reach = 0.05f; }
            if (S.Skill("cleave")) radius *= 1.15f;
            bool single = c.id == "ejecucion";
            var info = Sword(Mathf.RoundToInt(S.SwordDamage * (mul - 1f)), st.knockback * c.push, true); info.element = WeaponElement(w);
            if (staff || bow) info.amount = Mathf.Max(1, Mathf.RoundToInt((staff ? S.MagicDamage : S.ArrowDamage) * mul * 0.5f * PlayerAbilities.DamageMul * (info.crit ? 2 : 1)));    // the shots do the rest
            Vector2 at = AttackPoint(reach * 0.7f); var target = Closest(reach + 0.9f); if (!bow) info.amount = Mathf.RoundToInt(info.amount * TrickMul(c, target));
            if (first)
            {
                LastCombo = c.id; CombosDone++;
                UIRoot.Popup(Body + Vector2.up * 1.15f, _finale != null ? "¡" + _finale.name + "!" : c.name, _finale != null ? _finale.color : c.color);
                float big = _finale != null ? 1.6f : 1f; if (_finale != null) { HeroVoice.Tell(HeroVoice.Say.Combo, 0.7f); LastLong = _finale.name; LongDone++; CameraFollow.Shake(0.34f, 0.3f); Sfx.Play("riposte", 0.8f); }
                bool ground = c.id == "terremoto" || c.id == "verdugo";
                Vector2 fx = c.id == "torbellino" ? Body : c.id == "terremoto" ? (Vector2)transform.position + Vector2.up : c.id == "verdugo" ? (Vector2)transform.position + facing * reach * 0.4f + Vector2.up * 1.4f
                           : single && target ? target.Body + Vector2.up * 1.6f : single ? at + Vector2.up * 1.6f : c.id == "embestida" ? Body + facing * 1.3f : at;
                if (bow) BowFlash(c, big);
                else ComboArt.Effect(c, fx, facing, c.id == "cadena" || c.id == "torbellino" ? 0.75f : c.id == "danza" || c.id == "castigo" ? 0.7f : c.id == "rompeguardias" ? 0.85f : 1f);
                if (big > 1f && !bow) ComboArt.Effect(c, fx, facing, big);
                if (ground && !bow) { WeaponFx.Shockwave(transform.position + Vector3.up * 0.35f, radius, w); Sfx.Play("guard_break", 0.6f); }
                CameraFollow.Shake(ground || single ? 0.24f : 0.14f, ground ? 0.2f : 0.12f);
            }
            if (info.element != Element.None) WeaponFx.ElementBurst(at, info.element, Mathf.Clamp(radius, 0.8f, 1.5f));
            Reel(c, reach, radius, single ? target : null);
            if (_comboData == null) _comboData = AttackAnimationData.Make("Combo", c.id, 0.1f, 0.2f, 0.3f, 1f, 1f);
            _comboData.shape = c.shape; _comboData.arc = 150f; _comboData.sfxHit = WeaponTypes.HitSfx(set); bool swept = !single || target == null;
            if (!swept)
            {
                info.direction = facing; info.knockback *= 0.6f;
                if (target.health.Damage(info)) { OnWeaponHit(target.health, info); TrickHit(c, target.health); Fx.Spawn(FxKind.Hit, target.Body, 120); Sfx.Play("riposte", 0.7f); }
            }
            else Hitbox.Open(_comboData, info, reach, radius, c.dash > 0f && c.leap <= 0f ? (System.Action<Health, DamageInfo>)((h, d) => { PassThrough(h, d); TrickHit(c, h); }) : (h, d) => { OnWeaponHit(h, d); TrickHit(c, h); }, true);
            if (lastCut && target != null) StartCoroutine(HitStop(single || c.id == "castigo" ? 0.1f : 0.05f));
            TrickStrike(c, mul, first, lastCut);
            if (staff) ComboBolts(c, mul); else if (bow) BowTrick(c, mul, first, lastCut);
            return swept;
        }

        /// <summary>The bow lets go: a flash at the string and a ring that opens, never the sweep of a sword.</summary>
        void BowFlash(ComboDef c, float big)
        {
            Vector2 dir = AimDir; WeaponFx.Play("impact", Body + dir * 0.75f, c.color, 1.1f * big, 24f, 121); BladeCut.Between(Body + dir * 0.6f, Body + dir * (1.5f + big * 0.5f), c.color, 0.12f * big);
            if (c.trick is "rosa" or "explosiva" or "gracia" || big > 1f) WeaponFx.Play("shockwave", transform.position, c.color, 1.6f * big, 20f, 5);
        }

        EnemyController Closest(float range)
        {
            EnemyController best = null; float bd = range * Scale;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.health == null || e.health.IsDead) continue; Vector2 to = e.Body - Body; float d = to.magnitude;
                if (d < bd && (d < 0.5f || Vector2.Dot(to / d, facing) > 0.35f)) { bd = d; best = e; }
            }
            return best;
        }

        /// <summary>Those about to be struck lose their guard (and stagger, bog down) just before the blow, so no shield stops it.</summary>
        void Reel(ComboDef c, float reach, float radius, EnemyController only)
        {
            if (c.stagger <= 0f) return; var list = EnemyController.Active; bool around = c.shape == HitShape.Circle; Vector2 centre = Body + facing * (reach * Scale * (around ? 0.3f : 0.6f)); float r = (around ? radius : Mathf.Max(radius, reach * 0.6f)) * Scale + 0.25f;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i]; if (e == null || e.ally || e.health == null || e.health.IsDead || (only != null ? e != only : Vector2.Distance(e.Body, centre) > r)) continue;
                e.Stagger(c.stagger); if (c.slow > 0f) e.Bog(c.slow);
            }
        }

        /// <summary>The lunge goes through whoever it hits.</summary>
        void PassThrough(Health h, DamageInfo d)
        {
            OnWeaponHit(h, d); if (h == null) return;
            foreach (var mine in GetComponentsInChildren<Collider2D>()) foreach (var his in h.GetComponentsInChildren<Collider2D>()) if (mine && his && !mine.isTrigger && !his.isTrigger && !Physics2D.GetIgnoreCollision(mine, his)) StartCoroutine(Ghost(mine, his));
        }
        static IEnumerator Ghost(Collider2D a, Collider2D b) { Physics2D.IgnoreCollision(a, b, true); yield return new WaitForSeconds(0.45f); if (a && b) Physics2D.IgnoreCollision(a, b, false); }

        static Vector2 Turn(Vector2 v, float deg) => Quaternion.Euler(0, 0, deg) * v;
        /// <summary>Each shot of a volley is weaker than a lone one.</summary>
        static float ShotShare(ComboDef c) => c.bolts <= 1 ? 1f : c.ring ? 0.7f : 0.6f;

        void ComboBolts(ComboDef c, float mul)
        {
            var a = GameAssets.I; if (a == null || !SpendMana(c.bolts > 1 ? 5 : 4)) return; var el = WeaponElement(S.Weapon);
            if (S.Skill("bolt_fire")) el = Element.Fire; else if (S.Skill("bolt_frost")) el = Element.Frost;
            var prefab = el == Element.Fire && a.fireballPrefab ? a.fireballPrefab : a.magicBoltPrefab ? a.magicBoltPrefab : a.fireballPrefab;
            for (int i = 0; i < c.bolts; i++)
            {
                Vector2 d = Turn(AimDir, c.ring ? i * 360f / c.bolts : (i - (c.bolts - 1) / 2f) * 13f); bool crit = Random.value < S.CritChance;
                int dmg = Mathf.Max(1, Mathf.RoundToInt(S.MagicDamage * mul * ShotShare(c) * PlayerAbilities.DamageMul));
                var p = Projectile.Fire(prefab, Body + d * 0.5f, d, 10f, crit ? dmg * 2 : dmg, Team.Player, transform); if (!p) continue;
                p.crit = crit; p.element = el; p.pierce += (c.id == "embestida" ? 4 : 0) + (S.Skill("bolt_pierce") ? 2 : 0); p.impactFx = WeaponFx.ImpactOf(el); p.transform.localScale *= c.bolts == 1 ? 1.5f : 1.15f;
                var r = p.GetComponentInChildren<SpriteRenderer>(); if (r && el != Element.Fire && el != Element.None) r.color = WeaponFx.ElementColor(el);
                WeaponFx.Trail(p.gameObject, el == Element.None ? c.color : WeaponFx.ElementColor(el), c.bolts == 1 ? 0.24f : 0.16f);
            }
            Sfx.Play("magic_burst", 0.8f); WeaponFx.Play("magic", Body + facing * 0.45f, c.color, 1.3f, 22f, 121);
        }
    }
}
