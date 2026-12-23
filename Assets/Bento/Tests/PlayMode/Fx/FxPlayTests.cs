using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes dos efeitos visuais: Burst, Ring e FxDirector.</summary>
    public class FxPlayTests
    {
        [UnityTest]
        public IEnumerator BurstTemOitoPecasEDepoisSome()
        {
            var burst = Burst.Play(null, Vector3.zero, Color.white, 8, 2f, 0.3f);
            yield return null;
            Assert.AreEqual(8, burst.Alive);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(burst == null);
        }

        [UnityTest]
        public IEnumerator MesmaPosicaoDaMesmasDirecoes()
        {
            var a = Burst.Play(null, new Vector3(1f, 2f, 3f), Color.white, 8, 2f, 0.3f);
            var b = Burst.Play(null, new Vector3(1f, 2f, 3f), Color.white, 8, 2f, 0.3f);
            Assert.AreEqual(a.FirstVelocity.x, b.FirstVelocity.x, 0.001f);
            Assert.AreEqual(a.FirstVelocity.y, b.FirstVelocity.y, 0.001f);
            Assert.AreEqual(a.FirstVelocity.z, b.FirstVelocity.z, 0.001f);
            Object.Destroy(a.gameObject);
            Object.Destroy(b.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FlatNaoSobe()
        {
            var burst = Burst.Play(null, Vector3.zero, Color.white, 6, 2f, 0.3f, flat: true);
            Assert.AreEqual(0f, burst.FirstVelocity.y);
            Object.Destroy(burst.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DiretorTocaELimitaASeis()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            game.Events.Publish(new Collected { Kind = "nut", Amount = 1, Position = Vector3.zero });
            Assert.AreEqual(1, director.Played);
            for (var i = 0; i < 10; i++)
                game.Events.Publish(new Collected { Kind = "gear", Amount = 1, Position = new Vector3(i, 0f, 0f) });
            Assert.LessOrEqual(director.Live, 6);
            Object.Destroy(director.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MissaoELancamentoTocamDoisCada()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            game.Events.Publish(new MissionCompleted { Mission = "m" });
            Assert.AreEqual(2, director.Played);
            game.Events.Publish(new PlayerLaunched { Position = Vector3.zero });
            Assert.AreEqual(4, director.Played);
            Object.Destroy(director.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DestruirODiretorSoltaAsInscricoes()
        {
            var game = TestKit.Game(out var player, out _);
            var director = FxDirector.Create(game, game.LevelRoot);
            Object.Destroy(director.gameObject);
            yield return null;
            Assert.DoesNotThrow(() => game.Events.Publish(new Collected { Kind = "nut", Amount = 1 }));
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }
    }
}
