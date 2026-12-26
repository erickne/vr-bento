using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A nave do Bipe. Com tilt fica caída de lado (o começo da história); com launch=true
    /// decola quando o nível termina (o fim da história).
    /// </summary>
    public sealed class Rocket : MechanicBehaviour
    {
        private const float HeightM = 4.5f;            // altura da nave em pé
        private const float RadiusM = 0.9f;
        private const float LiftAccel = 6f;            // m/s² na decolagem
        private const float ShakeSeconds = 1.2f;       // treme antes de subir
        private const float ShakeM = 0.06f;
        private const float FlameEverySeconds = 0.08f;
        private const float GoneAboveM = 80f;          // some depois de subir isso

        private const float GreetM = 5f;               // m: a esta distância a nave dá o pulinho
        private const float AntennaM = 0.45f;          // m da antena no bico
        private const float AntennaSwayM = 0.06f;      // m que a ponta da antena balança
        private const float PortRingM = 0.33f;         // m de raio do aro da escotilha
        private const float PortBreathe = 0.05f;       // fração que o vidro da escotilha pulsa
        private const float BeltM = 0.035f;            // m de raio da faixa na cintura

        private Balanco _greet;                        // pulinho do desenho (só com a vida ligada)
        private bool _wasNear;
        private IDisposable _sub;
        private Transform _ship;
        private Vector3 _rest;
        private float _launchTime = -1f;
        private float _speed;
        private float _flame;

        /// <summary>Verdadeiro depois que a decolagem começou.</summary>
        public bool Launched => _launchTime >= 0f;
        /// <summary>O desenho da nave (filho que tomba e decola); a abertura o move e devolve no lugar.</summary>
        public Transform Ship => _ship;
        /// <summary>Quanto a nave já subiu, em metros.</summary>
        public float Climbed => _ship != null ? _ship.localPosition.y - _rest.y : 0f;

        protected override void OnInit(Params args)
        {
            _ship = new GameObject("Ship").transform;
            _ship.SetParent(transform, false);
            var white = new Color(0.93f, 0.94f, 0.97f);
            var red = new Color(0.9f, 0.25f, 0.2f);
            var glass = new Color(0.35f, 0.75f, 0.95f);

            if (Vida.On) BuildSoft(white, red, glass);
            else
            {
                Art.Part(PrimitiveType.Cylinder, _ship, new Vector3(0f, HeightM * 0.45f, 0f), new Vector3(RadiusM * 2f, HeightM * 0.32f, RadiusM * 2f), white);
                Art.Cone(_ship, new Vector3(0f, HeightM * 0.77f, 0f), new Vector3(RadiusM * 2f, HeightM * 0.23f, RadiusM * 2f), red);
                Art.Part(PrimitiveType.Cylinder, _ship, new Vector3(0f, HeightM * 0.1f, 0f), new Vector3(RadiusM * 1.3f, HeightM * 0.04f, RadiusM * 1.3f), new Color(0.3f, 0.3f, 0.36f));
                Art.Part(PrimitiveType.Sphere, _ship, new Vector3(0f, HeightM * 0.55f, RadiusM * 0.9f), new Vector3(0.7f, 0.7f, 0.25f), glass);
                for (var i = 0; i < 3; i++)
                {
                    var angle = i * 120f * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * RadiusM * 1.15f + Vector3.up * HeightM * 0.14f;
                    var fin = Art.Part(PrimitiveType.Cube, _ship, at, new Vector3(0.18f, HeightM * 0.28f, 0.9f), red);
                    fin.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f);
                }
            }

            var tilt = args.GetFloat("tilt", 0f);
            _ship.localRotation = Quaternion.Euler(0f, 0f, tilt);
            // Caída de lado, apoia no casco em vez de afundar no chão.
            _ship.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(tilt * Mathf.Deg2Rad)) * RadiusM, 0f);
            _rest = _ship.localPosition;

            var body = gameObject.AddComponent<CapsuleCollider>();
            body.radius = RadiusM;
            body.height = HeightM;
            body.center = new Vector3(0f, HeightM * 0.5f, 0f);
            body.direction = Mathf.Abs(tilt) > 45f ? 0 : 1;
            if (body.direction == 0) body.center = new Vector3(-Mathf.Sign(tilt) * HeightM * 0.5f, RadiusM, 0f);

            if (args.GetString("launch", "false") == "true")
                _sub = Game.Events.Subscribe<LevelCompleted>(_ => { _launchTime = 0f; Game.Audio.Play(Cue.Rumble, transform.position, 0.6f); });
        }

        // Nave macia: casco e bico de torno (barriga redonda), bocal em sino, escotilha com aro e vidro que pulsa,
        // aletas de quina redonda e antena que balança. Tudo dentro de "Visual", que dá um pulinho quando a criança chega.
        private void BuildSoft(Color white, Color red, Color glass)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(_ship, false);
            float h = HeightM, r = RadiusM;
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, h * 0.13f), new Vector2(r * 0.62f, h * 0.13f), new Vector2(r * 0.9f, h * 0.2f), new Vector2(r, h * 0.33f),
                new Vector2(r, h * 0.58f), new Vector2(r * 0.95f, h * 0.7f), new Vector2(r * 0.86f, h * 0.775f), new Vector2(0f, h * 0.775f),
            }), visual, Vector3.zero, white);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, h * 0.76f), new Vector2(r * 0.88f, h * 0.76f), new Vector2(r * 0.88f, h * 0.76f), new Vector2(r * 0.8f, h * 0.83f),
                new Vector2(r * 0.6f, h * 0.905f), new Vector2(r * 0.32f, h * 0.965f), new Vector2(r * 0.12f, h * 0.993f), new Vector2(0f, h),
            }), visual, Vector3.zero, red);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, h * 0.06f), new Vector2(r * 0.72f, h * 0.06f), new Vector2(r * 0.66f, h * 0.1f), new Vector2(r * 0.5f, h * 0.14f), new Vector2(0f, h * 0.14f),
            }), visual, Vector3.zero, new Color(0.3f, 0.3f, 0.36f));
            // Faixa vermelha na cintura: quebra o branco e mostra a curva do casco.
            Art.Soft(RoundMesh.Torus(r * 1.0f, BeltM, 12, 4), visual, new Vector3(0f, h * 0.3f, 0f), red);
            var port = Art.Soft(RoundMesh.Torus(PortRingM, 0.07f, 12, 5), visual, new Vector3(0f, h * 0.55f, r * 0.97f), red);
            port.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Vida.Mark(PecaMesh.BallPart(visual, new Vector3(0f, h * 0.55f, r * 0.9f), new Vector3(PortRingM * 2f, PortRingM * 2f, 0.3f), glass), Vida.Kind.Breathe, PortBreathe, 0.6f);
            for (var i = 0; i < 3; i++)
            {
                var angle = i * 120f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * r * 1.15f + Vector3.up * h * 0.14f;
                var fin = Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, h * 0.28f, 0.9f), 0.085f), visual, at, red);
                fin.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f);
            }
            Vida.Mark(PecaMesh.Stick(visual, new Vector3(0f, h - 0.03f, 0f), 0.025f, AntennaM, new Color(0.3f, 0.3f, 0.36f), 0.07f), Vida.Kind.Sway, AntennaSwayM, 2f);
            _greet = Balanco.On(visual);
        }

        private void Update()
        {
            if (_greet != null && _launchTime < 0f)
            {
                // A nave cumprimenta: um pulinho quando a criança chega perto (só o desenho).
                var near = PlayerWithin(GreetM);
                if (near && !_wasNear) _greet.Squash(0.5f);
                _wasNear = near;
            }
            if (_launchTime < 0f || _ship == null) return;
            var dt = Time.deltaTime;
            _launchTime += dt;

            _flame -= dt;
            if (_flame <= 0f)
            {
                _flame = FlameEverySeconds;
                Burst.Play(transform, _ship.position, new Color(1f, 0.6f, 0.1f), 6, 3f, 0.5f, 0.3f);
            }

            if (_launchTime < ShakeSeconds)
            {
                _ship.localPosition = _rest + new Vector3(Mathf.Sin(_launchTime * 70f), 0f, Mathf.Cos(_launchTime * 55f)) * ShakeM;
                return;
            }
            if (_speed <= 0f) Game.Audio.Play(Cue.RocketLaunch, transform.position, 0.8f);
            _speed += LiftAccel * dt;
            _ship.localPosition += Vector3.up * _speed * dt;
            if (Climbed > GoneAboveM) _ship.gameObject.SetActive(false);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
