using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Corredor de marretas de brinquedo ("hammers") ao longo de +z: cada marreta fica erguida, treme e pisca
    /// (tique-taque) por warn segundos, bate no chão sobre a faixa vermelha e sobe devagar. Só machuca quem está
    /// na faixa no instante da batida; esperar a marreta subir e passar é sempre possível (up segundos erguida).
    /// </summary>
    public sealed class Hammers : Challenge
    {
        private const float WarnSeconds = 1f;         // s tremendo antes de bater
        private const float SlamSeconds = 0.18f;      // s da batida
        private const float DownSeconds = 0.7f;       // s no chão
        private const float RiseSeconds = 1.2f;       // s subindo
        private const float StripeDepth = 1.3f;       // m da faixa de perigo ao longo do caminho
        private const float ArmLength = 3f;           // m do cabo
        private const float UpAngle = 80f;            // graus do cabo erguido
        private const float DownAngle = 25f;          // graus abaixo da horizontal: a cabeça encosta no chão
        private const float TickSeconds = 0.25f;

        private static readonly Color Head = new Color(0.95f, 0.35f, 0.3f);
        private static readonly Color HeadBand = new Color(1f, 0.85f, 0.3f);

        private float _width = 2.4f, _up = 2.5f, _clock, _tick;
        private Transform[] _arms;
        private Renderer[][] _heads;
        private Renderer[][] _stripes;
        private float[] _offsets;
        private bool[] _wasDown;
        private int _n;

        /// <summary>A marreta i está no chão (perigo) agora?</summary>
        public bool Down(int i) => State(i, out _) >= 2;
        /// <summary>A marreta i está avisando (vai bater)?</summary>
        public bool Warning(int i) => State(i, out _) == 1;

        protected override void Build(Params args)
        {
            _n = Mathf.Clamp(args.GetInt("n", 3), 1, 8);
            var gap = Mathf.Clamp(args.GetFloat("gap", 3f), 2f, 6f);
            _width = Mathf.Clamp(args.GetFloat("w", 2.4f), 1.6f, 4f);
            _up = Mathf.Max(1.5f, args.GetFloat("up", 2.5f));
            _clock = args.GetFloat("offset", 0f);
            _arms = new Transform[_n]; _heads = new Renderer[_n][]; _stripes = new Renderer[_n][]; _offsets = new float[_n]; _wasDown = new bool[_n];
            for (var i = 0; i < _n; i++)
            {
                var z = (i + 0.5f) * gap;
                _offsets[i] = i * Cycle * 0.37f;
                // Faixa no chão: o lugar onde a marreta bate, sempre à vista.
                var stripe = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.01f, z), new Vector3(_width, 0.02f, StripeDepth), ChallengeArt.Danger);
                BiomeArt.NoShadow(stripe);
                _stripes[i] = new[] { stripe.GetComponent<Renderer>() };
                for (var k = -1; k <= 1; k += 2)
                    Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.025f, z + k * StripeDepth * 0.5f), new Vector3(_width, 0.02f, 0.12f), ChallengeArt.Warn);
                // Poste ao lado e o cabo que gira em volta do eixo z (bate de lado para o meio do caminho).
                var side = _width * 0.5f + 0.5f;
                Art.Part(PrimitiveType.Cube, transform, new Vector3(side, 0.9f, z), new Vector3(0.4f, 1.8f, 0.4f), ChallengeArt.WoodDark);
                var arm = new GameObject("Arm" + i).transform;
                arm.SetParent(transform, false);
                arm.localPosition = new Vector3(side, 1.7f, z);
                Art.Part(PrimitiveType.Cube, arm, new Vector3(-ArmLength * 0.5f, 0f, 0f), new Vector3(ArmLength, 0.18f, 0.18f), ChallengeArt.Wood);
                var head = new GameObject("Head").transform;
                head.SetParent(arm, false);
                head.localPosition = new Vector3(-ArmLength + 0.3f, 0f, 0f);
                var body = Art.Part(PrimitiveType.Cylinder, head, Vector3.zero, new Vector3(1.1f, 0.6f, 1.1f), Head);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var band = Art.Part(PrimitiveType.Cylinder, head, Vector3.zero, new Vector3(1.14f, 0.12f, 1.14f), HeadBand);
                band.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _heads[i] = head.GetComponentsInChildren<Renderer>();
                _arms[i] = arm;
            }
        }

        private float Cycle => _up + WarnSeconds + SlamSeconds + DownSeconds + RiseSeconds;

        // 0 erguida, 1 aviso, 2 batendo, 3 no chão, 4 subindo; t = fração da fase.
        private int State(int i, out float t)
        {
            var c = Mathf.Repeat(_clock + _offsets[i], Cycle);
            if (c < _up) { t = c / _up; return 0; }
            c -= _up;
            if (c < WarnSeconds) { t = c / WarnSeconds; return 1; }
            c -= WarnSeconds;
            if (c < SlamSeconds) { t = c / SlamSeconds; return 2; }
            c -= SlamSeconds;
            if (c < DownSeconds) { t = c / DownSeconds; return 3; }
            c -= DownSeconds;
            t = c / RiseSeconds; return 4;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var warnNear = false;
            for (var i = 0; i < _n; i++)
            {
                var s = State(i, out var t);
                float lift = s switch
                {
                    0 => 1f,
                    1 => 1f,
                    2 => 1f - t * t,
                    3 => 0f,
                    _ => BiomeArt.Smooth(t),
                };
                var shake = s == 1 ? Mathf.Sin(t * 60f) * 4f * t : 0f;
                // Erguida: cabo quase em pé; no chão: cabo deitado, cabeça sobre a faixa.
                _arms[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(DownAngle, -UpAngle, lift) + shake);
                var down = s >= 2 && s <= 3;
                if (down && !_wasDown[i])
                {
                    var at = _arms[i].position + _arms[i].TransformVector(new Vector3(-ArmLength + 0.3f, 0f, 0f));
                    Sound(Cue.Hammer, at, 0.7f);
                    Burst.Play(transform, at + Vector3.down * 0.5f, Color.white, 10, 3f, 0.4f, 0.12f, 6f, true);
                }
                _wasDown[i] = down;
                if (s == 1)
                {
                    warnNear |= PlayerWithin(_arms[i].position, 7f);
                    if (ChallengeArt.Blink(t)) ChallengeArt.Tint(_heads[i], Color.white); else ChallengeArt.Untint(_heads[i]);
                }
                else ChallengeArt.Untint(_heads[i]);
                var stripeOn = s >= 1 && s <= 3;
                ChallengeArt.Tint(_stripes[i], stripeOn && (s > 1 || ChallengeArt.Blink(t)) ? ChallengeArt.Danger : Color.Lerp(ChallengeArt.Danger, ChallengeArt.StoneDark, 0.6f));
                if (s == 2 || (s == 3 && t < 0.3f))
                {
                    var z = _arms[i].localPosition.z;
                    if (FeetInside(transform, new Vector3(0f, 0.6f, z), new Vector3(_width + 0.3f, 1.6f, StripeDepth))) Strike(HeadBand);
                }
            }
            _tick -= dt;
            if (warnNear && _tick <= 0f) { _tick = TickSeconds; Sound(Cue.Tick, transform.position, 0.4f); }
        }
    }
}
