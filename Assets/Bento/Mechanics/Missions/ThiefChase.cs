using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Perseguição ("chase"): um ladrãozinho com uma engrenagem na cabeça foge dando voltas num caminho fechado e dá
    /// pulinhos de lado quando a criança chega perto. Encostar nele (ou acertar uma bolha, que o deixa tonto) pega:
    /// ele larga o que roubou em porcas e fica tonto. Se o tempo acaba, ele volta rindo para o começo e a criança tenta
    /// de novo (sem perder coração). Argumentos: id; path "x,z|x,z|..." (volta, metros desta peça); speed (m/s no
    /// Normal); time (s no Normal); look (crab, hooded); reward (o que solta) e amount.
    /// </summary>
    public sealed class ThiefChase : MissionChallenge, IBubbleTarget
    {
        private const float DefaultSpeedMps = 3.1f;     // um pouco menos que andar: cortar caminho pega
        private const float DefaultTimeS = 45f;
        private const float NoticeM = 7f;               // a criança chega a isto: ele começa a fugir
        private const float CatchM = 1.1f;              // encostar
        private const float DodgeNearM = 2.6f;          // perto assim, ele pula de lado
        private const float DodgeM = 2f;
        private const float DodgeS = 0.35f;
        private const float DodgeHopM = 0.6f;
        private const float DodgeEveryEasyS = 5f, DodgeEveryNormalS = 3f, DodgeEveryHardS = 2f;
        private const float StunS = 3f;                 // tonto depois da bolha
        private const float WaypointArriveM = 0.4f;
        private const float LootAboveM = 1.6f;
        private const float LootSpinDegPerS = 120f;
        private const float BubbleCenterM = 0.6f;
        private const float RewardRingM = 1.6f;
        private const float LowFraction = 0.25f;
        private const float TurnLerp = 10f;
        private const float IntroRunAtS = 1.2f;         // na cena de apresentação, ele sai correndo aqui

        private readonly List<Vector3> _loop = new List<Vector3>();
        private float _baseSpeed, _baseTime;
        private string _look, _reward;
        private int _amount;
        private Transform _body, _loot, _stars;
        private BaddieLook _baddie;
        private VillainLook _villain;
        private int _next;
        private float _timeLeft, _timeTotal;
        private float _dodgeT, _dodgeCooldown;
        private Vector3 _dodgeFrom, _dodgeTo;
        private float _stun;
        private bool _fleeing;

        /// <summary>Onde o ladrão está, no mundo.</summary>
        public Vector3 ThiefPosition => _body.position;
        /// <summary>O ladrão já percebeu a criança e está fugindo.</summary>
        public bool Fleeing => _fleeing;
        /// <summary>Tonto (depois de uma bolha): não foge.</summary>
        public bool Stunned => _stun > 0f;
        /// <summary>Velocidade de agora, m/s.</summary>
        public float Speed => _baseSpeed * Tuning.SpeedFactor;
        /// <summary>Segundos que faltam.</summary>
        public float TimeLeft => _timeLeft;
        /// <summary>A volta que ele faz, no mundo.</summary>
        public IReadOnlyList<Vector3> Loop => _loop;

        protected override string Kind => ChallengeKinds.Chase;
        protected override string Icon => "chase";
        protected override string[] HintIcons => new[] { "chase", "hand", _reward == "gear" ? "gear" : "nut" };
        protected override Vector3 GuidePoint => _body != null ? _body.position : transform.position;
        protected override IReadOnlyList<Vector3> TrailPoints
        {
            get
            {
                var closed = new List<Vector3>(_loop);
                if (_loop.Count > 1) closed.Add(_loop[0]);
                return closed;
            }
        }

        // A bolha também pega: deixa tonto, e aí é só encostar.
        public Vector3 BubbleCenter => _body.position + Vector3.up * BubbleCenterM;
        public bool CanBeBubbled => Phase == ChallengePhase.Running && _stun <= 0f;
        public void OnBubbleHit()
        {
            _stun = StunS;
            _stars.gameObject.SetActive(true);
            Game.Audio.Play(Cue.VillainDizzy, _body.position);
        }

        protected override void Build(Params args)
        {
            _baseSpeed = Mathf.Max(0.5f, args.GetFloat("speed", DefaultSpeedMps));
            _baseTime = Mathf.Max(5f, args.GetFloat("time", DefaultTimeS));
            _look = args.GetString("look", "crab");
            _reward = args.GetString("reward", "nut");
            _amount = Mathf.Clamp(args.GetInt("amount", 5), 0, 12);
            _loop.AddRange(ParsePath(args.GetString("path")));
            if (_loop.Count < 3)
            {
                _loop.Clear();
                for (var i = 0; i < 6; i++)
                {
                    var a = i * Mathf.PI / 3f;
                    _loop.Add(Ground(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6f));
                }
            }

            _body = new GameObject("Thief").transform;
            _body.SetParent(transform, false);
            var model = new GameObject("Model").transform;
            model.SetParent(_body, false);
            if (_look == "hooded") _villain = VillainLook.Build(model, "hooded");
            else { _baddie = BaddieLook.Build(model, _look); model.localScale = Vector3.one * 0.8f; }
            _loot = new GameObject("Loot").transform;
            _loot.SetParent(_body, false);
            _loot.localPosition = Vector3.up * LootAboveM;
            BuildLoot(_loot);
            _stars = BaddieLook.BuildStars(_body, LootAboveM + 0.1f).transform;
            _stars.gameObject.SetActive(false);
        }

        // Engrenagem laranja girando em cima da cabeça: é o que ele roubou.
        private static void BuildLoot(Transform parent)
        {
            var orange = new Color(1f, 0.55f, 0.1f);
            Art.Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.55f, 0.07f, 0.55f), orange).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 6; i++)
            {
                var a = i * 60f;
                var tooth = Art.Part(PrimitiveType.Cube, parent, Quaternion.Euler(0f, 0f, a) * Vector3.up * 0.3f, new Vector3(0.14f, 0.14f, 0.12f), orange);
                tooth.transform.localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }

        protected override void ResetChallenge()
        {
            if (_body == null) return;
            _next = 1;
            _fleeing = false;
            _stun = 0f;
            _dodgeT = -1f;
            _dodgeCooldown = 0f;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _body.gameObject.SetActive(Phase != ChallengePhase.Won);
            _body.localScale = Vector3.one;
            _body.position = _loop[0];
            _loot.gameObject.SetActive(true);
            _stars.gameObject.SetActive(false);
            _villain?.SetFleeing(false);
        }

        protected override bool ReadyToStart() => Near(_body.position, NoticeM, 4f);

        protected override void OnBegin()
        {
            _fleeing = true;
            _timeTotal = _baseTime * Tuning.TimeFactor;
            _timeLeft = _timeTotal;
            _villain?.SetFleeing(true);
            _villain?.Warn();
            _baddie?.Warn();
            Game.Audio.Play(Cue.VillainDash, _body.position);
        }

        protected override void TickRunning(float dt)
        {
            _timeLeft -= dt;
            if (Near(_body.position, CatchM * Tuning.ReachFactor, 2.4f) && _dodgeT < 0f) { Win(); return; }
            if (_timeLeft <= 0f) { Fail(false); return; }
            if (_stun > 0f)
            {
                _stun -= dt;
                _baddie?.Drive(0f);
                if (_stun <= 0f) _stars.gameObject.SetActive(false);
                return;
            }
            if (_dodgeT >= 0f) { Dodge(dt); return; }
            _dodgeCooldown -= dt;
            if (_dodgeCooldown <= 0f && Near(_body.position, DodgeNearM, 2.4f)) { StartDodge(); return; }
            Run(Speed * dt, dt);
        }

        private void Run(float meters, float dt)
        {
            var target = _loop[_next];
            var to = VillainMotion.Planar(target - _body.position);
            if (to.magnitude <= WaypointArriveM + meters) _next = (_next + 1) % _loop.Count;
            var dir = to.sqrMagnitude > 0.0001f ? to.normalized : _body.forward;
            var at = _body.position + dir * meters;
            at = Ground(at + Vector3.up * 1f);
            _body.position = at;
            _body.rotation = Quaternion.Slerp(_body.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-TurnLerp * dt));
            _baddie?.Drive(Speed);
        }

        // Pulinho de lado, para longe da criança.
        private void StartDodge()
        {
            var away = VillainMotion.Planar(_body.position - Player.Center);
            var side = Vector3.Cross(Vector3.up, _body.forward).normalized;
            if (Vector3.Dot(side, away) < 0f) side = -side;
            _dodgeFrom = _body.position;
            _dodgeTo = Ground(_body.position + side * DodgeM + Vector3.up * 1f);
            if (Mathf.Abs(_dodgeTo.y - _dodgeFrom.y) > 1f) _dodgeTo = _dodgeFrom + side * 0.3f;   // sem chão do lado: quase não pula
            _dodgeT = 0f;
            _dodgeCooldown = Level == DifficultyLevel.Hard ? DodgeEveryHardS : Level == DifficultyLevel.Normal ? DodgeEveryNormalS : DodgeEveryEasyS;
            if (Tuning.Easier) _dodgeCooldown *= 2f;
            Game.Audio.Play(Cue.Jump, _body.position, 0.5f);
        }

        private void Dodge(float dt)
        {
            _dodgeT += dt;
            var k = Mathf.Clamp01(_dodgeT / DodgeS);
            _body.position = Vector3.Lerp(_dodgeFrom, _dodgeTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * DodgeHopM;
            if (k >= 1f) _dodgeT = -1f;
        }

        protected override void TickAlways(float dt)
        {
            if (_loot != null && _loot.gameObject.activeSelf) _loot.Rotate(0f, LootSpinDegPerS * dt, 0f, Space.World);
        }

        protected override void OnWon()
        {
            _loot.gameObject.SetActive(false);
            _stars.gameObject.SetActive(true);
            _villain?.SetFleeing(false);
            _baddie?.Drive(0f);
            Game.Audio.Play(Cue.VillainDizzy, _body.position);
            var parent = Game.LevelRoot != null ? Game.LevelRoot : transform.parent;
            for (var i = 0; i < _amount; i++)
            {
                var a = i * Mathf.PI * 2f / Mathf.Max(1, _amount);
                var at = _body.position + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * RewardRingM;
                if (Game.Mechanics.Has(_reward)) Game.Mechanics.Spawn(_reward, new SpawnContext { Game = Game, Parent = parent, Position = at });
            }
        }

        // Cena de apresentação: o fujão pula com o prêmio na mão (o balão mostra o prêmio) e sai correndo pelo caminho.
        protected override MechanicIntroSpec IntroSpec()
        {
            if (_body == null || _loop.Count < 2) return null;
            var last = 0f;
            var far = _loop[_loop.Count / 2];
            return new MechanicIntroSpec
            {
                Danger = _loop[0], DangerActor = _body, Goal = far, ActionIcon = "chase", GoalIcon = _reward == "gear" ? "gear" : "nut",
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    if (t < IntroRunAtS)
                    {
                        _body.position = _loop[0] + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 9f)) * DodgeHopM * 0.5f);
                        return;
                    }
                    if (t - dt < IntroRunAtS) { _villain?.SetFleeing(true); _villain?.Warn(); _baddie?.Warn(); Game.Audio.Play(Cue.VillainDash, _body.position, 0.8f); }
                    Run(Speed * dt, dt);
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = 0;
            pipsDone = 0;
            low = fill < LowFraction;
        }
    }
}
