using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Camas elásticas em sequência ("trampolines") ao longo de +z: pisou numa, ela afunda e joga a criança até a
    /// próxima (height metros de altura, mira no centro da seguinte). Da última, um pulo simples para a frente.
    /// </summary>
    public sealed class Trampolines : Challenge
    {
        private const float Radius = 0.9f;            // m de cada cama
        private const float MaxGap = 3.2f;            // m entre camas: o que o andar (3,5 m/s) cobre no ar
        private const float Gravity = 25f;            // m/s², a do corpo da criança
        private const float FallFactor = 1.6f;        // a queda é mais pesada que a subida (MotorSettings)
        private const float SquashSeconds = 0.25f;    // s do afundar e voltar da lona
        private const float RearmSeconds = 0.3f;      // s antes de a mesma cama jogar de novo

        private static readonly Color[] Mats = { new Color(0.95f, 0.35f, 0.45f), new Color(0.35f, 0.65f, 1f), new Color(1f, 0.78f, 0.25f), new Color(0.45f, 0.85f, 0.45f) };

        private float _height = 3f, _gap = 4f;
        private Pad[] _beds;
        private Transform[] _mats;
        private float[] _squash, _rearm;

        /// <summary>Quantas vezes jogou a criança para cima.</summary>
        public int Bounces { get; private set; }

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 1, 10);
            // Até MaxGap o salto para a frente é o do andar: segurando para a frente chega, solto pula no lugar.
            _gap = Mathf.Clamp(args.GetFloat("gap", 3f), 2f, MaxGap);
            _height = Mathf.Clamp(args.GetFloat("height", 3f), 1.5f, 6f);
            _beds = new Pad[n]; _mats = new Transform[n]; _squash = new float[n]; _rearm = new float[n];
            for (var i = 0; i < n; i++)
            {
                var top = new Vector3(0f, 0.45f, (i + 0.5f) * _gap);
                var pad = AddPad(transform, top, new Vector3(Radius * 1.6f, 0.45f, Radius * 1.6f), false, "Bed" + i);
                Round(pad, Radius * 1.15f);   // a lona e o aro de ferro em volta seguram (e pulam) até a borda desenhada
                Art.Part(PrimitiveType.Cylinder, transform, top + Vector3.down * 0.05f, new Vector3(Radius * 2.3f, 0.06f, Radius * 2.3f), ChallengeArt.Iron);
                for (var k = 0; k < 4; k++)
                {
                    var a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    Art.Part(PrimitiveType.Cylinder, transform, top + new Vector3(Mathf.Sin(a) * Radius * 1.05f, -0.25f, Mathf.Cos(a) * Radius * 1.05f), new Vector3(0.1f, 0.22f, 0.1f), ChallengeArt.Iron);
                }
                _mats[i] = Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.01f, 0f), new Vector3(Radius * 2f, 0.02f, Radius * 2f), Mats[i % Mats.Length]).transform;
                ChallengeArt.Disc(pad.T, new Vector3(0f, 0.005f, 0f), Radius * 0.4f, Color.white);
                _beds[i] = pad;
            }
        }

        protected override void Tick(float dt)
        {
            for (var i = 0; i < _beds.Length; i++)
            {
                _rearm[i] -= dt;
                _squash[i] = Mathf.Max(0f, _squash[i] - dt);
                var s = _squash[i] / SquashSeconds;
                _mats[i].localPosition = new Vector3(0f, -0.01f - 0.2f * Mathf.Sin(s * Mathf.PI), 0f);
                if (Riding != _beds[i] || _rearm[i] > 0f) continue;
                _rearm[i] = RearmSeconds;
                _squash[i] = SquashSeconds;
                Bounces++;
                Sound(Cue.Spring, _beds[i].T.position, 0.6f);
                var up = Mathf.Sqrt(2f * Gravity * _height);
                var flight = up / Gravity + Mathf.Sqrt(2f * _height / (Gravity * FallFactor));
                // Para a próxima cama; da última, um pulinho de 2 m para fora.
                var from = Player.Body.position;
                var to = i + 1 < _beds.Length ? _beds[i + 1].T.position : _beds[i].T.position + transform.forward * 2.2f;
                var flat = to - from; flat.y = 0f;
                var v = flat / flight;
                Player.Launch(new Vector3(v.x, up, v.z));
                Sound(Cue.Spring, from, 0.6f);
                Burst.Play(transform, from, Color.white, 6, 2f, 0.3f, 0.1f, 4f, true);
            }
        }
    }
}
