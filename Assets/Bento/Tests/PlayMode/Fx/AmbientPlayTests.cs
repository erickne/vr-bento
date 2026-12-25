using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes das partículas: ambiente por tema, poeira, estrelinhas e faíscas da fogueira.</summary>
    public class AmbientPlayTests
    {
        private static readonly string[] Themes = { "forest", "cave", "lake", "mountain", "night" };

        [UnityTest]
        public IEnumerator CadaTemaTemParticulasENuncaPassaDeCentoEVinte()
        {
            var game = TestKit.Game(out var player, out _);
            var ambient = Ambient.Create(game, game.LevelRoot);
            foreach (var theme in Themes)
            {
                ambient.SetTheme(theme);
                Assert.LessOrEqual(ambient.Capacity, Ambient.MaxParticles, theme);
                yield return new WaitForSeconds(1f);
                Assert.Greater(ambient.Alive, 0, theme + " sem partículas");
                Assert.LessOrEqual(ambient.Alive, Ambient.MaxParticles, theme);
            }
            ambient.SetTheme("playground");
            yield return null;
            Assert.AreEqual(0, ambient.Capacity);
            Object.Destroy(ambient.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ambient_CamadasNovasCabemNoTeto()
        {
            // Chuva, ondinhas, pássaros e sombra de nuvem também respeitam o teto de 120.
            var game = TestKit.Game(out var player, out _);
            var ambient = Ambient.Create(game, game.LevelRoot);
            foreach (var theme in new[] { "swamp", "desert", "ice", "volcano", "clouds" })
            {
                ambient.SetTheme(theme);
                Assert.LessOrEqual(ambient.Capacity, Ambient.MaxParticles, theme);
                yield return new WaitForSeconds(0.4f);
                Assert.Greater(ambient.Alive, 0, theme + " sem partículas");
            }
            CollectionAssert.IsSubsetOf(new[] { "rain", "splashes", "ripples", "birds", "cloudshadows", "cave-fireflies", "dust-motes" }, new System.Collections.Generic.List<string>(Ambient.Layers));
            Object.Destroy(ambient.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PoeiraSoltaPartículasEDepoisSome()
        {
            var dust = Dust.Land(null, Vector3.zero);
            yield return null;
            Assert.Greater(dust.Alive, 0);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(dust == null, "a poeira deveria ter sumido");
        }

        [UnityTest]
        public IEnumerator EstrelinhasSomemSozinhas()
        {
            var sparkle = Sparkle.Play(null, Vector3.up, 10);
            yield return null;
            Assert.Greater(sparkle.Alive, 0);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(sparkle == null, "as estrelinhas deveriam ter sumido");
        }

        [UnityTest]
        public IEnumerator DiretorTocaPoeiraNaBarrigadaERastroNaArrancada()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            game.Events.Publish(new ActionMove { Kind = "pound", Position = Vector3.zero, Power = 1f });
            Assert.AreEqual(1, director.Played);
            game.Events.Publish(new ActionMove { Kind = "dash", Position = Vector3.zero });
            Assert.AreEqual(2, director.Played);
            game.Events.Publish(new ActionMove { Kind = "roll", Position = Vector3.zero });
            Assert.AreEqual(2, director.Played, "rolar não tem efeito próprio");
            Object.Destroy(director.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DiretorTocaEstrelinhasNoSegredoENoVilao()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            game.Events.Publish(new SecretFound { Id = "hat", Position = Vector3.zero });
            game.Events.Publish(new VillainCaptured { Look = "crow", Position = Vector3.one });
            // Captura: estrelas, anel rápido e estrelinhas (o clarão vai no pool, fora da conta).
            Assert.AreEqual(4, director.Played);
            Assert.AreEqual(4, director.Live);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, director.Live);
            Object.Destroy(director.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PousoRapidoLevantaPoeiraELentoNao()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            game.Events.Publish(new PlayerLanded { FallSpeed = 1f, Position = Vector3.zero });
            Assert.AreEqual(0, director.Played);
            game.Events.Publish(new PlayerLanded { FallSpeed = 8f, Position = Vector3.zero });
            Assert.AreEqual(1, director.Played);
            Object.Destroy(director.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DiretorRepassaOTemaEDestroiOAmbienteJunto()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            director.SetTheme("night");
            yield return new WaitForSeconds(0.5f);
            Assert.IsNotNull(Object.FindFirstObjectByType<Ambient>());
            Object.Destroy(director.gameObject);
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<Ambient>(), "o ambiente deveria sumir com o diretor");
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FogueiraSoltaFaiscas()
        {
            var game = TestKit.Game(out var player, out _);
            NightMechanics.Register(game.Mechanics);
            var go = game.Mechanics.Spawn("campfire", TestKit.At(game, Vector3.zero));
            yield return new WaitForSeconds(1.5f);
            var sparks = go.GetComponentInChildren<ParticleSystem>();
            Assert.IsNotNull(sparks, "a fogueira não tem faíscas");
            Assert.Greater(sparks.particleCount, 0);
            Assert.LessOrEqual(sparks.particleCount, 20);
            Object.Destroy(go);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }
    }
}
