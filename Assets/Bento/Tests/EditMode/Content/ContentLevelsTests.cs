using System;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Valida todo nível de toda historinha em Resources/Stories (mapas, legenda, missões e alcance).</summary>
    public class ContentLevelsTests
    {
        private static readonly string[] KnownTypes = new[]
        {
            "collectible", "nut", "gear", "heart", "spring", "checkpoint", "zone", "hazard", "block", "rocket",
            "owall", "olight", "odoor", "oswitch", "oprop", "opool", "oentrance", "oexit", "mood",
            "prop", "creature", "pen", "powerup", "ability", "chest", "workshop",
            "platform", "plate", "bridge", "campfire", "hider", "hooded", "saucer",
            "deck", "house", "tunnel", "ladder", "zipline", "ropebridge", "stumps", "swing",
            "crate", "cracked", "heavy", "chaser", "patrol", "thief", "secret", "sanctuary", "mirror", "racer",
            "quicksand", "cactus", "sandwind", "lava", "geyser", "crumble", "ice", "icicle", "snowball",
            "mud", "lilypad", "vinewall", "cloudbounce", "updraft", "drift",
            "lowgravity", "jetpack", "fuelpad", "sticky", "bouncy", "crystal", "firestone", "candy",
            // Elementos do cartão 60.
            "boulder", "droptiles", "gapbridge", "flameline", "torch", "brazier", "standtorch", "lamppost", "bonfire", "gust", "sidewind", "whirlwind",
            "headwind", "tailwind", "lever", "gate", "crank", "button", "pushcrate", "gong", "cannon", "waterwheel",
            "windmill", "lantern",
            // Construções do cartão 63.
            "castle", "castletower", "castlewall", "castlegate", "drawbridge", "castlelever", "lift", "secretdoor", "bookcase",
            "balcony", "castleroof", "courtyard", "hall", "dungeon", "lighthouse", "mill", "pyramid", "ship", "treevillage",
            "mine", "factory", "cave", "cavepart", "mood",
            // Vilões do cartão 61.
            "hopper", "charger", "spitter", "monkey", "bomber", "crab", "mole", "ghost", "twins", "roller", "snowman", "boss",
            "giant", "bigroller", "tower", "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird", "arena",
            // Vilões da leva 2 (cartão 66).
            "diver", "geese", "owl", "bat", "bee", "dragonfly", "gull", "vulture", "balloonist", "flyfish",
            "magma", "penguin", "sandshark", "stormcloud", "spider", "puffer",
            "knight", "mimic", "whistler", "medic", "beaver", "sumo", "popper", "tossers", "stack", "blower",
            "centipede", "octopus", "golem", "cloudwhale",
            "boss_eagle", "boss_magma", "boss_yeti", "boss_worm", "boss_glow", "boss_storm", "boss_duo", "boss_robot", "boss_slime",
            // Vilão do cartão 71.
            "pickpocket",
            // Itens do cartão 62.
            "itempickup", "ridesaucer"
        }.Concat(Bento.Mechanics.ChallengeMechanics.Names).Concat(ChallengeKinds.All).ToArray(); // desafios dos cartões 67 e 123

        private static readonly string[] GoalWords =
            new[] { "collect", "deliver", "bubble", "zone", "signal", "ability", "checkpoint" }.Concat(ChallengeKinds.All).ToArray();

        // Alcance da mola, em células: ela precisa estar perto da borda que sobe demais.
        private const int SpringReachCells = 2;
        // Diferença de degraus que o pulo simples vence (acima disso só mola ou pulo duplo).
        private const int SingleJumpSteps = 1;
        private const int DoubleJumpSteps = 2;

        private static List<LevelDef> AllLevels()
        {
            var list = new List<LevelDef>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Stories"))
            {
                if (!asset.text.Contains("\"height\"")) continue;
                var def = LevelDef.FromJson(asset.text);
                if (string.IsNullOrEmpty(def.id)) def.id = asset.name;
                // Maquete das fotos de estilo: não é jogada (o parquinho não tem história), então não segue as regras de travessia.
                if (def.id.StartsWith("amostra-visual")) continue;
                list.Add(def);
            }
            return list;
        }

        private static void Run(Action<LevelDef, List<string>> rule)
        {
            var levels = AllLevels();
            Assert.IsNotEmpty(levels, "nenhum nível encontrado em Resources/Stories");
            var errors = new List<string>();
            foreach (var def in levels) rule(def, errors);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private static LegendDef Legend(LevelDef def, char key) =>
            def.legend.FirstOrDefault(l => !string.IsNullOrEmpty(l.key) && l.key[0] == key);

        [Test]
        public void ExisteAoMenosUmNivelDaFloresta()
        {
            Assert.IsTrue(AllLevels().Any(l => l.id == "floresta-1"));
        }

        [Test]
        public void MapasTemMesmoTamanhoERetangulares()
        {
            Run((def, errors) =>
            {
                if (def.height.Length == 0) errors.Add($"{def.id}: height vazio");
                if (def.height.Length != def.things.Length)
                    errors.Add($"{def.id}: height tem {def.height.Length} linhas e things {def.things.Length}");
                var width = def.height.Length > 0 ? def.height[0].Length : 0;
                for (var r = 0; r < def.height.Length; r++)
                    if (def.height[r].Length != width) errors.Add($"{def.id}: height linha {r} tem {def.height[r].Length}, esperado {width}");
                for (var r = 0; r < def.things.Length; r++)
                    if (def.things[r].Length != width) errors.Add($"{def.id}: things linha {r} tem {def.things[r].Length}, esperado {width}");
            });
        }

        [Test]
        public void UmSoPontoDePartidaEmCimaDoChao()
        {
            Run((def, errors) =>
            {
                var starts = new List<(int r, int c)>();
                for (var r = 0; r < def.things.Length; r++)
                    for (var c = 0; c < def.things[r].Length; c++)
                        if (def.things[r][c] == 'S') starts.Add((r, c));
                if (starts.Count != 1) { errors.Add($"{def.id}: {starts.Count} letras S, esperado 1"); return; }
                if (def.HeightAt(starts[0].r, starts[0].c) < 0) errors.Add($"{def.id}: S sem chão em {starts[0]}");
            });
        }

        [Test]
        public void TodaLetraTemLegenda()
        {
            Run((def, errors) =>
            {
                for (var r = 0; r < def.things.Length; r++)
                    foreach (var ch in def.things[r])
                        if (ch != '.' && ch != 'S' && Legend(def, ch) == null)
                            errors.Add($"{def.id}: letra '{ch}' (linha {r}) sem legenda");
            });
        }

        [Test]
        public void NadaFicaSobreBuraco()
        {
            Run((def, errors) =>
            {
                for (var r = 0; r < def.things.Length; r++)
                    for (var c = 0; c < def.things[r].Length; c++)
                        if (def.things[r][c] != '.' && def.HeightAt(r, c) < 0)
                            errors.Add($"{def.id}: '{def.things[r][c]}' sobre buraco em linha {r}, coluna {c}");
            });
        }

        [Test]
        public void TiposSaoMecanicasConhecidas()
        {
            Run((def, errors) =>
            {
                foreach (var l in def.legend)
                    if (!KnownTypes.Contains(l.type)) errors.Add($"{def.id}: legenda '{l.key}' usa tipo desconhecido '{l.type}'");
                foreach (var e in def.entities)
                    if (!KnownTypes.Contains(e.type)) errors.Add($"{def.id}: entidade com tipo desconhecido '{e.type}'");
            });
        }

        [Test]
        public void MetasDeMissaoTemFormaPalavraDoisPontosAlgo()
        {
            Run((def, errors) =>
            {
                foreach (var m in def.missions)
                    foreach (var s in m.steps)
                    {
                        var parts = (s.goal ?? "").Split(':');
                        if (parts.Length != 2 || parts[1].Length == 0 || !GoalWords.Contains(parts[0]))
                            errors.Add($"{def.id}/{m.id}: meta inválida '{s.goal}'");
                    }
            });
        }

        // Quantas unidades de "kind" o nível entrega: letras da legenda e baús.
        private static int Supply(LevelDef def, string kind)
        {
            var total = 0;
            foreach (var line in def.things)
                foreach (var ch in line)
                {
                    var l = Legend(def, ch);
                    if (l == null) continue;
                    total += SupplyOf(l.type, l.args, kind);
                }
            foreach (var e in def.entities) total += SupplyOf(e.type, e.args, kind);
            return total;
        }

        private static int SupplyOf(string type, string args, string kind)
        {
            var p = new Params(args);
            switch (type)
            {
                case "nut": return kind == "nut" ? p.GetInt("amount", 1) : 0;
                case "gear": return kind == "gear" ? p.GetInt("amount", 1) : 0;
                case "collectible": return p.GetString("kind", "nut") == kind ? p.GetInt("amount", 1) : 0;
                case "chest": return p.GetString("kind", "nut") == kind ? p.GetInt("amount", 8) : 0;
                default: return 0;
            }
        }

        [Test]
        public void MissoesDeColetaTemMaterialSuficiente()
        {
            Run((def, errors) =>
            {
                foreach (var m in def.missions)
                    foreach (var s in m.steps)
                    {
                        if (s.goal != "collect:nut" && s.goal != "collect:gear") continue;
                        var kind = s.goal.Substring("collect:".Length);
                        var have = Supply(def, kind);
                        if (have < s.count) errors.Add($"{def.id}/{m.id}: pede {s.count} de {kind}, o nível tem {have}");
                    }
            });
        }

        [Test]
        public void AHistoriaTemTodasAsFasesEAsNormaisTemCincoMissoesOuMais()
        {
            CheckStory("nave-do-bipe", 47, 5, int.MaxValue);
        }

        [Test]
        public void AViagemAoEspacoTemNoveFasesCurtasDeCincoASeteMissoes()
        {
            CheckStory("espaco", 9, 5, 7);
        }

        // Quantas fases a historinha tem, quantas missões cada uma e a largura mínima do mapa.
        private static void CheckStory(string story, int levels, int minMissions, int maxMissions)
        {
            var ids = LevelLoader.Levels(story).ToArray();
            Assert.AreEqual(levels, ids.Length, story);
            foreach (var id in ids)
            {
                var def = LevelLoader.Load(story, id);
                Assert.IsNotNull(def, id);
                Assert.GreaterOrEqual(def.missions.Length, minMissions, id);
                Assert.LessOrEqual(def.missions.Length, maxMissions, id);
                Assert.GreaterOrEqual(def.Columns, 60, id);
            }
        }

        [Test]
        public void BuracoTemNoMaximoUmaCelulaDeLargura()
        {
            Run((def, errors) =>
            {
                if (def.theme == "playground") return;
                var low = ContentStories.LowGravityCells(def);
                var jet = ContentStories.HasJetpack(def);
                for (var r = 0; r < def.Rows; r++)
                    for (var c = 0; c < def.height[r].Length; c++)
                    {
                        if (def.HeightAt(r, c) >= 0) continue;
                        CheckRun(def, errors, r, c, 0, 1, low, jet);
                        CheckRun(def, errors, r, c, 1, 0, low, jet);
                    }
            });
        }

        // Trecho de buraco com chão nos dois lados e mais de 1 célula reprova. Na gravidade baixa (as duas bordas
        // dentro da zona) o limite é o do pulo lunar; numa fase com jato, o do jato (o alcance confere a ordem).
        private static void CheckRun(LevelDef def, List<string> errors, int r, int c, int dr, int dc, HashSet<(int, int)> low, bool jet)
        {
            // Só conta a partir do começo do trecho de buraco.
            if (InMap(def, r - dr, c - dc) && def.HeightAt(r - dr, c - dc) < 0) return;
            var len = 0;
            var rr = r; var cc = c;
            while (InMap(def, rr, cc) && def.HeightAt(rr, cc) < 0) { len++; rr += dr; cc += dc; }
            // Parede de cenário (altura 9) não é chão de onde se pula.
            var groundBefore = InMap(def, r - dr, c - dc) && Walkable(def, r - dr, c - dc);
            var groundAfter = InMap(def, rr, cc) && Walkable(def, rr, cc);
            var limit = 1;
            if (low.Contains((r - dr, c - dc)) && low.Contains((rr, cc))) limit = Mathf.Max(limit, ContentStories.LunarGap);
            if (jet) limit = Mathf.Max(limit, ContentStories.JetGap);
            if (len > limit && groundBefore && groundAfter)
                errors.Add($"{def.id}: buraco de {len} células em linha {r}, coluna {c} ({(dr == 0 ? "leste-oeste" : "norte-sul")})");
        }

        private static bool Walkable(LevelDef def, int r, int c) => def.HeightAt(r, c) >= 0 && def.HeightAt(r, c) != 9;

        private static bool InMap(LevelDef def, int r, int c) => r >= 0 && r < def.Rows && c >= 0 && c < def.height[r].Length;

        [Test]
        public void SubidasGrandesPedemMolaPertoOuPuloDuplo()
        {
            Run((def, errors) =>
            {
                if (def.theme == "playground") return;
                var springs = SpringCells(def);
                var low = ContentStories.LowGravityCells(def);
                var jet = ContentStories.HasJetpack(def);
                for (var r = 0; r < def.Rows; r++)
                    for (var c = 0; c < def.height[r].Length; c++)
                    {
                        if (def.HeightAt(r, c) < 0) continue;
                        CheckStep(def, errors, springs, r, c, r + 1, c, low, jet);
                        CheckStep(def, errors, springs, r, c, r, c + 1, low, jet);
                    }
            });
        }

        private static void CheckStep(LevelDef def, List<string> errors, List<(int r, int c)> springs, int r, int c, int r2, int c2,
            HashSet<(int, int)> low, bool jet)
        {
            if (!InMap(def, r2, c2) || def.HeightAt(r2, c2) < 0) return;
            // Altura 9 é parede de cenário: ninguém precisa subir nela.
            if (def.HeightAt(r, c) == 9 || def.HeightAt(r2, c2) == 9) return;
            var diff = Mathf.Abs(def.HeightAt(r, c) - def.HeightAt(r2, c2));
            if (diff <= SingleJumpSteps || diff == DoubleJumpSteps) return;
            // Pulo lunar (os dois lados na zona) e pulo com jato sobem mais.
            if (diff <= ContentStories.LunarClimb && low.Contains((r, c)) && low.Contains((r2, c2))) return;
            if (jet && diff <= ContentStories.JetClimb) return;
            var near = springs.Any(s => Cheb(s, (r, c)) <= SpringReachCells || Cheb(s, (r2, c2)) <= SpringReachCells);
            if (!near) errors.Add($"{def.id}: degrau de {diff} entre ({r},{c}) e ({r2},{c2}) sem mola por perto");
        }

        private static int Cheb((int r, int c) a, (int r, int c) b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.c - b.c));

        private static List<(int r, int c)> SpringCells(LevelDef def)
        {
            var list = new List<(int, int)>();
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                {
                    var l = Legend(def, def.things[r][c]);
                    if (l != null && (l.type == "spring" || l.type == "bouncy")) list.Add((r, c));
                }
            foreach (var e in def.entities)
            {
                if (e.type != "spring" && e.type != "bouncy") continue;
                var c = Mathf.RoundToInt(e.x / def.cell + (def.Columns - 1) * 0.5f);
                var r = Mathf.RoundToInt((def.Rows - 1) * 0.5f - e.z / def.cell);
                list.Add((r, c));
            }
            return list;
        }
    }
}
