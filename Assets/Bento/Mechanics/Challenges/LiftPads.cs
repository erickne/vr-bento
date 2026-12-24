using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Plataformas que sobem e descem ("liftpads") em fila ao longo de +z, cada uma meio tempo atrasada da vizinha:
    /// a escada "respira". Embaixo ficam no chão (0 m), em cima a h metros. Quem está em cima sobe junto.
    /// </summary>
    public sealed class LiftPads : Challenge
    {
        private const float PadSize = 1.6f;           // m de lado
        private const float RestShare = 0.25f;        // fração do ciclo parada em cada ponta (tempo para subir)

        private static readonly Color Top = new Color(0.45f, 0.75f, 0.95f);
        private static readonly Color Under = new Color(0.3f, 0.5f, 0.7f);

        private float _height = 2f, _period = 5f, _clock;
        private Pad[] _pads;
        private Transform[] _pistons;

        /// <summary>Altura (m) da plataforma i agora.</summary>
        public float HeightOf(int i) => _pads[i].T.localPosition.y;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 1, 12);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.2f), 1.6f, 3f);
            _height = Mathf.Clamp(args.GetFloat("h", 2f), 0.5f, 6f);
            _period = Mathf.Max(2f, args.GetFloat("period", 5f));
            _clock = args.GetFloat("offset", 0f);
            _pads = new Pad[n];
            _pistons = new Transform[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * gap), new Vector3(PadSize, 0.3f, PadSize), true, "Lift" + i);
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, -0.15f, 0f), new Vector3(PadSize, 0.3f, PadSize), Under);
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, 0.01f, 0f), new Vector3(PadSize * 0.85f, 0.02f, PadSize * 0.85f), Top);
                for (var k = 0; k < 2; k++) // setinhas de sobe-e-desce no topo
                {
                    var arrow = Art.Cone(pad.T, new Vector3((k - 0.5f) * 0.6f, 0.03f, 0f), new Vector3(0.35f, 0.35f, 0.05f), Color.white);
                    arrow.transform.localRotation = Quaternion.Euler(90f, 0f, k == 0 ? 0f : 180f);
                }
                _pistons[i] = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, ChallengeArt.Iron).transform;
                _pads[i] = pad;
            }
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
        }

        private void Pose()
        {
            for (var i = 0; i < _pads.Length; i++)
            {
                var t = Phase(_clock + i * _period * 0.5f, _period);
                // Parada embaixo, sobe, parada em cima, desce.
                float up;
                if (t < RestShare) up = 0f;
                else if (t < 0.5f) up = BiomeArt.Smooth((t - RestShare) / (0.5f - RestShare));
                else if (t < 0.5f + RestShare) up = 1f;
                else up = 1f - BiomeArt.Smooth((t - 0.5f - RestShare) / (0.5f - RestShare));
                var pos = _pads[i].T.localPosition;
                pos.y = up * _height;
                _pads[i].T.localPosition = pos;
                var bottom = -2f;
                var top = pos.y - 0.3f;
                _pistons[i].localPosition = new Vector3(pos.x, (top + bottom) * 0.5f, pos.z);
                _pistons[i].localScale = new Vector3(0.35f, Mathf.Max(0.05f, (top - bottom) * 0.5f), 0.35f);
            }
        }
    }
}
