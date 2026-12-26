using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Skate: por uns segundos a criança anda bem mais rápido em cima de uma prancha; depois ela descansa.</summary>
    public sealed class SkateTool : ToyTool
    {
        public const string Name = "skate";
        public const float SpeedMultiplier = 1.7f;
        public const float RideS = 5f;               // quanto dura a corrida
        public const float RechargeS = 8f;           // conta desde o toque (3 s parado depois da corrida)
        private const float WheelSpinDegPerSec = 900f;
        private static readonly Color Deck = new Color(0.95f, 0.35f, 0.3f);
        private static readonly Color Grip = new Color(0.2f, 0.2f, 0.26f);
        private static readonly Color Wheel = new Color(1f, 0.85f, 0.25f);
        private static readonly Color Wind = new Color(0.92f, 0.97f, 1f);

        private Transform _board;
        private readonly Transform[] _wheels = new Transform[4];
        private float _ride;
        private float _puff;

        public override string Item => Name;
        protected override string Icon => "skate";
        protected override float CooldownS => RechargeS;

        /// <summary>Segundos de corrida que ainda faltam.</summary>
        public float RideLeft => _ride;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            _ride = RideS;
            Game.Player.Abilities.AddBuff(Stat.Speed, SpeedMultiplier, RideS);
            Game.Audio.Play(Cue.Dash, Game.Player.Center);
            Ring.Play(Game.LevelRoot, Game.Player.Body.position + Vector3.up * 0.05f, Wind, 1.4f, 0.35f);
            // Faixas de vento para trás: a arrancada aparece mesmo com a criança ainda parada.
            Burst.Play(Game.LevelRoot, Game.Player.Body.position - Game.Player.Body.forward * 0.6f + Vector3.up * 0.4f, Wind, 14, 4f, 0.6f, 0.25f, 0f);
        }

        /// <summary>Desligado na barra (difícil): a corrida de skate para.</summary>
        protected override void OnSwitchedOff()
        {
            if (_ride <= 0f) return;
            _ride = 0f;
            Game.Player?.Abilities.Cancel(Stat.Speed);
        }

        protected override void Update()
        {
            base.Update();
            var player = Game?.Player;
            if (player == null || player.Body == null) return;
            _ride = Mathf.Max(0f, _ride - Time.deltaTime);
            var riding = _ride > 0f;
            if (!riding && _board == null) return;
            EnsureBoard(player.Body);
            _board.gameObject.SetActive(riding);
            if (!riding) return;
            var speed = new Vector3(player.Velocity.x, 0f, player.Velocity.z).magnitude;
            foreach (var wheel in _wheels)
                if (wheel != null) wheel.Rotate(WheelSpinDegPerSec * Mathf.Clamp01(speed / 4f) * Time.deltaTime, 0f, 0f, Space.Self);
            _puff -= Time.deltaTime;
            if (_puff > 0f || !player.Grounded || speed < 2f) return;
            _puff = 0.25f;
            Burst.Play(Game.LevelRoot, player.Body.position - player.Body.forward * 0.4f + Vector3.up * 0.08f, Wind, 3, 1.2f, 0.35f);
            Game.Audio.Play(Cue.Slide, player.Body.position, 0.35f);
        }

        private void OnDestroy()
        {
            if (_board != null) Destroy(_board.gameObject);
        }

        // A prancha embaixo dos pés (filha do corpo, vira junto).
        private void EnsureBoard(Transform body)
        {
            if (_board != null && _board.parent == body) return;
            if (_board != null) Destroy(_board.gameObject);
            _board = new GameObject("SkateUnderFeet").transform;
            _board.SetParent(body, false);
            _board.localPosition = new Vector3(0f, 0.07f, 0.02f);
            BuildBoard(_board, _wheels);
        }

        /// <summary>A prancha (tábua, lixa e quatro rodas); as rodas vão para wheels se vier. Também é o modelo da peça achada na fase.</summary>
        internal static void BuildBoard(Transform board, Transform[] wheels = null)
        {
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.34f, 0.05f, 0.92f), 0.024f), board, Vector3.zero, Deck);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.28f, 0.012f, 0.7f), 0.005f), board, new Vector3(0f, 0.03f, 0f), Grip);
            var i = 0;
            for (var z = -1; z <= 1; z += 2)
            for (var x = -1; x <= 1; x += 2)
            {
                var wheel = Art.Part(PrimitiveType.Cylinder, board, new Vector3(x * 0.15f, -0.035f, z * 0.3f), new Vector3(0.09f, 0.03f, 0.09f), Wheel);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                if (wheels != null) wheels[i] = wheel.transform;
                i++;
            }
        }
    }
}
