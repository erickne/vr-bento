using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class LevelBuilderPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private LevelInstance _level;
        private GameObject _testRoot;

        private static LevelDef Def(string height, string things, params LegendDef[] legend) =>
            new LevelDef { id = "t", cell = 2f, step = 1f, height = new[] { height }, things = new[] { things }, legend = legend };

        [TearDown]
        public void Cleanup()
        {
            if (_level != null) LevelBuilder.Unload(_game, _level);
            if (_testRoot != null) Object.Destroy(_testRoot);
            if (_player != null) Object.Destroy(_player.Body.gameObject);
            _level = null; _player = null;
        }

        [UnityTest]
        public IEnumerator Ground_RaycastHitsEachCellHeight()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0, 50, 0));
            _testRoot = _game.LevelRoot.gameObject;
            var def = Def("012", "S..");
            _level = LevelBuilder.Build(_game, def, null);
            yield return null;
            for (var c = 0; c < 3; c++)
            {
                var center = def.CellCenter(0, c);
                Assert.IsTrue(Physics.Raycast(new Vector3(center.x, 20f, center.z), Vector3.down, out var hit, 40f));
                Assert.AreEqual(c, hit.point.y, 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator Legend_CallsRegisteredMechanicWithPositionAndArgs()
        {
            _game = TestKit.Game(out _player, out _);
            _testRoot = _game.LevelRoot.gameObject;
            var calls = new List<SpawnContext>();
            _game.Mechanics.Register("fake", ctx =>
            {
                calls.Add(ctx);
                return new GameObject("fake");
            });
            var def = Def("012", "S.n", new LegendDef { key = "n", type = "fake", args = "a=3" });
            _level = LevelBuilder.Build(_game, def, null);
            yield return null;
            Assert.AreEqual(1, calls.Count);
            Assert.AreEqual(2f, calls[0].Position.y, 0.001f);
            Assert.AreEqual(def.CellCenter(0, 2).x, calls[0].Position.x, 0.001f);
            Assert.AreEqual(3, calls[0].Args.GetInt("a"));
            Assert.AreEqual(_level.Root, calls[0].Parent);
            Assert.AreEqual(1, _level.Spawned.Count);
        }

        [UnityTest]
        public IEnumerator MissingLegendAndUnknownMechanic_DoNotThrow()
        {
            _game = TestKit.Game(out _player, out _);
            _testRoot = _game.LevelRoot.gameObject;
            var def = Def("000", "SxY", new LegendDef { key = "Y", type = "nao_existe", args = "" });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("sem legenda"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("não existe"));
            Assert.DoesNotThrow(() => _level = LevelBuilder.Build(_game, def, null));
            yield return null;
            Assert.AreEqual(0, _level.Spawned.Count);
        }

        [UnityTest]
        public IEnumerator FallGuard_RespawnsPlayerBelowLimit()
        {
            _game = TestKit.Game(out _player, out _);
            _testRoot = _game.LevelRoot.gameObject;
            _level = LevelBuilder.Build(_game, Def("000", "S.."), null);
            _player.Body.position = new Vector3(0, -20f, 0);
            yield return null;
            Assert.AreEqual(1, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Build_TeleportsPlayer_UnloadDestroysRoot()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(30, 5, 30));
            _testRoot = _game.LevelRoot.gameObject;
            var def = Def("012", "..S");
            _level = LevelBuilder.Build(_game, def, null);
            yield return null;
            var expected = def.CellCenter(0, 2);
            Assert.AreEqual(expected.x, _player.Body.position.x, 0.001f);
            Assert.AreEqual(2f, _player.Body.position.y, 0.001f);
            Assert.AreEqual(_level.SpawnPoint, _player.RespawnPoint);
            var root = _level.Root.gameObject;
            LevelBuilder.Unload(_game, _level);
            _level = null;
            yield return null;
            Assert.IsTrue(root == null);
            Assert.IsNull(_game.LevelRoot);
        }
    }
}
