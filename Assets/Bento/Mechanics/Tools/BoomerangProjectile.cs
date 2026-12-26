using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>O bumerangue em voo: sai em arco para um lado, faz a curva e volta para a mão da criança.</summary>
    public sealed class BoomerangProjectile : MonoBehaviour, IPausable
    {
        public const float OutS = 0.7f;              // tempo de ida
        public const float ReachM = 9f;              // até onde vai
        private const float SideM = 2.5f;            // quanto abre para o lado
        private const float ReturnMps = 14f;         // volta para a mão
        private const float CatchM = 0.8f;           // chegou na mão
        private const float MaxS = 4f;               // se algo der errado, some
        private const float HitRadiusM = 0.9f;
        private const float SpinDegPerS = 1080f;
        private static readonly Color Wood = new Color(0.98f, 0.6f, 0.18f);

        private GameContext _game;
        private Vector3 _from, _forward, _side;
        private float _t;
        private Transform _model;
        private Vector3 _last;
        private readonly HashSet<Component> _hit = new HashSet<Component>();
        private readonly List<Component> _buffer = new List<Component>();

        /// <summary>Quantos alvos já acertou neste voo.</summary>
        public int Hits => _hit.Count;
        /// <summary>Verdadeiro depois da curva, voltando.</summary>
        public bool Returning => _t >= OutS;

        /// <summary>Lança o bumerangue de origin, para direction.</summary>
        public static BoomerangProjectile Launch(GameContext game, Vector3 origin, Vector3 direction)
        {
            var go = new GameObject("Boomerang");
            go.transform.SetParent(game.LevelRoot, false);
            go.transform.position = origin;
            var b = go.AddComponent<BoomerangProjectile>();
            b._game = game;
            b._from = origin;
            var flat = direction; flat.y = Mathf.Clamp(flat.y, -0.3f, 0.3f);
            b._forward = flat.normalized;
            b._side = Vector3.Cross(Vector3.up, b._forward).normalized;
            b._last = origin;
            b._model = new GameObject("Model").transform;
            b._model.SetParent(go.transform, false);
            BuildModel(b._model);
            return b;
        }

        /// <summary>O bumerangue (dois braços em V). Também é o modelo da peça achada na fase.</summary>
        internal static void BuildModel(Transform model)
        {
            var arm = Art.Part(PrimitiveType.Cube, model, new Vector3(0.2f, 0f, 0.1f), new Vector3(0.5f, 0.06f, 0.14f), Wood);
            arm.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var arm2 = Art.Part(PrimitiveType.Cube, model, new Vector3(-0.2f, 0f, 0.1f), new Vector3(0.5f, 0.06f, 0.14f), Wood);
            arm2.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _t += dt;
            Vector3 at;
            if (_t < OutS)
            {
                // Ida: meia volta de uma elipse para o lado.
                var k = _t / OutS;
                at = _from + _forward * (Mathf.Sin(k * Mathf.PI * 0.5f) * ReachM) + _side * (Mathf.Sin(k * Mathf.PI) * SideM);
            }
            else
            {
                var hand = _game.Player != null ? _game.Player.Center : _from;
                at = Vector3.MoveTowards(transform.position, hand, ReturnMps * dt);
                if ((hand - at).sqrMagnitude < CatchM * CatchM || _t > MaxS) { Destroy(gameObject); return; }
            }
            transform.position = at;
            _model.Rotate(0f, SpinDegPerS * dt, 0f, Space.World);
            // Acerta tudo que cruza o caminho, cada um uma vez só.
            for (var guard = 0; guard < 4; guard++)
            {
                var target = ToyTargets.AlongSegment(_game, _last, at, HitRadiusM, _buffer, _hit);
                if (target == null) break;
                _hit.Add(target);
                ToyTargets.Apply(_game, target, BoomerangTool.Name, _last, at - _last);
            }
            _last = at;
        }
    }
}
