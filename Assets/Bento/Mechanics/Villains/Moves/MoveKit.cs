using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Os movimentos especiais de um vilão (salto, super salto, corrida, tiro), ligados por argumento:
    /// "jump=1;superjump=1;sprint=1;shoot=mud". Cuida do relógio de cada um, move o corpo, mostra os avisos
    /// (agachar, tremer, fumaça, alvo no chão, estrelas de tonto) e lança os projéteis. Quem o usa só chama Tick.
    /// </summary>
    public sealed class MoveKit
    {
        public const int MaxShotsPerVillain = 2;
        public const float TouchRadiusM = 0.9f;      // corrida ou pouso encostando na criança
        public const float TouchHeightM = 1.5f;
        public const int MaxBounces = 3;             // tatu: rebate no máximo isto numa corrida
        private const float BodyRadiusM = 0.5f;      // folga da parede na corrida
        private const float PuffEveryS = 0.1f;
        private const float PuffLifeS = 0.5f;
        private const int PuffCount = 6;
        private const float StarsSpinDegPerS = 220f;
        private const float RollTurnDegPerS = 45f;    // tatu: curva atrás da criança rolando

        private readonly GameContext _game;
        private readonly Transform _self;
        private readonly Transform _pose;
        private readonly Fairness _fair;
        private readonly string _look;
        private readonly Action _touch;
        private readonly List<VillainShot> _shots = new List<VillainShot>();
        private readonly List<Transform> _puffs = new List<Transform>();
        private readonly List<float> _puffAge = new List<float>();
        private float _height;
        private float _puffClock;
        private int _order;
        private int _bounces;
        private Transform _stars;
        private Transform _sweat;
        private Transform _lane;
        private Transform _glow;
        private GameObject _mark;

        public HopMove Hop { get; set; }
        public SuperJumpMove SuperJump { get; set; }
        public SprintMove Sprint { get; set; }
        public ShootMove Shoot { get; set; }
        /// <summary>Ataques em ordem fixa (super salto, corrida, tiro), um de cada vez: o chefão.</summary>
        public bool Ordered { get; set; }
        /// <summary>Peso (o tamanho do vilão): pouso maior, onda de choque mais larga e empurrão mais forte.</summary>
        public float Heft { get; set; } = 1f;
        /// <summary>Corrida que rebate nas paredes e vira atrás da criança (o tatu).</summary>
        public bool Ricochet { get; set; }
        /// <summary>Alcance do tiro, em metros.</summary>
        public float ShotRange { get; set; } = ShootMove.RangeM;
        /// <summary>De onde sai o tiro (a mão, a boca do canhão). Sem isto, do alto da cabeça.</summary>
        public Func<Vector3> Muzzle { get; set; }
        /// <summary>Chamado no instante do tiro, para quem quer animar (macaco joga, flor cospe).</summary>
        public Action Fired { get; set; }

        public MoveKit(GameContext game, Transform self, Transform pose, float heightM, Fairness fair, string look, Action touch)
        {
            _game = game;
            _self = self;
            _pose = pose;
            _height = heightM;
            _fair = fair;
            _look = look;
            _touch = touch;
        }

        /// <summary>A fase pediu algum movimento especial?</summary>
        public static bool Wanted(Params args)
        {
            var shoot = args.GetString("shoot");
            return args.GetBool("jump") || args.GetBool("superjump") || args.GetBool("sprint") || (shoot.Length > 0 && shoot != "0");
        }

        /// <summary>Lê jump, superjump, sprint e shoot. Null se nenhum foi pedido (o vilão fica como sempre foi).</summary>
        public static MoveKit FromArgs(Params args, GameContext game, Transform self, Transform pose, float heightM,
            Fairness fair, string look, Action touch)
        {
            if (!Wanted(args)) return null;
            var shoot = args.GetString("shoot");
            if (shoot == "0") shoot = "";
            var pace = Pace.From(game);
            var kit = new MoveKit(game, self, pose, heightM, fair, look, touch);
            if (args.GetBool("jump")) kit.Hop = new HopMove(pace);
            if (args.GetBool("superjump")) kit.SuperJump = new SuperJumpMove(pace);
            if (args.GetBool("sprint")) kit.Sprint = new SprintMove(pace);
            if (shoot.Length > 0)
                kit.Shoot = new ShootMove(pace, shoot == "1" ? "mud" : shoot, args.GetBool("straight"), args.GetFloat("every", ShootMove.RestS));
            return kit;
        }

        /// <summary>Algum movimento em andamento: quem usa o kit não anda sozinho.</summary>
        public bool Busy => (Hop?.Clock.Busy ?? false) || (SuperJump?.Clock.Busy ?? false) || (Sprint?.Clock.Busy ?? false)
                            || (Shoot?.Clock.Busy ?? false);
        /// <summary>Tonto ou cansado: a janela para pisar ou prender.</summary>
        public bool Weak => SuperJump?.Clock.Phase == MovePhase.Weak || Sprint?.Clock.Phase == MovePhase.Weak
                            || Shoot?.Clock.Phase == MovePhase.Weak;
        /// <summary>Avisando um ataque (agachado, raspando o pé, mirando).</summary>
        public bool Warning => SuperJump?.Clock.Phase == MovePhase.Warn || Sprint?.Clock.Phase == MovePhase.Warn
                               || Shoot?.Clock.Phase == MovePhase.Warn;
        /// <summary>No ar (super salto ou pulo).</summary>
        public bool Airborne => SuperJump?.Clock.Phase == MovePhase.Act || Hop?.Clock.Phase == MovePhase.Act;
        /// <summary>Correndo (ou rolando).</summary>
        public bool Dashing => Sprint?.Clock.Phase == MovePhase.Act;
        /// <summary>Projéteis deste vilão ainda voando.</summary>
        public int ShotsAlive { get { _shots.RemoveAll(s => s == null || s.Done); return _shots.Count; } }

        /// <summary>Altura da cabeça (o chefão é maior).</summary>
        public void SetHeight(float heightM) => _height = heightM;

        /// <summary>Um passo. engaged: a criança está ao alcance e o vilão quer atacar.</summary>
        public void Tick(float dt, bool engaged)
        {
            UpdatePuffs(dt);
            if (Hop != null) TickHop(dt);
            if (SuperJump != null) TickSuperJump(dt);
            if (Sprint != null) TickSprint(dt);
            if (Shoot != null) TickShoot(dt);
            UpdatePose(dt);
            if (!Busy && engaged && _game.Player != null && !_fair.PlayerSafe) TryStart();
        }

        /// <summary>Interrompe tudo (levou golpe, foi preso) e some com os avisos.</summary>
        public void Cancel()
        {
            Hop?.Clock.Cancel();
            SuperJump?.Clock.Cancel();
            Sprint?.Clock.Cancel();
            Shoot?.Clock.Cancel();
            ClearMark();
            SetActive(_lane, false);
            SetActive(_stars, false);
            SetActive(_sweat, false);
            SetActive(_glow, false);
            if (_pose != null) { _pose.localPosition = Vector3.zero; _pose.localRotation = Quaternion.identity; _pose.localScale = Vector3.one; }
        }

        /// <summary>Some com o que ficou no nível (alvo no chão, faixa da corrida, fumaça).</summary>
        public void Dispose()
        {
            ClearMark();
            if (_lane != null) UnityEngine.Object.Destroy(_lane.gameObject);
            foreach (var puff in _puffs) if (puff != null) UnityEngine.Object.Destroy(puff.gameObject);
            _puffs.Clear();
            _puffAge.Clear();
        }

        // ---------- Começar ----------

        private void TryStart()
        {
            var feet = _game.Player.Body.position;
            var here = _self.position;
            var d = MoveMath.Planar(feet - here).magnitude;
            if (Ordered)
            {
                // Em ordem: espera o próximo ficar pronto em vez de pular para outro (o chefão alterna de verdade).
                for (var i = 0; i < 3; i++)
                {
                    var which = (_order + i) % 3;
                    var clock = which == 0 ? SuperJump?.Clock : which == 1 ? Sprint?.Clock : Shoot?.Clock;
                    if (clock == null) continue;
                    if (!clock.CanStart) return;
                    if (!Begin(which, feet, here, d)) continue;
                    _order = (which + 1) % 3;
                    return;
                }
                return;
            }
            for (var i = 0; i < 3; i++) if (Begin(i, feet, here, d)) return;
        }

        private bool Begin(int which, Vector3 feet, Vector3 here, float d)
        {
            switch (which)
            {
                case 0: return SuperJump != null && SuperJumpMove.InRange(d) && BeginSuperJump(here, feet);
                case 1: return Sprint != null && SprintMove.InRange(d) && BeginSprint(here, feet);
                default: return Shoot != null && ShootMove.InRange(d, ShotRange) && CanFire() && BeginShoot();
            }
        }

        private bool BeginSuperJump(Vector3 here, Vector3 feet)
        {
            if (!SuperJump.Clock.CanStart) return false;
            var aim = MoveMath.ClampReach(here, feet, SuperJumpMove.ReachM);
            if (_fair.InSafeZone(aim)) return false;
            if (!BaddieMotion.SafeGround(aim, Mathf.Max(aim.y, here.y), 4f, 8f, _game.Player.Body, out var y)) return false;
            if (!SuperJump.Begin(here, feet)) return false;
            SuperJump.SetTarget(new Vector3(aim.x, y, aim.z));
            ClearMark();
            _mark = BaddieLook.BuildTargetMark(_game.LevelRoot, SuperJump.Target, SuperJumpMove.ShockRadiusM * 2f * Mathf.Max(1f, Heft));
            Warn("superjump", Cue.VillainCharge);
            return true;
        }

        private bool BeginSprint(Vector3 here, Vector3 feet)
        {
            if (!Sprint.Begin(here, feet)) return false;
            _bounces = 0;
            ShowLane(true);
            Warn("sprint", Cue.VillainDash);
            return true;
        }

        private bool BeginShoot()
        {
            if (!Shoot.Clock.Start()) return false;
            Warn("shoot", Cue.VillainCharge, 0.5f);
            return true;
        }

        private void Warn(string move, string cue, float volume = 1f)
        {
            _game.Audio.Play(cue, _self.position, volume);
            _game.Events.Publish(new VillainWarned { Look = _look, Move = move, Position = _self.position });
        }

        // ---------- Pulo curto ----------

        /// <summary>Pula por cima do que barra (obstáculo baixo ou buraco curto) na direção dir. Falso se não há pouso.</summary>
        public bool TryHop(Vector3 dir)
        {
            if (Hop == null || Busy) return false;
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) return false;
            dir.Normalize();
            var here = _self.position;
            var ignore = _game.Player?.Body;
            foreach (var reach in new[] { HopMove.LengthM, HopMove.LengthM * 0.6f, HopMove.LengthM * 1.25f })
            {
                var to = here + dir * reach;
                if (_fair.InSafeZone(to)) continue;
                if (!BaddieMotion.SafeGround(to, here.y, HopMove.MaxRiseM + 0.6f, HopMove.MaxDropM, ignore, out var y)) continue;
                to.y = y;
                var mid = here + dir * (reach * 0.5f);
                var top = here.y;
                if (!BaddieMotion.SafeGround(mid, here.y, HopMove.MaxRiseM + 0.6f, HopMove.MaxDropM + 2f, ignore, out var midY)) continue;
                top = Mathf.Max(top, midY);
                if (!Hop.Begin(here, to, top)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Pulo curto até um ponto escolhido (o sapo anda assim). Falso se não há chão lá.</summary>
        public bool HopTo(Vector3 to)
        {
            if (Hop == null || Busy || _fair.InSafeZone(to)) return false;
            var here = _self.position;
            if (!BaddieMotion.SafeGround(to, here.y, HopMove.MaxRiseM + 0.6f, HopMove.MaxDropM, _game.Player?.Body, out var y)) return false;
            to.y = y;
            var mid = Vector3.Lerp(here, to, 0.5f);
            mid.y = Mathf.Max(here.y, y) + BaddieMotion.ChestM;   // passa por cima da beirada, não por dentro
            if (!BaddieMotion.Clear(mid, 0.3f, _game.Player?.Body)) return false;
            return Hop.Begin(here, to, Mathf.Max(here.y, y));
        }

        private void TickHop(float dt)
        {
            var c = Hop.Clock;
            var phase = c.Phase;
            c.Tick(dt);
            if (c.Phase == MovePhase.Act) _self.position = Hop.Position;
            else if (phase == MovePhase.Act) { _self.position = Hop.To; _game.Audio.Play(Cue.Land, _self.position, 0.5f); }
            if (c.Phase == MovePhase.Act) Face(Hop.To - Hop.From, dt);
        }

        // ---------- Super salto ----------

        private void TickSuperJump(float dt)
        {
            var c = SuperJump.Clock;
            var phase = c.Phase;
            c.Tick(dt);
            if (c.Phase == MovePhase.Warn) Face(SuperJump.Target - _self.position, dt);
            if (c.Phase == MovePhase.Act) _self.position = SuperJump.Position;
            if (phase == MovePhase.Act && c.Phase != MovePhase.Act) Land();
        }

        private void Land()
        {
            _self.position = SuperJump.Target;
            ClearMark();
            _game.Audio.Play(Cue.VillainLand, _self.position, Mathf.Clamp01(0.6f + 0.2f * Heft));
            Fx.Shock(_self, _self.position, new Color(1f, 0.92f, 0.75f, 0.8f), SuperJumpMove.ShockRadiusM * Mathf.Max(1f, Heft));   // pisão: a onda mostra o alcance
            _game.Audio.Play(Cue.VillainDizzy, _self.position, 0.6f);
            var player = _game.Player;
            if (player == null || _fair.PlayerSafe || player.Frozen) return;
            switch (SuperJump.Hit(player.Body.position))
            {
                case Landing.Squash: _touch?.Invoke(); break;
                case Landing.Push: player.Launch(SuperJump.Push(player.Body.position) * Mathf.Max(1f, Mathf.Sqrt(Heft))); break;
                default:
                    // Pesado: a onda de choque vai mais longe (quem pulou na hora escapa).
                    var d = MoveMath.Planar(player.Body.position - SuperJump.Target).magnitude;
                    if (Heft > 1f && player.Grounded && d <= SuperJumpMove.ShockRadiusM * Heft)
                        player.Launch(SuperJump.Push(player.Body.position));
                    break;
            }
        }

        // ---------- Corrida ----------

        private void TickSprint(float dt)
        {
            var c = Sprint.Clock;
            var phase = c.Phase;
            c.Tick(dt);
            if (c.Phase == MovePhase.Warn) { Face(Sprint.Dir, dt); PlaceLane(); }
            if (phase == MovePhase.Warn && c.Phase != MovePhase.Warn) ShowLane(false);
            if (c.Phase == MovePhase.Act) Dash(dt);
            if (phase == MovePhase.Act && c.Phase == MovePhase.Weak) _game.Audio.Play(Cue.VillainDizzy, _self.position, 0.5f);
        }

        private void Dash(float dt)
        {
            var player = _game.Player;
            var ignore = player?.Body;
            if (Ricochet && player != null)
                Sprint.Turn(MoveMath.Steer(Sprint.Dir, player.Body.position - _self.position, RollTurnDegPerS * dt));
            var step = Sprint.Speed * dt;
            var here = _self.position;
            if (BaddieMotion.Blocked(here, Sprint.Dir, step + BodyRadiusM, ignore, out var normal))
            {
                if (Ricochet && _bounces < MaxBounces)
                {
                    _bounces++;
                    Sprint.Turn(MoveMath.Bounce(Sprint.Dir, normal));
                    _game.Audio.Play(Cue.ShellBlock, here, 0.6f);
                    return;
                }
                _game.Audio.Play(Cue.VillainLand, here, 0.6f);
                Sprint.Bump(true);
                return;
            }
            var next = here + Sprint.Dir * step;
            // Nunca entra na zona segura nem cai de beirada: para e cansa.
            if (_fair.InSafeZone(next) || !BaddieMotion.Ground(next, here.y, VillainMotion.MaxStepM, VillainMotion.MaxStepM, ignore, out var y))
            {
                Sprint.Bump(false);
                return;
            }
            _self.position = new Vector3(next.x, y, next.z);
            Face(Sprint.Dir, dt * 3f);
            if (player != null && Touching(player) && !_fair.PlayerSafe && !player.Frozen)
            {
                _touch?.Invoke();
                Sprint.Bump(false);
            }
        }

        private bool Touching(IPlayer player)
        {
            var feet = player.Body.position;
            return MoveMath.Planar(feet - _self.position).magnitude <= TouchRadiusM && Mathf.Abs(feet.y - _self.position.y) < TouchHeightM;
        }

        // ---------- Tiro ----------

        private bool CanFire() =>
            ShotsAlive < MaxShotsPerVillain && VillainShot.Count(_game.LevelRoot) < VillainShot.MaxPerLevel;

        private void TickShoot(float dt)
        {
            var c = Shoot.Clock;
            var phase = c.Phase;
            if (c.Phase == MovePhase.Warn && _game.Player != null) Face(_game.Player.Body.position - _self.position, dt);
            c.Tick(dt);
            if (phase == MovePhase.Warn && c.Phase != MovePhase.Warn) FireAtPlayer();
        }

        private void FireAtPlayer()
        {
            var player = _game.Player;
            // A criança entrou na zona segura durante o aviso: não atira.
            if (player == null || _fair.PlayerSafe || !CanFire()) return;
            var from = Muzzle != null ? Muzzle() : _self.position + Vector3.up * (_height + 0.2f);
            Fire(from, player.Body.position, Shoot.Kind, Shoot.Straight);
            Fired?.Invoke();
        }

        /// <summary>Lança um projétil de from até o chão em target (ou reto até a criança). Respeita os tetos.</summary>
        public VillainShot Fire(Vector3 from, Vector3 target, string kind, bool straight)
        {
            if (!CanFire()) return null;
            VillainShot shot;
            if (straight)
            {
                var aim = (_game.Player != null ? _game.Player.Center : target) - from;
                shot = VillainShot.Launch(_game, _fair, _self, kind, from, aim.normalized * ShootMove.StraightMps, 0f, null);
            }
            else
            {
                if (BaddieMotion.Ground(target, target.y, 1.5f, 4f, _game.Player?.Body, out var y)) target.y = y;
                var t = MoveMath.FlightTime(from, target, ShootMove.SpeedMps, ShootMove.MinFlightS, ShootMove.MaxFlightS);
                shot = VillainShot.Launch(_game, _fair, _self, kind, from, MoveMath.ArcVelocity(from, target, t, VillainShot.Gravity),
                    VillainShot.Gravity, target);
            }
            _shots.Add(shot);
            _game.Audio.Play(Cue.VillainShoot, from);
            return shot;
        }

        // ---------- Avisos no corpo ----------

        private void UpdatePose(float dt)
        {
            if (_pose == null) return;
            var t = Time.time;
            Vector3 scale = Vector3.one, offset = Vector3.zero;
            var tiltX = 0f; var tiltZ = 0f;
            var sj = SuperJump?.Clock;
            var sp = Sprint?.Clock;
            var sh = Shoot?.Clock;
            var hp = Hop?.Clock;
            var dizzy = (sj != null && sj.Phase == MovePhase.Weak) || (sp != null && sp.Phase == MovePhase.Weak && Ricochet == false && WallDizzy(sp));
            var tired = (sp != null && sp.Phase == MovePhase.Weak && !dizzy) || (sh != null && sh.Phase == MovePhase.Weak);
            var glowing = false;

            if (sj != null && sj.Phase == MovePhase.Warn)
            {
                // Agacha cada vez mais, tremendo e brilhando: vai pular alto.
                var p = sj.Progress;
                scale = new Vector3(1f + 0.18f * p, 1f - 0.32f * p, 1f + 0.18f * p);
                offset.x = Mathf.Sin(t * 70f) * 0.07f * (0.4f + p);
                glowing = true;
            }
            else if ((sj != null && sj.Phase == MovePhase.Act) || (hp != null && hp.Phase == MovePhase.Act))
                scale = new Vector3(0.88f, 1.15f, 0.88f);
            else if (hp != null && hp.Phase == MovePhase.Warn)
                scale = new Vector3(1.1f, 0.8f, 1.1f);
            else if (sp != null && sp.Phase == MovePhase.Warn)
            {
                // Raspa o pé: balança para frente e para trás, soltando fumaça.
                tiltX = 12f + Mathf.Sin(t * 22f) * 10f;
                Puff(dt);
            }
            else if (sp != null && sp.Phase == MovePhase.Act)
            {
                tiltX = Ricochet ? 0f : 22f;
                Puff(dt);
            }
            else if (sh != null && sh.Phase == MovePhase.Warn)
            {
                // Mira: inclina para trás e pisca crescendo.
                tiltX = -12f * sh.Progress;
                var blink = Mathf.Sin(t * 50f) > 0f ? 1.1f : 1f;
                scale = Vector3.one * blink;
            }
            if (dizzy) tiltZ = Mathf.Sin(t * 6f) * 12f;
            if (tired) { tiltX = 15f; scale = new Vector3(1f, 1f + Mathf.Sin(t * 14f) * 0.05f, 1f); }

            _pose.localScale = scale;
            _pose.localPosition = offset;
            _pose.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
            ShowStars(dizzy, dt);
            ShowSweat(tired, t);
            ShowGlow(glowing, sj != null ? sj.Progress : 0f, t);
        }

        // A corrida que terminou na parede deixa a fraqueza mais longa: tonto com estrelas, não só cansado.
        private static bool WallDizzy(MoveClock c) => c.Length > c.WeakS * 1.2f;

        private void ShowStars(bool on, float dt)
        {
            if (on && _stars == null) _stars = BaddieLook.BuildStars(_self, _height + 0.25f).transform;
            if (_stars == null) return;
            _stars.gameObject.SetActive(on);
            if (on) _stars.Rotate(0f, StarsSpinDegPerS * dt, 0f, Space.Self);
        }

        private void ShowSweat(bool on, float t)
        {
            if (on && _sweat == null) _sweat = BaddieLook.BuildSweat(_self, _height).transform;
            if (_sweat == null) return;
            _sweat.gameObject.SetActive(on);
            if (on) _sweat.localPosition = new Vector3(0f, _height + Mathf.Abs(Mathf.Sin(t * 5f)) * 0.15f, 0f);
        }

        private void ShowGlow(bool on, float progress, float t)
        {
            if (on && _glow == null) _glow = BaddieLook.BuildGlow(_self).transform;
            if (_glow == null) return;
            _glow.gameObject.SetActive(on);
            if (on) _glow.localScale = Vector3.one * (0.8f + progress * 0.9f + Mathf.Sin(t * 20f) * 0.08f);
        }

        private void ShowLane(bool on)
        {
            if (on && _lane == null) _lane = BaddieLook.BuildLane(_self.parent, Sprint.Clock.ActS * Sprint.Speed).transform;
            SetActive(_lane, on);
            if (on) PlaceLane();
        }

        private void PlaceLane()
        {
            if (_lane == null) return;
            _lane.position = _self.position + Vector3.up * 0.03f;
            _lane.rotation = Quaternion.LookRotation(Sprint.Dir, Vector3.up);
        }

        private void Puff(float dt)
        {
            _puffClock -= dt;
            if (_puffClock > 0f) return;
            _puffClock = PuffEveryS;
            Transform puff = null;
            for (var i = 0; i < _puffs.Count; i++)
                if (_puffAge[i] >= PuffLifeS) { puff = _puffs[i]; _puffAge[i] = 0f; break; }
            if (puff == null && _puffs.Count < PuffCount)
            {
                puff = BaddieLook.BuildPuff(_self.parent).transform;
                _puffs.Add(puff);
                _puffAge.Add(0f);
            }
            if (puff == null) return;
            puff.gameObject.SetActive(true);
            puff.position = _self.position - _self.forward * 0.5f + _self.right * UnityEngine.Random.Range(-0.3f, 0.3f) + Vector3.up * 0.15f;
        }

        private void UpdatePuffs(float dt)
        {
            for (var i = 0; i < _puffs.Count; i++)
            {
                if (_puffs[i] == null || _puffAge[i] >= PuffLifeS) continue;
                _puffAge[i] += dt;
                var k = _puffAge[i] / PuffLifeS;
                _puffs[i].position += Vector3.up * (dt * 1.2f);
                _puffs[i].localScale = Vector3.one * Mathf.Lerp(0.35f, 0.8f, k);
                if (k >= 1f) _puffs[i].gameObject.SetActive(false);
            }
        }

        private void Face(Vector3 dir, float dt)
        {
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) return;
            _self.rotation = Quaternion.Slerp(_self.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-10f * dt));
        }

        private void ClearMark()
        {
            if (_mark != null) UnityEngine.Object.Destroy(_mark);
            _mark = null;
        }

        private static void SetActive(Transform t, bool on) { if (t != null) t.gameObject.SetActive(on); }
    }
}
