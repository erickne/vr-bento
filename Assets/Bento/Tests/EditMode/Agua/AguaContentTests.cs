using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 95: a água derruba. Varredura permanente de todas as fases das historinhas: nada que importa depende de
    /// pisar na água, os pontos de volta ficam em chão seco e longe dela, e nenhuma peça larga a criança na água.
    /// (Que cada missão continua possível sem água é o ReachabilityTests, que desde este cartão não pisa em '~'.)
    /// </summary>
    public class AguaContentTests
    {
        /// <summary>Distância mínima de um ponto de volta até a água, em metros.</summary>
        public const float SafeFromWaterM = 1.5f;
        /// <summary>Acima disto (m sobre a superfície) o ponto está num deck alto e a distância não conta.</summary>
        private const float HighAboveM = 2f;

        /// <summary>O que a criança precisa alcançar: alvos de missão, coletáveis, itens e bichos.</summary>
        private static readonly HashSet<string> Important = new HashSet<string>
        {
            "nut", "gear", "heart", "chest", "collectible", "itempickup", "powerup", "creature", "pen", "checkpoint", "zone",
            "jetpack", "ability", "workshop", "secret", "plate", "lever", "crank", "button", "gong", "campfire", "rocket",
        };

        private static IEnumerable<string> Levels() =>
            ContentStories.Stories.SelectMany(story => LevelLoader.Levels(story).Select(level => story + "/" + level));

        private static LevelDef Load(string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            return LevelLoader.Load(storyLevel.Substring(0, slash), storyLevel.Substring(slash + 1));
        }

        [Test]
        public void Agua_nada_importante_depende_de_pisar_na_agua([ValueSource(nameof(Levels))] string storyLevel)
        {
            var def = Load(storyLevel);
            var dry = new HashSet<int>(ReachabilityTests.ReachableAtEnd(def, false).Select(p => p.index));
            var lost = ReachabilityTests.ReachableAtEnd(def, true)
                .Where(p => Important.Contains(p.type) && !dry.Contains(p.index))
                .Select(p => $"{p.type} em ({p.at.x:F1}, {p.at.y:F1}, {p.at.z:F1}) só se alcança pela água").ToList();
            Assert.IsEmpty(lost, string.Join("\n", lost));
        }

        [Test]
        public void Agua_pontos_de_volta_em_chao_seco_longe_da_agua([ValueSource(nameof(Levels))] string storyLevel)
        {
            var def = Load(storyLevel);
            var errors = new List<string>();
            void Check(string what, Vector3 at, float y)
            {
                if (y - TerrainMesher.WaterSurfaceY >= HighAboveM) return;
                var d = DistanceToWater(def, at);
                if (d < SafeFromWaterM) errors.Add($"{what} em ({at.x:F1}, {y:F1}, {at.z:F1}) a {d:F2} m da água");
            }
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var key = def.things[r][c];
                var type = key == 'S' ? "S" : def.legend.FirstOrDefault(l => !string.IsNullOrEmpty(l.key) && l.key[0] == key)?.type;
                if (type != "S" && type != "checkpoint") continue;
                Check(type == "S" ? "partida" : "bandeira", def.CellCenter(r, c), TerrainMesher.TopY(def, r, c));
            }
            foreach (var e in def.entities.Where(e => e.type == "checkpoint"))
                Check("bandeira", new Vector3(e.x, e.y, e.z), e.y);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Agua_nenhuma_peca_larga_a_crianca_na_agua([ValueSource(nameof(Levels))] string storyLevel)
        {
            var def = Load(storyLevel);
            var ends = ReachabilityTests.LinkEndsOverWater(def).Select(e => $"{e.type}: ponta em ({e.end.x:F1}, {e.end.y:F1}, {e.end.z:F1}) cai na água").ToList();
            Assert.IsEmpty(ends, string.Join("\n", ends));
        }

        [Test]
        public void Agua_o_guarda_reconhece_agua_so_no_que_e_agua()
        {
            var def = new LevelDef { id = "poca", theme = "lake", height = new[] { "1~~1" }, things = new[] { "S..." } };
            Assert.IsTrue(WaterGuard.Deadly(def));
            var water = def.CellCenter(0, 1);
            Assert.IsTrue(WaterGuard.FeetInWater(def, new Vector3(water.x, TerrainMesher.WaterFloorY, water.z)), "no fundo da água");
            Assert.IsFalse(WaterGuard.FeetInWater(def, new Vector3(water.x, TerrainMesher.WaterSurfaceY + 0.05f, water.z)), "em cima de folha ou jangada");
            var land = def.CellCenter(0, 0);
            Assert.IsFalse(WaterGuard.FeetInWater(def, new Vector3(land.x, -0.4f, land.z)), "terra não é água");
            var lava = new LevelDef { id = "lava", theme = "volcano", height = new[] { "1~~1" }, things = new[] { "S..." } };
            Assert.IsFalse(WaterGuard.Deadly(lava), "a lava do tema tem comportamento próprio");
            var dry = new LevelDef { id = "seco", theme = "lake", height = new[] { "1111" }, things = new[] { "S..." } };
            Assert.IsFalse(WaterGuard.Deadly(dry));
        }

        /// <summary>Distância no plano até a célula de água mais perto, em metros (99 sem água).</summary>
        internal static float DistanceToWater(LevelDef def, Vector3 at)
        {
            var best = 99f;
            var half = def.cell * 0.5f;
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.height[r].Length; c++)
            {
                if (!def.IsWater(r, c)) continue;
                var p = def.CellCenter(r, c);
                var dx = Mathf.Max(Mathf.Abs(at.x - p.x) - half, 0f);
                var dz = Mathf.Max(Mathf.Abs(at.z - p.z) - half, 0f);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }
    }
}
