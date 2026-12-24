using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Efeito das armas de brinquedo num vilão que ainda não entende as armas sozinho (só IBubbleTarget):
    /// congela num bloco de gelo de pisar, deixa pintado e perdido, empurra ou deixa tonto. Enquanto dura,
    /// o comportamento dele fica desligado; a bolha e o pisão continuam valendo para mandar para a mochila.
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

        /// <summary>Aplica o golpe de uma arma.</summary>
        public void Apply(ToyHit hit)
        {
            switch (hit.Tool)
            {
                case "icegun": Freeze(FreezeS * hit.Power); break;
                case "paint": Blind(BlindS * hit.Power); break;
                case "blower": _push = hit.Direction * PushMps * hit.Power; Hold(); break;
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

        private void Freeze(float seconds)
        {
            _freeze = Mathf.Max(_freeze, seconds);
            _blind = 0f;
            Hold();
            if (_ice != null) return;
            // Bloco de gelo com colisor próprio: dá para subir nele.
            _ice = new GameObject("Ice");
            _ice.transform.SetParent(transform, false);
            _ice.transform.localPosition = new Vector3(0f, IceHeightM * 0.5f, 0f);
            _ice.transform.localRotation = Quaternion.identity;
            var box = _ice.AddComponent<BoxCollider>();
            box.size = new Vector3(IceSizeM, IceHeightM, IceSizeM);
            Art.Part(PrimitiveType.Cube, _ice.transform, Vector3.zero, new Vector3(IceSizeM, IceHeightM, IceSizeM), IceColor);
            Art.Part(PrimitiveType.Cube, _ice.transform, new Vector3(0.3f, 0.5f, -IceSizeM * 0.5f), new Vector3(0.15f, 0.5f, 0.02f), Color.white);
        }

        private void Blind(float seconds)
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

        private void Daze(float seconds)
        {
            _daze = Mathf.Max(_daze, seconds);
            Hold();
        }

        // Desliga o comportamento do vilão enquanto o efeito dura.
        private void Hold()
        {
            if (_target != null) _target.enabled = false;
        }

        private void Update()
        {
            if (_target == null) { Destroy(this); return; }
            // Foi para a mochila (bolha ou pisão): solta na hora para a animação de encolher rodar.
            if (!ToyTargets.Alive(_target) || (_target is Villain v && v.State == VillainState.Captured)) { Release(); return; }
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

        // Escorrega para longe; sem chão à frente, cai da plataforma.
        private void UpdatePush(float dt)
        {
            var step = _push * dt;
            var next = transform.position + step;
            if (!VillainMotion.TryStep(transform, next, -_push, dt, transform))
            {
                _push = Vector3.zero;
                _fall = FallS;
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
            if (!VillainMotion.TryStep(transform, transform.position + _wander * WanderMps * dt, _wander, dt, transform))
                _wander = -_wander;
        }

        private void Release()
        {
            _freeze = _blind = _daze = _fall = 0f;
            _push = Vector3.zero;
            if (_ice != null) { Destroy(_ice); _ice = null; }
            if (_paint != null) { Destroy(_paint); _paint = null; }
            if (_target != null) _target.enabled = true;
        }
    }
}
