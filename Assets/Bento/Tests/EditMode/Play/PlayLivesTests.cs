using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Dificuldade e corações: contagem por nível, proteção de 2 s, OutOfLives uma vez, coração devolvido e save por perfil.</summary>
    public class PlayLivesTests
    {
        private GameContext _game;
        private float _now;
        private int _changed, _out, _lastLeft, _lastMax;

        [SetUp]
        public void SetUp()
        {
            _game = new GameContext();
            _now = 100f;
            _changed = _out = 0;
            _game.Events.Subscribe<LivesChanged>(e => { _changed++; _lastLeft = e.Left; _lastMax = e.Max; });
            _game.Events.Subscribe<OutOfLives>(_ => _out++);
        }

        private Lives Make(DifficultyLevel level) => new Lives(_game, level, () => _now);
        private void Fall() => _game.Events.Publish(new PlayerRespawned { Position = Vector3.zero });

        [Test]
        public void HeartsPerDifficulty()
        {
            Assert.AreEqual(5, Difficulty.Hearts(DifficultyLevel.Easy));
            Assert.AreEqual(4, Difficulty.Hearts(DifficultyLevel.Normal));
            Assert.AreEqual(3, Difficulty.Hearts(DifficultyLevel.Hard));
            Assert.AreEqual(1f, Difficulty.VillainSpeed(DifficultyLevel.Easy));
            Assert.AreEqual(1f, Difficulty.VillainSpeed(DifficultyLevel.Normal));
            Assert.AreEqual(1.2f, Difficulty.VillainSpeed(DifficultyLevel.Hard), 1e-4f);
        }

        [Test]
        public void NormalStartsFullAndAnnounces()
        {
            var lives = Make(DifficultyLevel.Normal);
            Assert.AreEqual(4, lives.Left);
            Assert.AreEqual(4, lives.Max);
            Assert.AreEqual(1, _changed);
            Assert.AreEqual(4, _lastLeft);
            Assert.AreEqual(4, _lastMax);
        }

        [Test]
        public void EasyHasFiveHeartsLikeTheOthersLoseThem()
        {
            // Cartão 119: o fácil não tem mais corações infinitos; só tem mais corações.
            var lives = Make(DifficultyLevel.Easy);
            Assert.IsFalse(lives.Infinite);
            Assert.AreEqual(5, lives.Left);
            Assert.AreEqual(5, _lastMax);
            for (var i = 0; i < 5; i++) { Fall(); _now += 5f; }
            Assert.AreEqual(0, lives.Left);
            Assert.IsTrue(lives.Empty);
            Assert.AreEqual(1, _out);
        }

        [Test]
        public void FallLosesOneHeart()
        {
            var lives = Make(DifficultyLevel.Normal);
            Fall();
            Assert.AreEqual(3, lives.Left);
            Assert.AreEqual(3, _lastLeft);
        }

        [Test]
        public void TwoSecondProtectionAfterLosing()
        {
            var lives = Make(DifficultyLevel.Normal);
            Fall();
            _now += 1.9f;
            Fall();
            Assert.AreEqual(3, lives.Left);
            Assert.IsTrue(lives.Protected);
            _now += 0.2f;
            Assert.IsFalse(lives.Protected);
            Fall();
            Assert.AreEqual(2, lives.Left);
        }

        [Test]
        public void OutOfLivesFiresOnlyOnce()
        {
            var lives = Make(DifficultyLevel.Hard);
            for (var i = 0; i < 3; i++) { Fall(); _now += 3f; }
            Assert.AreEqual(0, lives.Left);
            Assert.IsTrue(lives.Empty);
            Assert.AreEqual(1, _out);
            for (var i = 0; i < 3; i++) { Fall(); _now += 3f; }
            Assert.AreEqual(1, _out);
            Assert.AreEqual(0, lives.Left);
        }

        [Test]
        public void ResetRefillsAndAllowsOutOfLivesAgain()
        {
            var lives = Make(DifficultyLevel.Hard);
            for (var i = 0; i < 3; i++) { Fall(); _now += 3f; }
            lives.Reset();
            Assert.AreEqual(3, lives.Left);
            Assert.AreEqual(3, _lastLeft);
            Assert.IsFalse(lives.Protected);
            for (var i = 0; i < 3; i++) { Fall(); _now += 3f; }
            Assert.AreEqual(2, _out);
        }

        [Test]
        public void HeartPickupReturnsOneUpToMax()
        {
            var lives = Make(DifficultyLevel.Normal);
            _game.Events.Publish(new Collected { Kind = "heart", Amount = 1 });
            Assert.AreEqual(4, lives.Left, "cheio não passa do máximo");
            Fall();
            _now += 3f;
            Fall();
            Assert.AreEqual(2, lives.Left);
            _game.Events.Publish(new Collected { Kind = "heart", Amount = 1 });
            Assert.AreEqual(3, lives.Left);
            _game.Events.Publish(new Collected { Kind = "nut", Amount = 1 });
            Assert.AreEqual(3, lives.Left);
        }

        [Test]
        public void HeartAfterOutOfLivesDoesNotRevive()
        {
            var lives = Make(DifficultyLevel.Hard);
            for (var i = 0; i < 3; i++) { Fall(); _now += 3f; }
            _game.Events.Publish(new Collected { Kind = "heart", Amount = 1 });
            Assert.AreEqual(0, lives.Left);
        }

        [Test]
        public void DisposeStopsListening()
        {
            var lives = Make(DifficultyLevel.Normal);
            lives.Dispose();
            Fall();
            Assert.AreEqual(4, lives.Left);
        }

        [Test]
        public void DifficultyIsSavedPerProfile()
        {
            var store = new MemorySaveStore();
            Assert.AreEqual(DifficultyLevel.Easy, Difficulty.Load(store, 0), "sem save é fácil");
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            Difficulty.Save(store, 1, DifficultyLevel.Normal);
            Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));
            Assert.AreEqual(DifficultyLevel.Normal, Difficulty.Load(store, 1));
            Assert.AreEqual(DifficultyLevel.Easy, Difficulty.Load(store, 2));
            Difficulty.Save(store, 0, DifficultyLevel.Easy);
            Assert.AreEqual(DifficultyLevel.Easy, Difficulty.Load(store, 0));
        }

        [Test]
        public void SavingDifficultyKeepsTheRestOfTheProfile()
        {
            var store = new MemorySaveStore();
            store.Save(0, new SaveData
            {
                level = "floresta-1",
                inventory = new[] { new SaveData.Counter { kind = "nut", total = 7 } },
            });
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var data = store.Load(0);
            Assert.AreEqual("floresta-1", data.level);
            Assert.AreEqual(2, data.inventory.Length);
            Assert.AreEqual(DifficultyLevel.Normal, Difficulty.Load(store, 0));
        }

        [Test]
        public void StrangeSavedValueFallsBackToEasy()
        {
            var store = new MemorySaveStore();
            store.Save(0, new SaveData { inventory = new[] { new SaveData.Counter { kind = Difficulty.SaveKind, total = 9 } } });
            Assert.AreEqual(DifficultyLevel.Easy, Difficulty.Load(store, 0));
        }
    }
}
