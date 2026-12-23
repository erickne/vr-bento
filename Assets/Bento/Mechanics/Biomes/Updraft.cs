using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Coluna de vento para cima: dentro dela a criança sobe devagar e, planando, sobe rápido.</summary>
    public sealed class Updraft : MechanicBehaviour
    {
        private const float SlowRise = 2.5f;         // m/s de subida normal
        private const float GlideRise = 6.5f;        // m/s de subida planando
        private const float Below = 0.3f;            // m abaixo da base que ainda pega
        private const int RingCount = 6;             // anéis que sobem mostrando o vento
        private const float RingSpeed = 3f;          // m/s dos anéis

        private float _height = 8f;
        private float _radius = 1.5f;
        private Transform[] _rings;

        /// <summary>Verdadeiro se a criança está dentro da coluna neste quadro.</summary>
        public bool Inside { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("height", 8f));
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", 1.5f));
            _rings = new Transform[RingCount];
            for (var i = 0; i < RingCount; i++)
                _rings[i] = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(_radius * 1.2f, 0.02f, _radius * 1.2f),
                    i % 2 == 0 ? new Color(0.75f, 0.92f, 1f) : Color.white).transform;
            // Base: disco branco no chão, para a criança ver onde começa.
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.04f, 0f), new Vector3(_radius * 2.1f, 0.02f, _radius * 2.1f), new Color(0.85f, 0.95f, 1f));
        }

        private void Update()
        {
            for (var i = 0; i < RingCount; i++)
            {
                var f = Mathf.Repeat(Time.time * RingSpeed / _height + i / (float)RingCount, 1f);
                _rings[i].localPosition = new Vector3(0f, f * _height, 0f);
                var s = Mathf.Sin(f * Mathf.PI);
                _rings[i].localScale = new Vector3(_radius * 1.6f * (0.4f + 0.6f * s), 0.02f, _radius * 1.6f * (0.4f + 0.6f * s));
            }

            Inside = false;
            if (Player == null) return;
            var rel = Player.Body.position - transform.position;
            if (new Vector2(rel.x, rel.z).magnitude > _radius || rel.y < -Below || rel.y > _height) return;
            Inside = true;
            var gliding = !Player.Grounded && Game.Input != null && Game.Input.Frame.JumpHeld && Player.Abilities.Has(Ability.Glide);
            Player.RequestRise(gliding ? GlideRise : SlowRise);
        }
    }
}
