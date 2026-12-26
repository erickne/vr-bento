using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Defesa ("defend"): bichinhos-praga chegam em ondas de todos os lados querendo apagar a fogueira. Encostar num
    /// bichinho o espanta (vira fumacinha e foge, ninguém se machuca). Cada um que chega na fogueira tira um pedaço da
    /// chama; sem chama, a fogueira reacende e as ondas recomeçam (sem perder coração). Vencer todas as ondas cumpre o
    /// passo. Argumentos: id; waves (ondas no Normal); per (bichinhos na 1ª onda); r (m de onde eles vêm); hp (vida da
    /// fogueira); speed (m/s no Normal); look (tipo de bichinho).
    /// </summary>
    public sealed class CampDefense : MissionChallenge
    {
        private const int DefaultWaves = 3;
        private const int DefaultPer = 3;
        private const float DefaultSpawnM = 9f;
        private const int DefaultHp = 5;
        private const int EasyExtraHp = 2;
        private const float DefaultSpeedMps = 1.5f;
        private const float StartM = 7f;                // a criança perto assim da fogueira: as ondas começam
        private const float ShooM = 1.2f;               // encostar espanta
        private const float FireReachM = 1.3f;          // bichinho perto assim apaga um pedaço
        private const float SpawnEveryS = 0.9f;         // entre um bichinho e outro da mesma onda
        private const float BetweenWavesS = 2.5f;
        private const float PestScale = 0.6f;
        private const float PoofS = 0.4f;
        private const float RingM = 2.6f;
        private const int IntroPests = 3;               // bichinhos na cena de apresentação
        private const float IntroAngleDeg = 200f;       // de que lado da fogueira eles vêm na cena
        private const float IntroSpreadDeg = 25f;
        private const float IntroMarchAtS = 0.8f;
        private const float IntroStopM = 0.6f;          // param este tanto antes de chegar (a cena não apaga a fogueira)               // anel de dica: fique aqui perto
        private static readonly Color Log = new Color(0.55f, 0.35f, 0.2f);
        private static readonly Color Flame = new Color(1f, 0.5f, 0.12f);
        private static readonly Color FlameCore = new Color(1f, 0.85f, 0.3f);

        private sealed class Pest
        {
            public Transform T;
            public BaddieLook Look;
            public bool Alive;
            public float Poof = -1f;
        }

        private readonly List<Pest> _pests = new List<Pest>();
        private int _baseWaves, _per, _baseHp;
        private float _spawnM, _baseSpeed;
        private string _look;
        private Transform _flame;
        private int _waves, _wave, _hp, _maxHp;
        private int _toSpawn, _spawned;
        private float _spawnT, _waveT;
        private float _angle;
        private readonly List<Vector3> _ring = new List<Vector3>();

        /// <summary>Vida da fogueira agora.</summary>
        public int Health => _hp;
        /// <summary>Vida máxima da fogueira nesta tentativa.</summary>
        public int MaxHealth => _maxHp;
        /// <summary>Ondas desta tentativa (com a dificuldade).</summary>
        public int Waves => _waves;
        /// <summary>Ondas já vencidas.</summary>
        public int WavesDone => _wave;
        /// <summary>Bichinhos andando agora.</summary>
        public int PestsAlive { get { var n = 0; foreach (var p in _pests) if (p.Alive) n++; return n; } }
        /// <summary>Posições dos bichinhos andando (para os testes e a captura).</summary>
        public IEnumerable<Vector3> PestPositions { get { foreach (var p in _pests) if (p.Alive) yield return p.T.position; } }
        /// <summary>Velocidade dos bichinhos agora, m/s.</summary>
        public float Speed => _baseSpeed * Tuning.SpeedFactor;

        protected override string Kind => ChallengeKinds.Defend;
        protected override string Icon => "defend";
        protected override string[] HintIcons => new[] { "defend", "hand", "heart" };
        protected override Vector3 GuidePoint => transform.position;
        protected override IReadOnlyList<Vector3> TrailPoints => _ring;

        protected override void Build(Params args)
        {
            _baseWaves = Mathf.Clamp(args.GetInt("waves", DefaultWaves), 1, 6);
            _per = Mathf.Clamp(args.GetInt("per", DefaultPer), 1, 6);
            _spawnM = Mathf.Max(4f, args.GetFloat("r", DefaultSpawnM));
            _baseHp = Mathf.Clamp(args.GetInt("hp", DefaultHp), 1, 12);
            _baseSpeed = Mathf.Max(0.3f, args.GetFloat("speed", DefaultSpeedMps));
            _look = args.GetString("look", "hopper");
            transform.position = Ground(transform.position + Vector3.up);
            BuildFire();
            var pool = _per + _baseWaves + 1;
            for (var i = 0; i < pool; i++) _pests.Add(BuildPest(i));
            for (var i = 0; i <= 12; i++)
            {
                var a = i * Mathf.PI * 2f / 12f;
                _ring.Add(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * RingM);
            }
        }

        // Fogueira de troncos cruzados com chama de cones; a chama encolhe quando perde vida.
        private void BuildFire()
        {
            var fire = new GameObject("Campfire").transform;
            fire.SetParent(transform, false);
            for (var i = 0; i < 4; i++)
            {
                var log = Art.Part(PrimitiveType.Cylinder, fire, new Vector3(0f, 0.15f, 0f), new Vector3(0.25f, 0.6f, 0.25f), Log);
                log.transform.localRotation = Quaternion.Euler(90f, i * 45f, 0f);
            }
            foreach (var a in new[] { 0f, 120f, 240f })
            {
                var rock = Art.Part(PrimitiveType.Sphere, fire, Quaternion.Euler(0f, a, 0f) * new Vector3(0.9f, 0.1f, 0f), new Vector3(0.45f, 0.3f, 0.45f), new Color(0.55f, 0.55f, 0.6f));
                rock.name = "Stone";
            }
            _flame = new GameObject("Flame").transform;
            _flame.SetParent(fire, false);
            _flame.localPosition = Vector3.up * 0.25f;
            Art.Cone(_flame, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.9f), Flame);
            Art.Cone(_flame, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.8f, 0.5f), FlameCore);
        }

        private Pest BuildPest(int i)
        {
            var root = new GameObject("Pest" + i).transform;
            root.SetParent(transform, false);
            var model = new GameObject("Model").transform;
            model.SetParent(root, false);
            model.localScale = Vector3.one * PestScale;
            var look = BaddieLook.Build(model, _look);
            root.gameObject.SetActive(false);
            return new Pest { T = root, Look = look };
        }

        protected override void ResetChallenge()
        {
            _waves = Tuning.Count(_baseWaves);
            _maxHp = _baseHp + (Level == DifficultyLevel.Easy ? EasyExtraHp : 0);
            _hp = _maxHp;
            _wave = 0;
            _toSpawn = 0;
            _spawned = 0;
            _waveT = 0f;
            foreach (var p in _pests) { p.Alive = false; p.Poof = -1f; p.T.gameObject.SetActive(false); }
            ShowFlame();
        }

        protected override bool ReadyToStart() => Near(transform.position, StartM, 4f);

        protected override void OnBegin()
        {
            // Os números podem ter mudado com as falhas: recalcula na hora de começar.
            _waves = Tuning.Count(_baseWaves);
            StartWave();
            Game.Audio.Play(Cue.Whistle, transform.position);
        }

        private void StartWave()
        {
            _toSpawn = Mathf.Min(_pests.Count, _per + _wave);
            _spawned = 0;
            _spawnT = 0f;
            _angle = Random.Range(0f, 360f);
        }

        protected override void TickRunning(float dt)
        {
            if (_waveT > 0f)
            {
                _waveT -= dt;
                if (_waveT <= 0f) StartWave();
                return;
            }
            if (_spawned < _toSpawn)
            {
                _spawnT -= dt;
                if (_spawnT <= 0f) { Spawn(); _spawnT = SpawnEveryS; }
            }
            var speed = Speed;
            foreach (var p in _pests)
            {
                if (!p.Alive) continue;
                var to = VillainMotion.Planar(transform.position - p.T.position);
                if (to.magnitude <= FireReachM) { Bite(p); continue; }
                if (Near(p.T.position, ShooM * Tuning.ReachFactor, 2.4f)) { Shoo(p); continue; }
                var dir = to.normalized;
                p.T.position = Ground(p.T.position + dir * speed * dt + Vector3.up);
                p.T.rotation = Quaternion.LookRotation(dir, Vector3.up);
                p.Look.Drive(speed * PestScale);
                if (Phase != ChallengePhase.Running) return;
            }
            if (Phase != ChallengePhase.Running) return;
            if (_spawned >= _toSpawn && PestsAlive == 0)
            {
                _wave++;
                Game.Audio.Play(Cue.Chime, transform.position);
                if (_wave >= _waves) { Win(); return; }
                _waveT = BetweenWavesS;
            }
        }

        private void Spawn()
        {
            foreach (var p in _pests)
            {
                if (p.Alive || p.Poof >= 0f) continue;
                // Cada um de um lado, girando: a criança precisa correr em volta.
                var a = (_angle + _spawned * 360f / Mathf.Max(1, _toSpawn) + _spawned * 37f) * Mathf.Deg2Rad;
                var at = Ground(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _spawnM + Vector3.up * 2f);
                p.T.position = at;
                p.T.localScale = Vector3.one;
                p.T.gameObject.SetActive(true);
                p.Alive = true;
                _spawned++;
                Game.Audio.Play(Cue.ScenePop, at, 0.6f);
                return;
            }
            _spawned++;   // sem bichinho livre: conta como se tivesse vindo
        }

        private void Shoo(Pest p)
        {
            p.Alive = false;
            p.Poof = PoofS;
            Game.Audio.Play(Cue.BubblePop, p.T.position);
        }

        private void Bite(Pest p)
        {
            p.Alive = false;
            p.Poof = PoofS;
            _hp = Mathf.Max(0, _hp - 1);
            ShowFlame();
            Game.Audio.Play(Cue.Hiss, transform.position);
            if (_hp <= 0) Fail(false);
        }

        private void ShowFlame()
        {
            var k = _maxHp > 0 ? (float)_hp / _maxHp : 1f;
            _flame.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, k);
        }

        protected override void TickAlways(float dt)
        {
            var flicker = 1f + 0.08f * Mathf.Sin(Time.time * 13f) + 0.05f * Mathf.Sin(Time.time * 7.3f);
            var k = _maxHp > 0 ? (float)_hp / _maxHp : 1f;
            _flame.localScale = new Vector3(1f, flicker, 1f) * Mathf.Lerp(0.25f, 1f, k);
            foreach (var p in _pests)
            {
                if (p.Poof < 0f) continue;
                p.Poof -= dt;
                p.T.localScale = Vector3.one * Mathf.Max(0.01f, p.Poof / PoofS);
                p.T.position += Vector3.up * dt * 2f;
                if (p.Poof <= 0f) { p.Poof = -1f; p.T.gameObject.SetActive(false); }
            }
        }

        protected override void OnWon() => Game.Audio.Play(Cue.Crackle, transform.position);

        // Cena de apresentação: uma fila de bichinhos vem andando para a fogueira (e para pertinho dela, sem apagar);
        // o balão de coração na fogueira mostra que ela tem vida.
        protected override MechanicIntroSpec IntroSpec()
        {
            var last = 0f;
            var count = Mathf.Min(_pests.Count, IntroPests);
            var from = transform.position + Quaternion.Euler(0f, IntroAngleDeg, 0f) * Vector3.forward * _spawnM;
            return new MechanicIntroSpec
            {
                Danger = Ground(from + Vector3.up * 2f), Goal = transform.position, ActionIcon = "defend", GoalIcon = "heart",
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    for (var i = 0; i < count; i++)
                    {
                        var p = _pests[i];
                        var at = IntroMarchAtS + i * SpawnEveryS * 0.5f;
                        if (t < at) continue;
                        if (!p.T.gameObject.activeSelf)
                        {
                            var a = (IntroAngleDeg + (i - (count - 1) * 0.5f) * IntroSpreadDeg) * Mathf.Deg2Rad;
                            p.T.position = Ground(transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * _spawnM + Vector3.up * 2f);
                            p.T.localScale = Vector3.one;
                            p.T.gameObject.SetActive(true);
                            Game.Audio.Play(Cue.ScenePop, p.T.position, 0.5f);
                        }
                        var to = VillainMotion.Planar(transform.position - p.T.position);
                        if (to.magnitude <= FireReachM + IntroStopM) { p.Look.Drive(0f); continue; }
                        var dir = to.normalized;
                        p.T.position = Ground(p.T.position + dir * Speed * dt + Vector3.up);
                        p.T.rotation = Quaternion.LookRotation(dir, Vector3.up);
                        p.Look.Drive(Speed * PestScale);
                    }
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _maxHp > 0 ? (float)_hp / _maxHp : 1f;
            pips = _waves;
            pipsDone = _wave;
            low = _hp <= 1;
        }
    }
}
