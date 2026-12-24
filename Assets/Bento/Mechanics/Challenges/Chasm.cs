using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Abismo com pedras ("chasm"): um vão de span metros ao longo de +z e w de largura, com pedras de pisar no
    /// caminho. Cair é queda de verdade: 3 m abaixo da borda a criança volta à beira de onde saiu (um coração).
    /// A beira de cada lado vira ponto seguro.
    /// </summary>
    public sealed class Chasm : Challenge
    {
        private const float StoneSize = 1.3f;         // m de lado de cada pedra
        private const float MaxGap = 1.5f;            // m de vão entre pedras (pulo folgado: o corpo salta ~3 m)

        private float _span = 7f, _width = 4f;

        /// <summary>Topos (locais) das pedras de pisar.</summary>
        public Vector3[] Stones { get; private set; }

        protected override void Build(Params args)
        {
            _span = Mathf.Clamp(args.GetFloat("span", 7f), 2f, 16f);
            _width = Mathf.Clamp(args.GetFloat("w", 4f), 2f, 10f);
            var n = Mathf.Max(0, args.GetInt("stones", Mathf.CeilToInt((_span - MaxGap) / (StoneSize + MaxGap))));
            ChallengeArt.Abyss(transform, new Vector3(0f, 0f, _span * 0.5f), new Vector2(_width, _span));
            Stones = new Vector3[n];
            var step = _span / (n + 1);
            for (var i = 0; i < n; i++)
            {
                var top = new Vector3((i % 2 == 0 ? 0.3f : -0.3f), 0f, (i + 1) * step);
                var pad = AddPad(transform, top, new Vector3(StoneSize, 1f, StoneSize), false, "Stone" + i);
                ChallengeArt.FloatingRock(pad.T, StoneSize * 0.55f, ChallengeArt.Grass);
                Stones[i] = top;
            }
            // Bandeirinhas nas duas beiras: começo e fim do trecho perigoso.
            for (var e = 0; e < 2; e++)
                WindFlag.Create(transform, new Vector3(_width * 0.5f - 0.3f, 0f, e == 0 ? -0.3f : _span + 0.3f), 1.4f, ChallengeArt.Warn);
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            var z = transform.InverseTransformPoint(Player.Body.position).z;
            var y = transform.InverseTransformPoint(Player.Body.position).y;
            if (Player.Grounded && y > -0.3f && (z < -0.2f || z > _span + 0.2f)) SafePoint(Player.Body.position);
            FellInto(new Vector3(0f, 0f, _span * 0.5f), new Vector2(_width, _span));
        }
    }
}
