using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Chão de gelatina: quica a criança sozinho a cada pouso, sempre na mesma altura (não precisa segurar nada).
    /// Args: size=LxC em células (padrão 2x2); height em metros, de 3 a 6 (padrão 4); color.
    /// </summary>
    public sealed class Bouncy : SurfacePatch
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float MinHeight = 3f, MaxHeight = 6f, DefaultHeight = 4f; // m
        private const float CooldownSeconds = 0.3f;
        private const float WobbleSeconds = 0.5f;
        private const float JellyThickness = 0.18f;  // m, só visual: o chão de verdade fica embaixo
        private const float JellyBevelM = 0.08f;     // m: raio da quina da gelatina macia
        private const float JellyWobbleM = 0.012f;   // m que a gelatina treme parada

        private Color _color = new Color(0.35f, 0.85f, 0.45f);
        private Transform _jelly;
        private float _cooldown;
        private float _wobble;

        /// <summary>Altura do quique, em metros.</summary>
        public float Height { get; private set; } = DefaultHeight;
        /// <summary>Quantas vezes já quicou a criança.</summary>
        public int Bounces { get; private set; }

        protected override Color SlabColor => _color * 0.75f;

        protected override void OnInit(Params args)
        {
            _color = args.GetColor("color", _color);
            Height = Mathf.Clamp(args.GetFloat("height", DefaultHeight), MinHeight, MaxHeight);
            base.OnInit(args);
        }

        protected override void Decorate(Params args)
        {
            _jelly = new GameObject("Jelly").transform;
            _jelly.SetParent(transform, false);
            if (Vida.On)
            {
                // Gelatina de quina bem redonda que treme sozinha, com o brilho em almofadinha por cima.
                Vida.Mark(Art.Soft(RoundMesh.SoftBox(new Vector3(Extent.x - 0.2f, JellyThickness, Extent.y - 0.2f), JellyBevelM), _jelly,
                    new Vector3(0f, JellyThickness * 0.5f, 0f), _color), Vida.Kind.Wobble, JellyWobbleM, 1.2f);
                Art.Soft(RoundMesh.SoftBox(new Vector3(Extent.x * 0.4f, 0.02f, 0.25f), 0.009f, 1), _jelly,
                    new Vector3(-Extent.x * 0.15f, JellyThickness + 0.01f, Extent.y * 0.2f), Color.Lerp(_color, Color.white, 0.6f));
                return;
            }
            Art.Part(PrimitiveType.Cube, _jelly, new Vector3(0f, JellyThickness * 0.5f, 0f),
                new Vector3(Extent.x - 0.2f, JellyThickness, Extent.y - 0.2f), _color);
            // Brilho de gelatina: uma faixa clara em cima, de lado a lado.
            Art.Part(PrimitiveType.Cube, _jelly, new Vector3(-Extent.x * 0.15f, JellyThickness + 0.01f, Extent.y * 0.2f),
                new Vector3(Extent.x * 0.4f, 0.02f, 0.25f), Color.Lerp(_color, Color.white, 0.6f));
        }

        protected override void Tick(bool on)
        {
            _cooldown -= Time.deltaTime;
            if (_wobble > 0f)
            {
                _wobble -= Time.deltaTime;
                var k = Mathf.Sin((1f - _wobble / WobbleSeconds) * Mathf.PI * 3f) * (_wobble / WobbleSeconds);
                _jelly.localScale = new Vector3(1f + 0.06f * k, 1f - 0.5f * k, 1f + 0.06f * k);
            }
            if (!on || _cooldown > 0f) return;
            if (!Player.Grounded && Player.Velocity.y > 0f) return; // subindo: já quicou
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * Height), v.z));
            Game.Audio.Play(Cue.Spring, transform.position);
            Bounces++;
            _cooldown = CooldownSeconds;
            _wobble = WobbleSeconds;
        }
    }
}
