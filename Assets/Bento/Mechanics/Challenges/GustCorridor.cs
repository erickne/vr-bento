using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Túnel de vento com obstáculos ("gustcorridor"): o vento contra do cartão 60 ("headwind") sopra o corredor
    /// inteiro (+z) e deixa a criança lenta; no caminho há blocos baixos para pular e pilares em zigue-zague para
    /// contornar. Não há vão nem perigo: o desafio é andar contra o vento sem perder o ritmo.
    /// </summary>
    public sealed class GustCorridor : Challenge
    {
        private const float BlockEvery = 3f;          // m entre obstáculos
        private const float BlockHeight = 0.5f;       // m dos blocos de pular (um pulo pequeno)

        private static readonly Color Block = new Color(0.55f, 0.7f, 0.9f);

        private float _length = 12f;

        /// <summary>O túnel de vento usado (do cartão 60), ou nulo se não estiver no catálogo.</summary>
        public GameObject Tunnel { get; private set; }

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 12f), 6f, 30f);
            var width = Mathf.Clamp(args.GetFloat("w", 3f), 2f, 6f);
            var force = Mathf.Clamp(args.GetFloat("force", 1.2f), 0.3f, 2.5f);
            var floor = AddPad(transform, new Vector3(0f, 0f, _length * 0.5f), new Vector3(width + 1f, 0.3f, _length), false, "Floor");
            Art.Part(PrimitiveType.Cube, floor.T, new Vector3(0f, -0.15f, 0f), new Vector3(width + 1f, 0.3f, _length), ChallengeArt.Stone);
            var i = 0;
            for (var z = BlockEvery; z < _length - 1f; z += BlockEvery, i++)
            {
                if (i % 2 == 0)
                {
                    // Bloco baixo atravessado: pular.
                    var block = AddPad(transform, new Vector3(0f, BlockHeight, z), new Vector3(width, BlockHeight, 0.6f), false, "Hop");
                    Art.Part(PrimitiveType.Cube, block.T, new Vector3(0f, -BlockHeight * 0.5f, 0f), new Vector3(width, BlockHeight, 0.6f), Block);
                    Art.Part(PrimitiveType.Cube, block.T, new Vector3(0f, 0.01f, 0f), new Vector3(width, 0.02f, 0.1f), Color.white);
                }
                else
                {
                    // Pilar de um lado: contornar pelo outro.
                    var side = (i / 2) % 2 == 0 ? 1f : -1f;
                    var pillar = AddPad(transform, new Vector3(side * width * 0.25f, 2f, z), new Vector3(width * 0.5f, 2f, 0.8f), false, "Pillar");
                    Art.Part(PrimitiveType.Cube, pillar.T, new Vector3(0f, -1f, 0f), new Vector3(width * 0.5f, 2f, 0.8f), ChallengeArt.StoneDark);
                }
            }
            Tunnel = SpawnPiece("headwind", Vector3.zero, 0f, System.FormattableString.Invariant($"length={_length};width={width};force={force}"));
        }

        protected override void Tick(float dt) { }
    }
}
