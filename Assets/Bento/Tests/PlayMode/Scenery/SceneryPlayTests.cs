using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class SceneryPlayTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _created) if (go != null) Object.Destroy(go);
            _created.Clear();
        }

        // Longe da origem, para sobras de outros testes não servirem de chão.
        private static readonly Vector3 Away = new Vector3(5000f, 0f, 5000f);

        private GameObject Track(GameObject go) { _created.Add(go); return go; }

        private static LevelDef Parquinho(string theme = null)
        {
            var def = LevelLoader.Load("playground", "parquinho");
            Assert.IsNotNull(def);
            if (theme != null) def.theme = theme;
            return def;
        }

        private Transform Build(LevelDef def, int seed)
        {
            var root = Track(new GameObject("SceneryRoot")).transform;
            return SceneryBuilder.Build(def, root, seed);
        }

        private static List<Vector3> Positions(Transform scenery)
        {
            var list = new List<Vector3>();
            foreach (Transform child in scenery) list.Add(child.position);
            return list;
        }

        [UnityTest]
        public IEnumerator BlobShadow_StaysOnFloorAndShrinksWithHeight()
        {
            var floor = Track(TestKit.Floor());
            floor.transform.position += Away;
            var target = Track(new GameObject("Target"));
            target.transform.position = Away + new Vector3(0f, 3f, 0f);
            Physics.SyncTransforms(); // o chão foi movido neste quadro; a física ainda não sabe
            var shadow = BlobShadow.Attach(target.transform, 0.6f);
            Track(shadow.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(shadow.Visible);
            Assert.That(shadow.transform.position.y, Is.InRange(0f, 0.05f));
            var high = shadow.transform.lossyScale.x;

            target.transform.position = Away + new Vector3(0f, 0.5f, 0f);
            yield return null;
            yield return null;
            Assert.Less(high, shadow.transform.lossyScale.x);
        }

        [UnityTest]
        public IEnumerator BlobShadow_IsSoftAndLightAndFadesWhenHigh()
        {
            var floor = Track(TestKit.Floor());
            floor.transform.position += Away;
            var target = Track(new GameObject("Target"));
            target.transform.position = Away + new Vector3(0f, 0.05f, 0f);
            Physics.SyncTransforms();
            var shadow = BlobShadow.Attach(target.transform, 0.6f);
            Track(shadow.gameObject);
            yield return null;
            yield return null;
            // Antes era um disco quase preto e sem borda; agora é uma mancha clara que esmaece até a borda.
            Assert.Less(shadow.Darkness, 0.6f, "clara no chão (antes era um disco opaco)");
            Assert.Greater(shadow.Darkness, 0.25f, "mas ainda dá para ver onde cai");
            var renderer = shadow.GetComponentInChildren<MeshRenderer>();
            var texture = (Texture2D)renderer.sharedMaterial.mainTexture;
            Assert.Less(texture.GetPixelBilinear(0.5f, 0.98f).a, 0.05f, "borda macia");
            Assert.Greater(texture.GetPixelBilinear(0.5f, 0.5f).a, 0.95f);
            var nearDark = shadow.Darkness;
            var nearRadius = shadow.Radius;

            target.transform.position = Away + new Vector3(0f, 5f, 0f);
            yield return null;
            yield return null;
            Assert.Less(shadow.Darkness, nearDark, "mais fraca lá no alto");
            Assert.Less(shadow.Radius, nearRadius, "e menor");
        }

        [UnityTest]
        public IEnumerator BlobShadow_HiddenWithoutGround_AndDiesWithTarget()
        {
            var target = Track(new GameObject("Target"));
            target.transform.position = Away + new Vector3(0f, 3f, 0f);
            var shadow = BlobShadow.Attach(target.transform, 0.6f);
            yield return null;
            yield return null;
            Assert.IsFalse(shadow.Visible);

            Object.Destroy(target);
            yield return null;
            yield return null;
            Assert.IsTrue(shadow == null);
        }

        [UnityTest]
        public IEnumerator Builder_Parquinho_HasTreesAndKeepsSpawnAndHolesClear()
        {
            var def = Parquinho();
            var scenery = Build(def, 7);
            yield return null;
            var info = scenery.GetComponent<SceneryInfo>();
            Assert.GreaterOrEqual(info.Trees, 4);
            Assert.AreEqual(12, info.Clouds);

            Vector3 spawn = default;
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                    if (def.things[r][c] == 'S') spawn = def.CellCenter(r, c);

            foreach (var collider in scenery.GetComponentsInChildren<Collider>())
            {
                var d = collider.transform.position - spawn;
                d.y = 0f;
                Assert.GreaterOrEqual(d.magnitude, 2.5f, collider.name);
            }

            foreach (Transform child in scenery)
            {
                if (child.name == "Cloud") continue;
                var column = Mathf.RoundToInt(child.position.x / def.cell + (def.Columns - 1) * 0.5f);
                var row = Mathf.RoundToInt((def.Rows - 1) * 0.5f - child.position.z / def.cell);
                Assert.GreaterOrEqual(def.HeightAt(row, column), 0, child.name);
                Assert.IsFalse(def.IsWater(row, column), child.name);
            }
        }

        [UnityTest]
        public IEnumerator Builder_SameSeedSamePositions_OtherSeedDiffers()
        {
            var def = Parquinho();
            var a = Positions(Build(def, 3));
            var b = Positions(Build(def, 3));
            var c = Positions(Build(def, 4));
            yield return null;
            Assert.AreEqual(a.Count, b.Count);
            for (var i = 0; i < a.Count; i++) Assert.AreEqual(a[i], b[i]);
            var same = a.Count == c.Count;
            for (var i = 0; same && i < a.Count; i++) same = a[i] == c[i];
            Assert.IsFalse(same);
        }

        [UnityTest]
        public IEnumerator Builder_Cave_HasNoCloudsNorTrees()
        {
            var info = Build(Parquinho("cave"), 1).GetComponent<SceneryInfo>();
            yield return null;
            Assert.AreEqual(0, info.Clouds);
            Assert.AreEqual(0, info.Trees);
            Assert.Greater(info.Rocks + info.Small, 0);
        }
    }
}
