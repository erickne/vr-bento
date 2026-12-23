using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Tirolesa: a criança encosta na roldana, é levada pelo cabo e solta no fim.</summary>
    public sealed class Zipline : MechanicBehaviour
    {
        private const float PoleHeight = 2.2f;       // m, altura dos postes
        private const float HangBelow = 1.3f;        // m dos pés até o cabo
        private const float GrabRadius = 1f;         // m do pé do poste de partida
        private const float AccelSeconds = 0.5f;     // s para chegar à velocidade cheia
        private const float ExitSpeed = 4f;          // m/s na direção do cabo ao soltar
        private const float ReturnSeconds = 1.5f;    // s da roldana voltando ao começo
        private const float GrabCooldown = 1f;       // s sem pegar de novo depois de soltar
        private const float JumpGrace = 0.2f;        // s depois de pegar em que o pulo é ignorado
        private const float CableThickness = 0.04f;  // m

        private Vector3 _startTop;
        private Vector3 _endTop;
        private Vector3 _dir;
        private float _length;
        private float _speed = 7f;
        private Transform _trolley;
        private float _dist;                          // m andados no cabo
        private float _rideClock;
        private float _returnFraction;                // 1 = no fim, 0 = no começo
        private float _cooldown;

        /// <summary>Verdadeiro enquanto a criança está sendo levada.</summary>
        public bool Riding { get; private set; }
        /// <summary>Onde a roldana está no cabo: 0 no começo, 1 no fim.</summary>
        public float Progress => Riding ? Mathf.Clamp01(_dist / _length) : _returnFraction;

        protected override void OnInit(Params args)
        {
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", 7f));
            var offset = new Vector3(args.GetFloat("dx", 12f), args.GetFloat("dy", -3f), args.GetFloat("dz", 0f));
            var start = transform.position;
            var end = start + offset;
            _startTop = start + Vector3.up * PoleHeight;
            _endTop = end + Vector3.up * PoleHeight;
            _length = Mathf.Max(0.5f, (_endTop - _startTop).magnitude);
            _dir = (_endTop - _startTop) / _length;

            var wood = new Color(0.45f, 0.3f, 0.15f);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, PoleHeight * 0.5f, 0f), new Vector3(0.2f, PoleHeight * 0.5f, 0.2f), wood);
            var endPole = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.2f, PoleHeight * 0.5f, 0.2f), wood);
            endPole.transform.position = end + Vector3.up * PoleHeight * 0.5f;
            var cable = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(CableThickness, _length * 0.5f, CableThickness), new Color(0.2f, 0.2f, 0.2f));
            cable.transform.SetPositionAndRotation((_startTop + _endTop) * 0.5f, Quaternion.FromToRotation(Vector3.up, _dir));
            _trolley = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.15f)).transform;
            _trolley.position = _startTop;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _cooldown -= dt;

            if (Riding) { UpdateRide(dt); return; }

            if (_returnFraction > 0f)
            {
                _returnFraction = Mathf.Max(0f, _returnFraction - dt / ReturnSeconds);
                _trolley.position = Vector3.Lerp(_startTop, _endTop, _returnFraction);
            }

            if (Player == null || Player.Held || _cooldown > 0f || _returnFraction > 0f) return;
            if ((Player.Body.position - transform.position).sqrMagnitude > GrabRadius * GrabRadius) return;
            Riding = true;
            Player.Held = true;
            _dist = 0f;
            _rideClock = 0f;
        }

        private void UpdateRide(float dt)
        {
            if (Player == null || !Player.Held) { EndRide(); return; } // alguém soltou a criança (ex.: voltou ao ponto seguro)

            _rideClock += dt;
            var jump = Game.Input != null && Game.Input.Frame.JumpPressed && _rideClock > JumpGrace;
            if (jump)
            {
                Player.Held = false;
                Player.Launch(Vector3.zero); // cai onde estiver
                EndRide();
                return;
            }

            var t = Mathf.Clamp01(_rideClock / AccelSeconds);
            _dist += _speed * (t * t * (3f - 2f * t)) * dt;
            if (_dist >= _length)
            {
                MoveTo(_endTop);
                Player.Held = false;
                Player.Launch(_dir * ExitSpeed);
                EndRide();
                return;
            }
            MoveTo(Vector3.Lerp(_startTop, _endTop, _dist / _length));
        }

        private void MoveTo(Vector3 cablePoint)
        {
            _trolley.position = cablePoint;
            Player.Body.position = cablePoint - Vector3.up * HangBelow;
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void EndRide()
        {
            _returnFraction = Mathf.Clamp01(_dist / _length);
            Riding = false;
            _cooldown = GrabCooldown;
        }

        private void OnDestroy()
        {
            if (Riding && Player != null) Player.Held = false;
        }
    }
}
