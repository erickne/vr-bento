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
        private const float BaseHeightM = 0.08f;     // m do pé da mola macia
        private const float PadUnderM = 0.02f;       // m do meio do tampo macio até a face de baixo dele
        private const float CoilRadiusM = 0.26f;     // m do raio da espiral
        private const float CoilWireM = 0.045f;      // m do raio do arame
        private const int CoilTurns = 3;
        private const float CoilWobbleM = 0.012f;    // m que o topo da espiral treme parado
        private const float PadBreathe = 0.04f;      // fração que o tampo incha e desincha, chamando para pular

        private Transform _coil;                     // espiral que estica junto com o tampo (só com a vida ligada)
        private float _coilRestM;                    // m de altura da espiral parada

        private float _height = 5f;
        private float _radius = 0.8f;
        private Transform _top;
        private float _stretchLeft;
        private float _cooldownLeft;

        protected override void OnInit(Params args)
        {
            _height = args.GetFloat("height", 5f);
            _radius = args.GetFloat("radius", 0.8f);
            if (Vida.On) { BuildSoft(); return; }
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.15f, 0.9f), new Color(0.85f, 0.15f, 0.15f));
            _top = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, TopHeight - 0.05f, 0f), new Vector3(1f, 0.05f, 1f), new Color(1f, 0.85f, 0.15f)).transform;
        }

        // Mola de verdade: pé baixo, espiral de arame e tampo redondo, do tamanho da de antes. A espiral estica com o tampo.
        private void BuildSoft()
        {
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.45f, 0f), new Vector2(0.45f, BaseHeightM * 0.5f), new Vector2(0.38f, BaseHeightM), new Vector2(0f, BaseHeightM),
            }), transform, Vector3.zero, new Color(0.85f, 0.15f, 0.15f));
            _coilRestM = TopHeight - 0.05f - PadUnderM - BaseHeightM;
            var coil = Art.Soft(PecaMesh.Coil(CoilRadiusM, _coilRestM, CoilTurns, CoilWireM), transform, new Vector3(0f, BaseHeightM, 0f), new Color(0.78f, 0.8f, 0.86f));
            Vida.Mark(coil, Vida.Kind.Wobble, CoilWobbleM);
            _coil = coil.transform;
            // Tampo com a origem no meio, como o cilindro de antes (o esticão mexe na posição dele).
            var pad = Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, -PadUnderM), new Vector2(0.36f, -PadUnderM), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.025f), new Vector2(0.44f, 0.05f), new Vector2(0f, 0.05f),
            }), transform, new Vector3(0f, TopHeight - 0.05f, 0f), new Color(1f, 0.85f, 0.15f));
            Vida.Mark(pad, Vida.Kind.Breathe, PadBreathe);
            _top = pad.transform;
        }

        private void Update()
        {
            _cooldownLeft -= Time.deltaTime;
            if (_stretchLeft > 0f)
            {
                _stretchLeft -= Time.deltaTime;
                var t = Mathf.Clamp01(_stretchLeft / StretchSeconds);
                _top.localPosition = new Vector3(0f, TopHeight - 0.05f + StretchHeight * Mathf.Sin(t * Mathf.PI), 0f);
                if (_coil != null) _coil.localScale = new Vector3(1f, (_top.localPosition.y - PadUnderM - BaseHeightM) / _coilRestM, 1f);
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
