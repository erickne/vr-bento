using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte invisível ("ghostbridge") sobre o vazio, ao longo de +z: as tábuas estão sempre lá (dá para pisar), mas
    /// só aparecem a reveal metros da criança, com poeirinha brilhante subindo delas. Longe, só brilhinhos fracos
    /// mostram a direção.
    /// Cair custa um coração e volta à beira.
    /// </summary>
    public sealed class GhostBridge : Challenge
    {
        private const float PlankDepth = 1f;          // m de cada tábua
        private const float FadeMeters = 1.2f;        // m em que a tábua vai de apagada a acesa

        private static readonly Color Ghost = new Color(0.7f, 0.85f, 1f);

        private float _length = 8f, _width = 1.6f, _reveal = 3f;
        private Pad[] _planks;
        private Transform[] _looks;
        private ParticleSystem[] _dust;
        private float[] _shown;

        /// <summary>Quanto a tábua i está visível (0 a 1).</summary>
        public float Shown(int i) => _shown[i];
        /// <summary>Quantas tábuas.</summary>
        public int Count => _planks.Length;

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 2f, 20f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.6f), 1f, 3f);
            _reveal = Mathf.Clamp(args.GetFloat("reveal", 3f), 1.5f, 8f);
            var n = Mathf.Max(2, Mathf.RoundToInt(_length / PlankDepth));
            var seg = _length / n;
            ChallengeArt.Abyss(transform, new Vector3(0f, -0.5f, _length * 0.5f), new Vector2(_width + 3f, _length));
            _planks = new Pad[n]; _looks = new Transform[n]; _dust = new ParticleSystem[n]; _shown = new float[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * seg), new Vector3(_width, 0.15f, seg - 0.05f), false, "Ghost" + i);
                var look = ChallengeArt.Plank(pad.T, Vector3.zero, new Vector3(_width, 0.14f, seg - 0.08f), Ghost);
                BiomeArt.Glowing(look);
                look.transform.localScale = new Vector3(1f, 0.01f, 1f);
                look.SetActive(false);
                _looks[i] = look.transform;
                _dust[i] = BiomeArt.Particles(pad.T, new Vector3(0f, 0.05f, 0f), new Color(0.85f, 0.95f, 1f, 0.9f), 0.08f, 1.2f, 0.4f, new Vector3(0.1f, 0.5f, 0.1f), _width * 0.35f, -0.1f, 12);
                _planks[i] = pad;
            }
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            var feet = Player.Body.position;
            for (var i = 0; i < _planks.Length; i++)
            {
                var d = Vector3.Distance(feet, _planks[i].T.position);
                var target = Mathf.Clamp01((_reveal + FadeMeters - d) / FadeMeters);
                var before = _shown[i];
                _shown[i] = Mathf.MoveTowards(_shown[i], target, dt * 3f);
                if (before < 0.5f && _shown[i] >= 0.5f) Sound(Cue.Chime, _planks[i].T.position, 0.15f);
                var on = _shown[i] > 0.01f;
                if (_looks[i].gameObject.activeSelf != on) _looks[i].gameObject.SetActive(on);
                if (on) _looks[i].localScale = new Vector3(1f, Mathf.Max(0.01f, _shown[i]), 1f);
                BiomeArt.Rate(_dust[i], 0.4f + _shown[i] * 8f);
            }
            var local = transform.InverseTransformPoint(feet);
            if (Player.Grounded && local.y > -0.3f && (local.z < -0.3f || local.z > _length + 0.3f)) SafePoint(feet);
            FellInto(new Vector3(0f, 0f, _length * 0.5f), new Vector2(_width + 3f, _length));
        }
    }
}
