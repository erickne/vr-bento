using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 56 jogando: macacão inteiro no boneco, cartões de história por historinha e mapa de 3 fases no espaço.</summary>
    public class AcabamentoPlayTests
    {
        private sealed class Recorder : IAudio
        {
            public readonly List<string> Cues = new List<string>();
            public void Play(string cue, Vector3? at = null, float volume = 1f) => Cues.Add(cue);
        }

        // Tronco e quatro membros: as peças do macacão clássico.
        private const int ClassicSuitParts = 5;

        [UnityTest]
        public IEnumerator MacacaoInteiroPintaTudoNaCorDoPersonagem()
        {
            var body = new GameObject("AcabamentoBody");
            try
            {
                var avatar = PlayerAvatar.Create(body.transform);
                Assert.IsFalse(avatar.FullSuit);
                Assert.AreEqual(ClassicSuitParts, avatar.SuitParts.Count);

                // Cartão 127: os personagens do espaço não pedem mais o macacão inteiro; o boneco ainda sabe montá-lo.
                var astronaut = StoryCatalog.Find("espaco").Characters[0];
                astronaut = new CharacterDef { Id = astronaut.Id, Main = astronaut.Main, Accent = astronaut.Accent, Head = astronaut.Head, FullSuit = true };
                avatar.SetCharacter(astronaut);
                yield return null;
                Assert.IsTrue(avatar.FullSuit);
                Assert.Greater(avatar.SuitParts.Count, ClassicSuitParts);
                foreach (var r in avatar.SuitParts) Assert.AreEqual(astronaut.Main, r.sharedMaterial.color, r.name);

                // A roupa do guarda-roupa troca a cor do macacão inteiro, peças novas incluídas.
                avatar.SetBodyColors(Color.magenta, Color.cyan);
                foreach (var r in avatar.SuitParts) Assert.AreEqual(Color.magenta, r.sharedMaterial.color, r.name);

                // Voltar ao clássico tira as peças a mais.
                avatar.SetCharacter(null);
                yield return null;
                Assert.IsFalse(avatar.FullSuit);
                Assert.AreEqual(ClassicSuitParts, avatar.SuitParts.Count);
                Assert.AreEqual(0, avatar.GetComponentsInChildren<Renderer>(false).Count(r => r.name == "Overall"));
            }
            finally { Object.Destroy(body); }
        }

        [UnityTest]
        public IEnumerator RoboDeSempreContinuaComOMesmoDesenho()
        {
            var body = new GameObject("AcabamentoRobot");
            try
            {
                var plain = PlayerAvatar.Create(body.transform);
                var robot = PlayerAvatar.Create(body.transform);
                robot.SetCharacter(CharacterRoster.Builtin()[0]);
                yield return null;
                Assert.IsFalse(robot.FullSuit);
                Assert.AreEqual(plain.GetComponentsInChildren<Renderer>().Length, robot.GetComponentsInChildren<Renderer>().Length);
            }
            finally { Object.Destroy(body); }
        }

        [UnityTest]
        public IEnumerator AberturaDoEspacoDecolaEDepoisViaja()
        {
            var root = new GameObject("AcabamentoCard");
            var audio = new Recorder();
            try
            {
                var card = StoryCard.Create(root.transform, audio);
                var done = 0;
                card.PlayIntro(StoryCatalog.Find("espaco").Intro, () => done++);
                Assert.AreEqual("intro", card.Scene);
                Assert.AreEqual(StoryFrames.Liftoff, card.Frame);
                yield return null;
                card.Advance(StoryFrames.Seconds(StoryFrames.Liftoff) + 0.5f);
                Assert.AreEqual(StoryFrames.Cruise, card.Frame);
                CollectionAssert.Contains(audio.Cues, Cue.Spring);
                // Na viagem não tem chão: é só céu e planetas.
                Assert.IsFalse(root.GetComponentsInChildren<Transform>(false).Any(t => t.name == "Ground"));
                card.Advance(99f);
                yield return null;
                Assert.AreEqual(1, done);
                Assert.IsFalse(card.Playing);
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator FinalDoEspacoTerminaEmFesta()
        {
            var root = new GameObject("AcabamentoEnding");
            var audio = new Recorder();
            try
            {
                var card = StoryCard.Create(root.transform, audio);
                var done = 0;
                card.PlayEnding(StoryCatalog.Find("espaco").Ending, () => done++);
                yield return null;
                card.Advance(StoryFrames.Seconds(StoryFrames.Cruise) + 1f);
                Assert.AreEqual(StoryFrames.Party, card.Frame);
                Assert.IsTrue(root.GetComponentsInChildren<Transform>(false).Any(t => t.name == "Bipe"), "o Bipe comemora");
                Assert.IsTrue(root.GetComponentsInChildren<Transform>(false).Any(t => t.name.StartsWith("Confetti")), "chove confete");
                card.Advance(99f);
                Assert.AreEqual(1, done);
                CollectionAssert.Contains(audio.Cues, Cue.LevelDone);
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator SemListaContinuaAQuedaDaNave()
        {
            var root = new GameObject("AcabamentoDefault");
            try
            {
                var card = StoryCard.Create(root.transform);
                card.PlayIntro(null, () => { });
                CollectionAssert.AreEqual(new[] { StoryFrames.Crash }, card.Frames);
                yield return null;
                card.PlayEnding(() => { });
                CollectionAssert.AreEqual(new[] { StoryFrames.Repair }, card.Frames);
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator MapaDoEspacoMostraTresFasesPorTela()
        {
            yield return MapNodes("espaco", 3);
        }

        [UnityTest]
        public IEnumerator MapaDaNaveContinuaComCincoFasesPorTela()
        {
            yield return MapNodes(StoryCatalog.Default, 5);
        }

        private static IEnumerator MapNodes(string story, int expected)
        {
            var app = GameApp.Create(new MemorySaveStore(), story);
            yield return null;
            try
            {
                app.Play(0, ViewMode.Screen);
                yield return null;
                Assert.AreEqual(expected, app.LevelsPerPage);
                Assert.IsTrue(app.Map.Visible);
                Assert.IsNotNull(app.Map.NodeButton(expected - 1));
                Assert.IsNull(app.Map.NodeButton(expected));
            }
            finally { Object.Destroy(app.gameObject); }
            yield return null;
        }
    }
}
