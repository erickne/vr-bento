using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>A vista escolhida fica no perfil, como a dificuldade, e não se perde ao trocar de historinha.</summary>
    public class CameraViewChoiceTests
    {
        [Test]
        public void CameraViewChoiceSavesPerProfile()
        {
            var store = new MemorySaveStore();
            Assert.AreEqual(ViewMode.Screen, ViewChoice.Load(store, 0));
            ViewChoice.Save(store, 0, ViewMode.FirstPerson);
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));
            Assert.AreEqual(ViewMode.Screen, ViewChoice.Load(store, 1));
            // O óculos não é uma vista guardada: vale terceira pessoa.
            ViewChoice.Save(store, 0, ViewMode.Goggles);
            Assert.AreEqual(ViewMode.Screen, ViewChoice.Load(store, 0));
        }

        [Test]
        public void CameraViewChoiceKeepsTheRestOfTheSave()
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            ViewChoice.Save(store, 0, ViewMode.FirstPerson);
            Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));
        }

        [Test]
        public void CameraViewChoiceOtherToggles()
        {
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Other(ViewMode.Screen));
            Assert.AreEqual(ViewMode.Screen, ViewChoice.Other(ViewMode.FirstPerson));
            Assert.AreEqual(ViewMode.Screen, ViewChoice.Other(ViewMode.Goggles));
        }

        [Test]
        public void CameraViewChoiceTravelsWithStorySwitch()
        {
            var store = new MemorySaveStore();
            store.Save(0, new SaveData { story = "a" });
            ViewChoice.Save(store, 0, ViewMode.FirstPerson);
            StoryProgress.Switch(store, 0, "b");
            Assert.AreEqual("b", store.Load(0).story);
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));
        }
    }
}
