using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Chão que esquenta ("hotfloor"): fileiras de ladrilhos ao longo de +z, alternando dois grupos. Um grupo fica
    /// morno (laranja, chiado e tique) por warm segundos, quente (vermelho, machuca) por hot segundos, esfria, e aí
    /// é a vez do outro. Enquanto um grupo está quente o outro é seguro: dá para atravessar de fileira em fileira.
    /// </summary>
    public sealed class HotFloor : Challenge
    {
        private const float TileMeters = 1.5f;        // m de cada fileira ao longo do caminho
        private const float CoolSeconds = 1f;         // s com tudo frio entre um grupo e outro

        private static readonly Color Cool = new Color(0.6f, 0.55f, 0.52f);
        private static readonly Color Warm = new Color(1f, 0.6f, 0.2f);
        private static readonly Color Hot = new Color(0.95f, 0.22f, 0.12f);

        private float _warm = 1.5f, _hot = 1.5f, _clock, _tick;
        private Pad[] _rows;
        private Renderer[][] _looks;
        private ParticleSystem[] _steam;

        /// <summary>A fileira i está quente (machuca)?</summary>
        public bool IsHot(int i) => Stage(i % 2, out _) == 2;
        /// <summary>A fileira i está morna (vai esquentar)?</summary>
        public bool IsWarm(int i) => Stage(i % 2, out _) == 1;
        /// <summary>Quantas fileiras.</summary>
        public int Count => _rows.Length;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 6), 2, 16);
            var width = Mathf.Clamp(args.GetFloat("w", 3f), 1.5f, 6f);
            _warm = Mathf.Max(1f, args.GetFloat("warm", 1.5f));
            _hot = Mathf.Max(0.5f, args.GetFloat("hot", 1.5f));
            _clock = args.GetFloat("offset", 0f);
            _rows = new Pad[n]; _looks = new Renderer[n][]; _steam = new ParticleSystem[n];
            var cells = Mathf.Max(1, Mathf.RoundToInt(width / TileMeters));
            for (var i = 0; i < n; i++)
            {
                var tiles = new System.Collections.Generic.List<Renderer>();
                var pad = AddPad(transform, new Vector3(0f, 0.05f, (i + 0.5f) * TileMeters), new Vector3(width, 0.3f, TileMeters), false, "Row" + i);
                for (var c = 0; c < cells; c++)
                {
                    var x = (c + 0.5f) * width / cells - width * 0.5f;
                    tiles.Add(Art.Part(PrimitiveType.Cube, pad.T, new Vector3(x, -0.15f, 0f), new Vector3(width / cells - 0.06f, 0.3f, TileMeters - 0.06f), Cool).GetComponent<Renderer>());
                    // Grupo pintado por baixo da cor: bolinha (grupo 0) ou risco (grupo 1), para quem não lê.
                    if (i % 2 == 0) Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(x, 0.005f, 0f), new Vector3(0.35f, 0.01f, 0.35f), ChallengeArt.StoneDark);
                    else Art.Part(PrimitiveType.Cube, pad.T, new Vector3(x, 0.005f, 0f), new Vector3(0.5f, 0.01f, 0.12f), ChallengeArt.StoneDark);
                }
                _looks[i] = tiles.ToArray();
                _steam[i] = BiomeArt.Particles(pad.T, new Vector3(0f, 0.05f, 0f), new Color(1f, 0.9f, 0.8f, 0.6f), 0.25f, 1f, 0f, new Vector3(0.2f, 1f, 0.2f), width * 0.4f, -0.5f, 20);
                _rows[i] = pad;
            }
        }

        private float Cycle => 2f * (_warm + _hot + CoolSeconds);

        // 0 frio, 1 morno, 2 quente, para o grupo g; t = fração da fase.
        private int Stage(int group, out float t)
        {
            var c = Mathf.Repeat(_clock - group * Cycle * 0.5f, Cycle);
            if (c < _warm) { t = c / _warm; return 1; }
            if (c < _warm + _hot) { t = (c - _warm) / _hot; return 2; }
            t = 0f; return 0;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var warmNear = false;
            for (var i = 0; i < _rows.Length; i++)
            {
                var s = Stage(i % 2, out var t);
                var color = s == 2 ? Hot : s == 1 ? Color.Lerp(Cool, Warm, 0.4f + 0.6f * t) : Cool;
                if (s == 0) ChallengeArt.Untint(_looks[i]); else ChallengeArt.Tint(_looks[i], color);
                BiomeArt.Rate(_steam[i], s == 2 ? 20f : s == 1 ? 6f * t : 0f);
                if (s == 1) warmNear |= PlayerWithin(_rows[i].T.position, 4f);
                if (s == 2 && IsOn(_rows[i])) Strike(Hot);
            }
            if (Player != null && transform.InverseTransformPoint(Player.Body.position).z < 0f) SafePoint(Player.Body.position);
            _tick -= dt;
            if (warmNear && _tick <= 0f) { _tick = 0.4f; Sound(Cue.Sizzle, transform.position, 0.3f); Sound(Cue.Tick, transform.position, 0.3f); }
        }
    }
}
