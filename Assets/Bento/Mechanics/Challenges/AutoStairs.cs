using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Escada rolante que desce sozinha ("autostairs"): sobe ao longo de +z até h metros, mas os degraus andam para
    /// baixo a speed m/s. Andando, sobe-se devagar; parada, a criança desce até o pé da escada (sem machucar).
    /// O piso é uma rampa suave; os degraus desenhados por cima correm para baixo.
    /// </summary>
    public sealed class AutoStairs : Challenge
    {
        private const float StepDepth = 0.5f;         // m de cada degrau desenhado
        private const float Landing = 1.5f;           // m de patamar parado no alto

        private static readonly Color Step = new Color(0.7f, 0.72f, 0.78f);
        private static readonly Color Edge = new Color(1f, 0.8f, 0.25f);

        private float _height = 2f, _length = 6f, _speed = 1.2f, _scroll;
        private Pad _ramp;
        private Transform _steps;
        private Transform[] _stepArt;
        private const float TickEveryS = 0.55f;       // s entre um tique e outro dos degraus
        private const float TickHearM = 9f;           // m: só com a criança por perto
        private float _tick;

        /// <summary>Velocidade (m/s) com que os degraus descem.</summary>
        public float Speed => _speed;

        protected override void Build(Params args)
        {
            _height = Mathf.Clamp(args.GetFloat("h", 2f), 0.5f, 5f);
            _length = Mathf.Max(_height * 2.2f, args.GetFloat("length", 6f)); // rampa nunca passa de ~24°
            var width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1.2f, 3f);
            _speed = Mathf.Clamp(args.GetFloat("speed", 1.2f), 0f, 2.5f);
            var slope = Mathf.Atan2(_height, _length) * Mathf.Rad2Deg;
            var run = Mathf.Sqrt(_height * _height + _length * _length);
            // Rampa: centro no meio, girada em x; a esteira empurra para o pé (-z local).
            _ramp = AddPad(transform, new Vector3(0f, _height * 0.5f, _length * 0.5f), new Vector3(width, 0.4f, run), false, "Ramp");
            _ramp.T.localRotation = Quaternion.Euler(-slope, 0f, 0f);
            _ramp.Belt = new Vector3(0f, 0f, -_speed);
            Art.Part(PrimitiveType.Cube, _ramp.T, new Vector3(0f, -0.25f, 0f), new Vector3(width, 0.5f, run), ChallengeArt.Iron);
            _steps = new GameObject("Steps").transform;
            _steps.SetParent(_ramp.T, false);
            var n = Mathf.CeilToInt(run / StepDepth);
            _stepArt = new Transform[n];
            for (var i = 0; i < n; i++)
            {
                var step = new GameObject("Step").transform;
                step.SetParent(_steps, false);
                Art.Part(PrimitiveType.Cube, step, new Vector3(0f, 0.02f, 0f), new Vector3(width * 0.96f, 0.04f, StepDepth - 0.04f), Step);
                Art.Part(PrimitiveType.Cube, step, new Vector3(0f, 0.045f, StepDepth * 0.5f - 0.04f), new Vector3(width * 0.96f, 0.02f, 0.06f), Edge);
                _stepArt[i] = step;
            }
            // Corrimão preto dos lados (firme: só desenhado, o corpo saía pela lateral da escada) e patamar parado no alto.
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, _ramp.T, new Vector3(s * (width * 0.5f + 0.08f), 0.4f, 0f), new Vector3(0.12f, 0.8f, run), new Color(0.18f, 0.18f, 0.22f))
                    .AddComponent<BoxCollider>();
            AddPad(transform, new Vector3(0f, _height, _length + Landing * 0.5f), new Vector3(width, _height + 1f, Landing), false, "Landing");
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, (_height - 1f) * 0.5f + 0.03f, _length + Landing * 0.5f), new Vector3(width, _height + 1f, Landing), ChallengeArt.Stone);
            Place(run);
        }

        protected override void Tick(float dt)
        {
            _scroll += _speed * dt;
            _tick -= dt;
            if (_tick <= 0f && PlayerWithin(TickHearM + _length * 0.5f))
            {
                _tick = TickEveryS;
                Game.Audio.Play(Cue.Conveyor, transform.position + transform.forward * (_length * 0.5f), 0.35f);
            }
            Place(_ramp.Size.z);
        }

        private void Place(float run)
        {
            for (var i = 0; i < _stepArt.Length; i++)
            {
                var z = Mathf.Repeat(i * StepDepth - _scroll, _stepArt.Length * StepDepth) - run * 0.5f + StepDepth * 0.5f;
                _stepArt[i].localPosition = new Vector3(0f, 0f, z);
                _stepArt[i].gameObject.SetActive(z < run * 0.5f);
            }
        }
    }
}
