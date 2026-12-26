using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Testes da conta do movimento, sem física: o "chão" é y = 0 simulado aqui.</summary>
    public class PlayerMotorModelTests
    {
        private const float Dt = 1f / 60f;

        private MotorSettings _settings;
        private PlayerAbilities _abilities;
        private MotorModel _model;
        private float _y;

        [SetUp]
        public void SetUp()
        {
            _settings = new MotorSettings();
            _abilities = new PlayerAbilities();
            _model = new MotorModel(_settings, _abilities);
            _y = 0f;
        }

        private bool Grounded => _y <= 0f && _model.Velocity.y <= 0f;

        /// <summary>Um passo com o chão simulado em y = 0.</summary>
        private Vector3 Tick(bool pressed = false, bool held = false, Vector3 move = default)
        {
            var velocity = _model.Step(new MotorCommand { MoveWorld = move, JumpPressed = pressed, JumpHeld = held }, Grounded, Dt);
            _y += velocity.y * Dt;
            if (_y < 0f) _y = 0f;
            return velocity;
        }

        private float JumpPeak(bool holdButton)
        {
            Tick(true, holdButton);
            var peak = _y;
            for (var i = 0; i < 240; i++)
            {
                Tick(false, holdButton);
                peak = Mathf.Max(peak, _y);
            }
            return peak;
        }

        [Test]
        public void FullJumpReachesJumpHeight()
        {
            Tick(); // assenta no chão
            Assert.AreEqual(_settings.JumpHeight, JumpPeak(true), 0.15f);
        }

        [Test]
        public void ReleasingEarlyCutsTheJump()
        {
            Tick();
            Assert.Less(JumpPeak(false), _settings.JumpHeight * 0.6f);
        }

        [Test]
        public void CoyoteAllowsLateJumpOnly()
        {
            // Sai do chão sem pular: 0,1 s depois ainda pula.
            _model.Step(default, true, Dt);
            for (var i = 0; i < 6; i++) _model.Step(default, false, Dt); // 0,1 s no ar
            _model.Step(new MotorCommand { JumpPressed = true, JumpHeld = true }, false, Dt);
            Assert.IsTrue(_model.JumpedThisStep);

            // 0,3 s depois, não.
            var late = new MotorModel(_settings, _abilities);
            late.Step(default, true, Dt);
            for (var i = 0; i < 18; i++) late.Step(default, false, Dt);
            late.Step(new MotorCommand { JumpPressed = true, JumpHeld = true }, false, Dt);
            Assert.IsFalse(late.JumpedThisStep);
        }

        [Test]
        public void BufferedJumpFiresOnLanding()
        {
            _model.Velocity = new Vector3(0f, -5f, 0f);
            _model.Step(new MotorCommand { JumpPressed = true, JumpHeld = true }, false, Dt);
            Assert.IsFalse(_model.JumpedThisStep);
            for (var i = 0; i < 5; i++) _model.Step(new MotorCommand { JumpHeld = true }, false, Dt); // ~0,1 s
            _model.Step(new MotorCommand { JumpHeld = true }, true, Dt); // tocou o chão
            Assert.IsTrue(_model.JumpedThisStep);
            Assert.Greater(_model.Velocity.y, 0f);
        }

        [Test]
        public void DoubleJumpNeedsTheAbilityAndWorksOnce()
        {
            var command = new MotorCommand { JumpPressed = true, JumpHeld = true };
            var hold = new MotorCommand { JumpHeld = true };

            Tick();
            Tick(true, true);
            for (var i = 0; i < 20; i++) Tick(false, true);
            _model.Step(command, false, Dt);
            Assert.IsFalse(_model.DoubleJumpedThisStep, "sem a habilidade não pula de novo");

            _abilities.Grant(Ability.DoubleJump);
            _model.Step(command, false, Dt);
            Assert.IsTrue(_model.DoubleJumpedThisStep);
            _model.Step(hold, false, Dt);
            _model.Step(command, false, Dt);
            Assert.IsFalse(_model.DoubleJumpedThisStep, "só uma vez por voo");
        }

        [Test]
        public void SpeedMultiplierRaisesCruiseSpeedBy50Percent()
        {
            float Cruise()
            {
                var model = new MotorModel(_settings, _abilities);
                var velocity = Vector3.zero;
                for (var i = 0; i < 120; i++)
                    velocity = model.Step(new MotorCommand { MoveWorld = Vector3.forward }, true, Dt);
                return new Vector3(velocity.x, 0f, velocity.z).magnitude;
            }

            var normal = Cruise();
            _abilities.AddBuff(Stat.Speed, 1.5f, 100f);
            Assert.AreEqual(normal * 1.5f, Cruise(), 0.01f);
        }

        [Test]
        public void GlideCapsFallSpeed()
        {
            _abilities.Grant(Ability.Glide);
            _model.Velocity = new Vector3(0f, -10f, 0f);
            for (var i = 0; i < 30; i++)
                _model.Step(new MotorCommand { JumpHeld = true }, false, Dt);
            Assert.AreEqual(-_settings.GlideFallSpeed, _model.Velocity.y, 0.001f);
        }
    
        // ---- corrida: interruptor e fôlego ----

        private float Run(int steps, bool toggleFirst = false, bool moving = true)
        {
            var velocity = Vector3.zero;
            for (var i = 0; i < steps; i++)
                velocity = _model.Step(new MotorCommand { MoveWorld = moving ? Vector3.forward : Vector3.zero, RunToggle = toggleFirst && i == 0 }, true, Dt);
            return new Vector3(velocity.x, 0f, velocity.z).magnitude;
        }

        [Test]
        public void FullStickWalksUntilTheRunToggleIsPressed()
        {
            Assert.AreEqual(_settings.WalkSpeed, Run(120), 0.01f);
            Assert.IsFalse(_model.RunOn);
            Assert.AreEqual(_settings.RunSpeed, Run(120, toggleFirst: true), 0.01f);
            Assert.IsTrue(_model.RunOn);
            Assert.AreEqual(_settings.WalkSpeed, Run(120, toggleFirst: true), 0.01f); // segundo toque desliga
            Assert.IsFalse(_model.RunOn);
        }

        [Test]
        public void StaminaLastsAboutTwentyFourSecondsThenRunningTurnsOff()
        {
            // Cartão 119: o fôlego dobrou (eram 12 s).
            Run(1, toggleFirst: true);
            Run(Mathf.RoundToInt(23.5f / Dt));
            Assert.IsTrue(_model.RunOn, "ainda tem fôlego aos 23,5 s");
            Run(Mathf.RoundToInt(0.6f / Dt));
            Assert.IsFalse(_model.RunOn, "o fôlego acabou perto dos 24 s");
            Assert.IsTrue(_model.Exhausted);
            Assert.AreEqual(0f, _model.Stamina, 0.001f);
            Assert.AreEqual(_settings.WalkSpeed, Run(30), 0.01f, "sem fôlego só anda, sem castigo");
        }

        [Test]
        public void ExhaustedRunWaitsForAQuarterBeforeTurningOnAgain()
        {
            Run(1, toggleFirst: true);
            Run(Mathf.RoundToInt(24.2f / Dt));
            Assert.IsTrue(_model.Exhausted);
            // Pausa de 0,3 s e então 4 s para encher do zero: 12,5% (3 s de corrida, o mesmo de antes) chega perto de
            // 0,3 + 0,5 = 0,8 s depois de acabar (0,2 s disso já passaram andando cansado no fim dos 24,2 s).
            Run(Mathf.RoundToInt(0.3f / Dt), toggleFirst: true, moving: false);
            Assert.IsFalse(_model.RunOn, "com menos de 25% o toque não liga");
            Assert.Less(_model.Stamina, _settings.RunRestartFraction);
            Run(Mathf.RoundToInt(0.4f / Dt), moving: false);
            Assert.IsFalse(_model.Exhausted);
            Run(1, toggleFirst: true);
            Assert.IsTrue(_model.RunOn);
        }

        [Test]
        public void StaminaRefillsAtTheSameRatePerSecondAfterAShortRest()
        {
            Run(1, toggleFirst: true);
            Run(Mathf.RoundToInt(6f / Dt));
            Run(1, toggleFirst: true); // desliga
            var low = _model.Stamina;
            Run(Mathf.RoundToInt(0.25f / Dt));
            Assert.AreEqual(low, _model.Stamina, 0.001f, "nada volta antes de 0,3 s");
            Run(Mathf.RoundToInt(0.1f / Dt + 1.0f / Dt));
            Assert.AreEqual(1f, _model.Stamina, 0.02f, "um quarto vazio enche em 1 s (a recarga por segundo não mudou)");
        }

        [Test]
        public void StandingStillWithRunOnSpendsNoStamina()
        {
            Run(1, toggleFirst: true, moving: false);
            Run(Mathf.RoundToInt(2f / Dt), moving: false);
            Assert.IsTrue(_model.RunOn);
            Assert.AreEqual(1f, _model.Stamina, 0.001f);
        }
    }
}
