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
        private const float StreakRate = 6f;         // riscos de vento por segundo
        private const float LeafRate = 1.5f;         // folhinhas por segundo
        private static readonly Color MistBlue = new Color(0.75f, 0.92f, 1f, 0.45f);
        private static readonly Color MistWhite = new Color(1f, 1f, 1f, 0.38f);

        private float _height = 8f;
        private float _radius = 1.5f;
        private Transform[] _rings;

        /// <summary>Verdadeiro se a criança está dentro da coluna neste quadro.</summary>
        public bool Inside { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("height", 8f));
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", 1.5f));
            Game.Audio.Loop("wind", transform, 0.7f);   // a coluna de vento sopra de perto
            _rings = new Transform[RingCount];
            for (var i = 0; i < RingCount; i++)
            {
                // Anel de névoa (meio transparente), não disco sólido: o vento se vê sem tapar a criança.
                var ring = BiomeArt.NoShadow(BiomeArt.Lathe("Ring", BiomeArt.RingProfile, transform, Vector3.zero, Vector3.one, Color.white));
                ring.GetComponent<Renderer>().sharedMaterial = BiomeArt.Mist(i % 2 == 0 ? MistBlue : MistWhite);
                _rings[i] = ring.transform;
            }
            // Riscos de vento e folhinhas subindo pela coluna.
            var flow = new GameObject("Flow").transform;
            flow.SetParent(transform, false);
            flow.localRotation = Quaternion.Euler(-90f, 0f, 0f); // +z local vira para cima
            ElementArt.Streaks(flow, new Vector3(0f, 0f, _height * 0.5f), new Vector3(_radius * 1.4f, _radius * 1.4f, _height), RingSpeed * 1.6f, StreakRate, Color.white);
            ElementArt.Leaves(flow, new Vector3(0f, 0f, _height * 0.5f), new Vector3(_radius, _radius, _height), RingSpeed, LeafRate, new Color(0.55f, 0.8f, 0.4f), new Color(0.95f, 0.8f, 0.4f));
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
                var w = _radius * 2f * (0.5f + 0.5f * s);
                _rings[i].localScale = new Vector3(w, 1f, w);
                _rings[i].localRotation = Quaternion.Euler(0f, Time.time * 90f + i * 40f, 0f);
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
