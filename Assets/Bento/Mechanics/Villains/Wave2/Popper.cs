using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "popper": palhaço-balão. Vem gingando; perto da criança, incha tremendo (aviso) e estoura em confete: quem está
    /// perto é empurrado para longe (sem perder coração). Fica murcho no chão por um tempo e enche de novo.
    /// Vence: correr para longe no aviso; bolha ou pisão quando murcho.
    /// </summary>
    public sealed class Popper : Baddie
    {
        public const float TriggerM = 2.6f;
        public const float SwellS = 1.2f;
        public const float BlastM = 3.2f;
        public const float PushMps = 8f;
        public const float FlatS = 3f;
        public const float RefillS = 0.8f;
        private const int Confetti = 14;
        private const float ConfettiS = 1.2f;

        private enum Mode { Walk, Swell, Flat, Refill }
        private Mode _mode;
        private float _clock;
        private GameObject _burst;
        private Vector3[] _bits;

        public bool Flat => _mode == Mode.Flat;
        public bool Swelling => _mode == Mode.Swell;

        protected override string Type => "popper";
        protected override float DefaultSpeedMps => 2f;
        protected override float StompTopM => Flat ? HeightM * 0.4f : HeightM;

        protected override void Think(float dt)
        {
            _clock -= dt;
            UpdateBurst(dt);
            switch (_mode)
            {
                case Mode.Walk:
                    Pose.localScale = Vector3.one;
                    if (!Sees()) { GoHome(dt); break; }
                    Visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 5f) * 10f);
                    Walk(ToPlayer, Speed, dt);
                    if (PlayerDistance > TriggerM || Fair.PlayerSafe) break;
                    _mode = Mode.Swell; _clock = SwellS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.Hiss, transform.position, 0.6f);
                    break;
                case Mode.Swell:
                    var k = 1f + 0.6f * (1f - Mathf.Clamp01(_clock / (SwellS * Pace.Warn)));
                    Pose.localScale = Vector3.one * k * (1f + 0.04f * Mathf.Sin(Time.time * 40f));
                    if (_clock > 0f) break;
                    Pop();
                    break;
                case Mode.Flat:
                    Pose.localScale = new Vector3(1.3f, 0.35f, 1.3f);
                    if (_clock <= 0f) { _mode = Mode.Refill; _clock = RefillS; }
                    break;
                case Mode.Refill:
                    Pose.localScale = Vector3.Lerp(new Vector3(1.3f, 0.35f, 1.3f), Vector3.one, 1f - Mathf.Clamp01(_clock / RefillS));
                    if (_clock <= 0f) _mode = Mode.Walk;
                    break;
            }
        }

        private void Pop()
        {
            Alert = false;
            Game.Audio.Play(Cue.ConfettiPop, transform.position);
            if (PlayerDistance < BlastM) Shove(Player.Body.position - transform.position, PushMps, 4f);
            _mode = Mode.Flat; _clock = FlatS * Pace.Weak;
            // Confete: pedacinhos coloridos que voam e somem (sem física).
            if (_burst != null) Destroy(_burst);
            _burst = new GameObject("Confetti");
            _burst.transform.SetParent(transform, false);
            _burst.transform.localPosition = Vector3.up * HeightM * 0.5f;
            _bits = new Vector3[Confetti];
            var colors = new[] { new Color(1f, 0.3f, 0.4f), new Color(1f, 0.9f, 0.2f), new Color(0.3f, 0.8f, 1f), new Color(0.5f, 1f, 0.4f) };
            for (var i = 0; i < Confetti; i++)
            {
                Art.Part(PrimitiveType.Cube, _burst.transform, Vector3.zero, Vector3.one * 0.12f, colors[i % colors.Length]);
                _bits[i] = Quaternion.Euler(-30f - (i % 3) * 20f, i * 360f / Confetti, 0f) * Vector3.forward * 5f;
            }
            Invoke(nameof(EndBurst), ConfettiS);
        }

        private void UpdateBurst(float dt)
        {
            if (_burst == null) return;
            for (var i = 0; i < _burst.transform.childCount && i < _bits.Length; i++)
            {
                _bits[i] += Vector3.down * 6f * dt;
                _burst.transform.GetChild(i).localPosition += _bits[i] * dt;
            }
        }

        private void EndBurst() { if (_burst != null) Destroy(_burst); }

        protected override void Hurt() => Alert = false;
        protected override void Woke() { if (_mode == Mode.Swell) { _mode = Mode.Walk; Pose.localScale = Vector3.one; } }
    }
}
