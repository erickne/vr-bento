using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Vilão comum para e olha a dancinha do corpo de verdade; o chefão não liga (cartão 71).</summary>
    public class ViloesDancaPlayTests
    {
        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private GameObject _floor;
        private PlayerMotor _motor;
        // Longe da origem, como nos testes de movimentos: outros testes podem deixar peças lá.
        private static readonly Vector3 Origin = new Vector3(-400f, 0f, 400f);
        private static Vector3 At(float x, float z) => Origin + new Vector3(x, 0f, z);

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            _floor = TestKit.Floor();
            _floor.transform.position = Origin + new Vector3(0f, -0.5f, 0f);
            _motor = PlayerMotor.Create(_game, _game.LevelRoot);
            _motor.Teleport(Origin + new Vector3(0f, 0.05f, 0f), 0f);
            VillainMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_fake.Body.gameObject);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
        }

        private static IEnumerator Seconds(float s)
        {
            var end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator ViloesDanca_vilao_perto_para_e_olha_e_volta_quando_ela_para()
        {
            var near = _game.Mechanics.Spawn("hopper", TestKit.At(_game, At(0f, 3f), "hp=2")).GetComponent<Hopper>();
            var far = _game.Mechanics.Spawn("hopper", TestKit.At(_game, At(0f, 20f), "hp=2")).GetComponent<Hopper>();
            var boss = _game.Mechanics.Spawn("boss_frog", TestKit.At(_game, At(-3f, 0f), "hp=3")).GetComponent<FrogKing>();
            yield return Seconds(0.2f);
            _input.Held.Dance = 2;
            yield return null;
            _input.Held.Dance = 0;
            yield return Seconds(0.4f);
            Assert.IsTrue(_motor.Dancing);
            Assert.IsTrue(near.Distracted, "perto para e olha");
            Assert.IsFalse(far.Distracted, "longe nem liga");
            Assert.IsFalse(boss.Distracted, "chefão não liga para dança");
            _input.Held.Move = Vector2.right;
            yield return null; yield return null; yield return null;
            _input.Held.Move = Vector2.zero;
            Assert.IsFalse(_motor.Dancing);
            yield return null;
            Assert.IsFalse(near.Distracted, "parou de dançar, volta ao normal");
        }
    }
}
