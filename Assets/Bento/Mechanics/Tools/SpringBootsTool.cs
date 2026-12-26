using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Botas de mola: um pulão bem alto a partir do chão, e depois a mola precisa de uns segundos para armar de novo.</summary>
    public sealed class SpringBootsTool : ToyTool
    {
        public const string Name = "springboots";
        public const float JumpHeightM = 5.5f;       // altura do pulão (o pulo comum sobe 2,2 m)
        public const float RechargeS = 4f;           // a mola arma de novo
        private const float GravityMps2 = 25f;       // a mesma gravidade do personagem (MotorSettings.Gravity)
        private static readonly Color SpringColor = new Color(1f, 0.82f, 0.2f);
        private static readonly Color DustColor = new Color(0.95f, 0.95f, 0.9f);
        private static readonly Color BootColor = new Color(0.92f, 0.28f, 0.28f);
        private const float SquashS = 0.25f;         // a mola encolhe e estica logo depois do pulão

        private Transform _boots;
        private float _squash;

        public override string Item => Name;
        protected override string Icon => "springboots";
        protected override float CooldownS => RechargeS;
        // Só do chão: no ar o toque espera um instante (se pousar logo, pula).
        protected override bool Ready => Game.Player.Grounded && !Game.Player.Held;

        /// <summary>Velocidade de subida do pulão, em m/s.</summary>
        public static float LaunchMps => Mathf.Sqrt(2f * GravityMps2 * JumpHeightM);

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            var velocity = player.Velocity;
            velocity.y = LaunchMps;
            player.Launch(velocity);
            var feet = player.Body.position;
            Game.Audio.Play(Cue.Spring, feet);
            Ring.Play(Game.LevelRoot, feet + Vector3.up * 0.05f, SpringColor, 1.6f, 0.4f);
            Burst.Play(Game.LevelRoot, feet + Vector3.up * 0.1f, DustColor, 8, 2.5f, 0.45f);
            _squash = SquashS;
        }

        protected override void Update()
        {
            base.Update();
            var player = Game?.Player;
            if (player == null || player.Body == null) return;
            var worn = Game.Items.InHand(Name);
            if (!worn && _boots == null) return;
            EnsureBoots(player.Body);
            _boots.gameObject.SetActive(worn);
            if (!worn) return;
            // As molas esticam no pulão e voltam.
            _squash = Mathf.Max(0f, _squash - Time.deltaTime);
            _boots.localScale = new Vector3(1f, 1f + Mathf.Sin(_squash / SquashS * Mathf.PI) * 0.8f, 1f);
        }

        private void OnDestroy()
        {
            if (_boots != null) Destroy(_boots.gameObject);
        }

        // Botas vermelhas com duas voltas de mola amarela em cada tornozelo (filhas do corpo), enquanto o item está na mão.
        private void EnsureBoots(Transform body)
        {
            if (_boots != null && _boots.parent == body) return;
            if (_boots != null) Destroy(_boots.gameObject);
            _boots = new GameObject("SpringBootsOnFeet").transform;
            _boots.SetParent(body, false);
            BuildBoots(_boots);
        }

        /// <summary>O par de botas com as molas. Também é o modelo da peça achada na fase.</summary>
        internal static void BuildBoots(Transform boots)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                Art.Soft(RoundMesh.SoftBox(new Vector3(0.17f, 0.11f, 0.27f), 0.04f), boots, new Vector3(side * 0.1f, 0.055f, 0.03f), BootColor);
                Art.Soft(RoundMesh.Torus(0.085f, 0.022f, 12, 6), boots, new Vector3(side * 0.1f, 0.15f, 0f), SpringColor);
                Art.Soft(RoundMesh.Torus(0.085f, 0.022f, 12, 6), boots, new Vector3(side * 0.1f, 0.21f, 0f), SpringColor);
            }
        }
    }
}
