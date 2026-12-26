using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Plataforma que vai e volta entre dois pontos e leva a criança que está em cima.</summary>
    public sealed class MovingPlatform : MechanicBehaviour
    {
        private const float Thickness = 0.3f;        // m, espessura do tampo
        private const float CarryAbove = 0.3f;       // m acima do topo em que os pés ainda contam como "em cima"
        private const float CarryBelow = 0.1f;       // m abaixo do topo em que ainda contam
        private const float VisualLiftM = 0.03f;    // m que o desenho do tampo sobe sobre o colisor (cartão 114)
        private const float RimWidth = 0.2f;         // m de borda laranja de cada lado
        private const float MaxLiftM = 1.2f;         // m que o trajeto pode subir para não passar por dentro do chão
        private const float SoftBevelM = 0.1f;       // m da quina redonda do tampo macio
        private const float GlowBreathe = 0.025f;    // fração que o miolo amarelo incha e desincha (peça que anda)

        private Vector3 _start;
        private Vector3 _end;
        private float _seconds = 3f;
        private float _wait = 1f;
        private float _w = 3f;
        private float _d = 3f;
        private bool _waitingSignal;
        private float _clock;                        // s andados desde o começo (só conta depois do sinal)
        private System.IDisposable _sub;
        private const float HearM = 12f;             // m: a partida só soa com a criança por perto
        private int _dir;                            // +1 indo, -1 voltando, 0 parada

        /// <summary>Onde está no trajeto: 0 no ponto inicial, 1 no final.</summary>
        public float Progress { get; private set; }
        /// <summary>Verdadeiro se já foi liberada (sem sinal, sempre).</summary>
        public bool Running => !_waitingSignal;
        /// <summary>Verdadeiro se levou a criança neste quadro.</summary>
        public bool Carrying { get; private set; }
        /// <summary>Ponto inicial do trajeto (topo do tampo, no mundo).</summary>
        public Vector3 From => _start;
        /// <summary>Ponto final do trajeto (topo do tampo, no mundo).</summary>
        public Vector3 To => _end;
        /// <summary>m: o maior lado do tampo.</summary>
        public float Span => Mathf.Max(_w, _d);

        protected override void OnInit(Params args)
        {
            _start = transform.position;
            _end = _start + new Vector3(args.GetFloat("dx", 6f), args.GetFloat("dy", 0f), args.GetFloat("dz", 0f));
            _seconds = Mathf.Max(0.1f, args.GetFloat("seconds", 3f));
            _wait = Mathf.Max(0f, args.GetFloat("wait", 1f));
            _w = args.GetFloat("w", 3f);
            _d = args.GetFloat("d", 3f);

            // O topo do tampo fica na posição da peça; o corpo desce 0,3 m.
            var inner = new Vector3(Mathf.Max(0.1f, _w - 2f * RimWidth), 0.02f, Mathf.Max(0.1f, _d - 2f * RimWidth));
            if (Vida.On)
            {
                // Tampo de quinas redondas num filho só de desenho (afunda ao pisar); o miolo amarelo pulsa devagar.
                var visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
                // Cartão 114: o desenho sobe 3 cm sobre o colisor (parada rente ao chão, o topo brigava com o terreno).
                Art.Soft(RoundMesh.SoftBox(new Vector3(_w, Thickness + VisualLiftM, _d), SoftBevelM), visual, new Vector3(0f, -Thickness * 0.5f + VisualLiftM * 0.5f, 0f), new Color(1f, 0.55f, 0.1f));
                var glow = Art.Soft(RoundMesh.SoftBox(inner, -1f, 1), visual, Vector3.up * VisualLiftM, new Color(1f, 0.85f, 0.15f));
                Vida.Mark(glow, Vida.Kind.Breathe, GlowBreathe);
                Pisada.Watch(visual, Game, Vector3.zero, new Vector2(_w * 0.5f, _d * 0.5f));
            }
            else
            {
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, -Thickness * 0.5f + VisualLiftM * 0.5f, 0f),
                    new Vector3(_w, Thickness + VisualLiftM, _d), new Color(1f, 0.55f, 0.1f));
                Art.Part(PrimitiveType.Cube, transform, Vector3.up * VisualLiftM, inner, new Color(1f, 0.85f, 0.15f));
            }
            var box = gameObject.AddComponent<BoxCollider>();
            // Cartão 114: o colisor sobe junto com o desenho (VisualLiftM): o pé fica em cima do tampo, não afundado nele.
            box.center = new Vector3(0f, -Thickness * 0.5f + VisualLiftM * 0.5f, 0f);
            box.size = new Vector3(_w, Thickness + VisualLiftM, _d);
            // Corpo cinemático: collider que se mexe precisa disso para a física não recalcular tudo.
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;

            var signal = args.GetString("signal", "");
            if (signal != "")
            {
                _waitingSignal = true;
                _sub = Game.Events.Subscribe<Signal>(e =>
                {
                    if (string.Equals(e.Name, signal, System.StringComparison.OrdinalIgnoreCase)) _waitingSignal = false;
                });
            }
        }

        // Cartão 91: com tudo já nascido, acerta o trajeto para a plataforma (e a nuvem com os pompons) nunca
        // entrar no chão, no cenário ou numa peça parada: encurta a ponta que encosta ou sobe o caminho um pouco.
        private void Start()
        {
            Physics.SyncTransforms();
            var from = _start;
            var to = _end;
            if (!PathClearance.Clear(transform, PathClearance.BoxesOf(transform), transform.rotation, ref from, ref to, MaxLiftM)) return;
            _start = from;
            _end = to;
            transform.position = Vector3.Lerp(_start, _end, Progress);
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (_waitingSignal) { Carrying = false; return; }

            var before = transform.position;
            var onTop = PlayerOnTop();

            _clock += Time.deltaTime;
            var was = Progress;
            Progress = Evaluate(_clock);
            var after = Vector3.Lerp(_start, _end, Progress);
            // Saiu de uma parada (ou virou): um zumbido curto de elevador.
            var dir = Progress > was ? 1 : Progress < was ? -1 : 0;
            if (dir != 0 && dir != _dir && PlayerWithin(after, HearM)) Game.Audio.Play(Cue.Lift, after, 0.45f);
            _dir = dir;
            transform.position = after;

            Carrying = onTop;
            if (!onTop) return;
            Player.Body.position += after - before;
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        /// <summary>Trajeto completo: ida, pausa, volta, pausa. Suaviza a partida e a chegada.</summary>
        private float Evaluate(float t)
        {
            var cycle = 2f * (_seconds + _wait);
            var m = t % cycle;
            if (m < _seconds) return Smooth(m / _seconds);
            m -= _seconds;
            if (m < _wait) return 1f;
            m -= _wait;
            if (m < _seconds) return Smooth(1f - m / _seconds);
            return 0f;
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        private bool PlayerOnTop()
        {
            if (Player == null || !Player.Grounded) return false;
            var local = transform.InverseTransformPoint(Player.Body.position);
            return Mathf.Abs(local.x) <= _w * 0.5f && Mathf.Abs(local.z) <= _d * 0.5f
                && local.y <= CarryAbove && local.y >= -CarryBelow;
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
