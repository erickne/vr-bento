using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Dirigível ("airship"): um balão gordo com hélice e um convés de madeira com grade nos lados. Parte do píer em
    /// z=0, faz um arco subindo arc metros e chega a (dx, dy, dz) em seconds segundos, espera wait e volta pelo mesmo
    /// caminho. Toca o sino ao sair. O convés carrega quem está em cima.
    /// </summary>
    public sealed class Airship : Challenge
    {
        private const float DeckWidth = 2.4f;         // m
        private const float DeckLength = 3.6f;        // m
        private const float BalloonAbove = 3.2f;      // m do convés ao meio do balão
        private const float RailHeight = 0.6f;        // m

        private static readonly Color Envelope = new Color(0.98f, 0.55f, 0.4f);
        private static readonly Color Stripe = new Color(1f, 0.9f, 0.55f);

        private float _dx, _dy = 2f, _dz = 14f, _arc = 2f, _seconds = 8f, _wait = 3f, _clock;
        private const float BalloonBreathe = 0.02f;  // fração que o balão incha e desincha
        private Transform _ship, _prop;
        private bool _wasMoving;

        /// <summary>Quanto da viagem foi feito (0 píer, 1 destino).</summary>
        public float Progress { get; private set; }

        protected override void Build(Params args)
        {
            _dx = Mathf.Clamp(args.GetFloat("dx", 0f), -30f, 30f);
            _dy = Mathf.Clamp(args.GetFloat("dy", 2f), -10f, 12f);
            _dz = Mathf.Clamp(args.GetFloat("dz", 14f), 4f, 40f);
            _arc = Mathf.Clamp(args.GetFloat("arc", 2f), 0f, 6f);
            _seconds = Mathf.Clamp(args.GetFloat("seconds", 8f), 3f, 30f);
            _wait = Mathf.Max(2f, args.GetFloat("wait", 3f));
            _clock = args.GetFloat("offset", 0f);
            _ship = new GameObject("Ship").transform;
            _ship.SetParent(transform, false);
            var deck = AddPad(_ship, Vector3.zero, new Vector3(DeckWidth, 0.3f, DeckLength), true, "Deck");
            Art.Part(PrimitiveType.Cube, deck.T, new Vector3(0f, -0.2f, 0f), new Vector3(DeckWidth, 0.4f, DeckLength), ChallengeArt.WoodDark);
            var planks = 5;
            for (var i = 0; i < planks; i++)
                ChallengeArt.Plank(deck.T, new Vector3(0f, 0.005f, (i + 0.5f) * DeckLength / planks - DeckLength * 0.5f), new Vector3(DeckWidth * 0.96f, 0.02f, DeckLength / planks - 0.04f), i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight);
            for (var s = -1; s <= 1; s += 2)
            {
                var rail = AddPad(_ship, new Vector3(s * DeckWidth * 0.5f, RailHeight, 0f), new Vector3(0.1f, RailHeight, DeckLength), true, "Rail");
                Art.Part(PrimitiveType.Cube, rail.T, Vector3.zero, new Vector3(0.1f, 0.08f, DeckLength), ChallengeArt.Warn);
                for (var k = -1; k <= 1; k++)
                    Art.Part(PrimitiveType.Cube, rail.T, new Vector3(0f, -RailHeight * 0.5f, k * DeckLength * 0.45f), new Vector3(0.06f, RailHeight, 0.06f), ChallengeArt.Warn);
                // Cordas do convés até o balão.
                for (var e = -1; e <= 1; e += 2)
                    ChallengeArt.Line(_ship, new Vector3(s * DeckWidth * 0.45f, 0.6f, e * DeckLength * 0.4f), new Vector3(s * 0.9f, BalloonAbove - 1f, e * DeckLength * 0.35f), 0.03f, ChallengeArt.Rope);
            }
            // Balão em bola leve que respira devagar (com a vida ligada); a esfera pronta custava 768 triângulos cada.
            var balloon = (Vida.On
                ? PecaMesh.BallPart(_ship, new Vector3(0f, BalloonAbove, 0f), new Vector3(2.6f, 2.2f, 5.4f), Envelope, 16, 8)
                : Art.Part(PrimitiveType.Sphere, _ship, new Vector3(0f, BalloonAbove, 0f), new Vector3(2.6f, 2.2f, 5.4f), Envelope)).transform;
            BiomeArt.NoShadow(balloon.gameObject);
            if (Vida.On)
            {
                Vida.Mark(balloon.gameObject, Vida.Kind.Breathe, BalloonBreathe, 0.5f);
                Vida.Mark(PecaMesh.BallPart(_ship, new Vector3(0f, BalloonAbove, 0f), new Vector3(2.65f, 0.4f, 5.45f), Stripe, 16, 6), Vida.Kind.Breathe, BalloonBreathe, 0.5f);
            }
            else Art.Part(PrimitiveType.Sphere, _ship, new Vector3(0f, BalloonAbove, 0f), new Vector3(2.65f, 0.4f, 5.45f), Stripe);
            for (var s = -1; s <= 1; s += 2) // lemes na traseira
                Art.Part(PrimitiveType.Cube, _ship, new Vector3(s * 0.7f, BalloonAbove + 0.3f, -2.6f), new Vector3(0.6f, 0.06f, 0.9f), Stripe).transform.localRotation = Quaternion.Euler(0f, 0f, s * 30f);
            _prop = new GameObject("Prop").transform;
            _prop.SetParent(_ship, false);
            _prop.localPosition = new Vector3(0f, BalloonAbove - 0.6f, -2.9f);
            for (var k = 0; k < 2; k++)
                Art.Part(PrimitiveType.Cube, _prop, Vector3.zero, new Vector3(1.2f, 0.15f, 0.05f), ChallengeArt.WoodDark).transform.localRotation = Quaternion.Euler(0f, 0f, k * 90f);
            Shadow(_ship, 1.6f);
            // Píer de saída (fixo).
            var pier = AddPad(transform, new Vector3(0f, 0f, -DeckLength * 0.5f - 1.2f), new Vector3(2f, 0.5f, 2.4f), false, "Pier");
            Art.Part(PrimitiveType.Cube, pier.T, new Vector3(0f, -0.25f, 0f), new Vector3(2f, 0.5f, 2.4f), ChallengeArt.Wood);
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cylinder, pier.T, new Vector3(s * 0.9f, -1.5f, 0f), new Vector3(0.2f, 1.3f, 0.2f), ChallengeArt.WoodDark);
            Pose(0f);
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var cycle = 2f * (_wait + _seconds);
            var t = Mathf.Repeat(_clock, cycle);
            float p;
            if (t < _wait) p = 0f;
            else if (t < _wait + _seconds) p = BiomeArt.Smooth((t - _wait) / _seconds);
            else if (t < 2f * _wait + _seconds) p = 1f;
            else p = 1f - BiomeArt.Smooth((t - 2f * _wait - _seconds) / _seconds);
            var moving = p > 0.001f && p < 0.999f;
            if (moving && !_wasMoving) Sound(Cue.Gong, _ship.position, 0.45f);
            _wasMoving = moving;
            _prop.localRotation = Quaternion.Euler(0f, 0f, _clock * (moving ? 720f : 90f));
            Pose(p);
        }

        private void Pose(float p)
        {
            Progress = p;
            var end = new Vector3(_dx, _dy, _dz);
            var pos = Vector3.Lerp(Vector3.zero, end, p) + Vector3.up * (_arc * 4f * p * (1f - p)) + Vector3.up * Mathf.Sin(_clock * 1.2f) * 0.08f;
            _ship.localPosition = pos;
            var flat = end; flat.y = 0f;
            var yaw = flat.sqrMagnitude > 0.01f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg : 0f;
            _ship.localRotation = Quaternion.Euler(0f, yaw * Mathf.Clamp01(p * 6f) * Mathf.Clamp01((1f - p) * 6f), 0f);
        }
    }
}
