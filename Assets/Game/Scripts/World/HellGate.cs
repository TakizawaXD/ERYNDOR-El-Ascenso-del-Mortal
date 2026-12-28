using UnityEngine;

namespace WoodsGame
{
    /// <summary>The altar of Monte Ceniza, where the Demon Lord used to wait (2026-11-28). Offer the souls of every boss of
    /// the Earth and it becomes the gate to Hell. Once open, it takes you there whenever you want.</summary>
    public class HellGate : Interactable
    {
        public Sprite[] runeFrames;          // the circle on the ground (lights up when the gate is open)
        SpriteRenderer _rune;
        float _armedUntil;
        LightGlow _glow;

        public static HellGate Current { get; private set; }

        void Start()
        {
            Current = this;
            var t = transform.Find("Rune");
            if (t) _rune = t.GetComponent<SpriteRenderer>();
            _glow = GetComponentInChildren<LightGlow>();
            Refresh(); VoidGate.Raise(this);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Refresh()
        {
            bool open = GameManager.State.Has(Souls.HellOpenFlag);
            if (_rune) _rune.color = open ? Color.white : new Color(0.55f, 0.35f, 0.35f, 0.7f);
            if (_glow) _glow.strength = open ? 0.9f : 0.35f;
        }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            if (s.Has(Souls.HellOpenFlag)) { HellDimension.Enter(this); return; }
            if (!Souls.All(s))
            {
                UIRoot.ShowDialog($"UN ALTAR DE OBSIDIANA. EN SU CENTRO ARDE UN CÍRCULO DE RUNAS QUE PIDE ALMAS.\n" +
                                  $"ALMAS DE LOS JEFES: {Souls.Count(s)}/{Souls.Total}.  FALTAN: {Souls.Missing(s).ToUpperInvariant()}.");
                Sfx.Play("error", 0.6f);
                return;
            }
            if (Time.time > _armedUntil)
            {
                _armedUntil = Time.time + 6f;
                UIRoot.ShowDialog("LAS ALMAS DE LOS JEFES TIEMBLAN EN TU INTERIOR. SI LAS OFRECES, EL ALTAR ABRIRÁ LA PUERTA DEL INFIERNO, " +
                                  "DONDE EL DIABLO ESPERA.  PULSA E OTRA VEZ PARA OFRECERLAS.");
                return;
            }
            _armedUntil = 0;
            StartCoroutine(Ritual(p));
        }

        System.Collections.IEnumerator Ritual(PlayerController p)
        {
            var s = GameManager.State;
            s.Set(Souls.HellOpenFlag);
            Sfx.Play("boss_roar"); CameraFollow.Shake(1.4f, 0.16f);
            for (int i = 0; i < Souls.Total; i++)
            {
                Fx.Spawn(FxKind.Summon, (Vector2)transform.position + Random.insideUnitCircle * 1.2f, 120, 10f);
                Fx.Spawn(FxKind.Explosion, (Vector2)transform.position + Random.insideUnitCircle * 0.8f, 121, 16f);
                yield return new WaitForSeconds(0.35f);
            }
            Refresh();
            UIRoot.TitleCard("LA PUERTA DEL INFIERNO", "LAS ALMAS HAN ABIERTO EL CAMINO");
            Quests.Refresh();
            yield return new WaitForSeconds(2.2f);
            HellDimension.Enter(this);
        }
    }
}
