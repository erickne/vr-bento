using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Corda de balanço: pendura num galho, balança sozinha e leva quem a agarra no ar.</summary>
    public sealed class SwingRope : MechanicBehaviour
    {
        private const float Gravity = 9.8f;          // m/s², só para o ritmo do pêndulo
        private const float GrabRadius = 0.9f;       // m da ponta
        private const float HangBelow = 0.6f;        // m dos pés até a ponta
        private const float RopeGripM = 0.45f;       // m acima da ponta onde as mãos seguram (só visual)
        private const float MaxHoldSeconds = 6f;     // s até soltar sozinha
        private const float RegrabCooldown = 1f;     // s sem agarrar depois de soltar
        private const float JumpBoost = 3f;          // m/s para cima ao pular da corda
        private const float JumpGrace = 0.2f;        // s depois de agarrar em que o pulo é ignorado
        private const float RopeThickness = 0.05f;   // m

        private float _length = 4f;
        private float _arcRad;
        private float _omega;
        private float _clock;
        private Transform _pivot;
        private Vector3 _prevTip;
        private Vector3 _tipVelocity;
        private float _holdClock;
        private float _cooldown;

        /// <summary>Verdadeiro enquanto a criança está agarrada.</summary>
        public bool Holding { get; private set; }
        /// <summary>Onde a ponta da corda está agora, no mundo.</summary>
        public Vector3 TipPosition => _pivot.TransformPoint(new Vector3(0f, -_length, 0f));

        protected override void OnInit(Params args)
        {
            _length = Mathf.Max(1f, args.GetFloat("length", 4f));
            _arcRad = args.GetFloat("arc", 50f) * Mathf.Deg2Rad;
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            _omega = Mathf.Sqrt(Gravity / _length);

            Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.15f, 0.6f, 0.15f), new Color(0.45f, 0.3f, 0.15f))
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // galho
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);
            Art.Part(PrimitiveType.Cylinder, _pivot, new Vector3(0f, -_length * 0.5f, 0f),
                new Vector3(RopeThickness, _length * 0.5f, RopeThickness), new Color(0.75f, 0.65f, 0.4f));
            Art.Part(PrimitiveType.Sphere, _pivot, new Vector3(0f, -_length, 0f), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.85f, 0.2f, 0.2f));
            _prevTip = TipPosition;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _clock += dt;
            _cooldown -= dt;
            _pivot.localRotation = Quaternion.Euler(_arcRad * Mathf.Rad2Deg * Mathf.Sin(_omega * _clock), 0f, 0f);
            var tip = TipPosition;
            if (dt > 0f) _tipVelocity = (tip - _prevTip) / dt;
            _prevTip = tip;

            if (Player == null) return;
            if (Holding) { UpdateHold(dt, tip); return; }

            if (Player.Held || Player.Grounded || _cooldown > 0f || !PlayerWithin(tip, GrabRadius)) return;
            Holding = true;
            Game.Audio.Play(Cue.Swing, tip);
            Player.Held = true;
            _holdClock = 0f;
        }

        private void UpdateHold(float dt, Vector3 tip)
        {
            if (!Player.Held) { Release(); return; } // alguém soltou a criança (ex.: voltou ao ponto seguro)

            _holdClock += dt;
            var jump = Game.Input != null && Game.Input.Frame.JumpPressed && _holdClock > JumpGrace;
            if (jump)
            {
                Player.Held = false;
                Player.Launch(_tipVelocity + Vector3.up * JumpBoost);
                Release();
                return;
            }
            if (_holdClock >= MaxHoldSeconds)
            {
                Player.Held = false;
                Player.Launch(_tipVelocity);
                Release();
                return;
            }
            Player.Body.position = tip - Vector3.up * HangBelow;
            (Player as PlayerMotor)?.Avatar.HoldAt(tip + Vector3.up * RopeGripM); // as mãos na corda, acima da ponta
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Release()
        {
            Holding = false;
            _cooldown = RegrabCooldown;
        }

        private void OnDestroy()
        {
            if (Holding && Player != null) Player.Held = false;
        }
    }
}
