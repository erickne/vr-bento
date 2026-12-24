using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bando que atravessa e empurra ("flock"): de every em every segundos um bando de passarinhos cruza o caminho
    /// (+z) de lado, numa faixa de depth metros, rente ao chão. Antes de chegar, o bando pia e uma mancha de
    /// sombras corre no chão na frente dele. Quem está na faixa é empurrado para o lado (push m), sem machucar;
    /// perto de um vão isso vira desafio de verdade.
    /// </summary>
    public sealed class Flock : Challenge
    {
        private const int Birds = 9;                  // passarinhos no bando
        private const float Speed = 7f;               // m/s do bando
        private const float WarnSeconds = 1.2f;       // s de piado e sombra antes de cruzar
        private const float FlyHeight = 1.1f;         // m do bando acima do chão
        private const float PushSeconds = 0.5f;       // s que o empurrão dura

        private static readonly Color Feather = new Color(0.35f, 0.4f, 0.55f);
        private static readonly Color Belly = new Color(0.95f, 0.9f, 0.8f);

        private float _span = 10f, _depth = 2f, _every = 5f, _push = 1.5f, _clock, _pushLeft;
        private Transform _flock;
        private Transform[] _birds, _shadows;
        private bool _pushed, _warned;

        /// <summary>O bando está passando agora?</summary>
        public bool Crossing { get; private set; }
        /// <summary>Está avisando (pios e sombra)?</summary>
        public bool Warning { get; private set; }
        /// <summary>Quantas vezes empurrou a criança.</summary>
        public int Pushes { get; private set; }

        protected override void Build(Params args)
        {
            _span = Mathf.Clamp(args.GetFloat("span", 10f), 4f, 24f);
            _depth = Mathf.Clamp(args.GetFloat("depth", 2f), 1f, 4f);
            _every = Mathf.Max(CrossSeconds + WarnSeconds + 1f, args.GetFloat("every", 5f));
            _push = Mathf.Clamp(args.GetFloat("push", 1.5f), 0.3f, 3f);
            _clock = args.GetFloat("offset", 0f);
            _flock = new GameObject("Flock").transform;
            _flock.SetParent(transform, false);
            _birds = new Transform[Birds];
            _shadows = new Transform[Birds];
            for (var i = 0; i < Birds; i++)
            {
                var bird = new GameObject("Bird" + i).transform;
                bird.SetParent(_flock, false);
                bird.localPosition = new Vector3(-(i % 3) * 0.7f - (i / 3) * 0.4f, (i % 2) * 0.35f, ((i / 3) - 1) * _depth * 0.35f + (i % 3 - 1) * 0.2f);
                Art.Part(PrimitiveType.Sphere, bird, Vector3.zero, new Vector3(0.45f, 0.28f, 0.28f), Feather);
                Art.Part(PrimitiveType.Sphere, bird, new Vector3(0.02f, -0.06f, 0f), new Vector3(0.36f, 0.16f, 0.22f), Belly);
                var beak = Art.Cone(bird, new Vector3(0.26f, 0f, 0f), new Vector3(0.08f, 0.12f, 0.08f), ChallengeArt.Warn);
                beak.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                for (var s = -1; s <= 1; s += 2)
                    Art.Part(PrimitiveType.Cube, bird, new Vector3(0f, 0.05f, s * 0.25f), new Vector3(0.22f, 0.03f, 0.35f), Feather).name = "Wing";
                _birds[i] = bird;
                _shadows[i] = ChallengeArt.Disc(transform, Vector3.zero, 0.22f, ChallengeArt.ShadowColor).transform;
            }
            // Faixa de passagem marcada no chão com pontinhos (por onde o bando cruza).
            for (var x = -_span * 0.5f; x <= _span * 0.5f; x += 1f)
                BiomeArt.NoShadow(Art.Part(PrimitiveType.Cylinder, transform, new Vector3(x, 0.01f, 0f), new Vector3(0.15f, 0.01f, 0.15f), Color.Lerp(Feather, Color.white, 0.5f)));
            Place(-1f);
        }

        private float CrossSeconds => (_span + 4f) / Speed;

        protected override void Tick(float dt)
        {
            _clock += dt;
            var t = Mathf.Repeat(_clock, _every);
            var start = _every - CrossSeconds;
            Warning = t >= start - WarnSeconds && t < start;
            Crossing = t >= start;
            if (Warning && !_warned) Sound(Cue.Tweet, transform.position, 0.6f);
            _warned = Warning;
            if (!Crossing) _pushed = false;
            Place(Crossing ? (t - start) / CrossSeconds : -1f);
            // Sombras correm na frente do bando durante o aviso, e embaixo dele ao cruzar.
            for (var i = 0; i < Birds; i++)
            {
                var show = Warning || Crossing;
                if (_shadows[i].gameObject.activeSelf != show) _shadows[i].gameObject.SetActive(show);
                if (!show) continue;
                var lead = Warning ? Mathf.Lerp(-_span * 0.5f - 2f, -_span * 0.5f + 1f, (t - start + WarnSeconds) / WarnSeconds) : _flock.localPosition.x;
                var b = _birds[i].localPosition;
                _shadows[i].localPosition = new Vector3(lead + b.x, 0.02f, b.z);
            }
            foreach (var bird in _birds)
            {
                var flap = Mathf.Sin(_clock * 18f + bird.GetSiblingIndex()) * 40f;
                for (var k = 0; k < bird.childCount; k++)
                    if (bird.GetChild(k).name == "Wing") bird.GetChild(k).localRotation = Quaternion.Euler(Mathf.Sign(bird.GetChild(k).localPosition.z) * flap, 0f, 0f);
            }
            if (Player == null) return;
            // Empurrão: o bando passa pela criança uma vez por travessia.
            if (Crossing && !_pushed)
            {
                var local = transform.InverseTransformPoint(Player.Body.position);
                if (Mathf.Abs(local.z) < _depth * 0.5f + 0.3f && local.y < FlyHeight + 1f && Mathf.Abs(local.x - _flock.localPosition.x) < 0.8f)
                {
                    _pushed = true;
                    _pushLeft = PushSeconds;
                    Pushes++;
                    Sound(Cue.Whoosh, Player.Center, 0.5f);
                    Burst.Play(transform, Player.Center, Color.white, 8, 2f, 0.4f, 0.1f, 0f);
                }
            }
            if (_pushLeft > 0f && !Player.Held)
            {
                _pushLeft -= dt;
                Player.Body.position += transform.right * (_push / PushSeconds) * dt;
                Physics.SyncTransforms();
            }
        }

        private void Place(float f)
        {
            var show = f >= 0f;
            if (_flock.gameObject.activeSelf != show) _flock.gameObject.SetActive(show);
            if (!show) return;
            var x = Mathf.Lerp(-_span * 0.5f - 2f, _span * 0.5f + 2f, f);
            _flock.localPosition = new Vector3(x, FlyHeight + Mathf.Sin(f * 20f) * 0.1f, 0f);
        }
    }
}
