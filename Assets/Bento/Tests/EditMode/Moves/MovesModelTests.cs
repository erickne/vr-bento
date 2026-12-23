using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Testes dos movimentos do botão de ação na conta pura, com chão simulado em y = 0.</summary>
    public class MovesModelTests
    {
        private const float Dt = 1f / 60f;

        private MotorSettings _settings;
        private PlayerAbilities _abilities;
        private MotorModel _model;
        private Vector3 _pos;

        [SetUp]
        public void SetUp()
        {
            _settings = new MotorSettings();
            _abilities = new PlayerAbilities();
            _model = new MotorModel(_settings, _abilities);
            _pos = Vector3.zero;
        }

        private bool Grounded => _pos.y <= 0f && _model.Velocity.y <= 0f;

        private Vector3 Tick(bool jump = false, bool held = false, bool action = false, Vector3 move = default)
        {
            var v = _model.Step(new MotorCommand
            {
                MoveWorld = move, JumpPressed = jump, JumpHeld = held, ActionPressed = action, Facing = Vector3.forward,
            }, Grounded, Dt);
            _pos += v * Dt;
            if (_pos.y < 0f) _pos.y = 0f;
            return v;
        }

        private void Wait(int steps, bool held = false, Vector3 move = default)
        {
            for (var i = 0; i < steps; i++) Tick(false, held, false, move);
        }

        private void Settle() => Wait(3);

        /// <summary>Pula e sobe até a altura pedida (o pulo é segurado).</summary>
        private void RiseTo(float height)
        {
            Tick(true, true);
            for (var i = 0; i < 240 && _pos.y < height; i++) Tick(false, true);
        }

        [Test]
        public void PoundFallsAt22AndMarksLandingOnce()
        {
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true);
            Assert.IsTrue(_model.Pounding);
            var steps = 0;
            var landed = 0;
            var fastest = 0f;
            for (var i = 0; i < 200 && landed == 0; i++)
            {
                var v = Tick();
                fastest = Mathf.Min(fastest, v.y);
                if (_model.PoundLandedThisStep) landed++;
                steps++;
            }
            Assert.AreEqual(1, landed);
            Assert.AreEqual(-_settings.PoundSpeed, fastest, 0.01f);
            Assert.IsFalse(_model.Pounding);
            Assert.AreEqual(1f, _model.PoundPower);
            Tick();
            Assert.IsFalse(_model.PoundLandedThisStep, "o aviso vale só no passo do pouso");
        }

        [Test]
        public void PoundHangsInTheAirForAShortWhile()
        {
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true);
            var held = 0;
            while (Tick().y > -0.01f && held < 100) held++;
            Assert.AreEqual(_settings.PoundHoldSeconds, held * Dt, 0.05f);
        }

        [Test]
        public void PoundAfterDoubleJumpHasPower2()
        {
            _abilities.Grant(Ability.DoubleJump);
            Settle();
            RiseTo(1f);
            Wait(12, true);                 // passa o coiote: daqui em diante é pulo duplo
            Tick(true, true);               // segundo pulo
            Assert.IsTrue(_model.DoubleJumpedThisStep);
            Wait(5, true);
            Tick(false, false, true);
            for (var i = 0; i < 300 && !_model.PoundLandedThisStep; i++) Tick();
            Assert.IsTrue(_model.PoundLandedThisStep);
            Assert.AreEqual(2f, _model.PoundPower);
        }

        [Test]
        public void PoundTakesAwayHorizontalControl()
        {
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true, Vector3.right);
            for (var i = 0; i < 10; i++) Assert.AreEqual(0f, Tick(false, false, false, Vector3.right).x, 0.001f);
        }

        [Test]
        public void BounceAfterPoundJumpsHigherThanNormal()
        {
            Settle();
            var normal = Peak(false);

            SetUp();
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true);
            while (!_model.PoundLandedThisStep) Tick();
            Wait(3);
            var bounce = Peak(true);
            Assert.Greater(bounce, normal + 0.5f);
            Assert.AreEqual(_settings.PoundBounceHeight, bounce, 0.2f);
        }

        [Test]
        public void BounceWindowCloses()
        {
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true);
            while (!_model.PoundLandedThisStep) Tick();
            Wait(Mathf.CeilToInt((_settings.PoundBounceWindow + 0.1f) / Dt));
            Assert.AreEqual(_settings.JumpHeight, Peak(true), 0.2f);
        }

        private float Peak(bool hold)
        {
            Tick(true, hold);
            var peak = _pos.y;
            for (var i = 0; i < 240; i++)
            {
                Tick(false, hold);
                peak = Mathf.Max(peak, _pos.y);
            }
            return peak;
        }

        [Test]
        public void DashLastsDashSecondsAndRespectsCooldown()
        {
            Settle();
            Tick(false, false, true, Vector3.forward);
            Assert.IsTrue(_model.DashStartedThisStep);
            var steps = 1;
            while (_model.Dashing && steps < 100) { Tick(false, false, false, Vector3.forward); steps++; }
            Assert.AreEqual(_settings.DashSeconds, steps * Dt, 0.05f);

            // Logo depois: sem arrancada.
            Wait(10, false, Vector3.forward);
            Tick(false, false, true, Vector3.forward);
            Assert.IsFalse(_model.DashStartedThisStep);
            Assert.IsFalse(_model.Dashing);

            // Passada a espera: arranca de novo.
            Wait(Mathf.CeilToInt(_settings.DashCooldown / Dt), false, Vector3.forward);
            Tick(false, false, true, Vector3.forward);
            Assert.IsTrue(_model.DashStartedThisStep);
        }

        [Test]
        public void DashMovesAtDashSpeedInTheMoveDirection()
        {
            Settle();
            var v = Tick(false, false, true, Vector3.right);
            Assert.AreEqual(_settings.DashSpeed, v.x, 0.01f);
            Assert.AreEqual(0f, v.z, 0.01f);
        }

        [Test]
        public void LongJumpDuringDashCrossesMoreThan6Meters()
        {
            Settle();
            Tick(false, false, true, Vector3.forward);   // arrancada
            Wait(3, true, Vector3.forward);
            var startZ = _pos.z;
            Tick(true, true, false, Vector3.forward);    // pulo durante a arrancada
            Assert.IsTrue(_model.JumpedThisStep);
            Assert.IsFalse(_model.Dashing);
            for (var i = 0; i < 200 && !Grounded; i++) Tick(false, true, false, Vector3.forward);
            Assert.Greater(_pos.z - startZ, 6f);
        }

        [Test]
        public void PlainJumpDoesNotCarryTheDash()
        {
            Settle();
            Tick(true, true, false, Vector3.forward);
            var startZ = _pos.z;
            for (var i = 0; i < 200 && !Grounded; i++) Tick(false, true, false, Vector3.forward);
            Assert.Less(_pos.z - startZ, 4f);
        }

        [Test]
        public void ActionWhileStandingRollsForward2AndAHalfMeters()
        {
            Settle();
            var startZ = _pos.z;
            Tick(false, false, true);
            Assert.IsTrue(_model.RollStartedThisStep);
            Assert.IsTrue(_model.Rolling);
            var steps = 1;
            while (_model.Rolling && steps < 100) { Tick(); steps++; }
            Assert.AreEqual(_settings.RollDistance, _pos.z - startZ, 0.2f);
            Assert.AreEqual(_settings.RollSeconds, steps * Dt, 0.05f);
            Assert.IsFalse(_model.Rolling);
        }

        [Test]
        public void NothingHappensWithoutAction()
        {
            Settle();
            RiseTo(1.2f);
            for (var i = 0; i < 60; i++)
            {
                Tick(false, false, false, Vector3.forward);
                Assert.IsFalse(_model.Pounding || _model.Dashing || _model.Rolling || _model.PoundLandedThisStep);
            }
            Assert.IsFalse(_model.DashStartedThisStep || _model.RollStartedThisStep);
        }

        [Test]
        public void LaunchCancelsMoves()
        {
            Settle();
            RiseTo(1.2f);
            Tick(false, false, true);
            Assert.IsTrue(_model.Pounding);
            _model.Launch(Vector3.up * 10f);
            Assert.IsFalse(_model.Pounding);
        }
    }
}
