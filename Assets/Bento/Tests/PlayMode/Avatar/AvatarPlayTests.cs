using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes do boneco animado: o movimento é medido pela posição do corpo.</summary>
    public class AvatarPlayTests
    {
        private GameObject _body;
        private PlayerAvatar _avatar;

        [SetUp]
        public void SetUp()
        {
            _body = new GameObject("AvatarTestBody");
            _avatar = PlayerAvatar.Create(_body.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_body);
        }

        /// <summary>Move o corpo à mão, velocity em m/s, durante seconds de tempo de jogo.</summary>
        private IEnumerator Move(Vector3 velocity, float seconds)
        {
            var left = seconds;
            while (left > 0f)
            {
                yield return null;
                _body.transform.position += velocity * Time.deltaTime;
                left -= Time.deltaTime;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator StandingStillDoesNotSwing()
        {
            yield return Move(Vector3.zero, 0.5f);
            Assert.Less(_avatar.SwingDegrees, 2f);
            Assert.IsFalse(_avatar.Airborne);
        }

        [UnityTest]
        public IEnumerator WalkingAndRunningSwingByHowFast()
        {
            yield return Move(Vector3.forward * 3f, 0.6f);
            Assert.That(_avatar.SwingDegrees, Is.InRange(20f, 40f));

            yield return Move(Vector3.forward * 7f, 0.6f);
            Assert.Greater(_avatar.SwingDegrees, 45f);
            Assert.Greater(_avatar.LeanDegrees, 5f);
        }

        [UnityTest]
        public IEnumerator StoppingCalmsTheSwing()
        {
            yield return Move(Vector3.forward * 5f, 0.6f);
            Assert.Greater(_avatar.SwingDegrees, 20f);
            yield return Move(Vector3.zero, 0.5f);
            Assert.Less(_avatar.SwingDegrees, 5f);
        }

        [UnityTest]
        public IEnumerator JumpAndLandToggleAirborne()
        {
            yield return null;
            _avatar.OnJump();
            Assert.IsTrue(_avatar.Airborne);
            yield return Move(Vector3.zero, 0.2f);
            Assert.IsTrue(_avatar.Airborne);
            _avatar.OnLand();
            Assert.IsFalse(_avatar.Airborne);
        }

        [UnityTest]
        public IEnumerator RisingFastIsAirborneWithoutOnJump()
        {
            // Olha durante a subida: no quadro depois de parar a velocidade já é zero.
            var seen = false;
            for (var left = 0.5f; left > 0f; left -= Time.deltaTime)
            {
                yield return null;
                _body.transform.position += Vector3.up * 4f * Time.deltaTime;
                seen |= _avatar.Airborne;
            }
            Assert.IsTrue(seen);
        }

        [UnityTest]
        public IEnumerator BlinksWhenStandingStill()
        {
            yield return new WaitForSeconds(6f);
            Assert.GreaterOrEqual(_avatar.Blinks, 1);
        }

        [UnityTest]
        public IEnumerator SetVisibleTogglesTheObject()
        {
            yield return null;
            _avatar.SetVisible(false);
            Assert.IsFalse(_avatar.gameObject.activeSelf);
            _avatar.SetVisible(true);
            Assert.IsTrue(_avatar.gameObject.activeSelf);
        }
    }
}
