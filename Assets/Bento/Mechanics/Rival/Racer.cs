using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum RacerState { Waiting, Ready, Racing, Won, Lost }

    /// <summary>
    /// Zuca, o guaxinim que aposta corrida com a criança. Acena, dá três pulinhos e corre até a chegada,
    /// esperando se ela ficar muito para trás. Se ela ganha, ele bate palmas, solta porcas e vira amigo
    /// que a segue; se ele ganha, comemora e volta ao começo para outra rodada. Ninguém se machuca.
    /// </summary>
    public sealed class Racer : MechanicBehaviour
    {
        // Ajuste (padrões dos argumentos)
        private const float DefaultSpeedMps = 3.6f;
        private const float DefaultStartM = 5f;           // distância em que ele percebe a criança
        private const float DefaultAheadM = 10f;          // chegada à frente, se o nível não deu caminho
        // Regras da corrida
        private const float FinishRadiusM = 2.5f;         // quem entra primeiro neste raio ganha
        private const float GiveUpGapM = 14f;             // criança tão atrás: ele para e espera
        private const float ResumeGapM = 8f;              // criança chegou a isto: ele volta a correr
        private const float WaypointArriveM = 0.3f;
        // Pulinhos
        private const int ReadyHops = 3;
        private const float HopS = 0.5f;
        private const float HopHeightM = 0.35f;
        // Fim da corrida
        private const float LostCheerS = 2f;
        private const float WonStopM = 1.6f;              // para a esta distância da chegada
        private const float WonWalkTimeoutS = 8f;         // se não chega, comemora onde estiver
        private const float WonClapS = 1.5f;
        private const int NutsReward = 5;
        private const float NutRingM = 2f;                // raio do anel de porcas em volta dele
        // Amigo
        private const float FriendDistanceM = 3f;
        private const float FriendSlackM = 0.5f;          // folga antes de voltar a andar
        private const float FriendCatchUpPerM = 0.5f;     // m/s a mais por metro de atraso
        private const float FriendMaxSpeedFactor = 2f;
        // Visual
        private const float TurnLerp = 8f;                // por segundo
        private const float BobM = 0.05f;
        private const float BobHz = 4.5f;
        private const float GoalPoleM = 2f;
        private const float GoalSearchM = 6f;             // quanto procura chão acima e abaixo da chegada

        private string _id;
        private float _speed;
        private float _startM;
        private readonly List<Vector3> _route = new List<Vector3>();   // [0] = começo, o último = chegada
        private int _next;                                // para qual ponto da rota ele vai
        private Vector3 _goalPos;
        private Transform _goalMark;
        private Transform _visual;
        private ZucaLook _look;
        private float _t;                                 // cronômetro do estado atual
        private int _hopsDone;
        private bool _paused;                             // esperando a criança alcançar
        private bool _moving;
        private bool _cheer;                              // braços para cima neste quadro
        private bool _arrived;                            // Won: já chegou perto da chegada
        private bool _childWon;

        public RacerState State { get; private set; } = RacerState.Waiting;
        /// <summary>Verdadeiro depois que a criança ganha e o Zuca termina de comemorar: ele a segue.</summary>
        public bool Friend { get; private set; }
        /// <summary>Onde fica a chegada, no mundo.</summary>
        public Vector3 GoalPosition => _goalPos;
        /// <summary>Verdadeiro enquanto ele para para esperar a criança.</summary>
        public bool WaitingForChild => _paused;

        // Enquanto a criança não ganhou, a seta do guia pode apontar para a corrida.
        public override bool Answers(string goal) =>
            isActiveAndEnabled && !_childWon && GoalKey.Matches(goal, "signal:" + _id + "_won");

        protected override void OnInit(Params args)
        {
            _id = args.GetString("id", "corrida");
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", DefaultSpeedMps));
            _startM = Mathf.Max(0.5f, args.GetFloat("start", DefaultStartM));
            Physics.SyncTransforms();
            if (VillainMotion.TryGround(transform.position, transform.position.y, 3f, 1f, null, out var y))
                transform.position = new Vector3(transform.position.x, y, transform.position.z);
            var home = transform.position;

            _route.Add(home);
            foreach (var text in args.GetString("path").Split('|'))
                if (VillainMotion.TryParsePoint(text, out var offset)) _route.Add(home + offset);
            if (_route.Count == 1) _route.Add(home + Vector3.forward * DefaultAheadM);
            _goalPos = _route[_route.Count - 1];
            if (VillainMotion.TryGround(_goalPos, home.y, GoalSearchM, GoalSearchM, null, out var goalY)) _goalPos.y = goalY;
            _route[_route.Count - 1] = _goalPos;
            _next = 1;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _look = ZucaLook.Build(_visual);
            BuildGoal();
        }

        // Bandeirinha na chegada. Fica filha do Zuca só para o guia achá-la pelo nome; a posição é mantida no mundo.
        private void BuildGoal()
        {
            _goalMark = new GameObject("Goal").transform;
            _goalMark.SetParent(transform, false);
            _goalMark.position = _goalPos;
            Art.Part(PrimitiveType.Cylinder, _goalMark, new Vector3(0f, GoalPoleM * 0.5f, 0f),
                new Vector3(0.08f, GoalPoleM * 0.5f, 0.08f), Color.white);
            Art.Part(PrimitiveType.Cube, _goalMark, new Vector3(0.3f, GoalPoleM - 0.25f, 0f),
                new Vector3(0.6f, 0.4f, 0.04f), new Color(0.9f, 0.15f, 0.15f));
        }

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            if (Player == null) return;
            var dt = Time.deltaTime;
            _t += dt;
            _moving = false;
            _cheer = false;
            var hop = 0f;
            switch (State)
            {
                case RacerState.Waiting: UpdateWaiting(dt); break;
                case RacerState.Ready: hop = UpdateReady(dt); break;
                case RacerState.Racing: UpdateRacing(dt); break;
                case RacerState.Won: hop = UpdateWon(dt); break;
                default: hop = UpdateLost(dt); break;
            }
            _goalMark.position = _goalPos;
            Animate(hop);
        }

        private void UpdateWaiting(float dt)
        {
            Face(Player.Body.position - transform.position, dt);
            if (!PlayerWithin(_startM)) return;
            Enter(RacerState.Ready);
            _hopsDone = 0;
        }

        // Três pulinhos, um por HopS, cada um com o som de passo de missão.
        private float UpdateReady(float dt)
        {
            Face(Player.Body.position - transform.position, dt);
            var index = Mathf.FloorToInt(_t / HopS);
            while (_hopsDone <= index && _hopsDone < ReadyHops)
            {
                Game.Audio.Play(Cue.MissionStep, transform.position);
                _hopsDone++;
            }
            if (index >= ReadyHops) { Enter(RacerState.Racing); return 0f; }
            _cheer = true;
            return Hop(_t);
        }

        private void UpdateRacing(float dt)
        {
            // Empate no mesmo quadro: a criança ganha.
            if (PlayerWithin(_goalPos, FinishRadiusM)) { ChildWins(); return; }
            if (Flat(transform.position - _goalPos).magnitude <= FinishRadiusM) { ZucaWins(); return; }

            var toChild = Flat(Player.Body.position - transform.position);
            var childBehind = Flat(Player.Body.position - _goalPos).magnitude > Flat(transform.position - _goalPos).magnitude;
            if (_paused) { if (toChild.magnitude <= ResumeGapM || !childBehind) _paused = false; }
            else if (toChild.magnitude > GiveUpGapM && childBehind) _paused = true;
            if (_paused) { Face(toChild, dt); return; }

            var to = Flat(_route[_next] - transform.position);
            if (to.magnitude < WaypointArriveM) { if (_next < _route.Count - 1) _next++; return; }
            Walk(to.normalized, _speed, dt);
        }

        private void ChildWins()
        {
            _childWon = true;
            _paused = false;
            _arrived = false;
            Enter(RacerState.Won);
            Game.Events.Publish(new Signal { Name = _id + "_won" });
            Game.Audio.Play(Cue.MissionDone, _goalPos);
        }

        private void ZucaWins()
        {
            _paused = false;
            _next = Mathf.Min(_next, _route.Count - 1);
            Enter(RacerState.Lost);
            Game.Events.Publish(new Signal { Name = _id + "_lost" });
            Game.Audio.Play(Cue.Checkpoint, transform.position);
        }

        // Won: corre até a chegada, bate palmas, solta as porcas e passa a seguir a criança.
        private float UpdateWon(float dt)
        {
            if (Friend) { Follow(dt); return 0f; }
            if (!_arrived)
            {
                var to = Flat(_goalPos - transform.position);
                if (to.magnitude <= WonStopM || _t > WonWalkTimeoutS || !Walk(to.normalized, _speed, dt))
                {
                    _arrived = true;
                    _t = 0f;
                    DropNuts();
                }
                return 0f;
            }
            Face(Player.Body.position - transform.position, dt);
            if (_t >= WonClapS) Friend = true;
            _cheer = true;
            return Hop(_t);
        }

        private void DropNuts()
        {
            var parent = Game.LevelRoot != null ? Game.LevelRoot : transform.parent;
            for (var i = 0; i < NutsReward; i++)
            {
                var angle = i * Mathf.PI * 2f / NutsReward;
                var at = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * NutRingM;
                Game.Mechanics.Spawn("nut", new SpawnContext { Game = Game, Parent = parent, Position = at });
            }
            Game.Audio.Play(Cue.PowerUp, transform.position);
        }

        // Lost: comemora, depois volta andando pelo caminho ao contrário até o começo.
        private float UpdateLost(float dt)
        {
            if (_t < LostCheerS) { Face(Player.Body.position - transform.position, dt); _cheer = true; return Hop(_t); }
            var to = Flat(_route[_next] - transform.position);
            if (to.magnitude < WaypointArriveM)
            {
                if (_next > 0) { _next--; return 0f; }
                Enter(RacerState.Waiting);
                _next = 1;
                return 0f;
            }
            Walk(to.normalized, _speed, dt);
            return 0f;
        }

        // Amigo: acompanha a criança a FriendDistanceM de distância, sem encostar.
        private void Follow(float dt)
        {
            var to = Flat(Player.Body.position - transform.position);
            var distance = to.magnitude;
            if (distance <= FriendDistanceM + FriendSlackM)
            {
                Face(to, dt);
                return;
            }
            var speed = Mathf.Min(_speed + (distance - FriendDistanceM) * FriendCatchUpPerM, _speed * FriendMaxSpeedFactor);
            Walk(to.normalized, speed, dt);
        }

        // ---------- Ajudantes ----------

        private void Enter(RacerState state)
        {
            State = state;
            _t = 0f;
        }

        private bool Walk(Vector3 dir, float speed, float dt)
        {
            var next = transform.position + dir * speed * dt;
            if (!VillainMotion.TryStep(transform, next, dir, dt, null)) return false;
            _moving = true;
            return true;
        }

        private void Face(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            var look = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-TurnLerp * dt));
        }

        private static Vector3 Flat(Vector3 v) => VillainMotion.Planar(v);

        // Altura de um pulinho a cada HopS segundos, a partir do tempo t do estado.
        private static float Hop(float t) => Mathf.Sin(Mathf.Repeat(t / HopS, 1f) * Mathf.PI) * HopHeightM;

        private void Animate(float hop)
        {
            var bob = _moving ? Mathf.Abs(Mathf.Sin(Time.time * BobHz * Mathf.PI)) * BobM : 0f;
            _visual.localPosition = new Vector3(0f, hop + bob, 0f);
            if (_moving) _look.Run(Time.time);
            else if (State == RacerState.Waiting) _look.Wave(Time.time);
            else if (_cheer) _look.Cheer(Time.time);
            else _look.Idle(Time.time);
        }
    }
}
