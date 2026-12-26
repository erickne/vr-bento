using System.Collections;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>A abertura em 3D (cartão 121) dentro da primeira fase: começa, segura a criança, não pula cedo e devolve tudo.</summary>
    public class Abertura121FilmePlayTests
    {
        private const string Story = "nave-do-bipe";

        private static IEnumerator Start(System.Action<GameApp> got)
        {
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(LevelLoader.Levels(Story)[0]);
            yield return null;
            got(app);
        }

        [UnityTest]
        public IEnumerator Abertura121_jornada_nova_passa_o_filme_e_nao_o_cartao()
        {
            GameApp app = null;
            yield return Start(a => app = a);
            Assert.IsTrue(app.Opening.Playing, "a abertura 3D deveria estar passando");
            Assert.IsFalse(app.Story.Playing, "o cartão 2D não passa mais na nave do Bipe");
            Assert.IsTrue(app.Game.Player.Frozen);
            Assert.Greater(app.Opening.Duration, 25f);
            Assert.Less(app.Opening.Duration, 40f);
            Object.Destroy(app.gameObject);
        }

        [UnityTest]
        public IEnumerator Abertura121_nao_pula_antes_de_dois_segundos()
        {
            GameApp app = null;
            yield return Start(a => app = a);
            app.Opening.Advance(1f);
            app.Opening.Skip();
            Assert.IsFalse(app.Opening.Skipped);
            Assert.IsFalse(app.Opening.SkipShown);
            app.Opening.Advance(1.5f);
            Assert.IsTrue(app.Opening.SkipShown);
            app.Opening.Skip();
            Assert.IsTrue(app.Opening.Skipped);
            Object.Destroy(app.gameObject);
        }

        [UnityTest]
        public IEnumerator Abertura121_no_fim_a_nave_volta_e_a_crianca_anda()
        {
            GameApp app = null;
            yield return Start(a => app = a);
            var rocket = app.Game.LevelRoot.GetComponentInChildren<Rocket>();
            var at = rocket.transform.position;
            var tilt = rocket.Ship.localRotation;
            var fog = Shader.GetGlobalVector("_VrFogRange");
            app.Opening.Advance(12f);   // no meio do mapa do mundo (a nave lá em cima, sem neblina)
            Assert.AreNotEqual(at, rocket.transform.position);
            app.Opening.Advance(999f);
            yield return null;
            Assert.IsFalse(app.Opening.Playing);
            Assert.AreEqual(at, rocket.transform.position);
            Assert.AreEqual(tilt, rocket.Ship.localRotation);
            Assert.AreEqual(fog, Shader.GetGlobalVector("_VrFogRange"));
            Assert.IsFalse(app.Game.Player.Frozen);
            Object.Destroy(app.gameObject);
        }
    }
}
