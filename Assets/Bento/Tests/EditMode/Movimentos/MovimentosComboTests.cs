using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Combinações com a corrida (mergulho, cambalhota, escorregão, pulo de parede) e dancinhas, na conta pura.</summary>
    public class MovimentosComboTests
    {
        private const float Dt = 1f / 60f;

        private MotorSettings _s;
        private MotorModel _model;
        private Vector3 _pos;

        [SetUp]
        public void SetUp()
        {
            _s = new MotorSettings();
            _model = new MotorModel(_s, new PlayerAbilities());
            _pos = Vector3.zero;
        }

        private bool Grounded => _pos.y <= 0f && _model.Velocity.y <= 0f;

        private Vector3 Tick(MotorCommand c)
        {
            if (c.Facing == Vector3.zero) c.Facing = Vector3.forward;
            var v = _model.Step(c, Grounded, Dt);
            _pos += v * Dt;
            if (_pos.y < 0f) _pos.y = 0f;
            return v;
        }

        private static MotorCommand Fwd(bool jump = false, bool run = false, bool action = false, bool ledge = false) =>
            new MotorCommand { MoveWorld = Vector3.forward, JumpPressed = jump, JumpHeld = true, RunToggle = run, ActionPressed = action, LedgeAhead = ledge };

        private void Steps(int n, MotorCommand c) { for (var i = 0; i < n; i++) Tick(c); }

        /// <summary>Liga a corrida e corre até a velocidade cheia.</summary>
        private void RunUp()
        {
            Tick(Fwd(run: true));
            Steps(30, Fwd());
            Assert.IsTrue(_model.RunOn);
        }

        /// <summary>Pula agora e devolve (altura máxima, distância até pousar).</summary>
        private (float apex, float distance) JumpAndMeasure(MotorCommand first, System.Func<int, MotorCommand> during = null)
        {
            var start = _pos;
            var apex = 0f;
            Tick(first);
            for (var i = 1; i < 300; i++)
            {
                Tick(during != null ? during(i) : Fwd());
                apex = Mathf.Max(apex, _pos.y);
                if (_pos.y <= 0f && _model.Velocity.y <= 0f) break;
            }
            return (apex, (_pos - start).z);
        }

        [Test]
        public void RunningJumpOnOpenGroundIsALowLongDive()
        {
            Steps(30, Fwd());
            var walk = JumpAndMeasure(Fwd(jump: true));
            Assert.IsFalse(_model.Diving);

            Steps(10, Fwd());
            RunUp();
            var stamina = _model.Stamina;
            var dive = JumpAndMeasure(Fwd(jump: true));
            Assert.Less(dive.apex, walk.apex - 0.5f, "o mergulho é mais baixo");
            Assert.Greater(dive.distance, walk.distance + 1f, "e mais comprido");
            Assert.Less(_model.Stamina, stamina - _s.DiveStaminaCost * 0.9f, "gasta fôlego");
        }

        [Test]
        public void DiveFlagAndStartAreSeenOnce()
        {
            RunUp();
            Tick(Fwd(jump: true));
            Assert.IsTrue(_model.DiveStartedThisStep);
            Assert.IsTrue(_model.Diving);
            Tick(Fwd());
            Assert.IsFalse(_model.DiveStartedThisStep);
        }

        [Test]
        public void RunningTowardALedgeKeepsTheHighJump()
        {
            RunUp();
            var jump = JumpAndMeasure(Fwd(jump: true, ledge: true), _ => Fwd(ledge: true));
            Assert.IsFalse(_model.DiveStartedThisStep);
            Assert.Greater(jump.apex, _s.DiveHeight + 0.5f, "com degrau na frente o pulo fica alto para subir");
        }

        [Test]
        public void StandingStillWithRunOnIsANormalJump()
        {
            RunUp();
            Steps(30, new MotorCommand());
            Tick(new MotorCommand { JumpPressed = true, JumpHeld = true });
            Assert.IsFalse(_model.Diving);
        }

        [Test]
        public void RunPressedAlmostTogetherWithJumpDivesAndKeepsRunning()
        {
            RunUp();
            Tick(Fwd(run: true)); // a criança aperta correr (o interruptor desliga)...
            Assert.IsFalse(_model.RunOn);
            Steps(Mathf.FloorToInt(_s.ComboWindow * 0.6f / Dt), Fwd());
            Tick(Fwd(jump: true)); // ...e logo o pulo: vale junto
            Assert.IsTrue(_model.Diving);
            Assert.IsTrue(_model.RunOn, "a combinação deixa a corrida ligada");
        }

        [Test]
        public void RunPressedLongBeforeJumpIsNotACombo()
        {
            RunUp();
            Tick(Fwd(run: true));
            Steps(Mathf.CeilToInt((_s.ComboWindow + 0.2f) / Dt), Fwd());
            Tick(Fwd(jump: true));
            Assert.IsFalse(_model.Diving);
            Assert.IsFalse(_model.RunOn);
        }

        [Test]
        public void JumpThenRunWithinTheWindowBecomesADive()
        {
            Steps(30, Fwd());
            Tick(Fwd(jump: true));
            Steps(5, Fwd());
            Tick(Fwd(run: true));
            Assert.IsTrue(_model.DiveStartedThisStep);
            Assert.IsTrue(_model.Diving);
            Assert.LessOrEqual(_model.Velocity.y, Mathf.Sqrt(2f * _s.Gravity * _s.DiveHeight) + 0.01f);
        }

        [Test]
        public void SpinInTheAirHappensOncePerJump()
        {
            RunUp();
            Tick(Fwd(jump: true, ledge: true)); // pulo alto, não mergulho
            Steps(25, Fwd(ledge: true));
            var before = _model.Velocity.y;
            Tick(Fwd(jump: true));
            Assert.IsTrue(_model.SpinStartedThisStep);
            Assert.Greater(_model.Velocity.y, before, "a cambalhota dá um impulso");
            Steps(5, Fwd());
            Tick(Fwd(jump: true));
            Assert.IsFalse(_model.SpinStartedThisStep, "só uma vez no ar");
        }

        [Test]
        public void NoSpinWithoutRunning()
        {
            Steps(30, Fwd());
            Tick(Fwd(jump: true));
            Steps(20, Fwd());
            Tick(Fwd(jump: true));
            Assert.IsFalse(_model.SpinStartedThisStep);
        }

        [Test]
        public void DoubleJumpStillComesBeforeTheSpin()
        {
            var abilities = new PlayerAbilities();
            abilities.Grant(Ability.DoubleJump);
            _model = new MotorModel(_s, abilities);
            RunUp();
            Tick(Fwd(jump: true));
            Steps(20, Fwd());
            Tick(Fwd(jump: true));
            Assert.IsTrue(_model.DoubleJumpedThisStep);
            Steps(10, Fwd());
            Tick(Fwd(jump: true));
            Assert.IsTrue(_model.SpinStartedThisStep, "depois do pulo duplo ainda há a cambalhota");
        }

        [Test]
        public void CombosNeverReachFartherThanTheOldDashLongJump()
        {
            // Referência: arrancada + pulo (o pulo longo que já existia antes das combinações).
            Steps(30, Fwd());
            Tick(Fwd(action: true));
            var longJump = JumpAndMeasure(Fwd(jump: true)).distance;

            SetUp();
            RunUp();
            var dive = JumpAndMeasure(Fwd(jump: true)).distance;
            // Mergulho + cambalhota no melhor momento (testa vários).
            var best = 0f;
            for (var at = 2; at < 30; at += 2)
            {
                SetUp();
                RunUp();
                var spinAt = at;
                best = Mathf.Max(best, JumpAndMeasure(Fwd(jump: true), i => Fwd(jump: i == spinAt)).distance);
            }
            // Pulo alto correndo (degrau à frente) + cambalhota no melhor momento.
            var highBest = 0f;
            for (var at = 2; at < 50; at += 2)
            {
                SetUp();
                RunUp();
                var spinAt = at;
                highBest = Mathf.Max(highBest, JumpAndMeasure(Fwd(jump: true, ledge: true), i => Fwd(jump: i == spinAt, ledge: true)).distance);
            }
            Assert.LessOrEqual(highBest, longJump + 0.3f, "pulo alto + cambalhota também não");
            SetUp();
            RunUp();
            Tick(Fwd(action: true)); // escorregão
            var slideJump = JumpAndMeasure(Fwd(jump: true)).distance;

            Assert.Greater(dive, 0f);
            Assert.LessOrEqual(best, longJump + 0.3f, "mergulho + cambalhota não deixa a fase mais furável que o pulo longo");
            Assert.LessOrEqual(slideJump, longJump + 0.3f);
        }

        [Test]
        public void RunningActionIsASlideThatCostsStamina()
        {
            RunUp();
            var stamina = _model.Stamina;
            Tick(Fwd(action: true));
            Assert.IsTrue(_model.SlideStartedThisStep);
            Assert.IsTrue(_model.Sliding);
            Assert.IsFalse(_model.Dashing);
            Assert.AreEqual(_s.SlideSpeed, new Vector3(_model.Velocity.x, 0f, _model.Velocity.z).magnitude, 0.01f);
            Assert.Less(_model.Stamina, stamina - _s.SlideStaminaCost * 0.9f);
            Steps(Mathf.CeilToInt(_s.SlideSeconds / Dt) + 1, Fwd());
            Assert.IsFalse(_model.Sliding);
        }

        [Test]
        public void WalkingActionIsStillTheDash()
        {
            Steps(30, Fwd());
            Tick(Fwd(action: true));
            Assert.IsTrue(_model.DashStartedThisStep);
            Assert.IsFalse(_model.Sliding);
        }

        [Test]
        public void WallJumpPushesAwayOncePerWall()
        {
            RunUp();
            Tick(Fwd(jump: true, ledge: true));
            Steps(10, Fwd(ledge: true));
            var wall = new MotorCommand { MoveWorld = Vector3.forward, JumpPressed = true, JumpHeld = true, WallNormal = Vector3.back, WallId = 7 };
            Tick(wall);
            Assert.IsTrue(_model.WallJumpedThisStep);
            Assert.Less(_model.Velocity.z, -_s.WallKickSpeed * 0.9f, "empurra para longe da parede");
            Assert.Greater(_model.Velocity.y, 0f);
            Steps(5, Fwd());
            Tick(wall);
            Assert.IsFalse(_model.WallJumpedThisStep, "a mesma parede não vale duas vezes");
            Steps(5, Fwd());
            wall.WallId = 8;
            wall.WallNormal = Vector3.forward;
            Tick(wall);
            Assert.IsTrue(_model.WallJumpedThisStep, "outra parede vale");
        }

        [Test]
        public void NoWallJumpWhenWalking()
        {
            Steps(30, Fwd());
            Tick(Fwd(jump: true));
            Steps(10, Fwd());
            Tick(new MotorCommand { MoveWorld = Vector3.forward, JumpPressed = true, JumpHeld = true, WallNormal = Vector3.back, WallId = 7 });
            Assert.IsFalse(_model.WallJumpedThisStep);
        }

        [Test]
        public void ExhaustedRunnerJustJumps()
        {
            RunUp();
            Steps(Mathf.CeilToInt(_s.RunStaminaSeconds / Dt) + 10, Fwd());
            Assert.IsTrue(_model.Exhausted);
            Tick(Fwd(jump: true));
            Assert.IsFalse(_model.Diving);
        }

        [Test]
        public void PoundAfterDoubleJumpIsStillTheStrongOne()
        {
            var abilities = new PlayerAbilities();
            abilities.Grant(Ability.DoubleJump);
            _model = new MotorModel(_s, abilities);
            Steps(5, new MotorCommand());
            Tick(new MotorCommand { JumpPressed = true, JumpHeld = true });
            Steps(20, new MotorCommand { JumpHeld = true });
            Tick(new MotorCommand { JumpPressed = true, JumpHeld = true });
            Steps(5, new MotorCommand { JumpHeld = true });
            Tick(new MotorCommand { ActionPressed = true });
            for (var i = 0; i < 200 && !_model.PoundLandedThisStep; i++) Tick(new MotorCommand());
            Assert.AreEqual(2f, _model.PoundPower);
        }

        [Test]
        public void DanceStartsStillOnTheGroundAndAnyCommandStopsIt()
        {
            Steps(5, new MotorCommand());
            Tick(new MotorCommand { Dance = 2 });
            Assert.IsTrue(_model.DanceStartedThisStep);
            Assert.AreEqual(2, _model.DanceIndex);
            Steps(30, new MotorCommand());
            Assert.AreEqual(2, _model.DanceIndex, "continua em laço");
            Assert.Greater(_model.DanceTime, 0.4f);

            Tick(new MotorCommand { Dance = 4 });
            Assert.AreEqual(4, _model.DanceIndex, "outra seta troca de dança");
            Assert.IsFalse(_model.DanceEndedThisStep);

            Tick(new MotorCommand { MoveWorld = Vector3.forward });
            Assert.AreEqual(0, _model.DanceIndex, "andar interrompe");
            Assert.IsTrue(_model.DanceEndedThisStep);

            foreach (var stop in new[]
                     {
                         new MotorCommand { JumpPressed = true }, new MotorCommand { ActionPressed = true },
                         new MotorCommand { RunToggle = true }, new MotorCommand { OtherPressed = true },
                     })
            {
                SetUp();
                Steps(5, new MotorCommand());
                Tick(new MotorCommand { Dance = 1 });
                Steps(3, new MotorCommand());
                Tick(stop);
                Assert.AreEqual(0, _model.DanceIndex);
            }
        }

        [Test]
        public void OneFrameWithoutGroundDoesNotStopTheDance()
        {
            Steps(5, new MotorCommand());
            Tick(new MotorCommand { Dance = 1 });
            _model.Step(new MotorCommand { Facing = Vector3.forward }, false, Dt); // o chão "piscou"
            Steps(3, new MotorCommand());
            Assert.AreEqual(1, _model.DanceIndex);
        }

        [Test]
        public void NoDanceInTheAir()
        {
            Steps(5, new MotorCommand());
            Tick(new MotorCommand { JumpPressed = true, JumpHeld = true });
            Steps(5, new MotorCommand { JumpHeld = true });
            Tick(new MotorCommand { Dance = 1 });
            Assert.AreEqual(0, _model.DanceIndex);
        }

        [Test]
        public void DancingRobotStandsStill()
        {
            Steps(5, new MotorCommand());
            Tick(new MotorCommand { Dance = 3 });
            Steps(20, new MotorCommand());
            Assert.AreEqual(0f, new Vector3(_model.Velocity.x, 0f, _model.Velocity.z).magnitude, 0.001f);
        }
    }
}
