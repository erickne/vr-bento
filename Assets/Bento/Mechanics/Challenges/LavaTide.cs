using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Maré de lava ("lavatide"): um poço com pedras baixas e ilhas altas ao longo de +z. A lava fica baixa por low
    /// segundos (as pedras baixas aparecem), ronca e borbulha 2 s, sobe e cobre as pedras baixas por high segundos,
    /// e desce. Nas ilhas altas nunca chega. Quem fica na lava perde um coração.
    /// </summary>
    public sealed class LavaTide : Challenge
    {
        private const float LowLevel = -0.6f;         // m da lava baixa
        private const float HighLevel = 0.25f;        // m da lava alta (cobre as pedras baixas, topo 0)
        private const float IslandTop = 0.9f;         // m do topo das ilhas
        private const float RiseSeconds = 1.5f;       // s subindo ou descendo
        private const float WarnSeconds = 2f;         // s de ronco antes de subir
        private const float StoneSize = 1.4f;         // m

        private float _low = 5f, _high = 3f, _length = 9f, _width = 3f, _clock, _rumble;
        private Transform _lava;
        private ParticleSystem _bubbles;
        private Renderer[][] _lowStones;

        /// <summary>Altura da lava agora (m, local).</summary>
        public float Level { get; private set; } = LowLevel;
        /// <summary>A lava está avisando que vai subir?</summary>
        public bool Warning { get; private set; }

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 2, 10);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2f), 1.6f, 2.6f);
            _low = Mathf.Max(3f, args.GetFloat("low", 5f));
            _high = Mathf.Max(1.5f, args.GetFloat("high", 3f));
            _width = Mathf.Clamp(args.GetFloat("w", 3f), 2f, 6f);
            _clock = args.GetFloat("offset", 0f);
            _length = (n + 1) * gap;
            var center = new Vector3(0f, 0f, _length * 0.5f);
            _lava = new GameObject("Lava").transform;
            _lava.SetParent(transform, false);
            ChallengeArt.LavaSheet(_lava, center, new Vector2(_width, _length));
            _bubbles = ChallengeArt.Embers(_lava, center, new Vector2(_width, _length), 3f);
            AddPad(transform, new Vector3(0f, LowLevel - 0.2f, _length * 0.5f), new Vector3(_width, 1f, _length), false, "Bed");
            // Marca da maré alta nas paredes: risco laranja mostra até onde a lava chega.
            for (var s = -1; s <= 1; s += 2)
            {
                Art.Part(PrimitiveType.Cube, transform, new Vector3(s * (_width * 0.5f + 0.2f), -0.4f, _length * 0.5f), new Vector3(0.4f, 1.6f, _length), ChallengeArt.LavaCrust);
                BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, transform, new Vector3(s * (_width * 0.5f - 0.005f), HighLevel, _length * 0.5f), new Vector3(0.03f, 0.08f, _length), ChallengeArt.LavaBright));
            }
            var lows = new System.Collections.Generic.List<Renderer[]>();
            for (var i = 0; i < n; i++)
            {
                var z = (i + 1) * gap;
                var island = i % 2 == 1; // baixa, alta, baixa, alta...: sempre um descanso seguro por perto
                var top = island ? IslandTop : 0f;
                var size = island ? StoneSize * 1.2f : StoneSize;
                var pad = AddPad(transform, new Vector3(0f, top, z), new Vector3(size, top + 2f, size), false, (island ? "Island" : "Stone") + i);
                var rock = Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, -(top + 2f) * 0.5f, 0f), new Vector3(size, top + 2f, size), island ? ChallengeArt.Stone : ChallengeArt.StoneDark);
                if (island) Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, 0.01f, 0f), new Vector3(size * 0.9f, 0.02f, size * 0.9f), ChallengeArt.Grass);
                else lows.Add(rock.GetComponentsInChildren<Renderer>());
            }
            _lowStones = lows.ToArray();
            Pose(0f);
        }

        private float Cycle => _low + WarnSeconds + RiseSeconds + _high + RiseSeconds;

        protected override void Tick(float dt)
        {
            _clock += dt;
            var t = Mathf.Repeat(_clock, Cycle);
            float up;
            Warning = t >= _low && t < _low + WarnSeconds;
            if (t < _low + WarnSeconds) up = 0f;
            else if (t < _low + WarnSeconds + RiseSeconds) up = BiomeArt.Smooth((t - _low - WarnSeconds) / RiseSeconds);
            else if (t < _low + WarnSeconds + RiseSeconds + _high) up = 1f;
            else up = 1f - BiomeArt.Smooth((t - _low - WarnSeconds - RiseSeconds - _high) / RiseSeconds);
            Pose(up);
            BiomeArt.Rate(_bubbles, Warning ? 30f : 3f + up * 6f);
            _rumble -= dt;
            if (Warning && _rumble <= 0f) { _rumble = 0.6f; Sound(Cue.Rumble, transform.TransformPoint(new Vector3(0f, 0f, _length * 0.5f)), 0.5f); }
            // As pedras baixas piscam no aviso: "saia daqui".
            var blink = Warning && ChallengeArt.Blink((t - _low) / WarnSeconds);
            foreach (var r in _lowStones) if (blink) ChallengeArt.Tint(r, ChallengeArt.LavaBright); else ChallengeArt.Untint(r);
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.z < 0.3f) SafePoint(Player.Body.position);
            if (Mathf.Abs(local.x) < _width * 0.5f && local.z > 0.5f && local.z < _length - 0.5f && local.y < Level + 0.05f) Hurt(ChallengeArt.LavaBright);
        }

        private void Pose(float up)
        {
            Level = Mathf.Lerp(LowLevel, HighLevel, up);
            _lava.localPosition = new Vector3(0f, Level, 0f);
        }
    }
}
