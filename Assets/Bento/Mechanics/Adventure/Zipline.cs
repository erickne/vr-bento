using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Tirolesa: a criança encosta na roldana, é levada pelo cabo e solta no fim.
    /// rise (m) faz o poste de partida mais alto: a roldana iça a criança até o cabo antes de descer.
    /// endrise (m) faz o poste de chegada mais alto: a criança solta lá em cima e cai no chão.
    /// Se, no caminho, o corpo pendurado encostar em algo sólido, ela solta ali em vez de atravessar.
    /// </summary>
    public sealed class Zipline : MechanicBehaviour
    {
        private const float PoleHeight = 2.2f;       // m, altura dos postes sem rise
        private const float HangBelow = 1.3f;        // m dos pés até o cabo
        private const float GrabRadius = 1f;         // m do pé do poste de partida
        private const float AccelSeconds = 0.5f;     // s para chegar à velocidade cheia
        private const float ExitSpeed = 4f;          // m/s na direção do cabo ao soltar
        private const float ReturnSeconds = 1.5f;    // s da roldana voltando ao começo
        private const float GrabCooldown = 1f;       // s sem pegar de novo depois de soltar
        private const float JumpGrace = 0.2f;        // s depois de pegar em que o pulo é ignorado
        private const float CableThickness = 0.04f;  // m
        private const float HoistSpeed = 4f;         // m/s subindo pelo poste alto até o cabo
        // Corpo pendurado, para ver se encostou em algo: um pouco mais fino que o colisor da criança.
        private const float BodyRadius = 0.25f;      // m
        private const float BodyBottom = 0.15f;      // m acima dos pés
        private const float BodyTop = 1.1f;          // m acima dos pés
        private const float ClearFromEnds = 0.8f;    // m do começo e do fim do cabo em que não se confere (postes, chão)

        private Vector3 _start;
        private Vector3 _startTop;
        private Vector3 _endTop;
        private Vector3 _dir;
        private float _length;
        private float _rise;
        private float _speed = 7f;
        private Transform _trolley;
        private float _dist;                          // m andados no cabo
        private float _hoist;                         // m já içados pelo poste (até _rise)
        private float _rideClock;
        private float _returnFraction;                // 1 = no fim, 0 = no começo
        private float _cooldown;
        private readonly Collider[] _overlaps = new Collider[8];

        /// <summary>Verdadeiro enquanto a criança está sendo levada.</summary>
        public bool Riding { get; private set; }
        /// <summary>Onde a roldana está no cabo: 0 no começo, 1 no fim.</summary>
        public float Progress => Riding ? Mathf.Clamp01(_dist / _length) : _returnFraction;
        /// <summary>Verdadeiro se a última descida acabou porque o corpo encostou em algo no meio do cabo.</summary>
        public bool LastStoppedByWall { get; private set; }

        /// <summary>Direção do cabo, do topo do poste de partida ao de chegada.</summary>
        public Vector3 Direction => _dir;

        protected override void OnInit(Params args)
        {
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", 7f));
            _rise = Mathf.Max(0f, args.GetFloat("rise", 0f));
            var endRise = Mathf.Max(0f, args.GetFloat("endrise", 0f));
            var offset = new Vector3(args.GetFloat("dx", 12f), args.GetFloat("dy", -3f), args.GetFloat("dz", 0f));
            _start = transform.position;
            var end = _start + offset;
            var startPole = PoleHeight + _rise;
            var endPole = PoleHeight + endRise;
            _startTop = _start + Vector3.up * startPole;
            _endTop = end + Vector3.up * endPole;
            _length = Mathf.Max(0.5f, (_endTop - _startTop).magnitude);
            _dir = (_endTop - _startTop) / _length;

            var wood = new Color(0.45f, 0.3f, 0.15f);
            var startPost = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.2f, startPole * 0.5f, 0.2f), wood);
            startPost.transform.position = _start + Vector3.up * startPole * 0.5f;
            var endPost = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.2f, endPole * 0.5f, 0.2f), wood);
            endPost.transform.position = end + Vector3.up * endPole * 0.5f;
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
            if ((Player.Body.position - _start).sqrMagnitude > GrabRadius * GrabRadius) return;
            Riding = true;
            Game.Audio.Play(Cue.Zipline, Player.Body.position);
            LastStoppedByWall = false;
            Player.Held = true;
            _dist = 0f;
            _hoist = Mathf.Max(0f, Player.Body.position.y - _start.y);
            _rideClock = 0f;
        }

        private void UpdateRide(float dt)
        {
            if (Player == null || !Player.Held) { EndRide(); return; } // alguém soltou a criança (ex.: voltou ao ponto seguro)

            _rideClock += dt;
            var jump = Game.Input != null && Game.Input.Frame.JumpPressed && _rideClock > JumpGrace;
            if (jump)
            {
                Release(Vector3.zero); // cai onde estiver
                return;
            }

            // Poste alto: primeiro sobe pelo poste, com a roldana lá em cima esperando.
            if (_hoist < _rise)
            {
                _hoist = Mathf.Min(_rise, _hoist + HoistSpeed * dt);
                _trolley.position = _startTop;
                Player.Body.position = _start + Vector3.up * _hoist;
                Physics.SyncTransforms();
                if (_hoist < _rise) { _rideClock = 0f; return; }
            }

            var t = Mathf.Clamp01(_rideClock / AccelSeconds);
            var before = _dist;
            _dist += _speed * (t * t * (3f - 2f * t)) * dt;
            if (_dist >= _length)
            {
                MoveTo(_endTop);
                Release(_dir * ExitSpeed);
                return;
            }
            var next = Vector3.Lerp(_startTop, _endTop, _dist / _length);
            if (_dist > ClearFromEnds && _dist < _length - ClearFromEnds && Blocked(next - Vector3.up * HangBelow))
            {
                // Não atravessa: fica onde estava e solta ali.
                _dist = before;
                LastStoppedByWall = true;
                Release(Vector3.zero);
                return;
            }
            MoveTo(next);
        }

        /// <summary>O corpo pendurado com os pés em feet encostaria em algo sólido (que não seja a própria criança)?</summary>
        private bool Blocked(Vector3 feet)
        {
            var count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (BodyBottom + BodyRadius), feet + Vector3.up * (BodyTop - BodyRadius),
                BodyRadius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = _overlaps[i];
                if (hit == null || hit.transform.IsChildOf(Player.Body) || hit.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        private void MoveTo(Vector3 cablePoint)
        {
            _trolley.position = cablePoint;
            Player.Body.position = cablePoint - Vector3.up * HangBelow;
            (Player as PlayerMotor)?.Avatar.HoldAt(cablePoint); // as mãos vão no cabo
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Release(Vector3 velocity)
        {
            Player.Held = false;
            Player.Launch(velocity);
            EndRide();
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
