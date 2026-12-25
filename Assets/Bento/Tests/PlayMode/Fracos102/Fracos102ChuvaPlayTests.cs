using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 102, chuva: risco mais largo, comprido e claro, com a mesma conta de partículas e dentro do teto.</summary>
    public class Fracos102ChuvaPlayTests
    {
        private const int RainMax = 40;        // tetos de antes do cartão: não podem subir
        private const int RainNearMax = 18;
        private const float OldCoreM = 0.09f * 0.14f;   // m: miolo mais largo do risco de antes (quadro de 9 cm, 14% de miolo)
        private const float OldLengthM = 0.09f * 5f;    // m: cinco vezes o risco de antes (um quadro de 9 cm, sem esticar)

        [UnityTest]
        public IEnumerator Fracos102_chuva_le_melhor_sem_passar_do_teto()
        {
            var game = TestKit.Game(out var player, out _);
            var ambient = Ambient.Create(game, game.LevelRoot);
            ambient.SetTheme("swamp");
            yield return new WaitForSeconds(0.4f);
            Assert.LessOrEqual(ambient.Capacity, Ambient.MaxParticles, "o pântano inteiro cabe no teto de sempre");
            Assert.LessOrEqual(ambient.Alive, Ambient.MaxParticles);

            var seen = 0;
            foreach (var ps in ambient.GetComponentsInChildren<ParticleSystem>())
            {
                if (ps.name != "Rain" && ps.name != "RainNear") continue;
                seen++;
                var main = ps.main;
                Assert.AreEqual(ps.name == "Rain" ? RainMax : RainNearMax, main.maxParticles, ps.name + ": a conta de partículas não muda");
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                Assert.AreEqual(ParticleSystemRenderMode.Stretch, renderer.renderMode);
                // Largura do miolo (o que se vê) e comprimento do risco. O comprimento vem do lengthScale: a queda é
                // do velocityOverLifetime, que quase não estica o risco.
                var core = main.startSize.constantMin * FxTextures.StreakHalf * 2f;
                Assert.Greater(core, OldCoreM * 1.8f, ps.name + ": miolo quase duas vezes mais largo");
                Assert.Less(main.startSize.constantMax, 0.15f, ps.name + ": mas não vira fita");
                var length = main.startSize.constantMin * renderer.lengthScale;
                Assert.Greater(length, OldLengthM, ps.name + ": risco bem mais comprido");
                Assert.Less(main.startSize.constantMax * renderer.lengthScale, 1f, ps.name + ": mas não vira cordão");
                // Opaco na cor e um pouco de soma de luz.
                Assert.AreEqual(1f, main.startColor.colorMin.a, 0.001f, ps.name);
                Assert.Greater(renderer.sharedMaterial.GetFloat("_Additive"), 0.05f, ps.name);
                Assert.Greater(renderer.sharedMaterial.GetFloat("_Boost"), 1f, ps.name);
            }
            Assert.AreEqual(2, seen, "chuva de longe e de perto");

            Object.Destroy(ambient.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }
    }
}
