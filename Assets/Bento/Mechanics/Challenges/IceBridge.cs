using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte de gelo que derrete ("icebridge"), em blocos ao longo de +z. Cada bloco derrete só enquanto a criança
    /// está em cima: afina, escurece, pinga e estala na metade. Em melt segundos parado no mesmo bloco ele cai;
    /// andando, nenhum chega lá. Sem ninguém, o gelo volta a crescer, e o bloco que caiu congela de novo.
    /// </summary>
    public sealed class IceBridge : Challenge
    {
        private const float BlockMeters = 1.25f;      // m de cada bloco
        private const float Thickness = 0.4f;         // m do bloco inteiro
        private const float FreezePerSecond = 0.25f;  // fração que volta por segundo sem ninguém
        private const float RefreezeSeconds = 4f;     // s até o bloco caído voltar

        private static readonly Color Frost = new Color(0.86f, 0.95f, 1f);
        private static readonly Color Melted = new Color(0.45f, 0.7f, 0.92f);

        private float _width = 1.8f, _melt = 2.5f;
        private Pad[] _blocks;
        private Transform[] _looks;
        private Renderer[][] _paint;
        private float[] _wear, _gone;
        private bool[] _cracked;
        private ParticleSystem[] _drips;

        /// <summary>Quanto o bloco i derreteu (0 inteiro, 1 cai).</summary>
        public float Wear(int i) => _wear[i];
        /// <summary>O bloco i ainda segura?</summary>
        public bool Holds(int i) => _blocks[i].Solid;
        /// <summary>Quantos blocos.</summary>
        public int Count => _blocks.Length;

        protected override void Build(Params args)
        {
            var length = Mathf.Clamp(args.GetFloat("length", 8f), 2f, 20f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1f, 3f);
            _melt = Mathf.Clamp(args.GetFloat("melt", 2.5f), 1f, 10f);
            var n = Mathf.Max(2, Mathf.RoundToInt(length / BlockMeters));
            var seg = length / n;
            _blocks = new Pad[n]; _looks = new Transform[n]; _paint = new Renderer[n][];
            _wear = new float[n]; _gone = new float[n]; _cracked = new bool[n]; _drips = new ParticleSystem[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * seg), new Vector3(_width, Thickness, seg - 0.05f), false, "Ice" + i);
                var look = new GameObject("Look").transform;
                look.SetParent(pad.T, false);
                Art.Part(PrimitiveType.Cube, look, new Vector3(0f, -0.5f, 0f), new Vector3(_width, 1f, seg - 0.06f), Frost);
                // Brilhos brancos no topo: lê como gelo, não como pedra azul.
                Art.Part(PrimitiveType.Cube, look, new Vector3(-_width * 0.2f, 0.01f, -seg * 0.15f), new Vector3(_width * 0.35f, 0.02f, 0.06f), Color.white).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                Art.Part(PrimitiveType.Cube, look, new Vector3(_width * 0.15f, 0.01f, seg * 0.2f), new Vector3(_width * 0.25f, 0.02f, 0.05f), Color.white).transform.localRotation = Quaternion.Euler(0f, -20f, 0f);
                look.localScale = new Vector3(1f, Thickness, 1f);
                _looks[i] = look;
                _paint[i] = look.GetComponentsInChildren<Renderer>();
                _drips[i] = BiomeArt.Particles(pad.T, new Vector3(0f, -Thickness, 0f), new Color(0.6f, 0.85f, 1f, 0.9f), 0.07f, 0.8f, 0f, new Vector3(0.05f, -0.5f, 0.05f), _width * 0.35f, 9f, 8);
                _blocks[i] = pad;
            }
        }

        protected override void Tick(float dt)
        {
            for (var i = 0; i < _blocks.Length; i++)
            {
                var pad = _blocks[i];
                if (!pad.Solid)
                {
                    _gone[i] += dt;
                    var grow = Mathf.Clamp01((_gone[i] - RefreezeSeconds) / 0.8f);
                    _looks[i].localScale = new Vector3(1f, Thickness * Mathf.Max(0.05f, grow), 1f);
                    pad.T.gameObject.SetActive(grow > 0f);
                    if (grow >= 1f && !IsOn(pad))
                    {
                        pad.Solid = true; _wear[i] = 0f; _cracked[i] = false;
                        Sound(Cue.Chime, pad.T.position, 0.25f);
                    }
                    ChallengeArt.Untint(_paint[i]);
                    continue;
                }
                var on = Riding == pad;
                _wear[i] = on ? _wear[i] + dt / _melt : Mathf.Max(0f, _wear[i] - dt * FreezePerSecond);
                BiomeArt.Rate(_drips[i], on ? 10f : _wear[i] > 0.2f ? 2f : 0f);
                if (_wear[i] >= 0.5f && !_cracked[i]) { _cracked[i] = true; Sound(Cue.Crack, pad.T.position, 0.45f); }
                if (_wear[i] < 0.3f) _cracked[i] = false;
                var w = _wear[i];
                _looks[i].localScale = new Vector3(1f - 0.08f * w, Thickness * (1f - 0.65f * w), 1f - 0.08f * w);
                // Cor em degraus (não um material por quadro): azul mais fundo quanto mais derreteu.
                var step = Mathf.Floor(w * 4f) / 4f;
                if (step <= 0f) ChallengeArt.Untint(_paint[i]); else ChallengeArt.Tint(_paint[i], Color.Lerp(Frost, Melted, step));
                if (w >= 1f)
                {
                    pad.Solid = false; _gone[i] = 0f;
                    Sound(Cue.Splash, pad.T.position, 0.5f);
                    Burst.Play(transform, pad.T.position, Frost, 10, 2.5f, 0.6f, 0.16f, 9f);
                    BiomeArt.Rate(_drips[i], 0f);
                }
            }
        }
    }
}
