using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>A bola de tinta: voa em arco, pinta o vilão que acertar e, no chão, vira uma mancha que vai sumindo.</summary>
    public sealed class PaintBall : MonoBehaviour, IPausable
    {
        public const float SpeedMps = 11f;           // lenta, dá para ver
        public const float GravityMps2 = 9f;
        public const float SplatS = 6f;              // a mancha no chão some nesse tempo
        private const float LobUpMps = 3f;           // empurrão para cima, para o arco
        private const float HitRadiusM = 0.9f;
        private const float SplatRadiusM = 1.1f;
        private const float MaxFlyS = 3f;
        private static readonly Color PaintColor = new Color(0.85f, 0.3f, 0.85f);

        private GameContext _game;
        private Vector3 _velocity;
        private float _age;
        private bool _landed;
        private Material _splat;
        private readonly List<Component> _buffer = new List<Component>();

        /// <summary>Verdadeiro depois de cair no chão (virou mancha).</summary>
        public bool Landed => _landed;

        /// <summary>Lança a bola. Com alvo, o arco é calculado para cair nele.</summary>
        public static PaintBall Launch(GameContext game, Vector3 origin, Vector3 direction, Component target)
        {
            var go = new GameObject("PaintBall");
            go.transform.SetParent(game.LevelRoot, false);
            go.transform.position = origin;
            var ball = go.AddComponent<PaintBall>();
            ball._game = game;
            ball._velocity = direction * SpeedMps + Vector3.up * LobUpMps;
            if (target != null)
            {
                // Arco que chega no alvo: tempo pela distância no plano, subida que compensa a queda.
                var to = ToyTargets.CenterOf(target) - origin;
                var flat = new Vector3(to.x, 0f, to.z);
                var time = Mathf.Max(0.25f, flat.magnitude / SpeedMps);
                ball._velocity = flat / time + Vector3.up * (to.y / time + 0.5f * GravityMps2 * time);
            }
            Art.Part(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 0.35f, PaintColor);
            return ball;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _age += dt;
            if (_landed) { Fade(); return; }
            var from = transform.position;
            _velocity += Vector3.down * GravityMps2 * dt;
            var to = from + _velocity * dt;
            var target = ToyTargets.AlongSegment(_game, from, to, HitRadiusM, _buffer);
            if (target != null)
            {
                ToyTargets.Apply(_game, target, PaintTool.Name, from, _velocity);
                _game.Audio.Play(Cue.PaintSplat, to);
                Burst.Play(transform.parent, to, PaintColor, 12, 3f, 0.5f);
                Destroy(gameObject);
                return;
            }
            var step = to - from;
            if (Physics.Raycast(from, step.normalized, out var hit, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && (_game.Player == null || !hit.collider.transform.IsChildOf(_game.Player.Body)))
            {
                Land(hit);
                return;
            }
            transform.position = to;
            if (_age > MaxFlyS) Destroy(gameObject);
        }

        // Vira mancha deitada no chão.
        private void Land(RaycastHit hit)
        {
            _landed = true;
            _age = 0f;
            _game.Audio.Play(Cue.PaintSplat, hit.point);
            foreach (Transform child in transform) Destroy(child.gameObject);
            transform.position = hit.point + hit.normal * 0.03f;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            var disc = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(SplatRadiusM * 2f, 0.01f, SplatRadiusM * 1.6f), PaintColor);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0.8f, 0f, 0.6f), new Vector3(0.4f, 0.012f, 0.4f), PaintColor);
            _splat = disc.GetComponent<Renderer>().material;
        }

        // A mancha encolhe até sumir.
        private void Fade()
        {
            var k = 1f - Mathf.Clamp01(_age / SplatS);
            transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, k);
            if (k <= 0f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_splat != null) Destroy(_splat);
        }
    }
}
