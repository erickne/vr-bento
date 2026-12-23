using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Mostra para onde ir: uma seta grande pulando em cima do alvo do passo atual (aparece até
    /// atrás de parede) e uma setinha nos pés da criança apontando o caminho.
    /// </summary>
    public sealed class GoalGuide : MonoBehaviour
    {
        private const float ScanEverySeconds = 0.4f;
        private const float BeaconHeightM = 2.6f;      // acima do alvo
        private const float BeaconBobM = 0.35f;
        private const float BeaconBobHz = 1.4f;
        private const float CompassRadiusM = 1.3f;     // distância da setinha aos pés
        private const float CompassHideM = 2.5f;         // perto do alvo a setinha some
        private const int ZTestAlways = 8;

        private static readonly Color Yellow = new Color(1f, 0.85f, 0.1f);

        private GameContext _game;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<MechanicBehaviour> _pieces = new List<MechanicBehaviour>();
        private Transform _beacon;
        private Transform _compass;
        private string _goal;
        private float _scan;

        /// <summary>A peça para onde o guia aponta agora (null se não há).</summary>
        public MechanicBehaviour Target { get; private set; }
        /// <summary>O objetivo que o guia está usando (pode ser o que vem antes do passo, como juntar porcas).</summary>
        public string ActiveGoal { get; private set; }

        public static GoalGuide Create(GameContext game, Transform parent)
        {
            var go = new GameObject("GoalGuide");
            go.transform.SetParent(parent, false);
            var guide = go.AddComponent<GoalGuide>();
            guide._game = game;
            guide.Build();
            guide._subs.Add(game.Events.Subscribe<MissionStepStarted>(e => { guide._goal = e.Goal; guide._scan = 0f; }));
            guide._subs.Add(game.Events.Subscribe<LevelCompleted>(_ => { guide._goal = null; guide._scan = 0f; }));
            return guide;
        }

        private void Build()
        {
            // Material próprio: a seta precisa aparecer por cima de tudo.
            var paint = new Material(Art.Paint(Yellow)) { renderQueue = 4000 };
            paint.SetFloat("_ZTest", ZTestAlways);

            _beacon = Arrow("Beacon", paint, 0.9f);
            _beacon.localRotation = Quaternion.Euler(180f, 0f, 0f);   // ponta para baixo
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
            head.GetComponent<MeshRenderer>().sharedMaterial = paint;
            shaft.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return root;
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        private void LateUpdate()
        {
            _scan -= Time.deltaTime;
            if (_scan <= 0f) { _scan = ScanEverySeconds; Target = Find(); }
            if (Target == null || !Target.isActiveAndEnabled || _game.Player == null)
            {
                _beacon.gameObject.SetActive(false);
                _compass.gameObject.SetActive(false);
                return;
            }

            var at = Target.transform.position;
            var bob = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * BeaconBobHz)) * BeaconBobM;
            _beacon.gameObject.SetActive(true);
            _beacon.position = at + Vector3.up * (BeaconHeightM + bob);
            _beacon.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);

            var feet = _game.Player.Center;
            var way = at - feet;
            way.y = 0f;
            var show = way.magnitude > CompassHideM;
            _compass.gameObject.SetActive(show);
            if (!show) return;
            var dir = way.normalized;
            _compass.position = new Vector3(feet.x, feet.y - 0.35f, feet.z) + dir * CompassRadiusM;
            // Deitada no chão, com a ponta para o alvo.
            _compass.rotation = Quaternion.LookRotation(Vector3.down, dir);
        }

        // A peça de maior prioridade que responde ao objetivo; empate, a mais perto.
        private MechanicBehaviour Find()
        {
            ActiveGoal = _goal;
            if (string.IsNullOrEmpty(_goal) || _game.LevelRoot == null || _game.Player == null) return null;
            _game.LevelRoot.GetComponentsInChildren(false, _pieces);
            var best = Best(_goal);
            if (best != null) return best;

            // Ninguém responde ainda: talvez falte algo antes (porcas para a oficina).
            foreach (var piece in _pieces)
            {
                var first = piece.NeedsFirst(_goal);
                if (first == null) continue;
                ActiveGoal = first;
                return Best(first);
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
