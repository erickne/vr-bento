using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 99: todo chefão com nome tem a sua arena numa fase, um a cada uns 4 níveis da historinha principal (de 3 a 6
    /// fases entre um e outro, nenhum nas 3 primeiras), e cada arena nova tem chão plano no anel, corações e bandeira
    /// logo antes do portão, um passo de missão para a seta e é alcançável sem pisar na água.
    /// </summary>
    public class Chefes99ContentTests
    {
        private const string Main = "nave-do-bipe";
        private const int NoBossBefore = 3;          // nenhuma arena nas 3 primeiras fases
        private const int MinGap = 3, MaxGap = 6;    // fases entre uma arena e a próxima
        private const float NearGateM = 14f;         // bandeira e coração até tanto do portão, do lado de fora
        private const float FloorSlackM = 1f;        // o chão do anel conta até tanto além do raio
        private const float WaterM = 1.5f;           // bandeira longe da água (cartão 95)

        /// <summary>Os chefões com nome (o "boss" genérico é a base de todos e não tem fase própria).</summary>
        public static readonly string[] Named =
        {
            "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird", "boss_eagle", "boss_magma",
            "boss_yeti", "boss_worm", "boss_glow", "boss_storm", "boss_duo", "boss_robot", "boss_slime"
        };

        /// <summary>As arenas que o cartão 99 pôs, como "historinha/fase".</summary>
        public static readonly string[] Placed =
        {
            "nave-do-bipe/pantano-1", "nave-do-bipe/pantano-2", "nave-do-bipe/pantano-3", "nave-do-bipe/deserto-3",
            "nave-do-bipe/montanha-2", "nave-do-bipe/nuvens-2", "nave-do-bipe/nuvens-3", "nave-do-bipe/lago-6", "espaco/marte-2"
        };

        private static IEnumerable<(string entry, LevelDef def)> AllLevels() =>
            ContentStories.Stories.SelectMany(s => LevelLoader.Levels(s).Select(l => (s + "/" + l, LevelLoader.Load(s, l))));

        private static IEnumerable<EntityDef> Arenas(LevelDef def) => def.entities.Where(e => e.type == "arena");

        private static string BossOf(EntityDef arena) => new Params(arena.args).GetString("boss", "boss");

        private static LevelDef Load(string entry)
        {
            var slash = entry.IndexOf('/');
            var def = LevelLoader.Load(entry.Substring(0, slash), entry.Substring(slash + 1));
            Assert.IsNotNull(def, entry);
            return def;
        }

        [Test]
        public void Chefes99_todo_chefao_com_nome_tem_arena_numa_fase()
        {
            var used = AllLevels().SelectMany(x => Arenas(x.def).Select(BossOf)).ToHashSet();
            var missing = Named.Where(n => !used.Contains(n)).ToList();
            Assert.IsEmpty(missing, "chefões sem fase: " + string.Join(", ", missing));
            Assert.GreaterOrEqual(used.Count(Named.Contains), 10, "ao menos dez chefões com fase");
        }

        [Test]
        public void Chefes99_uma_arena_a_cada_uns_quatro_niveis()
        {
            var levels = LevelLoader.Levels(Main);
            var at = new List<int>();
            for (var i = 0; i < levels.Length; i++)
                if (Arenas(LevelLoader.Load(Main, levels[i])).Any()) at.Add(i + 1);
            Assert.Greater(at.Count, 0);
            Assert.Greater(at[0], NoBossBefore, "arena cedo demais: fase " + at[0]);
            var gaps = at.Zip(at.Skip(1), (a, b) => b - a).ToList();
            var wrong = gaps.Select((g, i) => (g, i)).Where(x => x.g < MinGap || x.g > MaxGap)
                .Select(x => $"{levels[at[x.i] - 1]}→{levels[at[x.i + 1] - 1]}: {x.g}").ToList();
            Assert.IsEmpty(wrong, "fases " + string.Join(", ", at) + "; espaço fora de 3..6: " + string.Join(", ", wrong));
            Assert.LessOrEqual(levels.Length - at[at.Count - 1], MaxGap, "fim da historinha longe da última arena");
        }

        [Test]
        public void Chefes99_toda_arena_tem_passo_de_missao([ValueSource(nameof(ArenaLevels))] string entry)
        {
            var def = Load(entry);
            foreach (var a in Arenas(def))
            {
                var signal = "signal:" + new Params(a.args).GetString("signal", "boss");
                Assert.IsTrue(def.missions.Any(m => m.steps.Any(s => s.goal == signal)), $"{entry}: arena sem passo {signal}");
            }
        }

        /// <summary>Fases com alguma arena, nas duas historinhas.</summary>
        public static IEnumerable<string> ArenaLevels() =>
            AllLevels().Where(x => Arenas(x.def).Any()).Select(x => x.entry);

        [Test]
        public void Chefes99_arena_nova_bem_montada([ValueSource(nameof(Placed))] string entry)
        {
            var def = Load(entry);
            var arena = Arenas(def).SingleOrDefault();
            Assert.IsNotNull(arena, entry + ": uma arena");
            var args = new Params(arena.args);
            Assert.IsFalse(args.Has("hp"), "sem hp=: a vida segue a dificuldade");
            var radius = args.GetFloat("radius", 9f);
            var center = new Vector3(arena.x, arena.y, arena.z);
            var forward = Quaternion.Euler(0f, arena.yaw, 0f) * Vector3.forward;
            var gate = center + forward * radius;
            var problems = new List<string>();

            // Chão plano, sem água nem buraco, em todo o anel.
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.Columns; c++)
                {
                    var p = def.CellCenter(r, c);
                    if (Planar(p - center) > radius + FloorSlackM) continue;
                    if (def.HeightAt(r, c) < 0 || def.IsWater(r, c) || Mathf.Abs(def.HeightAt(r, c) * def.step - arena.y) > 0.01f)
                        problems.Add($"célula ({r},{c}) fora do chão do anel");
                }

            // Bandeira e coração do lado de fora, perto do portão; a bandeira longe da água.
            var pieces = ContentStories.Pieces(def).ToList();
            bool Outside((string type, Params args, Vector3 at) p) => Planar(p.at - center) > radius && Planar(p.at - gate) <= NearGateM;
            var flag = pieces.Where(p => p.type == "checkpoint" && Outside(p)).ToList();
            if (flag.Count == 0) problems.Add("sem bandeira perto do portão");
            if (!pieces.Any(p => p.type == "heart" && Outside(p))) problems.Add("sem coração perto do portão");
            foreach (var f in flag)
                if (AguaContentTests.DistanceToWater(def, f.at) < WaterM) problems.Add($"bandeira em {f.at} perto da água");

            // Nada mais dentro do anel (a luta começa ao entrar: nada para pegar lá dentro).
            foreach (var p in pieces)
                if (p.type != "arena" && Planar(p.at - center) < radius + 0.5f) problems.Add($"{p.type} dentro do anel em {p.at}");

            // Arena, bandeira e coração alcançáveis sem pisar na água; o passo da missão vem antes da nave.
            var reach = ReachabilityTests.ReachableAtEnd(def, false);
            if (!reach.Any(p => p.type == "arena")) problems.Add("arena fora de alcance");
            if (!reach.Any(p => p.type == "checkpoint" && Planar(p.at - gate) <= NearGateM)) problems.Add("bandeira do portão fora de alcance");
            var ids = def.missions.Select(m => m.id).ToList();
            if (ids.IndexOf("chefe") < 0 || ids.IndexOf("chefe") > ids.IndexOf("nave")) problems.Add("missão chefe antes da nave");
            Assert.IsEmpty(problems, entry + ":\n" + string.Join("\n", problems));
        }

        private static float Planar(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
