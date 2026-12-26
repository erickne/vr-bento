using System.Linq;
using System.Text.RegularExpressions;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 56: personagens com macacão inteiro, ícones dos tesouros, cartões e mapa por historinha, tons do cenário.</summary>
    public class AcabamentoTests
    {
        private const string Espaco = "espaco";
        private static readonly string[] Treasures = { "crystal", "firestone", "candy", "jetpack" };

        // ---------------------------------------------------------------- 1. personagens

        [Test]
        public void PersonagensDoEspacoTemOMesmoCorpoDosRobosEDiferentes()
        {
            var all = StoryCatalog.Find(Espaco).Characters;
            Assert.AreEqual(3, all.Length);
            // Cartão 127: sem macacão inteiro e sem tamanho maior (os robôs do modo estrela ficavam gordos).
            Assert.IsTrue(all.All(c => !c.FullSuit && c.InGame && Mathf.Approximately(c.Scale, 1f)));
            // Laranja, rosa e verde: cores bem distantes entre si e do macacão azul clássico.
            var colors = all.Select(c => c.Main).Append(CharacterRoster.ClassicMain).ToArray();
            for (var i = 0; i < colors.Length; i++)
            for (var j = i + 1; j < colors.Length; j++)
                Assert.Greater(Distance(colors[i], colors[j]), 0.35f, $"{i} e {j} parecidos demais");
            // Ninguém de macacão quase branco (o capacete é que é claro).
            foreach (var c in all) Assert.Less(Mathf.Min(c.Main.r, c.Main.g, c.Main.b), 0.75f, c.Id);
        }

        [Test]
        public void RobosDeSempreNaoGanhamMacacaoInteiro()
        {
            Assert.IsTrue(CharacterRoster.Builtin().All(c => !c.FullSuit));
            Assert.IsTrue(CharacterRoster.For(StoryCatalog.Default).All(c => !c.FullSuit));
        }

        private static float Distance(Color a, Color b) =>
            Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));

        // ---------------------------------------------------------------- 2. ícones

        [Test]
        public void IconesDosTesourosEDoJatoExistem()
        {
            foreach (var name in Treasures)
            {
                Assert.IsTrue(Icons.Has(name), name);
                Assert.AreNotSame(Icons.Get("circle"), Icons.Get(name), name);
                Assert.AreNotSame(Icons.Get("star"), Icons.Get(name), name);
            }
        }

        [Test]
        public void MissoesDeColetaDoEspacoMostramOProprioTesouro()
        {
            var seen = 0;
            foreach (var id in StoryCatalog.Find(Espaco).Levels)
            foreach (var mission in LevelLoader.Load(Espaco, id).missions)
            foreach (var step in mission.steps)
            {
                Assert.IsTrue(Icons.Has(step.icon), $"{id}: ícone '{step.icon}'");
                if (!step.goal.StartsWith("collect:")) continue;
                Assert.AreEqual(step.goal.Substring("collect:".Length), step.icon, $"{id}: {step.goal}");
                seen++;
            }
            Assert.GreaterOrEqual(seen, 18);
        }

        // ---------------------------------------------------------------- 3. cartões de história

        [Test]
        public void NaveDoBipeContaAQuedaEOConserto()
        {
            var info = StoryCatalog.Find(StoryCatalog.Default);
            CollectionAssert.AreEqual(new[] { StoryFrames.Crash }, info.Intro);
            CollectionAssert.AreEqual(new[] { StoryFrames.Repair }, info.Ending);
        }

        [Test]
        public void EspacoDecolaEViajaEntrePlanetas()
        {
            var info = StoryCatalog.Find(Espaco);
            CollectionAssert.AreEqual(new[] { StoryFrames.Liftoff, StoryFrames.Cruise }, info.Intro);
            CollectionAssert.AreEqual(new[] { StoryFrames.Cruise, StoryFrames.Party }, info.Ending);
            foreach (var f in info.Intro.Concat(info.Ending)) Assert.Greater(StoryFrames.Seconds(f), 0f, f);
        }

        [Test]
        public void QuadroQueNaoExisteEIgnoradoComAviso()
        {
            LogAssert.Expect(LogType.Warning, new Regex("explosao"));
            LogAssert.Expect(LogType.Warning, new Regex("sumico"));
            var info = StoryCatalog.Parse(@"{""id"":""x"",""intro"":[""explosao"",""cruise""],""ending"":[""sumico""]}");
            CollectionAssert.AreEqual(new[] { StoryFrames.Cruise }, info.Intro);
            CollectionAssert.AreEqual(StoryFrames.DefaultEnding, info.Ending);
        }

        // ---------------------------------------------------------------- 4. mapa

        [Test]
        public void FasesPorTelaDoMapaVemDoStoryJson()
        {
            Assert.AreEqual(StoryInfo.DefaultLevelsPerPage, StoryCatalog.Find(StoryCatalog.Default).LevelsPerPage);
            Assert.AreEqual(5, StoryInfo.DefaultLevelsPerPage);
            Assert.AreEqual(3, StoryCatalog.Find(Espaco).LevelsPerPage);
            Assert.AreEqual(5, StoryCatalog.Parse(@"{""id"":""x""}").LevelsPerPage);
            Assert.AreEqual(StoryInfo.MaxLevelsPerPage, StoryCatalog.Parse(@"{""id"":""x"",""levelsPerPage"":40}").LevelsPerPage);
        }

        // ---------------------------------------------------------------- 5. tons do cenário

        [Test]
        public void ThemesJsonAceitaTomDePedraEArvore()
        {
            var defs = ThemeRegistry.Parse(@"{""themes"":[{""id"":""acabamento-x"",""from"":""forest"",
                ""rockTint"":""#FF000080"",""treeTint"":""#00FF00""}]}", "teste");
            var set = defs[0].Scenery;
            Assert.AreEqual(new Color(1f, 0f, 0f, 128f / 255f), set.RockTint.Value);
            Assert.AreEqual(Color.green, set.TreeTint.Value);
            Assert.AreEqual(ScenerySet.For("forest").SmallTint, set.SmallTint);
        }

        [Test]
        public void SemTomFicaODoTemaDePartida()
        {
            var defs = ThemeRegistry.Parse(@"{""themes"":[{""id"":""acabamento-y"",""from"":""desert""}]}", "teste");
            Assert.AreEqual(ScenerySet.For("desert").RockTint, defs[0].Scenery.RockTint);
        }

        [Test]
        public void LuaEMarteTemTomProprio()
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#A8442AC0", out var marsRock));
            Assert.AreEqual(marsRock, ThemeRegistry.Get("mars").Scenery.RockTint.Value);
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#B4B7C2C0", out var moonTree));
            Assert.AreEqual(moonTree, ThemeRegistry.Get("moon").Scenery.TreeTint.Value);
        }
    }
}
