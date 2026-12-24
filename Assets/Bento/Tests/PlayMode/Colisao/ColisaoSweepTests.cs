using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Varredura permanente de colisão (cartão 73): cada peça com volume sólido, com os argumentos padrão e com todas as
    /// variações usadas nas fases, é montada sozinha e conferida. Peça nova (ou variação nova numa fase) entra sozinha.
    /// </summary>
    public class ColisaoSweepTests
    {
        /// <summary>Peças com volume sólido: construções, pontes, plataformas, desafios e elementos. Vilões ficam de fora.</summary>
        public static readonly string[] Solid =
        {
            // Construções (Castle) e casas (Structures).
            "castle", "castletower", "castlewall", "castlegate", "drawbridge", "castlelever", "lift", "secretdoor", "bookcase",
            "balcony", "castleroof", "courtyard", "hall", "dungeon", "lighthouse", "mill", "pyramid", "ship", "treevillage",
            "mine", "factory", "cave", "cavepart", "house", "deck", "tunnel",
            // Básicas, aventura e biomas que têm piso ou parede.
            "block", "platform", "bridge", "ropebridge", "stumps", "crumble", "drift", "vinewall", "lilypad", "cloudbounce",
            // Desafios.
            "swaybridge", "plankrun", "spinbridge", "buttonbridge", "icebridge", "crankbridge", "rainbow", "logroll", "pillars",
            "blinkpads", "spinpads", "liftpads", "conveyor", "trampolines", "pendulums", "hammers", "sawrun", "songblocks",
            "autostairs", "lavahop", "hotfloor", "chasm", "narrowpath", "ghostbridge", "chainlift", "cablecar", "airship",
            "floatrocks", "windferry",
            // Elementos (cartão 60) com corpo.
            "droptiles", "gapbridge", "gate", "pushcrate", "cannon", "waterwheel", "windmill", "lantern", "lever", "crank",
            "button", "gong", "brazier", "torch", "standtorch", "lamppost", "bonfire",
        };

        /// <summary>
        /// Construções: tudo o que se vê nelas é parede, piso, degrau ou telhado, então tudo tem que ter colisor.
        /// Nos desafios e elementos há partes atravessáveis por desenho (serra, martelo, pá girando, chama, vela de barco
        /// que encosta e devolve): neles a varredura confere só colisor fino, e o corpo de verdade confere o resto.
        /// </summary>
        public static readonly string[] Built =
        {
            "castle", "castletower", "castlewall", "castlegate", "drawbridge", "secretdoor", "bookcase", "balcony",
            "castleroof", "courtyard", "hall", "dungeon", "lighthouse", "mill", "pyramid", "ship", "treevillage", "mine",
            "factory", "cave", "cavepart", "house", "deck", "tunnel", "block", "platform", "bridge", "ropebridge", "stumps",
            "gate",
        };

        /// <summary>Casos (nome, argumentos): o padrão de cada peça e cada variação que aparece em alguma fase.</summary>
        public static IEnumerable<TestCaseData> Cases() => CasesNamed("Colisao_", Solid);

        /// <summary>Os mesmos casos, só das peças de types, com outro começo de nome (para outra bateria de testes).</summary>
        public static IEnumerable<TestCaseData> CasesNamed(string prefix, string[] types)
        {
            var seen = new HashSet<string>();
            var list = new List<(string, string)>();
            void Add(string type, string args)
            {
                args ??= "";
                if (System.Array.IndexOf(types, type) < 0 || !seen.Add(type + "|" + args)) return;
                list.Add((type, args));
            }
            foreach (var name in types) Add(name, "");
            foreach (var story in StoryCatalog.All)
                foreach (var levelId in story.Levels)
                {
                    var level = LevelLoader.Load(story.Id, levelId);
                    if (level == null) continue;
                    foreach (var e in level.entities) Add(e.type, e.args);
                    foreach (var l in level.legend) Add(l.type, l.args);
                }
            list.Sort((a, b) => string.CompareOrdinal(a.Item1 + "|" + a.Item2, b.Item1 + "|" + b.Item2));
            foreach (var (type, args) in list)
                yield return new TestCaseData(type, args).Returns(null).SetName($"{prefix}{type}({(args.Length == 0 ? "padrao" : args)})");
        }

        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private GameObject _floor;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            MechanicPacks.RegisterAll(_game.Mechanics, typeof(BasicMechanics).Assembly);
            _floor = TestKit.Floor(200f);
            _fake.Teleport(new Vector3(500f, 0f, 500f), 0f);   // longe: nada abre, cai ou reage à criança
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            Object.Destroy(_floor);
        }

        // O que é de enfeite por desenho e pode ser atravessado (fica escrito o porquê).
        private static bool Exempt(Renderer r)
        {
            // Modelo pronto (barril, lanterna) com cápsula própria: a cápsula é o colisor de propósito, mais redonda que o desenho.
            if (r.GetComponentInParent<CapsuleCollider>() != null) return true;
            // Carrinho da mina: anda com a criança dentro, e o próprio Mine a leva; as laterais baixas (0,08 m) ficam
            // só desenhadas para não empurrar quem viaja. Pendência anotada no relatório do cartão 73.
            if (r.transform.parent != null && r.transform.parent.name == "Cart") return true;
            for (var t = r.transform; t != null; t = t.parent)
            {
                var m = t.GetComponent<MechanicBehaviour>();
                if (m == null) continue;
                // Coletáveis e itens que uma peça põe em cima: pegar é passar por eles.
                if (m is Collectible) return true;
                break;
            }
            return false;
        }

        [UnityTest, TestCaseSource(nameof(Cases))]
        public IEnumerator Sweep(string type, string args)
        {
            var go = _game.Mechanics.Spawn(type, TestKit.At(_game, Vector3.zero, args));
            Assert.IsNotNull(go, "a peça não nasceu");
            yield return null;
            yield return null;
            var holes = System.Array.IndexOf(Built, type) >= 0 ? ColisaoProbe.Uncovered(go.transform, Exempt) : new List<ColisaoProbe.Hole>();
            var thin = ColisaoProbe.Thin(go.transform);
            var problems = "";
            if (holes.Count > 0) problems += "\nmalha sem colisor:" + ColisaoProbe.Report(holes);
            if (thin.Count > 0) problems += "\ncolisor fino demais:" + ColisaoProbe.Report(thin);
            Assert.IsEmpty(problems, $"{type}({args}):{problems}");
        }
    }
}
