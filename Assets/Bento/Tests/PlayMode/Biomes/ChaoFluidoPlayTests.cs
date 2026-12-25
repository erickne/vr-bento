using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Chão especial orgânico (cartão 92): contorno torto, manchas vizinhas fundidas e zona igual ao desenho.</summary>
    public class ChaoFluidoPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(40f, 0f, 40f));
            BiomeMechanics.Register(_game.Mechanics);
            SpaceMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private SurfacePatch Spawn(string name, Vector3 at, string args) =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args, 0f)).GetComponent<SurfacePatch>();

        private PatchField Field => _game.LevelRoot.GetComponent<PatchField>();

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        // Onde a borda desenhada cruza a reta que sai do centro da mancha na direção dir (metros do centro).
        private float EdgeAlong(SurfacePatch patch, Vector3 dir)
        {
            var c = patch.transform.position;
            var r = 0f;
            while (r < 30f && Field.Distance(patch, c + dir * r) < 0f) r += 0.01f;
            return r;
        }

        [Test]
        public void ChaoFluido_single_cell_outline_is_not_a_straight_square()
        {
            var patch = Spawn("quicksand", Vector3.zero, "size=1x1");
            // Borda de cima (z+) medida em três pontos de x: num quadrado daria sempre 1 m.
            float EdgeZ(float x) { var z = 0f; while (z < 2f && patch.OwnDistance(new Vector3(x, 0f, z)) < 0f) z += 0.005f; return z; }
            float a = EdgeZ(0f), b = EdgeZ(0.4f), c = EdgeZ(0.7f);
            Assert.Greater(Mathf.Max(a, Mathf.Max(b, c)) - Mathf.Min(a, Mathf.Min(b, c)), 0.1f, $"borda reta: {a} {b} {c}");
            Assert.Greater(patch.OwnDistance(new Vector3(0.95f, 0f, 0.95f)), 0f, "canto do quadrado fica fora (redondo)");
            Assert.Less(patch.OwnDistance(Vector3.zero), -0.5f, "meio fica dentro");
            Assert.LessOrEqual(a, 1.001f, "nunca passa do retângulo do nível");
        }

        [Test]
        public void ChaoFluido_adjacent_cells_merge_without_seam()
        {
            var left = Spawn("mud", Vector3.zero, "size=1x1");
            Spawn("mud", new Vector3(2f, 0f, 0f), "size=1x1");
            Field.Rebuild();
            for (var z = -0.5f; z <= 0.5f; z += 0.05f)
                Assert.Less(Field.Distance(left, new Vector3(1f, 0f, z)), 0f, $"fresta entre as duas em z={z}");
            var mesh = Field.MeshOf("Mud");
            Assert.IsNotNull(mesh);
            var renderers = 0;
            foreach (var r in _game.LevelRoot.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Patches_Mud") renderers++;
            Assert.AreEqual(1, renderers, "uma malha por tipo");
            // Nenhum vértice da costura (x = 1, no meio) fica fora da mancha: não há faixa de borda entre as duas.
            var v = mesh.vertices;
            var edge = new System.Collections.Generic.List<Vector2>();
            mesh.GetUVs(0, edge);
            var checkedSeam = 0;
            for (var i = 0; i < v.Length; i++)
            {
                if (Mathf.Abs(v[i].x - 1f) > 0.13f || Mathf.Abs(v[i].z) > 0.5f) continue;
                Assert.Less(edge[i].x, 0f, $"vértice de borda na costura em {v[i]}");
                checkedSeam++;
            }
            Assert.Greater(checkedSeam, 3);
        }

        [Test]
        public void ChaoFluido_merged_patches_act_once()
        {
            var left = Spawn("mud", Vector3.zero, "size=1x1");
            var right = Spawn("mud", new Vector3(2f, 0f, 0f), "size=1x1");
            var seam = new Vector3(1f, 0f, 0.3f);
            Assert.IsTrue(left.Covers(seam) ^ right.Covers(seam), "na costura só uma das duas age");
        }

        private static readonly string[] Kinds = { "quicksand", "mud", "sticky", "ice", "lava" };

        [UnityTest]
        public IEnumerator ChaoFluido_zone_matches_drawing_for_each_kind()
        {
            var dirs = new[] { Vector3.right, Vector3.forward, new Vector3(-0.7071f, 0f, 0.7071f), new Vector3(0.6f, 0f, -0.8f) };
            foreach (var kind in Kinds)
            {
                var patch = Spawn(kind, Vector3.zero, "size=3x2");
                foreach (var dir in dirs)
                {
                    var edge = EdgeAlong(patch, dir);
                    Assert.Less(edge, 3.01f, $"{kind}: maior que o retângulo do nível");
                    _player.RespawnPoint = new Vector3(40f, 0f, 40f);
                    if (kind == "lava") yield return new WaitForSeconds(1.05f); // a lava espera 1 s entre dois respawns
                    _player.Teleport(dir * (edge - 0.25f), 0f);
                    var requests = _player.TerrainRequests;
                    var respawns = _player.Respawns;
                    yield return Frames(3);
                    if (kind == "lava") Assert.Greater(_player.Respawns, respawns, $"{kind} {dir}: em cima do desenho não agiu");
                    else Assert.Greater(_player.TerrainRequests, requests, $"{kind} {dir}: em cima do desenho não agiu");

                    _player.Teleport(dir * (edge + 0.3f), 0f);
                    yield return Frames(2);
                    requests = _player.TerrainRequests;
                    respawns = _player.Respawns;
                    yield return Frames(3);
                    Assert.AreEqual(requests, _player.TerrainRequests, $"{kind} {dir}: 0,3 m fora ainda agiu");
                    Assert.AreEqual(respawns, _player.Respawns, $"{kind} {dir}: 0,3 m fora ainda agiu");
                }
                Object.Destroy(patch.gameObject);
                _player.Teleport(new Vector3(40f, 0f, 40f), 0f);
                yield return Frames(3);
            }
        }

        [Test]
        public void ChaoFluido_zone_check_does_not_allocate()
        {
            var patch = Spawn("quicksand", Vector3.zero, "size=3x3");
            Spawn("quicksand", new Vector3(6f, 0f, 0f), "size=3x3");
            patch.Covers(Vector3.zero);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            var hits = 0;
            for (var i = 0; i < 2000; i++)
                if (patch.Covers(new Vector3(i * 0.003f, 0f, 0.5f))) hits++;
            var after = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.Greater(hits, 0);
            Assert.AreEqual(before, after, "a conta por quadro não pode alocar");
        }
    }
}
