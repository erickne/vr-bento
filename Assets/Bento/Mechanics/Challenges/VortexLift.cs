using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Elevador de redemoinho ("vortexlift"): o redemoinho do cartão 60 ("whirlwind") num pátio, e uma ilha alta logo
    /// à frente (+z) com o topo um pouco abaixo da boca do funil. Lá em cima a criança sai girando e cai na ilha; uma
    /// trilha de brilhinhos aponta a ilha. A ilha tem uma rampa de volta para descer andando (ramp=0 tira).
    /// </summary>
    public sealed class VortexLift : Challenge
    {
        private const float IslandSize = 3.2f;        // m da ilha de chegada
        private const float BelowMouth = 0.8f;        // m entre o topo da ilha e a boca do funil

        private float _height = 6f;

        /// <summary>O redemoinho usado (do cartão 60), ou nulo se não estiver no catálogo.</summary>
        public GameObject Vortex { get; private set; }
        /// <summary>Topo (local) da ilha de chegada.</summary>
        public Vector3 Top { get; private set; }

        protected override void Build(Params args)
        {
            _height = Mathf.Clamp(args.GetFloat("height", 6f), 3f, 12f);
            var radius = Mathf.Clamp(args.GetFloat("r", 1.6f), 1f, 3f);
            Vortex = SpawnPiece("whirlwind", Vector3.zero, 0f, System.FormattableString.Invariant($"r={radius};height={_height}"));
            // Pátio redondo embaixo do funil.
            var yard = AddPad(transform, Vector3.zero, new Vector3(radius * 2.6f, 0.2f, radius * 2.6f), false, "Yard");
            Art.Part(PrimitiveType.Cylinder, yard.T, new Vector3(0f, -0.1f, 0f), new Vector3(radius * 3f, 0.1f, radius * 3f), ChallengeArt.Stone);
            Top = new Vector3(0f, _height - BelowMouth, radius + IslandSize * 0.5f - 0.4f);
            var island = AddPad(transform, Top, new Vector3(IslandSize, _height, IslandSize), false, "Island");
            Art.Part(PrimitiveType.Cube, island.T, new Vector3(0f, -_height * 0.5f, 0f), new Vector3(IslandSize, _height, IslandSize), ChallengeArt.StoneDark);
            Art.Part(PrimitiveType.Cube, island.T, new Vector3(0f, 0.02f, 0f), new Vector3(IslandSize * 0.95f, 0.04f, IslandSize * 0.95f), ChallengeArt.Grass);
            // Brilhinhos em escada do pátio até a ilha: "sobe por aqui".
            for (var k = 1; k <= 4; k++)
            {
                var spark = ElementArt.Sparkle(transform, 0f);
                spark.localPosition = new Vector3(0f, k * _height / 5f, Top.z * k / 5f);
            }
            // Rampa de volta (do outro lado da ilha) para descer sem pular; ramp=0 quando a ilha encosta em chão alto.
            if (args.GetInt("ramp", 1) == 0) return;
            var run = _height * 2.2f;
            var ramp = AddPad(transform, new Vector3(0f, Top.y * 0.5f, Top.z + IslandSize * 0.5f + run * 0.5f), new Vector3(1.4f, 0.3f, Mathf.Sqrt(run * run + Top.y * Top.y)), false, "Ramp");
            ramp.T.localRotation = Quaternion.Euler(Mathf.Atan2(Top.y, run) * Mathf.Rad2Deg, 0f, 0f);
            Art.Part(PrimitiveType.Cube, ramp.T, new Vector3(0f, -0.15f, 0f), new Vector3(1.4f, 0.3f, ramp.Size.z), ChallengeArt.Wood);
        }

        protected override void Tick(float dt) { }
    }
}
