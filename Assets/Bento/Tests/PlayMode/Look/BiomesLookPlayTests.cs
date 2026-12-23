using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes dos cinco biomas novos: cores, céu, cenário, partículas, som e as fases de amostra.</summary>
    public class BiomesLookPlayTests
    {
        private static readonly string[] New = { "desert", "volcano", "ice", "swamp", "clouds" };
        private static readonly string[] Old = { "forest", "cave", "night", "lake", "mountain", "dusk", "playground" };

        // Cores "iguais" se cada canal fica a menos disto.
        private const float SameColor = 0.06f;

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < SameColor && Mathf.Abs(a.g - b.g) < SameColor && Mathf.Abs(a.b - b.b) < SameColor;

        [Test]
        public void Biomas_TemChaoECeuDiferentesDeTodosOsOutros()
        {
            var all = new List<string>(New);
            all.AddRange(Old);
            foreach (var name in New)
            {
                var a = LevelTheme.For(name);
                foreach (var other in all)
                {
                    if (other == name) continue;
                    var b = LevelTheme.For(other);
                    Assert.IsFalse(Near(a.Top, b.Top), $"chão de {name} igual ao de {other}");
                    Assert.IsFalse(Near(a.Fog, b.Fog) && Near(a.Zenith, b.Zenith), $"céu de {name} igual ao de {other}");
                }
            }
            CollectionAssert.AreEquivalent(New, LevelTheme.Biomes);
        }

        [Test]
        public void Biomas_TemJeitoProprio()
        {
            Assert.AreEqual(1f, LevelTheme.For("volcano").WaterGlow, "lava brilha");
            Assert.Greater(LevelTheme.For("volcano").Water.r, 0.9f, "lava é laranja");
            Assert.Less(LevelTheme.For("swamp").FogStart, LevelTheme.For("forest").FogStart * 0.5f, "névoa do pântano começa perto");
            Assert.Less(LevelTheme.For("desert").Clouds, 0.1f, "deserto quase sem nuvens");
            Assert.Greater(LevelTheme.For("clouds").SunScale, 1.5f, "sol grande nas nuvens");
            Assert.AreEqual(1f, LevelTheme.ByWater(LevelTheme.For("volcano").Water).WaterGlow);
            Assert.IsNull(LevelTheme.ByWater(LevelTheme.For("forest").Water), "água comum segue o padrão");

            var lava = Art.Water(LevelTheme.For("volcano").Water, Color.black);
            Assert.AreEqual(1f, lava.GetFloat("_Glow"));
            Assert.AreEqual(0f, Art.Water(LevelTheme.For("lake").Water, Color.black).GetFloat("_Glow"));
            Assert.AreEqual(1f, Art.Ground("ice").GetFloat("_Gloss"), "gelo brilha");
            Assert.AreEqual(1f, Art.Ground("volcano").GetFloat("_Veins"), "rocha com veios");
            Assert.AreEqual(0f, Art.Ground("mountain").GetFloat("_Gloss"), "neve continua fosca");
        }

        [Test]
        public void Biomas_TemChaoCenarioESomProprios()
        {
            var grounds = new HashSet<Material>();
            var sounds = new List<float[]>();
            foreach (var name in Old) { grounds.Add(Art.Ground(name)); sounds.Add(Ambience.Build(name)); }
            var playground = ScenerySet.For("playground");
            foreach (var name in New)
            {
                Assert.IsTrue(grounds.Add(Art.Ground(name)), name + " reaproveitou o chão de outro tema");
                var set = ScenerySet.For(name);
                Assert.IsNotEmpty(set.Rocks, name);
                Assert.IsNotEmpty(set.Small, name);
                Assert.AreNotEqual(playground.Small, set.Small, name + " usa o cenário padrão");

                Assert.AreEqual(name, Ambience.Normalize(name));
                var sound = Ambience.Build(name);
                foreach (var other in sounds) Assert.AreNotEqual(other, sound, name + " tem o som de outro tema");
                sounds.Add(sound);
            }
        }

        [UnityTest]
        public IEnumerator Biomas_TemParticulasProprias()
        {
            var game = TestKit.Game(out var player, out _);
            var ambient = Ambient.Create(game, game.LevelRoot);
            foreach (var name in New)
            {
                ambient.SetTheme(name);
                Assert.AreEqual(name, ambient.Theme);
                Assert.Greater(ambient.Capacity, 0, name);
                Assert.LessOrEqual(ambient.Capacity, Ambient.MaxParticles, name);
                yield return new WaitForSeconds(0.5f);
                Assert.Greater(ambient.Alive, 0, name + " sem partículas");
            }
            Object.Destroy(ambient.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Biomas_FaseDeAmostraMontaComCenario()
        {
            foreach (var name in New)
            {
                var game = TestKit.Game(out var player, out _, new Vector3(0f, 30f, 0f));
                var testRoot = game.LevelRoot.gameObject;
                var def = LevelLoader.Load("nave-do-bipe", "amostra-" + name);
                Assert.IsNotNull(def, name);
                Assert.AreEqual(name, def.theme);
                LevelInstance level = null;
                // As peças (porca, mola) não estão registradas aqui: o aviso de "não existe" é esperado.
                LogAssert.ignoreFailingMessages = true;
                Assert.DoesNotThrow(() => level = LevelBuilder.Build(game, def, null), name);
                LogAssert.ignoreFailingMessages = false;
                yield return null;
                var scenery = level.Root.Find("Scenery");
                Assert.IsNotNull(scenery, name);
                var info = scenery.GetComponent<SceneryInfo>();
                Assert.Greater(info.Trees + info.Rocks + info.Small, 5, name + " sem enfeites");
                LevelBuilder.Unload(game, level);
                Object.Destroy(testRoot);
                Object.Destroy(player.Body.gameObject);
                yield return null;
            }
        }
    }
}
