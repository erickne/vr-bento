using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Vento de lado sobre o vazio ("voidwind"): uma passarela de w metros (1,6) sobre o abismo, ao longo de +z, com a
    /// rajada do cartão 60 ("gust") soprando de lado (+x) em ciclos. A rajada avisa (bandeira e chiado) antes de
    /// soprar; a criança atravessa na pausa (off segundos) ou segura andando contra o vento (força menor que o passo).
    /// Cair custa um coração e volta à beira.
    /// </summary>
    public sealed class VoidWind : Challenge
    {
        private float _length = 10f, _width = 1.2f;

        /// <summary>A rajada que sopra aqui (do cartão 60), ou nulo se não estiver no catálogo.</summary>
        public Gust Wind { get; private set; }

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 10f), 4f, 24f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.6f), 0.8f, 3f);
            var force = Mathf.Clamp(args.GetFloat("force", 2f), 0.5f, 3f);
            var on = args.GetFloat("on", 1.5f);
            var off = args.GetFloat("off", 3f);
            ChallengeArt.Abyss(transform, new Vector3(0f, -0.5f, _length * 0.5f), new Vector2(_width + 6f, _length));
            var beam = AddPad(transform, new Vector3(0f, 0f, _length * 0.5f), new Vector3(_width, 0.4f, _length), false, "Walk");
            Art.Part(PrimitiveType.Cube, beam.T, new Vector3(0f, -0.2f, 0f), new Vector3(_width, 0.4f, _length), ChallengeArt.Stone);
            for (var z = 0.5f; z < _length; z += 1f)
                BiomeArt.NoShadow(Art.Part(PrimitiveType.Cube, beam.T, new Vector3(0f, 0.005f, z - _length * 0.5f), new Vector3(_width * 0.9f, 0.01f, 0.06f), ChallengeArt.StoneDark));
            var gust = SpawnPiece("gust", Vector3.zero, 0f, System.FormattableString.Invariant($"length={_length};width={_width + 2f};force={force};on={on};off={off}"));
            Wind = gust != null ? gust.GetComponent<Gust>() : null;
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (Player.Grounded && local.y > -0.3f && (local.z < -0.3f || local.z > _length + 0.3f)) SafePoint(Player.Body.position);
            FellInto(new Vector3(0f, 0f, _length * 0.5f), new Vector2(_width + 6f, _length));
        }
    }
}
