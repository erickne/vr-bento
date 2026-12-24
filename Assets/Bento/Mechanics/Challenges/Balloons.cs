using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Cacho de balões ("balloons"): no chão, um cacho preso numa estaca. Apertar usar perto agarra os balões e a
    /// criança sobe h metros enquanto anda dz para a frente (+z), em seconds segundos, e é posta com cuidado na
    /// plataforma lá de cima. Pular solta (cai). O cacho volta à estaca depois de um tempo.
    /// </summary>
    public sealed class Balloons : Challenge
    {
        private const float GrabReach = 1.6f;         // m para agarrar
        private const float HangMeters = 1.9f;        // m dos balões acima da mão
        private const float BalloonGripM = 1.15f;     // m acima dos pés onde as mãos seguram o barbante (só visual)
        private const float BackSeconds = 2f;         // s até o cacho voltar à estaca
        private const float LandingSize = 2.4f;       // m da plataforma de chegada

        private static readonly Color[] Colors =
        {
            new Color(1f, 0.35f, 0.4f), new Color(1f, 0.8f, 0.25f), new Color(0.4f, 0.7f, 1f), new Color(0.5f, 0.9f, 0.5f), new Color(0.85f, 0.5f, 1f),
        };

        private float _height = 4f, _dz = 4f, _seconds = 3f, _ride, _back;
        private Transform _bunch, _hint;
        private bool _riding;

        /// <summary>A criança está pendurada nos balões?</summary>
        public bool Riding => _riding;

        protected override void Build(Params args)
        {
            _height = Mathf.Clamp(args.GetFloat("h", 4f), 1.5f, 12f);
            _dz = Mathf.Clamp(args.GetFloat("dz", 4f), 0f, 12f);
            _seconds = Mathf.Clamp(args.GetFloat("seconds", 3f), 1.5f, 10f);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.3f, 0.12f), ChallengeArt.WoodDark);
            _bunch = new GameObject("Bunch").transform;
            _bunch.SetParent(transform, false);
            for (var i = 0; i < Colors.Length; i++)
            {
                var a = i * Mathf.PI * 2f / Colors.Length;
                var at = new Vector3(Mathf.Sin(a) * 0.4f, HangMeters + (i % 2) * 0.3f, Mathf.Cos(a) * 0.4f);
                var ball = Art.Part(PrimitiveType.Sphere, _bunch, at, new Vector3(0.6f, 0.72f, 0.6f), Colors[i]);
                Art.Part(PrimitiveType.Sphere, ball.transform, new Vector3(-0.18f, 0.2f, -0.25f), Vector3.one * 0.18f, Color.white); // brilho
                ChallengeArt.Line(_bunch, new Vector3(0f, 0.6f, 0f), at + Vector3.down * 0.35f, 0.015f, Color.white);
            }
            // A mão: um aro amarelo onde a criança segura.
            Art.Part(PrimitiveType.Cylinder, _bunch, new Vector3(0f, 0.6f, 0f), new Vector3(0.25f, 0.03f, 0.25f), ChallengeArt.Warn);
            var top = new Vector3(0f, _height, _dz);
            var landing = AddPad(transform, top, new Vector3(LandingSize, 0.5f, LandingSize), false, "Landing");
            ChallengeArt.FloatingRock(landing.T, LandingSize * 0.55f, ChallengeArt.Grass);
            Round(landing, LandingSize * 0.55f);   // ilha redonda: segura até a borda desenhada, sem quinas no ar
            _hint = ElementArt.Sparkle(transform, 3f);
            _hint.localPosition = new Vector3(0f, 3f, 0f);
            Shadow(_bunch, 0.5f);
        }

        protected override void Tick(float dt)
        {
            if (!_riding)
            {
                if (_back > 0f)
                {
                    _back -= dt;
                    if (_back <= 0f) { _bunch.localPosition = Vector3.zero; Sound(Cue.Chime, transform.position, 0.3f); }
                    else _bunch.localPosition += Vector3.up * 2f * dt;
                }
                var ready = _back <= 0f;
                if (_hint.gameObject.activeSelf != ready) _hint.gameObject.SetActive(ready);
                if (ready) _bunch.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 1.5f) * 0.08f, 0f);
                if (ready && Player != null && !Player.Held && UsePressed(transform.position + Vector3.up * 0.8f, GrabReach)) Grab();
                return;
            }
            if (!Player.Held) { _riding = false; _back = BackSeconds; return; } // outra peça assumiu
            if (JumpPressed) { Drop(); Player.Launch(Vector3.zero); return; }
            _ride += dt / _seconds;
            var f = Mathf.Min(1f, _ride);
            var up = BiomeArt.EaseOut(f);
            var pos = new Vector3(Mathf.Sin(f * Mathf.PI * 3f) * 0.2f, up * (_height + 0.4f), BiomeArt.Smooth(f) * _dz);
            _bunch.localPosition = pos;
            Player.Body.position = transform.TransformPoint(pos + Vector3.down * 0.1f);
            (Player as PlayerMotor)?.Avatar.HoldAt(Player.Body.position + Vector3.up * BalloonGripM); // segura o barbante
            Physics.SyncTransforms();
            if (f >= 1f)
            {
                Drop();
                Player.Body.position = transform.TransformPoint(new Vector3(0f, _height + 0.05f, _dz));
                Physics.SyncTransforms();
                Player.Launch(Vector3.zero);
                Sound(Cue.Land, Player.Body.position, 0.4f);
            }
        }

        private void Grab()
        {
            _riding = true;
            _ride = 0f;
            Player.Held = true;
            _hint.gameObject.SetActive(false);
            Sound(Cue.Whoosh, transform.position, 0.4f);
        }

        private void Drop()
        {
            _riding = false;
            _back = BackSeconds;
            if (Player != null) Player.Held = false;
        }

        private void OnDestroy()
        {
            if (_riding && Player != null) Player.Held = false;
        }
    }
}
