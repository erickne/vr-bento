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

        private const float HandleDropM = 0.22f;     // m da barra de segurar até a roldana, junto dos postes
        private const float SagPerM = 0.02f;         // m de barriga do cabo por metro de vão
        private const float SagMinM = 0.12f, SagMaxM = 0.35f; // m: limites da barriga
        private const float PostAboveM = 0.1f;       // m de poste acima de onde o cabo prende
        private const float PostBackM = 0.2f;        // m que cada poste recua da ponta do cabo
        private const float GripHalfM = 0.22f;       // m: meia largura da barra de segurar
        private const float SwingDeg = 7f;           // graus que a barra balança parada
        private const float SwingHz = 0.45f;         // balanços por segundo

        private Transform _carriage, _hanger, _grip; // roldana, haste e barra (só com a vida ligada)
        private float _sag, _swing, _phase;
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
            if (Vida.On) { BuildSoft(end, startPole, endPole, wood); return; }
            var startPost = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.2f, startPole * 0.5f, 0.2f), wood);
            startPost.transform.position = _start + Vector3.up * startPole * 0.5f;
            var endPost = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.2f, endPole * 0.5f, 0.2f), wood);
            endPost.transform.position = end + Vector3.up * endPole * 0.5f;
            var cable = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(CableThickness, _length * 0.5f, CableThickness), new Color(0.2f, 0.2f, 0.2f));
            cable.transform.SetPositionAndRotation((_startTop + _endTop) * 0.5f, Quaternion.FromToRotation(Vector3.up, _dir));
            _trolley = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.15f)).transform;
            _trolley.position = _startTop;
        }

        // Tirolesa macia: postes de torno com bola no topo, cabo com barriga (preso mais alto nos postes) e, no lugar
        // da bola, uma roldana no cabo com a barra de segurar pendurada. A barra fica sempre no ponto das mãos.
        private void BuildSoft(Vector3 end, float startPole, float endPole, Color wood)
        {
            _sag = Mathf.Clamp(_length * SagPerM, SagMinM, SagMaxM);
            var above = HandleDropM + _sag;
            // Os postes recuam um palmo para trás de cada ponta: a barra de segurar fica na frente do poste, à vista.
            var flat = new Vector3(_dir.x, 0f, _dir.z);
            var back = flat.sqrMagnitude > 1e-6f ? flat.normalized * PostBackM : Vector3.zero;
            Art.Soft(PecaMesh.Rod(0.1f, startPole + above + PostAboveM, 8, 0.13f), transform, Vector3.zero, wood).transform.position = _start - back;
            Art.Soft(PecaMesh.Rod(0.1f, endPole + above + PostAboveM, 8, 0.13f), transform, Vector3.zero, wood).transform.position = end + back;
            var along = Quaternion.LookRotation(_dir, flat.sqrMagnitude > 1e-6f ? Vector3.up : Vector3.forward);
            var span = _length + PostBackM * 2f;                               // o cabo vai de poste a poste
            var rounded = Mathf.Max(0.1f, Mathf.Round(span * 10f) / 10f);      // o comprimento que a malha da corda usa
            var cable = PecaMesh.Rope(transform, Vector3.zero, span, _sag, new Color(0.2f, 0.2f, 0.2f), CableThickness * 0.5f).transform;
            cable.SetPositionAndRotation(_startTop - _dir * PostBackM + along * Vector3.up * above, along);
            cable.localScale = new Vector3(PecaMesh.ThinScale, 1f, span / rounded);

            var yellow = new Color(1f, 0.85f, 0.15f);
            var iron = new Color(0.36f, 0.38f, 0.42f);
            _trolley = new GameObject("Trolley").transform;
            _trolley.SetParent(transform, false);
            _trolley.SetPositionAndRotation(_startTop, along);
            _carriage = new GameObject("Carriage").transform;
            _carriage.SetParent(_trolley, false);
            Art.Soft(RoundMesh.Torus(0.1f, 0.045f, 10, 5), _carriage, Vector3.zero, yellow).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            _hanger = PecaMesh.Stick(_carriage, Vector3.zero, 0.018f, 1f, iron, 0f, 5, Vector3.down).transform;
            _grip = new GameObject("Grip").transform;
            _grip.SetParent(_carriage, false);
            PecaMesh.Stick(_grip, new Vector3(-GripHalfM, 0f, 0f), 0.035f, GripHalfM * 2f, yellow, 0f, 6, Vector3.right);
            foreach (var side in new[] { -1f, 1f })
                PecaMesh.BallPart(_grip, new Vector3(side * GripHalfM, 0f, 0f), Vector3.one * 0.11f, yellow, 8, 4);
            _phase = Mathf.Repeat(_start.x * 0.37f + _start.z * 0.61f, 1f) * Mathf.PI * 2f;
            PlaceHandle();
        }

        // Põe a roldana na altura do cabo ali (a barriga some perto dos postes) e balança a barra quando ninguém segura.
        private void PlaceHandle()
        {
            // Posição no cabo de poste a poste (0 a 1): a barriga é maior no meio do vão.
            var v = (PostBackM + Progress * _length) / (_length + PostBackM * 2f);
            var drop = HandleDropM + _sag * (1f - 4f * v * (1f - v));
            _carriage.localPosition = new Vector3(0f, drop, 0f);
            _hanger.localScale = new Vector3(PecaMesh.ThinScale, drop, PecaMesh.ThinScale);
            _grip.localPosition = new Vector3(0f, -drop, 0f);
            _swing = Mathf.MoveTowards(_swing, Riding ? 0f : 1f, Time.deltaTime * 2f);
            _carriage.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * SwingHz * Mathf.PI * 2f + _phase) * SwingDeg * _swing);
        }

        private void LateUpdate()
        {
            if (_carriage != null) PlaceHandle();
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
