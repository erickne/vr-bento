using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Raio ondulado vermelho e azul do robô até o alvo do ímã (cartão 111): dois fios que se enroscam.</summary>
    public sealed class MagnetBeam : MonoBehaviour
    {
        /// <summary>Quanto o raio dura (s).</summary>
        public const float LifeS = 1.1f;
        private const int Points = 28;
        private const float AmplitudeM = 0.35f;
        private const float Waves = 3f;
        private const float WaveSpeed = 14f;
        private const float WidthM = 0.16f;
        private static readonly Color Red = new Color(0.98f, 0.25f, 0.3f);
        private static readonly Color Blue = new Color(0.25f, 0.5f, 1f);

        private GameContext _game;
        private Component _target;
        private LineRenderer _a, _b;
        private float _age;

        /// <summary>O raio está aceso.</summary>
        public bool Alive => this != null && _age < LifeS;

        /// <summary>Acende o raio do robô até target.</summary>
        public static MagnetBeam Play(GameContext game, Component target)
        {
            var go = new GameObject("MagnetBeam");
            go.transform.SetParent(game.LevelRoot, false);
            var beam = go.AddComponent<MagnetBeam>();
            beam._game = game;
            beam._target = target;
            beam._a = Line(go.transform, Red);
            beam._b = Line(go.transform, Blue);
            beam.Draw();
            return beam;
        }

        private static LineRenderer Line(Transform parent, Color color)
        {
            var go = new GameObject("Wire");
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Ambient.ParticleMaterial();
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.startColor = line.endColor = color;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= LifeS || _game?.Player == null || !ToyTargets.Alive(_target)) { Destroy(gameObject); return; }
            Draw();
        }

        private void Draw()
        {
            var player = _game.Player;
            var from = player.Center + Vector3.up * 0.1f;
            var to = ToyTargets.CenterOf(_target);
            var dir = to - from;
            var right = Vector3.Cross(dir, Vector3.up);
            right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
            var up = Vector3.Cross(right, dir.normalized);
            var fade = Mathf.Clamp01((LifeS - _age) / 0.25f);   // some no fim
            _a.widthMultiplier = _b.widthMultiplier = WidthM * fade;
            for (var i = 0; i < Points; i++)
            {
                var u = i / (Points - 1f);
                var envelope = Mathf.Sin(u * Mathf.PI) * AmplitudeM;
                var phase = u * Waves * Mathf.PI * 2f - _age * WaveSpeed;
                var along = Vector3.Lerp(from, to, u);
                _a.SetPosition(i, along + (right * Mathf.Sin(phase) + up * Mathf.Cos(phase)) * envelope);
                _b.SetPosition(i, along - (right * Mathf.Sin(phase) + up * Mathf.Cos(phase)) * envelope);
            }
        }
    }
}
