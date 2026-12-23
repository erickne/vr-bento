using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class BasicsPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _);
            BasicMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        [UnityTest]
        public IEnumerator Nut_IsCollectedWhenPlayerArrives()
        {
            Collected? seen = null;
            _game.Events.Subscribe<Collected>(c => seen = c);
            var nut = Spawn("nut", Vector3.zero);
            _player.Teleport(new Vector3(5f, 0f, 0f), 0f);
            yield return null; yield return null;
            Assert.IsFalse(seen.HasValue);
            Assert.IsTrue(nut != null);

            _player.Teleport(Vector3.zero, 0f);
            for (var i = 0; i < 3 && !seen.HasValue; i++) yield return null;
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual("nut", seen.Value.Kind);
            yield return null;
            Assert.IsTrue(nut == null);
            Assert.AreEqual(1, _game.Inventory.Get("nut"));
        }

        [UnityTest]
        public IEnumerator Nut_IsPulledByMagnet()
        {
            _player.Abilities.AddBuff(Stat.Magnet, 4f, 10f);
            _player.Teleport(new Vector3(4f, 0f, 0f), 0f);
            var nut = Spawn("nut", Vector3.zero);
            var t = 0f;
            while (nut != null && t < 2f) { yield return null; t += Time.deltaTime; }
            Assert.IsTrue(nut == null, "a porca devia ter chegado em menos de 2 s");
            Assert.AreEqual(1, _game.Inventory.Get("nut"));
        }

        [UnityTest]
        public IEnumerator Gear_PublishesGearKind()
        {
            Collected? seen = null;
            _game.Events.Subscribe<Collected>(c => seen = c);
            Spawn("gear", Vector3.zero, "amount=1");
            yield return null;
            for (var i = 0; i < 3 && !seen.HasValue; i++) yield return null;
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual("gear", seen.Value.Kind);
        }

        [UnityTest]
        public IEnumerator Spring_LaunchesToTheRightHeight()
        {
            Spawn("spring", Vector3.zero, "height=5");
            _player.Teleport(new Vector3(0f, 0.4f, 0f), 0f);
            yield return null; yield return null;
            Assert.That(_player.LastLaunch.y, Is.InRange(15f, 16.5f));
        }

        [UnityTest]
        public IEnumerator Checkpoint_FiresOnlyOnce()
        {
            var count = 0;
            _game.Events.Subscribe<CheckpointReached>(_ => count++);
            Spawn("checkpoint", new Vector3(3f, 0f, 0f), "id=a");
            yield return null;
            Assert.AreEqual(0, count);
            _player.Teleport(new Vector3(3f, 0f, 0f), 0f);
            yield return null; yield return null;
            _player.Teleport(new Vector3(20f, 0f, 0f), 0f);
            yield return null;
            _player.Teleport(new Vector3(3f, 0f, 0f), 0f);
            yield return null; yield return null;
            Assert.AreEqual(1, count);
            Assert.AreEqual(new Vector3(3f, 0f, 0f), _player.RespawnPoint);
        }

        [UnityTest]
        public IEnumerator Zone_FiresAgainWhenItsStepStartsWithTheChildInside()
        {
            var count = 0;
            _game.Events.Subscribe<ZoneEntered>(z => { if (z.Zone == "z") count++; });
            Spawn("zone", Vector3.zero, "id=z");
            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null; yield return null;
            Assert.AreEqual(1, count);
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Icon = "star", Count = 1, Goal = "zone:other" });
            yield return null; yield return null;
            Assert.AreEqual(1, count, "passo de outra zona não mexe nesta");
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Icon = "star", Count = 1, Goal = "zone:z" });
            yield return null; yield return null;
            Assert.AreEqual(2, count);
        }

        [UnityTest]
        public IEnumerator Zone_FiresOncePerEntry()
        {
            var count = 0;
            _game.Events.Subscribe<ZoneEntered>(z => { if (z.Zone == "z") count++; });
            Spawn("zone", Vector3.zero, "id=z");
            _player.Teleport(new Vector3(0f, 0f, 0f), 0f);
            yield return null; yield return null; yield return null;
            _player.Teleport(new Vector3(30f, 0f, 0f), 0f);
            yield return null;
            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null; yield return null;
            Assert.AreEqual(2, count);
        }

        [UnityTest]
        public IEnumerator Hazard_RespawnsOnce()
        {
            Spawn("hazard", Vector3.zero);
            _player.RespawnPoint = new Vector3(30f, 0f, 0f);
            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null; yield return null;
            Assert.AreEqual(1, _player.Respawns);
        }

        [Test]
        public void Register_AddsAllNineNames()
        {
            var registry = new MechanicRegistry();
            BasicMechanics.Register(registry);
            foreach (var name in new[] { "collectible", "nut", "gear", "spring", "checkpoint", "zone", "hazard", "block", "prop" })
                Assert.IsTrue(registry.Has(name), name);
        }

        [UnityTest]
        public IEnumerator BlockAndProp_Spawn()
        {
            var block = Spawn("block", Vector3.zero, "w=2;h=1;d=2");
            Assert.IsNotNull(block.GetComponent<BoxCollider>());
            LogAssert.Expect(LogType.Warning, "Bento: modelo 'nao_existe' não encontrado.");
            Assert.IsNull(Spawn("prop", Vector3.zero, "model=nao_existe"));
            Assert.IsNotNull(Spawn("prop", Vector3.zero, "model=tree_oak"));
            yield return null;
        }
    }
}
