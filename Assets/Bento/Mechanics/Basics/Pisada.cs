using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Afundadinha de pisar (cartão 100): quando a criança pousa na peça, só o desenho desce uns centímetros e volta
    /// balançando. Vai num filho que só tem desenho; o colisor fica no pai e nunca mexe. Só é criada com a vida ligada.
    /// </summary>
    public sealed class Pisada : MonoBehaviour
    {
        /// <summary>m que o desenho desce no pisão de força 1 (menos que a folga das varreduras de piso, 0,15 m).</summary>
        public const float DipM = 0.05f;
        /// <summary>Balanços por segundo depois do pisão.</summary>
        public const float BounceHz = 2.6f;
        /// <summary>Segundos até o balanço sumir.</summary>
        public const float SettleS = 0.6f;
        private const float AboveM = 0.4f;   // m acima do topo em que os pés ainda contam como "em cima"
        private const float BelowM = 0.2f;   // m abaixo do topo em que ainda contam

        private GameContext _game;
        private Vector3 _top;                // meio do topo, no espaço do pai
        private Vector2 _half;               // m: meia largura (x) e meio fundo (z) do topo
        private float _strength = 1f;
        private float _restY;
        private float _age = SettleS;
        private bool _on;

        /// <summary>Verdadeiro enquanto o desenho ainda balança do último pisão.</summary>
        public bool Moving => _age < SettleS;

        /// <summary>
        /// Liga a afundadinha no filho de desenho visual. top é o meio do topo e half a meia largura e o meio fundo, no
        /// espaço do pai (a peça com o colisor). strength 1 desce DipM; peça pequena pode pedir mais.
        /// </summary>
        public static Pisada Watch(Transform visual, GameContext game, Vector3 top, Vector2 half, float strength = 1f)
        {
            var step = visual.gameObject.AddComponent<Pisada>();
            step._game = game;
            step._top = top;
            step._half = half;
            step._strength = strength;
            step._restY = visual.localPosition.y;
            return step;
        }

        private void Update()
        {
            var player = _game != null ? _game.Player : null;
            var on = false;
            if (player != null && player.Grounded && transform.parent != null)
            {
                var local = transform.parent.InverseTransformPoint(player.Body.position) - _top;
                on = Mathf.Abs(local.x) <= _half.x && Mathf.Abs(local.z) <= _half.y && local.y <= AboveM && local.y >= -BelowM;
            }
            if (on && !_on) _age = 0f;
            _on = on;
            if (_age >= SettleS) return;
            _age += Time.deltaTime;
            var p = transform.localPosition;
            if (_age >= SettleS) p.y = _restY;
            else
            {
                var fade = 1f - _age / SettleS;
                p.y = _restY - DipM * _strength * Mathf.Sin(_age * BounceHz * Mathf.PI * 2f) * fade * fade;
            }
            transform.localPosition = p;
        }
    }
}
