using System.Collections;
using System.Collections.Generic;
using Bento.App;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bento.Tests
{
    /// <summary>Álbum dos bichos: grade por espécie, retratos, voltar e reabrir.</summary>
    public class AlbumPlayTests
    {
        private static readonly string[] Six = { "fox", "bunny", "bird", "frog", "bee", "owl" };

        private GameObject _root;
        private AlbumScreen _album;
        private int _backCount;

        private static Dictionary<string, int> Two() => new Dictionary<string, int> { ["fox"] = 3, ["frog"] = 1, ["owl"] = 0 };

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("AlbumTestRoot");
            _album = AlbumScreen.Create(_root.transform);
            _backCount = 0;
            _album.BackRequested += () => _backCount++;
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator StartsHidden()
        {
            yield return null;
            Assert.IsFalse(_album.Visible);
        }

        [UnityTest]
        public IEnumerator ShowCountsTiles()
        {
            _album.Show(Six, Two());
            yield return null;
            Assert.AreEqual(6, _album.TileCount);
            Assert.AreEqual(2, _album.CapturedTiles);
            Assert.IsTrue(_album.IsCaptured("fox"));
            Assert.IsFalse(_album.IsCaptured("bunny"));
            Assert.IsFalse(_album.IsCaptured("owl"));
            Assert.IsTrue(_album.Visible);
        }

        [UnityTest]
        public IEnumerator EveryTileHasATexture()
        {
            _album.Show(Six, Two());
            yield return null;
            Assert.AreEqual(6, _album.Portraits.Count);
            foreach (var raw in _album.Portraits) Assert.IsNotNull(raw.texture);
            Assert.AreEqual(6, _root.GetComponentsInChildren<RawImage>(true).Length);
        }

        [UnityTest]
        public IEnumerator PhotoModelsAreDestroyed()
        {
            _album.Show(Six, Two());
            yield return null;
            yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType<CreatureLook>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator BackButtonRaisesEvent()
        {
            _album.Show(Six, Two());
            yield return null;
            _album.BackButton.onClick.Invoke();
            Assert.AreEqual(1, _backCount);
        }

        [UnityTest]
        public IEnumerator ShowTwiceDoesNotDuplicate()
        {
            _album.Show(Six, Two());
            _album.Show(Six, Two());
            yield return null;
            Assert.AreEqual(6, _album.TileCount);
            Assert.AreEqual(6, _root.GetComponentsInChildren<RawImage>(true).Length);
        }
    }
}
