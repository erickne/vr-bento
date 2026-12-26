using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Corredor de serrinhas de brinquedo ("sawrun") ao longo de +z: discos de dentes macios (espuma) correm de um
    /// lado ao outro do caminho num trilho marcado no chão. Em cada lado param rest segundos; antes de sair piscam
    /// e fazem tique. Encostar custa um coração. Os trilhos ficam à vista para a criança ver por onde passam.
    /// </summary>
    public sealed class SawRun : Challenge
    {
        private const float Radius = 0.6f;            // m do disco (grande para ser visto de longe)
        private const float ToothAt = 0.82f;          // fração do raio até o centro dos dentes: rodando, não entram no chão (cartão 91)
        private const float WarnSeconds = 0.8f;       // s piscando antes de sair do lado
        private const float TickSeconds = 0.25f;
        private const float SpinDegrees = 540f;       // graus por segundo do disco

        private static readonly Color Disc = new Color(0.85f, 0.88f, 0.95f);
        private static readonly Color Teeth = new Color(1f, 0.55f, 0.25f);
        private static readonly Color Track = new Color(0.35f, 0.35f, 0.42f);

        private float _width = 3f, _speed = 2f, _rest = 1.6f, _clock, _tick;
        private Transform[] _saws, _discs;
        private Renderer[][] _looks;
        private float[] _offsets;
        private int _n;

        /// <summary>Lado a lado do disco i agora: -1 esquerda, 1 direita.</summary>
        public float Side(int i) => _saws[i].localPosition.x / (_width * 0.5f);
        /// <summary>O disco i está avisando que vai sair?</summary>
        public bool Warning(int i) { Where(i, out var w); return w; }

        protected override void Build(Params args)
        {
            _n = Mathf.Clamp(args.GetInt("n", 3), 1, 8);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.5f), 1.8f, 5f);
            _width = Mathf.Clamp(args.GetFloat("w", 3f), 2f, 5f);
            _speed = Mathf.Clamp(args.GetFloat("speed", 2f), 0.8f, 4f);
            _rest = Mathf.Max(1f, args.GetFloat("rest", 1.6f));
            _clock = args.GetFloat("offset", 0f);
            _saws = new Transform[_n]; _discs = new Transform[_n]; _looks = new Renderer[_n][]; _offsets = new float[_n];
            for (var i = 0; i < _n; i++)
            {
                var z = (i + 0.5f) * gap;
                _offsets[i] = i * 0.5f * Cycle;
                // Trilho: canaleta escura com pontas amarelas onde o disco para.
                BiomeArt.NoShadow(Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.01f, z), new Vector3(_width + Radius * 2f, 0.02f, 0.3f), Track));
                for (var s = -1; s <= 1; s += 2)
                    BiomeArt.NoShadow(Art.Part(PrimitiveType.Cylinder, transform, new Vector3(s * (_width * 0.5f + Radius), 0.015f, z), new Vector3(0.5f, 0.015f, 0.5f), ChallengeArt.Warn));
                var saw = new GameObject("Saw" + i).transform;
                saw.SetParent(transform, false);
                saw.localPosition = new Vector3(-_width * 0.5f - Radius, Radius, z);
                var disc = new GameObject("Disc").transform;
                disc.SetParent(saw, false);
                var face = Art.Part(PrimitiveType.Cylinder, disc, Vector3.zero, new Vector3(Radius * 2f, 0.05f, Radius * 2f), Disc);
                face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (var k = 0; k < 8; k++)
                {
                    var a = k * Mathf.PI / 4f;
                    var tooth = Art.Part(PrimitiveType.Sphere, disc, new Vector3(Mathf.Cos(a) * Radius * ToothAt, Mathf.Sin(a) * Radius * ToothAt, 0f), Vector3.one * 0.22f, Teeth);
                    tooth.name = "Tooth";
                }
                Art.Part(PrimitiveType.Sphere, disc, Vector3.zero, new Vector3(0.25f, 0.25f, 0.14f), ChallengeArt.Danger);
                _discs[i] = disc;
                _looks[i] = disc.GetComponentsInChildren<Renderer>();
                _saws[i] = saw;
            }
        }

        private float Travel => (_width + Radius * 2f) / _speed;
        private float Cycle => 2f * (_rest + Travel);

        // Posição de -1 a 1 do disco i, e se está no aviso de saída.
        private float Where(int i, out bool warning)
        {
            var t = Mathf.Repeat(_clock + _offsets[i], Cycle);
            var half = _rest + Travel;
            var leg = t < half ? t : t - half;
            var dir = t < half ? 1f : -1f;
            warning = leg < _rest && leg >= _rest - WarnSeconds;
            var f = leg < _rest ? 0f : BiomeArt.Smooth((leg - _rest) / Travel);
            return -dir + 2f * dir * f;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var warnNear = false;
            for (var i = 0; i < _n; i++)
            {
                var x = Where(i, out var warning);
                var pos = _saws[i].localPosition;
                var moving = Mathf.Abs(pos.x - x * (_width * 0.5f + Radius)) > 0.0001f;
                pos.x = x * (_width * 0.5f + Radius);
                _saws[i].localPosition = pos;
                _discs[i].localRotation = Quaternion.Euler(0f, 0f, -_clock * SpinDegrees * (moving ? 1f : 0.3f));
                if (warning)
                {
                    warnNear |= PlayerWithin(_saws[i].position, 7f);
                    if (ChallengeArt.Blink(Mathf.Repeat(_clock, 1f))) ChallengeArt.Tint(_looks[i], Color.white); else ChallengeArt.Untint(_looks[i]);
                }
                else ChallengeArt.Untint(_looks[i]);
                if (moving && Mathf.Repeat(_clock + i * 0.3f, 0.9f) < Time.deltaTime && PlayerWithin(_saws[i].position, 8f)) Sound(Cue.Saw, _saws[i].position, 0.3f);
                if (Touches(_saws[i].position, Radius * 0.85f)) Strike(Teeth, _saws[i].position);
            }
            _tick -= dt;
            if (warnNear && _tick <= 0f) { _tick = TickSeconds; Sound(Cue.Tick, transform.position, 0.35f); }
        }
    }
}
