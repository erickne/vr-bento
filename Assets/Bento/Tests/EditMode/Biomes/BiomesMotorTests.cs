using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Os pedidos de chão especial do motor: areia/lama (lento), gelo (escorrega) e vento para cima.</summary>
    public class BiomesMotorTests
    {
        private const float Dt = 1f / 60f;

        private MotorSettings _settings;
        private PlayerAbilities _abilities;
        private MotorModel _model;

        [SetUp]
        public void SetUp()
        {
            _settings = new MotorSettings();
            _abilities = new PlayerAbilities();
            _model = new MotorModel(_settings, _abilities);
        }

        private float RunSpeedAfter(float seconds)
        {
            var move = new MotorCommand { MoveWorld = Vector3.forward };
            for (var i = 0; i < Mathf.RoundToInt(seconds / Dt); i++) _model.Step(move, true, Dt);
            return new Vector2(_model.Velocity.x, _model.Velocity.z).magnitude;
        }

        [Test]
        public void SpeedScaleSlowsWalking()
        {
            _model.SpeedScale = 0.4f;
            Assert.AreEqual(_settings.WalkSpeed * 0.4f, RunSpeedAfter(1f), 0.05f);
        }

        [Test]
        public void JumpScaleLowersTheJump()
        {
            _model.Step(default, true, Dt);
            _model.JumpScale = 0.5f;
            _model.Step(new MotorCommand { JumpPressed = true, JumpHeld = true }, true, Dt);
            var y = 0f; var peak = 0f;
            var v = _model.Velocity.y;
            for (var i = 0; i < 240; i++)
            {
                y += v * Dt; peak = Mathf.Max(peak, y);
                v = _model.Step(new MotorCommand { JumpHeld = true }, false, Dt).y;
            }
            Assert.AreEqual(_settings.JumpHeight * 0.5f, peak, 0.2f);
        }

        [Test]
        public void LowGripAcceleratesSlowly()
        {
            _model.Grip = 0.1f;
            var slow = RunSpeedAfter(0.3f);
            var normal = new MotorModel(_settings, _abilities);
            var move = new MotorCommand { MoveWorld = Vector3.forward };
            for (var i = 0; i < 18; i++) normal.Step(move, true, Dt);
            Assert.Less(slow, 1.2f);
            Assert.AreEqual(_settings.WalkSpeed, new Vector2(normal.Velocity.x, normal.Velocity.z).magnitude, 0.01f);
        }

        [Test]
        public void LowGripBrakesSlowlyAndKeepsSliding()
        {
            _model.Velocity = new Vector3(0f, 0f, 3.5f);
            _model.Grip = 0.1f;
            for (var i = 0; i < 30; i++) _model.Step(default, true, Dt); // 0,5 s sem apertar nada
            Assert.Greater(_model.Velocity.z, 2f, "no gelo não para na hora");

            var grippy = new MotorModel(_settings, _abilities) { Velocity = new Vector3(0f, 0f, 3.5f) };
            for (var i = 0; i < 30; i++) grippy.Step(default, true, Dt);
            Assert.AreEqual(0f, grippy.Velocity.z, 0.01f, "no chão normal para em ~0,12 s");
        }

        [Test]
        public void GripDoesNotChangeAirControl()
        {
            _model.Grip = 0.1f;
            var move = new MotorCommand { MoveWorld = Vector3.forward };
            for (var i = 0; i < 18; i++) _model.Step(move, false, Dt);
            Assert.AreEqual(_settings.WalkSpeed, _model.Velocity.z, 0.01f);
        }

        [Test]
        public void RiseLiftsTheChildInTheAir()
        {
            _model.Rise = 2.5f;
            for (var i = 0; i < 30; i++) _model.Step(default, false, Dt);
            Assert.AreEqual(2.5f, _model.Velocity.y, 0.3f);
        }

        [Test]
        public void RiseDoesNotSlowAFasterClimb()
        {
            _model.Velocity = new Vector3(0f, 10f, 0f);
            _model.Rise = 2.5f;
            var after = _model.Step(default, false, Dt);
            Assert.Greater(after.y, 9f);
        }

        [Test]
        public void NoRiseMeansFalling()
        {
            for (var i = 0; i < 30; i++) _model.Step(default, false, Dt);
            Assert.Less(_model.Velocity.y, -5f);
        }
    }
}
