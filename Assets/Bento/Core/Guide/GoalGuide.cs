using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Mostra para onde ir: uma seta grande pulando em cima do alvo do passo atual (aparece até
    /// atrás de parede) e uma setinha nos pés da criança apontando o caminho.
    /// A criança nunca fica sem seta enquanto a fase não acabou: se ninguém responde ao passo, nem ao que falta
    /// antes dele, a seta vai para a próxima bandeira ainda não alcançada e, sem bandeira, para a zona mais perto.
    /// </summary>
    public sealed class GoalGuide : MonoBehaviour
    {
        private const float ScanEverySeconds = 0.4f;
        private const float BeaconHeightM = 2.6f;      // acima do alvo
        private const float BeaconBobM = 0.35f;
        private const float BeaconBobHz = 1.4f;
        private const float CompassRadiusM = 1.3f;     // distância da setinha aos pés
        private const float CompassHideM = 2.5f;         // perto do alvo a setinha some
        private const float CompassHeadGapM = 0.45f;   // terceira pessoa: da ponta de baixo da setinha ao topo da cabeça (antena e chapéu contam)
        private const float CompassOverheadScale = 1.5f; // terceira pessoa: a setinha sobre a cabeça é maior, para a criança ler
        private const float HeadGapM = 0.6f;           // folga entre a ponta da seta e o topo da cabeça (antena e chapéu contam)
        private const float MaxLiftM = 1.6f;           // a seta nunca sobe mais que isto por causa de um robô (não sai do quadro)
        private const float OverRobotRadiusM = 1.2f;   // robô a esta distância (no chão) do alvo pode bater na seta
        private const float LiftRiseS = 0.1f;
        private const float LiftFallS = 0.35f;
        private const int ZTestAlways = 8;
        private const string FallbackCheckpoint = "checkpoint:*";
        private const string FallbackZone = "zone:*";

        private static readonly Color Yellow = new Color(1f, 0.85f, 0.1f);

        private GameContext _game;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<MechanicBehaviour> _pieces = new List<MechanicBehaviour>();
        private Transform _beacon;
        private Transform _compass;
        private readonly List<PlayerAvatar> _robots = new List<PlayerAvatar>();
        private float _tipBelowM = 0.6f;     // do pivô da seta grande até a ponta
        private float _lift, _liftVel;
        private string _goal;
        private float _scan;

        /// <summary>A peça para onde o guia aponta agora (null se não há).</summary>
        public MechanicBehaviour Target { get; private set; }
        /// <summary>O objetivo que o guia está usando (pode ser o que vem antes do passo, como juntar porcas).</summary>
        public string ActiveGoal { get; private set; }
        /// <summary>Verdadeiro quando ninguém respondia ao passo e a seta foi para uma bandeira ou zona de reserva.</summary>
        public bool UsingFallback { get; private set; }
        /// <summary>A seta grande está à vista.</summary>
        public bool BeaconShown => _beacon != null && _beacon.gameObject.activeSelf;
        /// <summary>A setinha dos pés está à vista (some perto do alvo).</summary>
        public bool CompassShown => _compass != null && _compass.gameObject.activeSelf;

        public static GoalGuide Create(GameContext game, Transform parent)
        {
            var go = new GameObject("GoalGuide");
            go.transform.SetParent(parent, false);
            var guide = go.AddComponent<GoalGuide>();
            guide._game = game;
            guide.Build();
            guide._subs.Add(game.Events.Subscribe<MissionStepStarted>(e => { guide._goal = e.Goal; guide._scan = 0f; }));
            guide._subs.Add(game.Events.Subscribe<LevelCompleted>(_ => { guide._goal = null; guide._scan = 0f; }));
            // Depois de voltar ao ponto seguro ou de fechar uma missão, procura de novo na hora.
            guide._subs.Add(game.Events.Subscribe<PlayerRespawned>(_ => guide._scan = 0f));
            guide._subs.Add(game.Events.Subscribe<MissionCompleted>(_ => guide._scan = 0f));
            return guide;
        }

        private void Build()
        {
            // Material próprio: a seta precisa aparecer por cima de tudo.
            var paint = new Material(Art.Paint(Yellow)) { renderQueue = 4000 };
            paint.SetFloat("_ZTest", ZTestAlways);

            _beacon = Arrow("Beacon", paint, 0.9f);
            _beacon.localRotation = Quaternion.Euler(180f, 0f, 0f);   // ponta para baixo
            // A ponta fica abaixo do pivô: medida nos desenhos, para a folga da cabeça ser exata.
            var low = float.MaxValue;
            foreach (var r in _beacon.GetComponentsInChildren<Renderer>()) low = Mathf.Min(low, r.bounds.min.y);
            if (low < float.MaxValue) _tipBelowM = Mathf.Max(0.2f, _beacon.position.y - low);
            _compass = Arrow("Compass", paint, 0.45f);
            _beacon.gameObject.SetActive(false);
            _compass.gameObject.SetActive(false);
        }

        private Transform Arrow(string name, Material paint, float size)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var head = Art.Cone(root, new Vector3(0f, size * 0.25f, 0f), new Vector3(size, size * 0.6f, size * 0.35f), Yellow);
            var shaft = Art.Part(PrimitiveType.Cube, root, new Vector3(0f, -size * 0.35f, 0f), new Vector3(size * 0.38f, size * 0.7f, size * 0.2f), Yellow);
            // A seta é um sinal, não uma coisa do mundo: não faz sombra no chão.
            foreach (var part in new[] { head, shaft })
            {
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = paint;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        private void LateUpdate()
        {
            // Cena de história: as peças estão desligadas e a seta some; no fim ela procura de novo na hora.
            if (_game.Pause.Active)
            {
                _scan = 0f;
                _beacon.gameObject.SetActive(false);
                _compass.gameObject.SetActive(false);
                return;
            }
            _scan -= Time.deltaTime;
            // O alvo sumiu (foi pego, desligou) ou deixou de responder: procura outro já, sem esperar a volta.
            // (object) para ver também o alvo destruído, que o Unity diz ser null; sem alvo, a volta normal procura.
            var lost = (object)Target != null && (Target == null || !Target.isActiveAndEnabled || !Target.Answers(ActiveGoal));
            if (_scan <= 0f || (lost && !string.IsNullOrEmpty(_goal)))
            {
                _scan = ScanEverySeconds;
                Target = Find();
                // Os robôs da partida (a criança e o amigo): a seta se afasta da cabeça de quem estiver embaixo dela.
                if (transform.parent != null) transform.parent.GetComponentsInChildren(true, _robots);
            }
            if (Target == null || !Target.isActiveAndEnabled || _game.Player == null)
            {
                _beacon.gameObject.SetActive(false);
                _compass.gameObject.SetActive(false);
                return;
            }

            var at = Target.transform.position;
            var bob = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * BeaconBobHz)) * BeaconBobM;
            _beacon.gameObject.SetActive(true);
            // Robô embaixo da seta (a criança parada no alvo, pulando, o amigo): a ponta fica HeadGapM acima do topo real
            // da cabeça, com antena e chapéu. Sobe rápido e desce devagar para não tremer.
            var wanted = 0f;
            foreach (var robot in _robots)
            {
                if (robot == null || !robot.ShownInWorld) continue;
                var off = robot.transform.position - at;
                off.y = 0f;
                if (off.magnitude > OverRobotRadiusM) continue;
                var pivot = robot.TopY() + HeadGapM + _tipBelowM;
                wanted = Mathf.Max(wanted, pivot - (at.y + BeaconHeightM));
            }
            wanted = Mathf.Clamp(wanted, 0f, MaxLiftM);
            _lift = Mathf.SmoothDamp(_lift, wanted, ref _liftVel, wanted > _lift ? LiftRiseS : LiftFallS);
            _beacon.position = at + Vector3.up * (BeaconHeightM + _lift + bob);
            _beacon.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);

            var feet = _game.Player.Center;
            var way = at - feet;
            way.y = 0f;
            var show = way.magnitude > CompassHideM;
            _compass.gameObject.SetActive(show);
            if (!show) return;
            var dir = way.normalized;
            var cam = _game.Camera?.Camera;
            if (cam != null && !_game.Camera.FirstPerson && !_game.Camera.Goggles && OverHead(cam, dir)) return;
            _compass.localScale = Vector3.one;
            _compass.position = new Vector3(feet.x, feet.y - 0.35f, feet.z) + dir * CompassRadiusM;
            // Deitada no chão, com a ponta para o alvo.
            _compass.rotation = Quaternion.LookRotation(Vector3.down, dir);
        }

        // Terceira pessoa: a setinha fica de frente para a lente, bem acima da cabeça (antena e chapéu contam), e aponta como num mapa visto de cima:
        // para a frente da câmera = para cima na tela. Assim a forma aparece inteira em qualquer direção e nunca cruza o robô.
        private bool OverHead(Camera cam, Vector3 dir)
        {
            var avatar = _game.Player.Body != null ? _game.Player.Body.GetComponentInChildren<PlayerAvatar>() : null;
            if (avatar == null || !avatar.ShownInWorld) return false;
            var camT = cam.transform;
            var flat = camT.forward; flat.y = 0f;
            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, flat);
            var screenUp = flat * Vector3.Dot(dir, flat) + right * Vector3.Dot(dir, right);
            // Ponta para a lente de frente: o desenho nunca fica de ponta (sempre de face para a câmera).
            var face = camT.forward;
            var up = Vector3.ProjectOnPlane(screenUp, face);
            if (up.sqrMagnitude < 1e-4f) up = camT.up;
            _compass.localScale = Vector3.one * CompassOverheadScale;
            var half = 0.45f * CompassOverheadScale * 0.9f;   // meia altura do desenho (tamanho 0.45)
            var at = avatar.transform.position;
            _compass.position = new Vector3(at.x, avatar.TopY() + CompassHeadGapM + half, at.z);
            _compass.rotation = Quaternion.LookRotation(face, up.normalized);
            return true;
        }

        // A peça de maior prioridade que responde ao objetivo; empate, a mais perto.
        private MechanicBehaviour Find()
        {
            ActiveGoal = _goal;
            UsingFallback = false;
            if (string.IsNullOrEmpty(_goal) || _game.LevelRoot == null || _game.Player == null) return null;
            _game.LevelRoot.GetComponentsInChildren(false, _pieces);
            var best = Best(_goal);
            if (best != null) return best;

            // Ninguém responde ainda: talvez falte algo antes (porcas para a oficina). Tenta cada pedido.
            foreach (var piece in _pieces)
            {
                var first = piece == null ? null : piece.NeedsFirst(_goal);
                if (first == null) continue;
                best = Best(first);
                if (best == null) continue;
                ActiveGoal = first;
                return best;
            }

            // Nada para apontar: a próxima bandeira, ou a zona mais perto (a saída, a nave). Nunca a seta some.
            foreach (var fallback in new[] { FallbackCheckpoint, FallbackZone })
            {
                best = Best(fallback);
                if (best == null) continue;
                ActiveGoal = fallback;
                UsingFallback = true;
                return best;
            }
            return null;
        }

        private MechanicBehaviour Best(string goal)
        {
            MechanicBehaviour best = null;
            var bestPriority = int.MinValue;
            var bestDistance = float.MaxValue;
            var from = _game.Player.Center;
            foreach (var piece in _pieces)
            {
                if (piece == null || !piece.Answers(goal)) continue;
                var distance = (piece.transform.position - from).sqrMagnitude;
                if (piece.GoalPriority < bestPriority) continue;
                if (piece.GoalPriority == bestPriority && distance >= bestDistance) continue;
                best = piece;
                bestPriority = piece.GoalPriority;
                bestDistance = distance;
            }
            return best;
        }
    }
}
