using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bola gigante: de tempos em tempos rola pelo corredor (+z local). Antes ronca, a sombra aparece no alto e
    /// cai poeirinha. Encostar manda ao ponto seguro; quem fica nos nichos ao lado dos pilares escapa.
    /// </summary>
    public sealed class Boulder : MechanicBehaviour
    {
        private const float WarningSeconds = 1.4f;   // s de aviso antes de rolar
        private const float SinkSeconds = 0.6f;      // s para a bola afundar no buraco do fim
        private const float TouchMargin = 0.35f;     // m além do raio que já conta como encostar
        private const float PillarSize = 0.9f;       // m de lado de cada pilar
        private const float PillarHeight = 2.6f;     // m
        private const float DustRate = 18f;          // grãos por segundo no aviso

        private static readonly Color Rock = new Color(0.62f, 0.55f, 0.48f);
        private static readonly Color RockDark = new Color(0.45f, 0.39f, 0.34f);
        private static readonly Color Groove = new Color(0.4f, 0.35f, 0.3f);
        private static readonly Color Shade = new Color(0.22f, 0.2f, 0.2f);

        private float _length = 16f;                // m do corredor
        // Cartão 91: caroços quase dentro da bola (passam meio por cento do raio), senão rolando eles entravam no chão.
        private const float LumpAt = 0.78f;         // fração do raio até o centro dos caroços
        private float _radius = 1.2f;               // m da bola
        private float _speed = 6f;                  // m/s rolando
        private float _period = 7f;                 // s de um ciclo inteiro
        private float _clock;
        private Transform _ball;
        private Transform _spin;
        private Transform _shadow;
        private ParticleSystem _dust;
        private ParticleSystem _trail;
        private float _cooldown;
        private bool _wasWarning, _wasRolling;

        /// <summary>Verdadeiro no aviso antes de rolar.</summary>
        public bool Warning { get; private set; }
        /// <summary>Verdadeiro enquanto a bola rola.</summary>
        public bool Rolling { get; private set; }
        /// <summary>Distância já rolada, em metros.</summary>
        public float Travel { get; private set; }

        protected override void OnInit(Params args)
        {
            _length = Mathf.Max(4f, args.GetFloat("length", 16f));
            _radius = Mathf.Clamp(args.GetFloat("r", 1.2f), 0.5f, 3f);
            _speed = Mathf.Max(1f, args.GetFloat("speed", 6f));
            var roll = _length / _speed;
            _period = Mathf.Max(roll + WarningSeconds + SinkSeconds + 0.5f, args.GetFloat("period", 7f));
            _clock = args.GetFloat("offset", 0f);

            // Trilho rebaixado no chão e um buraco de pedra no fim, para onde a bola some.
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.015f, _length * 0.5f), new Vector3(_radius * 1.6f, 0.02f, _length), Groove);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.03f, _length), new Vector3(_radius * 2.3f, 0.02f, _radius * 2.3f), Shade);
            BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, transform, new Vector3(0f, 0f, _length), new Vector3(_radius * 2.9f, 0.8f, _radius * 2.9f), RockDark);
            // Pilares (esconderijos) ao lado do trilho, nas posições de hide=z1,z2 (metros).
            var hides = BiomeArt.List(args.GetString("hide", ""), 8);
            foreach (var z in hides)
            {
                if (z <= 0f || z >= _length) continue;
                foreach (var side in new[] { -1f, 1f })
                {
                    var x = side * (_radius + PillarSize * 0.5f + 0.8f);
                    var pillar = Art.Part(PrimitiveType.Cube, transform, new Vector3(x, PillarHeight * 0.5f, z), new Vector3(PillarSize, PillarHeight, PillarSize), Rock);
                    pillar.AddComponent<BoxCollider>();
                    if (Vida.On)
                    {
                        // Pilar macio: o colisor fica na peça de antes (sem desenho); a pedra de quina redonda e o capitel entram ao lado.
                        PecaMesh.Bare(pillar);
                        Art.Soft(RoundMesh.SoftBox(new Vector3(PillarSize, PillarHeight, PillarSize), 0.12f), transform, new Vector3(x, PillarHeight * 0.5f, z), Rock);
                        Art.Soft(RoundMesh.SoftBox(new Vector3(PillarSize * 1.25f, 0.2f, PillarSize * 1.25f), 0.08f), transform, new Vector3(x, PillarHeight + 0.1f, z), RockDark);
                        continue;
                    }
                    Art.Part(PrimitiveType.Cube, transform, new Vector3(x, PillarHeight + 0.1f, z), new Vector3(PillarSize * 1.25f, 0.2f, PillarSize * 1.25f), RockDark);
                }
            }
            // A bola: esfera com faixas mais escuras, para ver que está girando.
            _ball = new GameObject("Ball").transform;
            _ball.SetParent(transform, false);
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(_ball, false);
            // Bola leve de torno (16 lados): a esfera pronta custava 768 triângulos, e cada caroço outro tanto.
            if (Vida.On) PecaMesh.BallPart(_spin, Vector3.zero, Vector3.one * (_radius * 2f), Rock, 16, 8);
            else Art.Part(PrimitiveType.Sphere, _spin, Vector3.zero, Vector3.one * (_radius * 2f), Rock);
            Art.Part(PrimitiveType.Cylinder, _spin, Vector3.zero, new Vector3(_radius * 2.04f, _radius * 0.12f, _radius * 2.04f), RockDark);
            var band = Art.Part(PrimitiveType.Cylinder, _spin, Vector3.zero, new Vector3(_radius * 2.04f, _radius * 0.12f, _radius * 2.04f), RockDark).transform;
            band.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
            {
                var lump = Quaternion.Euler(i * 70f, i * 95f, 0f) * Vector3.forward * (_radius * LumpAt);
                if (Vida.On) PecaMesh.BallPart(_spin, lump, Vector3.one * (_radius * 0.45f), RockDark, 8, 4);
                else Art.Part(PrimitiveType.Sphere, _spin, lump, Vector3.one * (_radius * 0.45f), RockDark);
            }
            // Sombra no começo do trilho: cresce no aviso.
            _shadow = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.035f, 0f), new Vector3(_radius * 2f, 0.01f, _radius * 2f), Shade).transform;
            BiomeArt.NoShadow(_shadow.gameObject);
            _dust = BiomeArt.Particles(transform, new Vector3(0f, PillarHeight + 1.5f, 0f), new Color(0.75f, 0.68f, 0.58f, 0.9f), 0.14f, 1f, 0f, new Vector3(0.6f, -0.5f, 0.6f), _radius, 8f);
            _trail = BiomeArt.Particles(transform, Vector3.zero, new Color(0.8f, 0.72f, 0.6f, 0.8f), 0.35f, 0.8f, 0f, new Vector3(1.2f, 0.8f, 0.4f), _radius * 0.6f, 2f);
            Place(0f, false);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _clock += dt;
            _cooldown -= dt;
            var roll = _length / _speed;
            var t = Mathf.Repeat(_clock, _period);
            var start = _period - roll - SinkSeconds;
            Warning = t >= start - WarningSeconds && t < start;
            Rolling = t >= start && t < start + roll;
            var sinking = t >= start + roll;

            if (Warning && !_wasWarning) Game.Audio.Play(Cue.Rumble, transform.position, 0.8f);
            if (Rolling && !_wasRolling) Game.Audio.Play(Cue.Rumble, transform.position, 1f);
            _wasWarning = Warning;
            _wasRolling = Rolling;

            var warn = Warning ? (t - (start - WarningSeconds)) / WarningSeconds : 0f;
            BiomeArt.Rate(_dust, Warning ? DustRate : 0f);
            BiomeArt.Rate(_trail, Rolling ? 20f : 0f);
            _shadow.gameObject.SetActive(Warning || Rolling);
            var shadowSize = _radius * 2f * (Warning ? Mathf.Lerp(0.3f, 1f, BiomeArt.Smooth(warn)) : 1f);
            _shadow.localScale = new Vector3(shadowSize, 0.01f, shadowSize);

            if (Rolling)
            {
                Travel = (t - start) * _speed;
                Place(Travel, true);
                Touch();
            }
            else if (sinking)
            {
                Travel = _length;
                var f = BiomeArt.Smooth((t - start - roll) / SinkSeconds);
                Place(_length, true, f);
            }
            else
            {
                Travel = 0f;
                // Escondida no alto até a hora; no aviso desce do teto do corredor, balançando.
                var drop = Warning ? BiomeArt.EaseOut(warn) : 0f;
                _ball.gameObject.SetActive(Warning);
                _ball.localPosition = new Vector3(Mathf.Sin(Time.time * 30f) * 0.03f * drop, _radius + (1f - drop) * (PillarHeight + 2f), 0f);
            }
        }

        private void Place(float z, bool visible, float sink = 0f)
        {
            _ball.gameObject.SetActive(visible && sink < 0.99f);
            _ball.localPosition = new Vector3(0f, _radius - sink * _radius * 2.2f, z);
            _spin.localRotation = Quaternion.Euler(z / _radius * Mathf.Rad2Deg, 0f, 0f);
            _shadow.localPosition = new Vector3(0f, 0.035f, z);
            _trail.transform.localPosition = new Vector3(0f, 0.1f, z - _radius * 0.8f);
        }

        private void Touch()
        {
            if (Player == null || _cooldown > 0f) return;
            var reach = _radius + TouchMargin;
            if ((Player.Center - _ball.position).sqrMagnitude > reach * reach) return;
            _cooldown = 1f;
            Burst.Play(transform, Player.Center, new Color(0.8f, 0.72f, 0.6f), 14, 3f, 0.6f, 0.2f, 6f, true);
            Player.Respawn();
        }
    }
}
