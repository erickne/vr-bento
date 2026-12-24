using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Tronco que rola ("logroll") deitado ao longo de +z sobre o vão: gira devagar e empurra quem está em cima para o
    /// lado (push m/s). Com flip, troca de lado de tempos em tempos, parando um instante antes (tique e setas).
    /// </summary>
    public sealed class LogRoll : Challenge
    {
        private const float TopWidth = 1.1f;          // m de topo em que dá para ficar
        private const float StopSeconds = 0.8f;       // s parado antes de trocar de lado

        private static readonly Color Bark = new Color(0.48f, 0.3f, 0.17f);
        private static readonly Color BarkDark = new Color(0.34f, 0.2f, 0.11f);
        private static readonly Color Rings = new Color(0.86f, 0.68f, 0.44f);

        private float _radius = 0.6f, _push = 1f, _flip, _clock, _dir = 1f;
        private Pad _top;
        private Transform _log, _arrows;
        private float _spin;

        /// <summary>Empurrão de lado agora, em m/s (sinal = lado).</summary>
        public float PushNow { get; private set; }

        protected override void Build(Params args)
        {
            var length = Mathf.Clamp(args.GetFloat("length", 8f), 3f, 16f);
            _radius = Mathf.Clamp(args.GetFloat("r", 0.6f), 0.4f, 1.2f);
            _push = Mathf.Clamp(args.GetFloat("push", 1f), 0f, 3f);
            _flip = Mathf.Max(0f, args.GetFloat("flip", 0f));
            // O topo do tronco fica 0,3 m acima do chão das margens: um passo, não um pulo.
            var center = new Vector3(0f, 0.3f - _radius, length * 0.5f);
            _log = new GameObject("Log").transform;
            _log.SetParent(transform, false);
            _log.localPosition = center;
            var body = Art.Part(PrimitiveType.Cylinder, _log, Vector3.zero, new Vector3(_radius * 2f, length * 0.5f + 0.3f, _radius * 2f), Bark);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var k = 0; k < 6; k++)
            {
                var stripe = Art.Part(PrimitiveType.Cube, _log, Vector3.zero, new Vector3(0.08f, _radius * 2.04f, length * 0.9f), BarkDark);
                stripe.transform.localRotation = Quaternion.Euler(0f, 0f, k * 30f);
            }
            for (var e = -1; e <= 1; e += 2)
            {
                var ring = Art.Part(PrimitiveType.Cylinder, _log, new Vector3(0f, 0f, e * (length * 0.5f + 0.31f)), new Vector3(_radius * 1.8f, 0.01f, _radius * 1.8f), Rings);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            _top = AddPad(transform, new Vector3(0f, 0.3f, length * 0.5f), new Vector3(TopWidth, 0.3f, length), false, "Top");
            // O tronco segura pela forma dele (cápsula deitada que não gira): o topo plano de 1,1 m deixava a criança no ar
            // nas bordas, onde o tronco já curva para baixo (cartão 76).
            var round = _top.T.gameObject.AddComponent<CapsuleCollider>();
            round.direction = 2;
            round.radius = _radius;
            round.height = length + 0.6f + _radius;   // meia ponta redonda além do desenho: a parte reta cobre quase todo o tronco
            round.center = new Vector3(0f, -_radius, 0f);
            UseShape(_top, round, _radius);
            // Setas no chão das margens mostram para que lado o tronco empurra.
            _arrows = new GameObject("Arrows").transform;
            _arrows.SetParent(transform, false);
            for (var e = 0; e < 2; e++)
            {
                var arrow = Art.Cone(_arrows, new Vector3(0f, 0.03f, e == 0 ? -0.8f : length + 0.8f), new Vector3(0.5f, 0.5f, 0.1f), ChallengeArt.Warn);
                arrow.transform.localRotation = Quaternion.Euler(90f, 90f, 0f);
                BiomeArt.NoShadow(arrow);
            }
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var speed = 1f;
            if (_flip > 0f)
            {
                var t = Mathf.Repeat(_clock, _flip);
                if (t < dt) { _dir = -_dir; Sound(Cue.Creak, _log.position, 0.45f); }
                if (t > _flip - StopSeconds) speed = 0f;
                if (t > _flip - StopSeconds && Mathf.Repeat(t, 0.3f) < dt) Sound(Cue.Tick, _log.position, 0.35f);
            }
            PushNow = _push * _dir * speed;
            _top.Belt = new Vector3(PushNow, 0f, 0f);
            _spin += PushNow / _radius * Mathf.Rad2Deg * dt;
            _log.localRotation = Quaternion.Euler(0f, 0f, -_spin);
            _arrows.localScale = new Vector3(_dir, 1f, 1f);
        }
    }
}
