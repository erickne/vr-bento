using NUnit.Framework;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    public class CoreContractsTests
    {
        [Test]
        public void EventBus_DeliversAndUnsubscribes()
        {
            var bus = new EventBus();
            var seen = 0;
            var subscription = bus.Subscribe<Signal>(_ => seen++);
            bus.Publish(new Signal { Name = "a" });
            subscription.Dispose();
            bus.Publish(new Signal { Name = "b" });
            Assert.AreEqual(1, seen);
        }

        [Test]
        public void Inventory_CountsCollectedAndSpends()
        {
            var game = new GameContext();
            game.Events.Publish(new Collected { Kind = "nut", Amount = 3 });
            Assert.AreEqual(3, game.Inventory.Get("nut"));
            Assert.IsFalse(game.Inventory.Spend("nut", 5));
            Assert.IsTrue(game.Inventory.Spend("nut", 2));
            Assert.AreEqual(1, game.Inventory.Get("nut"));
        }

        [Test]
        public void Params_ParsesWithDefaults()
        {
            var args = new Params("power=12.5; kind=gear;big=true;color=ff8800");
            Assert.AreEqual(12.5f, args.GetFloat("power"));
            Assert.AreEqual("gear", args.GetString("kind"));
            Assert.IsTrue(args.GetBool("big"));
            Assert.AreEqual(7, args.GetInt("missing", 7));
            Assert.AreEqual(new Color(1f, 0x88 / 255f, 0f, 1f), args.GetColor("color", Color.black));
        }

        [Test]
        public void Abilities_BuffExpiresAndGrantIsPermanent()
        {
            var abilities = new PlayerAbilities();
            abilities.Grant(Ability.DoubleJump);
            abilities.AddBuff(Stat.Speed, 1.5f, 2f);
            Assert.AreEqual(1.5f, abilities.Multiplier(Stat.Speed));
            abilities.Tick(2.1f);
            Assert.AreEqual(1f, abilities.Multiplier(Stat.Speed));
            Assert.IsTrue(abilities.Has(Ability.DoubleJump));
        }

        [Test]
        public void LevelDef_ReadsGrid()
        {
            var level = LevelDef.FromJson("{\"id\":\"t\",\"cell\":2,\"step\":1,\"height\":[\"012\",\".~3\"],\"things\":[\"S..\",\"...\"]}");
            Assert.AreEqual(2, level.Rows);
            Assert.AreEqual(3, level.Columns);
            Assert.AreEqual(-1, level.HeightAt(1, 0));
            Assert.IsTrue(level.IsWater(1, 1));
            Assert.AreEqual(new Vector3(2f, 2f, 1f), level.CellCenter(0, 2));
        }

        [Test]
        public void Registry_UnknownMechanicIsIgnored()
        {
            var game = new GameContext();
            game.Mechanics.Register("x", c => new GameObject("x"));
            var made = game.Mechanics.Spawn("x", new SpawnContext { Game = game });
            Assert.IsNotNull(made);
            Object.DestroyImmediate(made);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("não existe"));
            Assert.IsNull(game.Mechanics.Spawn("nope", new SpawnContext { Game = game }));
        }
    }
}
