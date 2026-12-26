using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fuga ("escape"): uma pedra enorme e risonha rola atrás da criança por um caminho até a saída. Chegar na saída
    /// vence (a pedra bate e vira pó). Se a pedra encosta, a criança volta ao começo da fuga (Player.Respawn: um
    /// coração, como cair num buraco; ninguém se machuca) e a pedra também. Argumentos: id; path "x,z|x,z|..." (metros
    /// desta peça): o primeiro ponto é onde a pedra espera, o segundo é o começo da fuga, o último é a saída;
    /// speed (m/s no Normal); lead (s de vantagem); r (raio da pedra, m).
    /// </summary>
    public sealed class BoulderEscape : MissionChallenge
    {
        private const float DefaultSpeedMps = 4.7f;     // mais que andar (4,1); no Difícil (x1,15) ainda menos que correr (5,5)
        private const float DefaultLeadS = 1.5f;
        private const float DefaultRadiusM = 1.5f;
        private const float StartRadiusM = 2.5f;        // a criança neste raio do começo: a fuga começa
        private const float ExitRadiusM = 3f;
        private const float CatchExtraM = 0.3f;         // a pedra pega a este tanto além do raio dela
        private const float RumbleEveryS = 1.2f;
        private const float CrashS = 0.8f;              // tempo virando pó na saída
        private const float WaitBobM = 0.08f;
        private static readonly Color Rock = new Color(0.6f, 0.57f, 0.62f);
        private static readonly Color RockDark = new Color(0.42f, 0.4f, 0.47f);

        private readonly List<Vector3> _path = new List<Vector3>();
        private float _baseSpeed, _baseLead, _radius;
        private Transform _boulder, _ball;
        private int _next;
        private float _lead;
        private float _rumbleT;
        private float _crashT = -1f;
        private Vector3 _exitMark;

        /// <summary>Onde a pedra está, no mundo.</summary>
        public Vector3 BoulderPosition => _boulder.position;
        /// <summary>O começo da fuga (onde a criança volta se a pedra pega).</summary>
        public Vector3 StartPoint => _path.Count > 1 ? _path[1] : transform.position;
        /// <summary>A saída.</summary>
        public Vector3 ExitPoint => _path.Count > 0 ? _path[_path.Count - 1] : transform.position;
        /// <summary>A pedra está rolando (a vantagem acabou).</summary>
        public bool Rolling => Phase == ChallengePhase.Running && _lead <= 0f;
        /// <summary>Velocidade da pedra agora, m/s.</summary>
        public float Speed => _baseSpeed * Tuning.SpeedFactor;
        /// <summary>Os pontos do caminho, no mundo.</summary>
        public IReadOnlyList<Vector3> Path => _path;

        protected override string Kind => ChallengeKinds.Escape;
        protected override string Icon => "escape";
        protected override string[] HintIcons => new[] { "escape", "speed", "flag" };
        protected override Vector3 GuidePoint => Phase == ChallengePhase.Running ? ExitPoint : StartPoint;
        protected override IReadOnlyList<Vector3> TrailPoints => _path.Count > 1 ? _path.GetRange(1, _path.Count - 1) : _path;

        protected override void Build(Params args)
        {
            _baseSpeed = Mathf.Max(0.5f, args.GetFloat("speed", DefaultSpeedMps));
            _baseLead = Mathf.Max(0f, args.GetFloat("lead", DefaultLeadS));
            _radius = Mathf.Max(0.5f, args.GetFloat("r", DefaultRadiusM));
            _path.AddRange(ParsePath(args.GetString("path")));
            if (_path.Count < 3)
            {
                _path.Clear();
                _path.Add(transform.position - transform.forward * 6f);
                _path.Add(transform.position);
                _path.Add(transform.position + transform.forward * 20f);
            }
            BuildBoulder();
            BuildExit();
        }

        // Bolão de pedra com manchas e cara de bobo (não é bravo: é uma brincadeira de correr).
        private void BuildBoulder()
        {
            _boulder = new GameObject("Boulder").transform;
            _boulder.SetParent(transform, false);
            _ball = new GameObject("Ball").transform;
            _ball.SetParent(_boulder, false);
            _ball.localPosition = Vector3.up * _radius;
            Art.Part(PrimitiveType.Sphere, _ball, Vector3.zero, Vector3.one * _radius * 2f, Rock);
            foreach (var (p, s) in new[] { (new Vector3(0.6f, 0.5f, 0.4f), 0.5f), (new Vector3(-0.5f, -0.3f, 0.6f), 0.4f), (new Vector3(0.2f, -0.7f, -0.5f), 0.45f), (new Vector3(-0.4f, 0.6f, -0.5f), 0.35f) })
                Art.Part(PrimitiveType.Sphere, _ball, p.normalized * _radius * 0.88f, Vector3.one * _radius * s, RockDark);
            // Olhos e boca na frente, fora da bola que gira, para a cara não rodar.
            var face = new GameObject("Face").transform;
            face.SetParent(_boulder, false);
            face.localPosition = new Vector3(0f, _radius * 1.15f, _radius * 0.92f);
            foreach (var x in new[] { -0.32f, 0.32f })
            {
                Art.Part(PrimitiveType.Sphere, face, new Vector3(x * _radius, 0.15f * _radius, 0f), Vector3.one * _radius * 0.34f, Color.white);
                Art.Part(PrimitiveType.Sphere, face, new Vector3(x * _radius, 0.15f * _radius, 0.12f * _radius), Vector3.one * _radius * 0.16f, new Color(0.15f, 0.1f, 0.2f));
            }
            Art.Part(PrimitiveType.Sphere, face, new Vector3(0f, -0.25f * _radius, 0.02f), new Vector3(_radius * 0.5f, _radius * 0.18f, _radius * 0.1f), new Color(0.35f, 0.1f, 0.15f));
        }

        // Arco de saída: dois postes e uma faixa verde no fim do caminho.
        private void BuildExit()
        {
            var exit = new GameObject("Exit").transform;
            exit.SetParent(transform, false);
            exit.position = ExitPoint;
            var from = _path[_path.Count - 2];
            var dir = ExitPoint - from;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) exit.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var green = new Color(0.3f, 0.85f, 0.4f);
            foreach (var x in new[] { -2f, 2f })
                Art.Part(PrimitiveType.Cylinder, exit, new Vector3(x, 1.4f, 0f), new Vector3(0.22f, 1.4f, 0.22f), Color.white);
            Art.Part(PrimitiveType.Cube, exit, new Vector3(0f, 2.8f, 0f), new Vector3(4.4f, 0.4f, 0.12f), green);
            _exitMark = ExitPoint;
        }

        protected override void ResetChallenge()
        {
            _next = 1;
            _lead = 0f;
            _crashT = -1f;
            _boulder.gameObject.SetActive(Phase == ChallengePhase.Armed || Phase == ChallengePhase.Running);
            _boulder.localScale = Vector3.one;
            _boulder.position = _path[0];
            FaceAlong(_path[1] - _path[0]);
        }

        protected override bool ReadyToStart() => Near(StartPoint, StartRadiusM);

        protected override void OnBegin()
        {
            _boulder.gameObject.SetActive(true);
            _lead = _baseLead + Tuning.ExtraLeadS;
            // A criança voltando ao começo cai aqui, inclusive quando os corações acabam.
            Player.RespawnPoint = StartPoint;
            Game.Audio.Play(Cue.Rumble, _boulder.position);
        }

        protected override void TickRunning(float dt)
        {
            if (Near(ExitPoint, ExitRadiusM)) { Win(); return; }
            if (_lead > 0f)
            {
                _lead -= dt;
                _ball.localPosition = Vector3.up * (_radius + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * WaitBobM);
                return;
            }
            Roll(Speed * dt);
            // A pedra chegou embaixo antes da criança (ela ficou para trás ou desviou): perdeu a corrida, sem coração;
            // a pedra volta ao topo e a fuga recomeça. Antes, a pedra parava lá e a fuga ficava correndo para sempre.
            if (_next >= _path.Count) { Fail(false); return; }
            _rumbleT -= dt;
            if (_rumbleT <= 0f) { _rumbleT = RumbleEveryS; Game.Audio.Play(Cue.Rumble, _boulder.position, 0.7f); }
            var center = _boulder.position + Vector3.up * _radius;
            if (Near(center - Vector3.up * _radius, _radius + CatchExtraM, _radius * 2f + 0.5f))
            {
                // Uma bandeira no meio da rampa pode ter mudado o ponto seguro: volta sempre para o começo da fuga.
                Player.RespawnPoint = StartPoint;
                Fail(true);
            }
        }

        // Anda pelo caminho; na saída (fim) fica parada.
        private void Roll(float meters)
        {
            while (meters > 0f && _next < _path.Count)
            {
                var target = _path[_next];
                var to = target - _boulder.position;
                var d = to.magnitude;
                if (d <= meters) { _boulder.position = target; meters -= d; _next++; continue; }
                var step = to / d * meters;
                _boulder.position += step;
                FaceAlong(to);
                _ball.Rotate(Vector3.right, meters / _radius * Mathf.Rad2Deg, Space.Self);
                meters = 0f;
            }
        }

        private void FaceAlong(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) _boulder.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        protected override void OnWon()
        {
            _crashT = CrashS;
            Game.Audio.Play(Cue.Crack, _boulder.position);
            // Daqui para a frente o ponto seguro é a saída: cair depois não devolve ao alto da fuga.
            if (Player != null) Player.RespawnPoint = ExitPoint;
        }

        protected override void TickAlways(float dt)
        {
            if (_crashT < 0f) return;
            _crashT -= dt;
            _boulder.localScale = Vector3.one * Mathf.Max(0.01f, _crashT / CrashS);
            if (_crashT <= 0f) { _boulder.gameObject.SetActive(false); _crashT = -1f; }
        }

        // Cena de apresentação: a pedra balança, começa a rolar pelo caminho e a saída brilha.
        protected override MechanicIntroSpec IntroSpec()
        {
            var last = 0f;
            var ahead = new List<Vector3>(_path);   // o robozinho corre à frente da pedra, não dentro dela
            if (ahead.Count > 2) ahead.RemoveAt(0);
            return new MechanicIntroSpec
            {
                Danger = _path[0], DangerActor = _boulder, Goal = ExitPoint, ActionIcon = "escape", GoalIcon = "flag", Ghost = ahead,
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    if (t < intro.ActionAtS) { _ball.localPosition = Vector3.up * (_radius + Mathf.Abs(Mathf.Sin(t * 12f)) * WaitBobM); return; }
                    if (t - dt < intro.ActionAtS) Game.Audio.Play(Cue.Rumble, _boulder.position, 0.8f);
                    Roll(Speed * dt);
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            // Quanto a criança já andou até a saída; vermelho quando a pedra está perto.
            var total = Vector3.Distance(StartPoint, _exitMark);
            var left = Player != null ? Vector3.Distance(Player.Center, _exitMark) : total;
            fill = total > 0.1f ? 1f - Mathf.Clamp01(left / total) : 1f;
            pips = 0;
            pipsDone = 0;
            low = Rolling && Player != null && Vector3.Distance(Player.Center, _boulder.position) < _radius + 4f;
        }
    }
}
