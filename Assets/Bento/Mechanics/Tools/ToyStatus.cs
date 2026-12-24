using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Efeito das armas de brinquedo num vilão: congela num bloco de gelo de pisar, deixa pintado e perdido, empurra ou
    /// deixa tonto. No vilão antigo (Villain, Thief) o comportamento fica desligado enquanto dura; o Baddie fica ligado
    /// e só para de pensar (vê Busy), para o pisão, a bolha e a mochila continuarem do jeito dele.
    /// </summary>
    public sealed class ToyStatus : MonoBehaviour
    {
        public const float FreezeS = 4f;             // gelo da pistola (forte = x1.6)
        public const float BlindS = 5f;              // tinta nos olhos
        public const float DazeS = 1.2f;             // tontura do bumerangue no último golpe e do ímã
        public const float PushMps = 9f;             // velocidade do sopro (forte = x1.6)
        public const float PushDecayPerS = 3.5f;     // o sopro perde força
        public const float FallS = 0.7f;             // caindo da plataforma antes de reaparecer em casa
        public const float WanderMps = 1.1f;         // andar perdido, pintado
        public const float WanderTurnS = 1.3f;       // troca de rumo
        private const float IceSizeM = 1.5f;         // lado do bloco de gelo
        private const float IceHeightM = 1.7f;
        private static readonly Color IceColor = new Color(0.65f, 0.9f, 1f, 0.55f);
        private static readonly Color PaintColor = new Color(0.85f, 0.3f, 0.85f);

        private MonoBehaviour _target;
        private float _freeze, _blind, _daze, _fall;
        private Vector3 _push;
        private Vector3 _wander;
        private float _wanderTurn;
        private Vector3 _home;
        private GameObject _ice, _paint;
        private bool _keepEnabled;     // Baddie: não desliga, ele mesmo para de pensar
        private bool _flying;          // voador: o sopro e o andar perdido não procuram chão
        private float _iceSide = IceSizeM, _iceHeight = IceHeightM;
        private readonly RaycastHit[] _wall = new RaycastHit[4];

        /// <summary>Quem quer cuidar sozinho da tontura (o Baddie fecha os olhos). Nulo: a tontura fica aqui.</summary>
        public System.Action<float> OnDazed;

        /// <summary>Segundos de gelo que faltam.</summary>
        public float FrozenLeft => _freeze;
        /// <summary>Segundos de tinta que faltam.</summary>
        public float BlindLeft => _blind;
        /// <summary>Verdadeiro enquanto o sopro ainda empurra.</summary>
        public bool Pushed => _push.sqrMagnitude > 0.01f || _fall > 0f;
        /// <summary>Verdadeiro durante algum efeito (o vilão está desligado).</summary>
        public bool Busy => _freeze > 0f || _blind > 0f || _daze > 0f || Pushed;
        /// <summary>O bloco de gelo de pisar, quando congelado.</summary>
        public Collider Ice => _ice != null ? _ice.GetComponent<Collider>() : null;

        /// <summary>O status do alvo (criado na primeira vez).</summary>
        public static ToyStatus On(MonoBehaviour target)
        {
            var status = target.GetComponent<ToyStatus>();
            if (status != null) return status;
            status = target.gameObject.AddComponent<ToyStatus>();
            status._target = target;
            status._home = target is Villain v ? v.Home : target is Thief t ? t.Camp : target.transform.position;
            return status;
        }

        /// <summary>O status de um vilão que continua ligado (Baddie): casa, tamanho do gelo e se voa.</summary>
        public static ToyStatus On(MonoBehaviour target, Vector3 home, float heightM, float widthM, bool flying)
        {
            var status = On(target);
            status._home = home;
            status._keepEnabled = true;
            status._flying = flying;
            status._iceHeight = Mathf.Max(IceHeightM, heightM + 0.2f);
            status._iceSide = Mathf.Max(IceSizeM, widthM * 1.3f);
            return status;
        }

        /// <summary>Verdadeiro enquanto está dentro do gelo.</summary>
        public bool Frozen => _freeze > 0f;

        /// <summary>Aplica o golpe de uma arma.</summary>
        public void Apply(ToyHit hit)
        {
            switch (hit.Tool)
            {
                case "icegun": Freeze(FreezeS * hit.Power); break;
                case "paint": Blind(BlindS * hit.Power); break;
                case "blower": Push(hit.Direction * PushMps * hit.Power); break;
                case "boomerang": Boomerang(hit); break;
                case "magnet": Magnet(hit); break;
            }
        }

        // Bumerangue: tira uma vida; no último golpe só deixa tonto (quem manda para a mochila é a bolha ou o pisão).
        private void Boomerang(ToyHit hit)
        {
            if (_target is Villain v && v.HitsLeft <= 1) { Daze(DazeS * hit.Power); return; }
            if (_target is IBubbleTarget bubble && bubble.CanBeBubbled) bubble.OnBubbleHit();
        }

        // Ímã: puxa a peça roubada do ladrão (forte); no vilão de hoje, sem escudo, só um tranco.
        private void Magnet(ToyHit hit)
        {
            if (_target is Thief thief && thief.CanBeBubbled && !thief.Dropped) { thief.OnBubbleHit(); return; }
            Daze(DazeS * hit.Power);
        }

        /// <summary>Empurra com essa velocidade (m/s); o sopro perde força sozinho.</summary>
        public void Push(Vector3 velocity)
        {
            velocity.y = 0f;
            _push = velocity;
            Hold();
        }

        /// <summary>Congela por seconds num bloco de gelo de pisar.</summary>
        public void Freeze(float seconds)
        {
            _freeze = Mathf.Max(_freeze, seconds);
            _blind = 0f;
            Hold();
            if (_ice != null) return;
            // Bloco de gelo com colisor próprio: dá para subir nele.
            _ice = new GameObject("Ice");
            _ice.transform.SetParent(transform, false);
            _ice.transform.localRotation = Quaternion.identity;
            var box = _ice.AddComponent<BoxCollider>();
            _ice.transform.localPosition = new Vector3(0f, _iceHeight * 0.5f, 0f);
            box.size = new Vector3(_iceSide, _iceHeight, _iceSide);
            Art.Part(PrimitiveType.Cube, _ice.transform, Vector3.zero, new Vector3(_iceSide, _iceHeight, _iceSide), IceColor);
            Art.Part(PrimitiveType.Cube, _ice.transform, new Vector3(0.3f, 0.5f, -_iceSide * 0.5f), new Vector3(0.15f, 0.5f, 0.02f), Color.white);
        }

        /// <summary>Pinta os olhos por seconds: anda perdido (o gelo ganha da tinta).</summary>
        public void Blind(float seconds)
        {
            if (_freeze > 0f) return; // gelo ganha da tinta
            _blind = Mathf.Max(_blind, seconds);
            _wanderTurn = 0f;
            Hold();
            if (_paint != null) return;
            // Mancha de tinta no rosto.
            _paint = new GameObject("Paint");
            _paint.transform.SetParent(transform, false);
            _paint.transform.localPosition = new Vector3(0f, 1.1f, 0.3f);
            Art.Part(PrimitiveType.Sphere, _paint.transform, Vector3.zero, new Vector3(0.6f, 0.3f, 0.25f), PaintColor);
            Art.Part(PrimitiveType.Sphere, _paint.transform, new Vector3(0.25f, 0.2f, 0f), Vector3.one * 0.18f, PaintColor);
        }

        /// <summary>Tonto por seconds (ou quem cuida da tontura faz do jeito dele).</summary>
        public void Daze(float seconds)
        {
            if (OnDazed != null) { OnDazed(seconds); return; }
            _daze = Mathf.Max(_daze, seconds);
            Hold();
        }

        // Desliga o comportamento do vilão enquanto o efeito dura.
        private void Hold()
        {
            if (_target != null && !_keepEnabled) _target.enabled = false;
        }

        private void Update()
        {
            if (_target == null) { Destroy(this); return; }
            // Foi para a mochila (bolha ou pisão): solta na hora para a animação de encolher rodar.
            if (Gone()) { Release(); return; }
            if (!Busy) return;
            var dt = Time.deltaTime;
            if (_fall > 0f) UpdateFall(dt);
            else if (_push.sqrMagnitude > 0.01f) UpdatePush(dt);
            else if (_blind > 0f && _freeze <= 0f) UpdateWander(dt);
            _freeze = Mathf.Max(0f, _freeze - dt);
            _blind = Mathf.Max(0f, _blind - dt);
            _daze = Mathf.Max(0f, _daze - dt);
            if (!Busy) Release();
        }

        // Baddie: só solta quando vai para a mochila (debaixo da terra ele só não leva arma nova).
        private bool Gone()
        {
            if (_target is Baddie b) return b.State == BaddieState.Captured;
            return !ToyTargets.Alive(_target) || (_target is Villain v && v.State == VillainState.Captured);
        }

        // Voador: escorrega no ar, sem chão, e para na parede.
        private bool FlyStep(Vector3 step)
        {
            var length = step.magnitude;
            if (length < 0.0001f) return true;
            var count = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.5f, step / length, _wall, length + 0.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (!_wall[i].collider.transform.IsChildOf(transform)) return false;
            transform.position += step;
            return true;
        }

        // Escorrega para longe; sem chão à frente, cai da plataforma.
        private void UpdatePush(float dt)
        {
            var step = _push * dt;
            if (_flying)
            {
                if (!FlyStep(step)) _push = Vector3.zero;
                _push *= Mathf.Exp(-PushDecayPerS * dt);
                return;
            }
            var next = transform.position + step;
            if (!VillainMotion.TryStep(transform, next, -_push, dt, transform, out var wall))
            {
                _push = Vector3.zero;
                if (!wall) _fall = FallS;   // parede: só para (nunca atravessa); beirada: cai e volta para casa
                return;
            }
            _push *= Mathf.Exp(-PushDecayPerS * dt);
        }

        // Cai um pouco e reaparece em casa, tonto: ninguém se machuca.
        private void UpdateFall(float dt)
        {
            _fall -= dt;
            transform.position += Vector3.down * 6f * dt;
            if (_fall > 0f) return;
            transform.position = _home;
            Burst.Play(transform.parent, _home + Vector3.up, Color.white, 10, 2f, 0.5f);
            Daze(DazeS);
        }

        // Pintado: anda devagar para lados ao acaso, sem ver a criança.
        private void UpdateWander(float dt)
        {
            _wanderTurn -= dt;
            if (_wanderTurn <= 0f)
            {
                _wanderTurn = WanderTurnS;
                var a = Random.Range(0f, Mathf.PI * 2f);
                _wander = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            }
            var moved = _flying ? FlyStep(_wander * WanderMps * dt)
                : VillainMotion.TryStep(transform, transform.position + _wander * WanderMps * dt, _wander, dt, transform);
            if (!moved) _wander = -_wander;
        }

        private void Release()
        {
            _freeze = _blind = _daze = _fall = 0f;
            _push = Vector3.zero;
            if (_ice != null) { Destroy(_ice); _ice = null; }
            if (_paint != null) { Destroy(_paint); _paint = null; }
            if (_target != null && !_keepEnabled) _target.enabled = true;
        }
    }
}
