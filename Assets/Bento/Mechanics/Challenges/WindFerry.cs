using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Corrente de vento entre ilhas ("windferry"): duas ilhas com um vão de gap metros (4,5 por padrão, longe
    /// demais para um pulo sozinho) e o vento a favor do cartão 60 ("tailwind") soprando por cima do vão, que estica
    /// o pulo até a outra ilha. Fitas e folhas mostram a corrente. Cair no vão custa um coração e volta à ilha.
    /// </summary>
    public sealed class WindFerry : Challenge
    {
        private const float IslandSize = 3.5f;        // m das ilhas

        private float _gap = 4.5f;

        /// <summary>O vento usado (do cartão 60), ou nulo se não estiver no catálogo.</summary>
        public GameObject Wind { get; private set; }

        protected override void Build(Params args)
        {
            _gap = Mathf.Clamp(args.GetFloat("gap", 4.5f), 2f, 8f);
            var force = Mathf.Clamp(args.GetFloat("force", 4f), 1f, 6f);
            var rise = Mathf.Clamp(args.GetFloat("rise", 0f), -1f, 1f);
            for (var e = 0; e < 2; e++)
            {
                var top = new Vector3(0f, e * rise, e == 0 ? -IslandSize * 0.5f : _gap + IslandSize * 0.5f);
                var pad = AddPad(transform, top, new Vector3(IslandSize, 1f, IslandSize), false, "Island" + e);
                ChallengeArt.FloatingRock(pad.T, IslandSize * 0.55f, ChallengeArt.Grass);
            }
            ChallengeArt.Abyss(transform, new Vector3(0f, -0.5f, _gap * 0.5f), new Vector2(IslandSize + 2f, _gap));
            // O vento cobre a beira das duas ilhas: quem pula já sai empurrado.
            Wind = SpawnPiece("tailwind", new Vector3(0f, 0f, -1.5f), 0f, System.FormattableString.Invariant($"length={_gap + 3f};width={IslandSize};force={force}"));
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (Player.Grounded && local.y > -0.3f && (local.z < -0.3f || local.z > _gap + 0.3f)) SafePoint(Player.Body.position);
            FellInto(new Vector3(0f, 0f, _gap * 0.5f), new Vector2(IslandSize + 2f, _gap));
        }
    }
}
