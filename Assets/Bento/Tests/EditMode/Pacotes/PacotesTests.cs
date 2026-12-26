using System.Linq;
using System.Text.RegularExpressions;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Temas, historinhas, mecânicas e progresso por registro (cartão 54), sem Unity rodando.</summary>
    public class PacotesTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void OsDozeTemasDoJogoEstaoRegistrados()
        {
            foreach (var id in new[] { "forest", "cave", "night", "lake", "mountain", "dusk", "desert", "volcano", "ice", "swamp", "clouds", "playground" })
            {
                Assert.IsTrue(ThemeRegistry.TryGet(id, out _), id);
                Assert.IsTrue(ThemeRegistry.IsBuiltin(id), id);
            }
        }

        [Test]
        public void TemaDesconhecidoViraOParquinhoComoAntes()
        {
            Assert.AreEqual("playground", ThemeRegistry.Get("xyz").Id);
            Assert.AreEqual("playground", ThemeRegistry.Get(null).Id);
            Assert.AreEqual("forest", ThemeRegistry.Get(" FOREST ").Id);
            Assert.AreEqual("forest", Ambience.Normalize("xyz"));
            Assert.IsEmpty(ThemeRegistry.Get("xyz").Particles);
        }

        [Test]
        public void ValoresDosTemasDoJogoNaoMudaram()
        {
            Assert.AreEqual(26f, LevelTheme.For("cave").FogStart);
            Assert.AreEqual(LevelBuilder.CaveWater, ThemeRegistry.Get("cave").Water);
            Assert.AreEqual(1f, ThemeRegistry.Get("volcano").Ground.Veins);
            Assert.IsTrue(ThemeRegistry.Get("desert").Border.Mesa);
            CollectionAssert.AreEqual(new[] { "sparks", "ash" }, ThemeRegistry.Get("volcano").Particles);
            Assert.AreEqual(ScenerySet.For("forest").Trees, ScenerySet.For("forest").Trees);
            Assert.AreEqual("tree_oak", ScenerySet.For("night").Trees[0]);
            // Os biomas continuam donos da água deles, e só eles entre os temas do jogo.
            foreach (var biome in LevelTheme.Biomes)
                Assert.AreEqual(LevelTheme.For(biome).Water, LevelTheme.ByWater(LevelTheme.For(biome).Water).Water, biome);
            Assert.IsNull(LevelTheme.ByWater(LevelTheme.For("forest").Water));
        }

        [Test]
        public void ForDevolveCopiaQueNaoEstragaORegistro()
        {
            var t = LevelTheme.For("forest");
            t.Top = Color.black;
            Assert.AreNotEqual(Color.black, LevelTheme.For("forest").Top);
            var s = ScenerySet.For("forest");
            s.Trees[0] = "x";
            Assert.AreNotEqual("x", ScenerySet.For("forest").Trees[0]);
        }

        [Test]
        public void ThemesJsonPartirDeUmTemaETrocaSoOQueDiz()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nao_existe"));
            LogAssert.Expect(LogType.Warning, new Regex("fumaca"));
            var defs = ThemeRegistry.Parse(@"{""themes"":[{""id"":""pacotes-x"",""from"":""volcano"",""top"":""#FF0000"",
                ""fogStart"":12,""trees"":[""rock_tallA"",""nao_existe""],""particles"":[""ash"",""fumaca""],""ambience"":""cave""}]}", "teste");
            Assert.AreEqual(1, defs.Length);
            var d = defs[0];
            Assert.AreEqual("pacotes-x", d.Id);
            Assert.AreEqual(Color.red, d.Look.Top);
            Assert.AreEqual(12f, d.Look.FogStart);
            Assert.AreEqual(LevelTheme.For("volcano").FogEnd, d.Look.FogEnd);
            Assert.AreEqual(LevelTheme.For("volcano").Side, d.Look.Side);
            CollectionAssert.AreEqual(new[] { "rock_tallA" }, d.Scenery.Trees);
            CollectionAssert.AreEqual(ScenerySet.For("volcano").Rocks, d.Scenery.Rocks);
            CollectionAssert.AreEqual(new[] { "ash" }, d.Particles);
            Assert.AreEqual("cave", d.Ambience);
            Assert.AreEqual(1f, d.Ground.Veins);
            Assert.IsTrue(d.OwnsWater);
        }

        [Test]
        public void ThemesJsonNaoTrocaUmTemaDoJogo()
        {
            LogAssert.Expect(LogType.Warning, new Regex("forest"));
            Assert.IsEmpty(ThemeRegistry.Parse(@"{""themes"":[{""id"":""forest"",""top"":""#000000""}]}", "teste"));
        }

        [Test]
        public void TemaDoPacoteDeTesteFoiRegistrado()
        {
            Assert.IsTrue(ThemeRegistry.TryGet("teste-lua", out var def));
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#D9D9E6", out var top));
            Assert.AreEqual(top, def.Look.Top);
            Assert.AreEqual(top, LevelTheme.For("teste-lua").Top);
        }

        [Test]
        public void OCatalogoListaANaveEEscondeParquinhoETeste()
        {
            var listed = StoryCatalog.Listed().Select(s => s.Id).ToArray();
            CollectionAssert.AreEqual(new[] { StoryCatalog.Default, "espaco" }, listed);
            var nave = StoryCatalog.Find("nave-do-bipe");
            Assert.AreEqual("ship", nave.Icon);
            Assert.AreEqual(47, nave.Levels.Length);
            Assert.IsNull(StoryCatalog.Find("playground"));
            var withTests = StoryCatalog.Listed(true).Select(s => s.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "nave-do-bipe", "espaco", "pacote-teste" }, withTests);
        }

        [Test]
        public void StoryJsonLePersonagens()
        {
            var info = StoryCatalog.Parse(@"{""id"":""x"",""listed"":true,""color"":""#00FF00"",
                ""characters"":[{""id"":""a"",""body"":""#FF0000"",""head"":""tall"",""scale"":0.8}]}");
            Assert.AreEqual(Color.green, info.Color);
            Assert.AreEqual(1, info.Characters.Length);
            Assert.AreEqual(Color.red, info.Characters[0].Main);
            Assert.AreEqual(HeadShape.Tall, info.Characters[0].Head);
            Assert.AreEqual(1f, info.Characters[0].Scale, "cartão 127: todo robô tem o tamanho do robô das fases");
            Assert.IsTrue(info.Characters[0].InGame);
        }

        [Test]
        public void OsRobosDeSempreSaoAsCoresDosPerfisESoNaAbertura()
        {
            var all = CharacterRoster.For(StoryCatalog.Default);
            Assert.AreEqual(3, all.Length);
            Assert.AreEqual(new Color(1f, 0.6f, 0.2f), all[0].Main);
            Assert.IsNull(CharacterRoster.InGame(StoryCatalog.Default, 1));
            Assert.AreEqual("lunar", CharacterRoster.InGame("pacote-teste", 2).Id);
        }

        [Test]
        public void ReflexaoRegistraOsMesmosNomesQueOsOnzeNaMao()
        {
            var manual = new MechanicRegistry();
            BasicMechanics.Register(manual);
            CaptureMechanics.Register(manual);
            ItemMechanics.Register(manual);
            NightMechanics.Register(manual);
            StructureMechanics.Register(manual);
            AdventureMechanics.Register(manual);
            VillainMechanics.Register(manual);
            MoveMechanics.Register(manual);
            HubMechanics.Register(manual);
            RivalMechanics.Register(manual);
            BiomeMechanics.Register(manual);
            SpaceMechanics.Register(manual); // cartão 55: o pacote do espaço também é achado sozinho
            CastleMechanics.Register(manual); // cartão 63: castelos, prédios grandes, cavernas e zonas de clima
            ChallengeMechanics.Register(manual); // cartão 67: desafios de travessia

            var found = new MechanicRegistry();
            Assert.AreEqual(14, MechanicPacks.RegisterAll(found, typeof(BasicMechanics).Assembly));
            CollectionAssert.AreEquivalent(manual.Names.ToArray(), found.Names.ToArray());
        }

        [Test]
        public void TrocarDeHistorinhaNaoApagaAOutra()
        {
            var store = new MemorySaveStore();
            var nave = new SaveData { story = "nave-do-bipe", completedLevels = new[] { "floresta-1" } };
            store.Save(0, nave);
            Difficulty.Save(store, 0, DifficultyLevel.Hard);

            StoryProgress.Switch(store, 0, "espaco");
            var profile = store.Load(0);
            Assert.AreEqual("espaco", profile.story);
            Assert.IsEmpty(profile.completedLevels);
            Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));

            // Joga um pouco no espaço: o save da partida não carrega a lista, o Merge mantém.
            store.Save(0, StoryProgress.Merge(store.Load(0), new SaveData { story = "espaco", completedLevels = new[] { "lua-1" } }));
            CollectionAssert.AreEqual(new[] { "floresta-1" }, StoryProgress.ForStory(store.Load(0), "nave-do-bipe").completedLevels);

            StoryProgress.Switch(store, 0, "nave-do-bipe");
            profile = store.Load(0);
            Assert.AreEqual("nave-do-bipe", profile.story);
            CollectionAssert.AreEqual(new[] { "floresta-1" }, profile.completedLevels);
            CollectionAssert.AreEqual(new[] { "lua-1" }, StoryProgress.ForStory(profile, "espaco").completedLevels);
            Assert.AreEqual(1, profile.stories.Length);
        }

        [Test]
        public void PerfilSemHistorinhaNaoMudaDeJeito()
        {
            var store = new MemorySaveStore();
            StoryProgress.Switch(store, 1, "espaco");
            Assert.IsFalse(store.Exists(1), "trocar de historinha não cria perfil");
            Assert.IsNull(StoryProgress.ForStory(new SaveData(), "nave-do-bipe"));
        }

        [Test]
        public void GravidadeBaixaFazOPuloIrMaisAlto()
        {
            Assert.Greater(PeakHeight(0.3f, 0f), PeakHeight(1f, 0f) * 2f);
        }

        [Test]
        public void JatoSeguradoSobeAteOTeto()
        {
            var settings = new MotorSettings();
            var model = new MotorModel(settings, new PlayerAbilities()) { Thrust = 40f };
            var held = new MotorCommand { JumpHeld = true };
            for (var i = 0; i < 60; i++) model.Step(held, false, Dt);
            Assert.AreEqual(settings.ThrustMaxRiseSpeed, model.Velocity.y, 0.01f);
            // Soltou o botão: o jato para e a gravidade volta a puxar.
            for (var i = 0; i < 30; i++) model.Step(default, false, Dt);
            Assert.Less(model.Velocity.y, 0f);
        }

        [Test]
        public void JatoNaoEmpurraNoChao()
        {
            var model = new MotorModel(new MotorSettings(), new PlayerAbilities()) { Thrust = 40f };
            var held = new MotorCommand { JumpHeld = true };
            for (var i = 0; i < 10; i++) model.Step(held, true, Dt);
            Assert.LessOrEqual(model.Velocity.y, 0f);
        }

        // Altura máxima de um pulo segurado, integrando a velocidade do modelo.
        private static float PeakHeight(float gravity, float thrust)
        {
            var model = new MotorModel(new MotorSettings(), new PlayerAbilities()) { GravityScale = gravity, Thrust = thrust };
            for (var i = 0; i < 5; i++) model.Step(default, true, Dt);
            var y = 0f;
            var peak = 0f;
            var v = model.Step(new MotorCommand { JumpPressed = true, JumpHeld = true }, true, Dt);
            for (var i = 0; i < 600; i++)
            {
                y += v.y * Dt;
                peak = Mathf.Max(peak, y);
                if (y < 0f) break;
                model.GravityScale = gravity;
                v = model.Step(new MotorCommand { JumpHeld = true }, false, Dt);
            }
            return peak;
        }
    }
}
