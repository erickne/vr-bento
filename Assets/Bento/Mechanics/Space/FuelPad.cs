using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Plataforma de recarga do jato: pisar nela enche o tanque da mochila na hora (Signal "jetfuel").
    /// Sem mochila não faz nada além de acender. Args: size=LxC em células (padrão 1x1).
    /// </summary>
    public sealed class FuelPad : SurfacePatch
    {
        private const float RepeatSeconds = 0.25f;   // de quanto em quanto tempo avisa enquanto a criança está em cima
        private static readonly Color Base = new Color(0.2f, 0.62f, 0.66f);
        private static readonly Color LightOff = new Color(0.12f, 0.3f, 0.32f);
        private static readonly Color LightOn = new Color(0.55f, 1f, 0.75f);

        private Renderer[] _lights = new Renderer[0];
        private float _repeat;
        private bool _wasOn;

        /// <summary>Quantas vezes já avisou a mochila.</summary>
        public int Refills { get; private set; }

        protected override Color SlabColor => Base;
        protected override Vector2 DefaultCells => new Vector2(1f, 1f);

        protected override void Decorate(Params args)
        {
            // Quatro luzes nos cantos: acendem com a criança em cima.
            var lights = new Renderer[4];
            for (var i = 0; i < 4; i++)
            {
                var x = (i % 2 == 0 ? -0.5f : 0.5f) * (Extent.x - 0.4f);
                var z = (i < 2 ? -0.5f : 0.5f) * (Extent.y - 0.4f);
                lights[i] = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(x, 0.12f, z), new Vector3(0.25f, 0.03f, 0.25f), LightOff).GetComponent<Renderer>();
            }
            _lights = lights;
            // Seta para cima no meio: "aqui sobe".
            Art.Cone(transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.5f, 0.3f, 0.5f), LightOn);
        }

        protected override void Tick(bool on)
        {
            if (on != _wasOn) foreach (var l in _lights) l.sharedMaterial = Art.Paint(on ? LightOn : LightOff);
            _repeat -= Time.deltaTime;
            if (on && (!_wasOn || _repeat <= 0f))
            {
                Game.Events.Publish(new Signal { Name = Jetpack.FuelSignal });
                if (!_wasOn) Game.Audio.Play(Cue.PowerUp, transform.position, 0.5f);
                Refills++;
                _repeat = RepeatSeconds;
            }
            _wasOn = on;
        }
    }
}
