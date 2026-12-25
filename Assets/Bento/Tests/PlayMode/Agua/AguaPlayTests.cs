using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 95: a água derruba em toda fase das duas historinhas. Cada fase com água é montada pelo carregador de
    /// verdade; em cada célula de água um raio de cima mostra onde um corpo que cai para: se para na água, o guarda
    /// tem que pegar; se para numa folha, deck ou navio, é chão seguro. Depois um corpo cai de verdade e volta ao ponto
    /// seguro perdendo um coração.
    /// </summary>
    public class AguaPlayTests
    {
        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private readonly List<Lives> _lives = new List<Lives>();

        [TearDown]
        public void TearDown()
        {
            foreach (var l in _lives) l.Dispose();
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player?.Body != null) Object.Destroy(g.Player.Body.gameObject);
            }
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear(); _lives.Clear();
        }

        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        /// <summary>Fases das historinhas que têm água que derruba.</summary>
        public static IEnumerable<string> WaterLevels()
        {
            foreach (var story in Stories)
                foreach (var id in LevelLoader.Levels(story))
                    if (WaterGuard.Deadly(LevelLoader.Load(story, id))) yield return story + "/" + id;
        }

        [UnityTest]
        public IEnumerator Agua_toda_fase_derruba_quem_cai_na_agua([ValueSource(nameof(WaterLevels))] string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            var def = LevelLoader.Load(storyLevel.Substring(0, slash), storyLevel.Substring(slash + 1));
            var game = TestKit.Game(out var player, out _);
            _games.Add(game);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            Object.Destroy(game.LevelRoot.gameObject);
            var level = LevelBuilder.Build(game, def, null);
            var lives = new Lives(game, DifficultyLevel.Normal, () => Time.time);
            _lives.Add(lives);
            yield return null;
            Physics.SyncTransforms();
            var guard = level.Root.GetComponent<WaterGuard>();
            Assert.IsNotNull(guard, "fase com água sem guarda");

            // Onde um corpo que cai em cada célula de água para.
            var open = new List<Vector3>();
            var safe = 0;
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.height[r].Length; c++)
            {
                if (!def.IsWater(r, c)) continue;
                var p = level.Root.TransformPoint(def.CellCenter(r, c));
                var top = TopHit(new Vector3(p.x, 40f, p.z), player.Body);
                if (top > TerrainMesher.WaterSurfaceY - WaterGuard.SinkTrigger) { safe++; continue; }
                var feet = new Vector3(p.x, top, p.z);
                Assert.IsTrue(WaterGuard.FeetInWater(def, level.Root.InverseTransformPoint(feet)), $"célula de água em {feet} não derruba");
                open.Add(feet);
            }
            Assert.IsNotEmpty(open, "nenhuma célula de água aberta");

            // Um tombo de verdade: espirra, afunda, volta ao ponto seguro e perde um coração.
            var start = player.RespawnPoint;
            var before = lives.Left;
            player.Teleport(open[open.Count / 2], 0f);
            var end = Time.time + 2f;
            while (player.Respawns == 0 && Time.time < end) yield return null;
            Assert.AreEqual(1, player.Respawns, "a água não mandou de volta");
            Assert.AreEqual(before - 1, lives.Left, "não perdeu coração");
            Assert.Less(Vector3.Distance(player.Body.position, start), 0.01f, "não voltou ao ponto seguro");
            Assert.IsFalse(player.Frozen || player.Held, "ficou preso depois do tombo");
            Assert.IsFalse(WaterGuard.OverWater(def, level.Root.InverseTransformPoint(start)), "o ponto de volta é dentro da água");
            Debug.Log($"Agua {storyLevel}: {open.Count} células abertas derrubam, {safe} cobertas por peça (seguras)");
        }

        [UnityTest]
        public IEnumerator Agua_o_robo_de_verdade_anda_para_a_agua_e_volta_sem_ficar_preso()
        {
            var game = TestKit.Game(out var fake, out var input);
            _games.Add(game);
            _extra.Add(fake.Body.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            var def = new LevelDef { id = "agua-teste", theme = "lake", height = new[] { "11111~~~~~" }, things = new[] { "S........." }, spawnYaw = 90f };
            var parent = new GameObject("Fase");
            _extra.Add(parent);
            var motor = PlayerMotor.Create(game, parent.transform);
            game.Player = motor;
            var level = LevelBuilder.Build(game, def, parent.transform);
            var lives = new Lives(game, DifficultyLevel.Normal, () => Time.time);
            _lives.Add(lives);
            var respawned = 0;
            var sub = game.Events.Subscribe<PlayerRespawned>(_ => respawned++);
            var start = motor.RespawnPoint;
            for (var i = 0; i < 10; i++) yield return null;
            ((FakeCamera)game.Camera).PlanarForward = Vector3.right;
            input.Held.Move = Vector2.up;
            var guard = level.Root.GetComponent<WaterGuard>();
            var end = Time.time + 6f;
            var sank = false;
            while (respawned == 0 && Time.time < end) { sank |= guard.Sinking; yield return null; }
            input.Held.Move = Vector2.zero;
            sub.Dispose();
            Assert.AreEqual(1, respawned, "andou para a água e não voltou");
            Assert.IsTrue(sank, "não afundou antes de voltar");
            Assert.AreEqual(lives.Max - 1, lives.Left);
            Assert.Less(Vector3.Distance(motor.Body.position, start), 0.5f);
            Assert.IsFalse(motor.Held || motor.Frozen, "ficou preso");
            // Depois de voltar ele anda de novo (um pouquinho, longe da água: a partida fica na borda do mapa).
            yield return null;
            var x = motor.Body.position.x;
            input.Held.Move = Vector2.up;
            yield return new WaitForSeconds(0.4f);
            input.Held.Move = Vector2.zero;
            Assert.Greater(motor.Body.position.x, x + 0.1f, "não anda depois do tombo");
        }

        [UnityTest]
        public IEnumerator Agua_folha_de_vitoria_regia_segura_a_crianca_sobre_a_agua()
        {
            var game = TestKit.Game(out var player, out _);
            _games.Add(game);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            Object.Destroy(game.LevelRoot.gameObject);
            var def = new LevelDef
            {
                id = "folha", theme = "swamp", height = new[] { "1~~~1" }, things = new[] { "S...." },
                entities = new[] { new EntityDef { type = "lilypad", x = 0f, y = 0f, z = 0f, args = "r=1.2;sink=0.4" } },
            };
            var level = LevelBuilder.Build(game, def, null);
            player.Teleport(new Vector3(0f, 0.02f, 0f), 0f);
            for (var t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                // A criança fica nos pés da folha, que dá sua afundadinha.
                var pad = level.Spawned.First(s => s.GetComponent<LilyPad>() != null).transform;
                player.Teleport(new Vector3(0f, pad.position.y + 0.02f, 0f), 0f);
                yield return null;
            }
            Assert.AreEqual(0, player.Respawns, "a folha deixou a criança cair na água");
        }

        // Altura do primeiro colisor sólido que um raio de cima encontra (BottomY se nada).
        private static float TopHit(Vector3 from, Transform ignore)
        {
            var best = TerrainMesher.BottomY;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(ignore)) best = Mathf.Max(best, hit.point.y);
            return best;
        }
    }
}
