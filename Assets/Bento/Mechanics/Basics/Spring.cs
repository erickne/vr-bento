using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Mola: lança a criança para cima quando ela pisa no tampo.</summary>
    public sealed class Spring : MechanicBehaviour
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float TopHeight = 0.4f;        // m, altura do tampo sobre o chão
        private const float TopReach = 0.6f;         // m acima do tampo em que ainda pega
        private const float TopBelow = 0.5f;         // m abaixo do tampo em que ainda pega
        private const float StretchSeconds = 0.2f;   // duração do esticão do tampo
        private const float StretchHeight = 0.35f;   // m a mais de altura do tampo no esticão
        private const float CooldownSeconds = 0.3f;

        private float _height = 5f;
        private float _radius = 0.8f;
        private Transform _top;
        private float _stretchLeft;
        private float _cooldownLeft;

        protected override void OnInit(Params args)
        {
            _height = args.GetFloat("height", 5f);
            _radius = args.GetFloat("radius", 0.8f);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.15f, 0.9f), new Color(0.85f, 0.15f, 0.15f));
            _top = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, TopHeight - 0.05f, 0f), new Vector3(1f, 0.05f, 1f), new Color(1f, 0.85f, 0.15f)).transform;
        }

        private void Update()
        {
            _cooldownLeft -= Time.deltaTime;
            if (_stretchLeft > 0f)
            {
                _stretchLeft -= Time.deltaTime;
                var t = Mathf.Clamp01(_stretchLeft / StretchSeconds);
                _top.localPosition = new Vector3(0f, TopHeight - 0.05f + StretchHeight * Mathf.Sin(t * Mathf.PI), 0f);
            }

            if (Player == null || _cooldownLeft > 0f) return;

            var feet = Player.Body.position;
            var flat = new Vector2(feet.x - transform.position.x, feet.z - transform.position.z);
            var aboveTop = feet.y - (transform.position.y + TopHeight);
            if (flat.magnitude > _radius || aboveTop > TopReach || aboveTop < -TopBelow) return;
            if (!Player.Grounded && Player.Velocity.y > 0f) return; // subindo: deixa passar

            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * _height), v.z));
            Game.Audio.Play(Cue.Spring, transform.position);
            _stretchLeft = StretchSeconds;
            _cooldownLeft = CooldownSeconds;
        }
    }
}
