using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Elevador de correntes ("chainlift"): uma plataforma com grade baixa sobe h metros por correntes que passam numa
    /// roda lá em cima. Espera wait segundos embaixo, sino toca, sobe em seconds, espera em cima, desce.
    /// Quem está em cima vai junto; a grade não deixa cair de lado.
    /// </summary>
    public sealed class ChainLift : Challenge
    {
        private const float Size = 2f;                // m de lado da plataforma
        private const float RailHeight = 0.6f;        // m da grade
        private const float LinkMeters = 0.35f;       // m entre elos desenhados

        private float _height = 6f, _seconds = 4f, _wait = 3f, _clock;
        private Pad _deck;
        private Transform[] _chains;
        private Transform _wheel;
        private bool _wasMoving;

        /// <summary>Altura da plataforma agora (m).</summary>
        public float Height => _deck.T.localPosition.y;

        protected override void Build(Params args)
        {
            _height = Mathf.Clamp(args.GetFloat("h", 6f), 1f, 20f);
            _seconds = Mathf.Clamp(args.GetFloat("seconds", 4f), 1.5f, 15f);
            _wait = Mathf.Max(1.5f, args.GetFloat("wait", 3f));
            _clock = args.GetFloat("offset", 0f);
            _deck = AddPad(transform, Vector3.zero, new Vector3(Size, 0.3f, Size), true, "Deck");
            Art.Part(PrimitiveType.Cube, _deck.T, new Vector3(0f, -0.15f, 0f), new Vector3(Size, 0.3f, Size), ChallengeArt.Iron);
            ChallengeArt.Plank(_deck.T, new Vector3(0f, 0.01f, 0f), new Vector3(Size * 0.9f, 0.02f, Size * 0.9f), ChallengeArt.Wood);
            // Grade nos lados x; frente e trás abertas para entrar e sair (+z/-z).
            for (var s = -1; s <= 1; s += 2)
            {
                var rail = AddPad(_deck.T, new Vector3(s * Size * 0.5f, RailHeight, 0f), new Vector3(0.1f, RailHeight, Size), true, "Rail");
                Art.Part(PrimitiveType.Cube, rail.T, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.08f, Size), ChallengeArt.Warn);
                for (var k = -1; k <= 1; k++)
                    Art.Part(PrimitiveType.Cube, rail.T, new Vector3(0f, -RailHeight * 0.5f, k * Size * 0.45f), new Vector3(0.06f, RailHeight, 0.06f), ChallengeArt.Warn);
            }
            // Pórtico com a roda no alto.
            var top = _height + 1.8f;
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, transform, new Vector3(s * (Size * 0.5f + 0.4f), top * 0.5f - 1f, 0f), new Vector3(0.35f, top + 2f, 0.35f), ChallengeArt.WoodDark);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, top, 0f), new Vector3(Size + 1.2f, 0.35f, 0.5f), ChallengeArt.WoodDark);
            _wheel = new GameObject("Wheel").transform;
            _wheel.SetParent(transform, false);
            _wheel.localPosition = new Vector3(0f, top - 0.5f, 0f);
            var rim = Art.Part(PrimitiveType.Cylinder, _wheel, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), ChallengeArt.Iron);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Art.Part(PrimitiveType.Cube, _wheel, Vector3.zero, new Vector3(0.1f, 0.75f, 0.1f), ChallengeArt.Danger);
            _chains = new Transform[2];
            for (var s = 0; s < 2; s++) _chains[s] = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.05f, ChallengeArt.Iron).transform;
            Pose(0f);
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var cycle = 2f * (_wait + _seconds);
            var t = Mathf.Repeat(_clock, cycle);
            float up;
            if (t < _wait) up = 0f;
            else if (t < _wait + _seconds) up = BiomeArt.Smooth((t - _wait) / _seconds);
            else if (t < 2f * _wait + _seconds) up = 1f;
            else up = 1f - BiomeArt.Smooth((t - 2f * _wait - _seconds) / _seconds);
            var moving = up > 0.001f && up < 0.999f;
            if (moving && !_wasMoving) Sound(Cue.Gong, _deck.T.position, 0.35f);
            _wasMoving = moving;
            Pose(up);
            if (moving && Mathf.Repeat(_clock, 0.5f) < dt) Sound(Cue.Clank, _deck.T.position, 0.15f);
        }

        private void Pose(float up)
        {
            var y = up * _height;
            _deck.T.localPosition = new Vector3(0f, y, 0f);
            _wheel.localRotation = Quaternion.Euler(y / 0.4f * Mathf.Rad2Deg, 0f, 0f);
            var top = _wheel.localPosition;
            for (var s = 0; s < 2; s++)
            {
                var x = (s * 2 - 1) * Size * 0.3f;
                ChallengeArt.Stretch(_chains[s], new Vector3(x * 0.4f, top.y, 0f), new Vector3(x, y + 0.05f, 0f), 0.05f);
            }
        }
    }
}
