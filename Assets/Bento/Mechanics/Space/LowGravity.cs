using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Zona de gravidade baixa (Lua): dentro dela o pulo vai mais alto e cai devagar. Não desenha nada:
    /// a fase lunar inteira é uma zona só, e o céu preto já conta onde a criança está.
    /// Args: size=LxC em células (padrão 4x4) ou radius em metros; g (fração da gravidade, padrão 0.3); top em metros.
    /// </summary>
    public sealed class LowGravity : MechanicBehaviour
    {
        private const float MoonGravity = 0.3f;      // fração da gravidade normal
        private const float DefaultTop = 40f;        // m acima da peça que ainda contam como dentro
        private const float Below = 2f;              // m abaixo da peça que ainda contam (descer um degrau)

        private Vector2 _extent;                     // m, largura (x) e comprimento (z)
        private float _radius;                       // m; 0 = retângulo
        private float _top;
        private const float EnterCooldownS = 4f;     // s entre um aviso de entrada e outro
        private float _enterAt = -10f;

        /// <summary>Fração da gravidade pedida dentro da zona.</summary>
        public float Scale { get; private set; } = MoonGravity;
        /// <summary>A criança estava dentro no último quadro.</summary>
        public bool PlayerInside { get; private set; }

        protected override void OnInit(Params args)
        {
            _extent = BiomeArt.Size(args, new Vector2(4f, 4f));
            _radius = Mathf.Max(0f, args.GetFloat("radius", 0f));
            _top = Mathf.Max(1f, args.GetFloat("top", DefaultTop));
            Scale = Mathf.Clamp(args.GetFloat("g", MoonGravity), 0.05f, 1f);
        }

        private void Update()
        {
            var inside = Inside();
            if (inside && !PlayerInside && Time.time - _enterAt > EnterCooldownS)
            {
                _enterAt = Time.time;
                Game.Audio.Play(Cue.Float, Player.Body.position, 0.5f);
            }
            PlayerInside = inside;
            if (PlayerInside) Player.RequestGravity(Scale);
        }

        private bool Inside()
        {
            if (Player == null) return false;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.y < -Below || local.y > _top) return false;
            if (_radius > 0f) return new Vector2(local.x, local.z).sqrMagnitude <= _radius * _radius;
            return Mathf.Abs(local.x) <= _extent.x * 0.5f && Mathf.Abs(local.z) <= _extent.y * 0.5f;
        }
    }
}
