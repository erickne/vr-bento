using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Mochila a jato: a criança pega no chão e fica com ela até o fim da fase. No ar, com o pulo segurado,
    /// empurra para cima enquanto o tanque curto durar; o tanque enche pisando no chão um instante ou num fuelpad.
    /// Pegar publica Collected kind=jetpack (meta "collect:jetpack"). Args: thrust (m/s²), tank (s), radius (m).
    /// </summary>
    public sealed class Jetpack : MechanicBehaviour
    {
        /// <summary>Nome do Signal que o fuelpad publica para encher o tanque.</summary>
        public const string FuelSignal = "jetfuel";

        private const float DefaultThrust = 22f;     // m/s²: abaixo da gravidade, o jato estica o pulo em vez de voar
        private const float DefaultTank = 2f;        // s de empuxo com o tanque cheio
        private const float RefillGroundSeconds = 0.5f;
        private const float PickRadius = 1.1f;       // m
        private const float SpinSpeed = 90f;         // graus por segundo, enquanto espera no chão
        private const float HoverHeight = 0.6f;      // m
        private static readonly Vector3 BackOffset = new Vector3(0f, 0.85f, -0.32f); // nas costas, em metros
        // O motor só soma empuxo abaixo deste teto de subida; acima dele o tanque não gasta.
        private static readonly float RiseCap = new MotorSettings().ThrustMaxRiseSpeed + 0.05f;

        private static readonly Color White = new Color(0.95f, 0.95f, 0.97f);
        private static readonly Color Gray = new Color(0.45f, 0.47f, 0.52f);
        private static readonly Color Stripe = new Color(1f, 0.45f, 0.1f);
        private static readonly Color FlameOuter = new Color(1f, 0.55f, 0.1f);
        private static readonly Color FlameInner = new Color(1f, 0.92f, 0.4f);
        private static readonly Color GaugeFull = new Color(0.3f, 0.9f, 0.45f);

        private float _thrust = DefaultThrust;
        private float _tankSeconds = DefaultTank;
        private float _radius = PickRadius;
        private Transform _pack;
        private Transform _flames;
        private Transform _gauge;
        private float _groundTime;
        private IDisposable _fuelSub;

        /// <summary>A criança já pegou a mochila.</summary>
        public bool Taken { get; private set; }
        /// <summary>Segundos de empuxo que ainda restam no tanque.</summary>
        public float Fuel { get; private set; }
        /// <summary>O jato está empurrando neste quadro (chama acesa).</summary>
        public bool Firing { get; private set; }
        /// <summary>Capacidade do tanque, em segundos.</summary>
        public float TankSeconds => _tankSeconds;

        public override bool Answers(string goal) => !Taken && isActiveAndEnabled && GoalKey.Matches(goal, "collect:jetpack");

        protected override void OnInit(Params args)
        {
            _thrust = Mathf.Max(1f, args.GetFloat("thrust", DefaultThrust));
            _tankSeconds = Mathf.Max(0.2f, args.GetFloat("tank", DefaultTank));
            _radius = args.GetFloat("radius", PickRadius);
            Fuel = _tankSeconds;
            _pack = BuildPack(transform).transform;
            _pack.localPosition = Vector3.up * HoverHeight;
            _fuelSub = Game.Events.Subscribe<Signal>(e => { if (e.Name == FuelSignal && Taken) Fuel = _tankSeconds; });
        }

        private GameObject BuildPack(Transform parent)
        {
            var root = new GameObject("Pack");
            root.transform.SetParent(parent, false);
            var t = root.transform;
            Art.Part(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.42f, 0.5f, 0.2f), White);
            Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.12f, -0.105f), new Vector3(0.43f, 0.08f, 0.02f), Stripe);
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(-0.12f, -0.3f, -0.02f), new Vector3(0.12f, 0.08f, 0.12f), Gray);
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.12f, -0.3f, -0.02f), new Vector3(0.12f, 0.08f, 0.12f), Gray);
            _gauge = Art.Part(PrimitiveType.Cube, t, new Vector3(0f, -0.05f, -0.105f), new Vector3(0.08f, 0.26f, 0.02f), GaugeFull).transform;
            _flames = new GameObject("Flames").transform;
            _flames.SetParent(t, false);
            foreach (var x in new[] { -0.12f, 0.12f })
            {
                // Cone de ponta para baixo: a base fica no bocal.
                var outer = Art.Cone(_flames, new Vector3(x, -0.34f, -0.02f), new Vector3(0.12f, 0.35f, 0.12f), FlameOuter);
                outer.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                var inner = Art.Cone(_flames, new Vector3(x, -0.34f, -0.02f), new Vector3(0.07f, 0.22f, 0.07f), FlameInner);
                inner.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }
            _flames.gameObject.SetActive(false);
            return root;
        }

        private void Update()
        {
            if (Player == null) return;
            if (!Taken)
            {
                _pack.Rotate(0f, SpinSpeed * Time.deltaTime, 0f, Space.Self);
                if (PlayerWithin(_pack.position, _radius)) Take();
                return;
            }

            if (Player.Grounded)
            {
                _groundTime += Time.deltaTime;
                if (_groundTime >= RefillGroundSeconds) Fuel = _tankSeconds;
            }
            else _groundTime = 0f;

            var held = Game.Input != null && Game.Input.Frame.JumpHeld;
            Firing = false;
            if (!Player.Grounded && Fuel > 0f)
            {
                Player.RequestThrust(_thrust);
                if (held && Player.Velocity.y <= RiseCap)
                {
                    Firing = true;
                    Fuel = Mathf.Max(0f, Fuel - Time.deltaTime);
                }
            }

            _flames.gameObject.SetActive(Firing);
            if (Firing) _flames.localScale = new Vector3(1f, 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 18f, 0f), 1f);
            var level = Fuel / _tankSeconds;
            _gauge.localScale = new Vector3(0.08f, Mathf.Max(0.01f, 0.26f * level), 0.02f);
            _gauge.localPosition = new Vector3(0f, -0.18f + 0.13f * level, -0.105f);
        }

        private void Take()
        {
            Taken = true;
            Fuel = _tankSeconds;
            // A mochila vai para as costas: filha do corpo, que vira para onde a criança anda.
            _pack.SetParent(Player.Body, false);
            _pack.localPosition = BackOffset;
            _pack.localRotation = Quaternion.identity; // a faixa e o marcador ficam virados para a câmera
            Game.Events.Publish(new Collected { Kind = "jetpack", Amount = 1, Position = transform.position });
            Game.Audio.Play(Cue.PowerUp, transform.position);
        }

        private void OnDestroy()
        {
            _fuelSub?.Dispose();
            // Fim da fase: a mochila sai das costas junto com o nível.
            if (_pack != null && Taken) Destroy(_pack.gameObject);
        }
    }
}
