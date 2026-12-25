using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Céu procedural e luz por hora do dia.</summary>
    public class SkyPlayTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<Object> _assets = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _created) if (go != null) Object.Destroy(go);
            foreach (var a in _assets) if (a != null) Object.Destroy(a);
            _created.Clear();
            _assets.Clear();
        }

        [Test]
        public void Sky_cada_tema_tem_a_sua_hora()
        {
            Assert.AreEqual(SkyHour.Day, LevelTheme.For("forest").Hour);
            Assert.AreEqual(SkyHour.Morning, LevelTheme.For("lake").Hour);
            Assert.AreEqual(SkyHour.Cold, LevelTheme.For("mountain").Hour);
            Assert.AreEqual(SkyHour.Underground, LevelTheme.For("cave").Hour);
            Assert.AreEqual(SkyHour.Night, LevelTheme.For("night").Hour);
            Assert.AreEqual(SkyHour.Dusk, LevelTheme.For("dusk").Hour);
        }

        [Test]
        public void Sky_noite_tem_lua_e_estrelas_sem_mudar_o_escuro()
        {
            var night = LevelTheme.For("night");
            Assert.IsTrue(night.Moon);
            Assert.Greater(night.Stars, 0f);
            Assert.AreEqual(0.4f, night.Dark, 1e-4f);
            Assert.AreEqual(0f, LevelTheme.For("forest").Stars);
        }

        [Test]
        public void Sky_entardecer_tem_luz_baixa_e_quente()
        {
            var dusk = LevelTheme.For("dusk");
            var day = LevelTheme.For("forest");
            Assert.Less(dusk.SunDirection.y, day.SunDirection.y);
            Assert.Greater(dusk.SunDirection.y, 0f, "o sol ainda está acima do horizonte");
            Assert.Greater(dusk.LightTint.r, dusk.LightTint.b);
            Assert.Greater(dusk.Fog.r, dusk.Fog.b);
        }

        [Test]
        public void Sky_material_da_caverna_nao_tem_sol_nem_nuvens()
        {
            var m = Sky.Apply(LevelTheme.For("cave"));
            _assets.Add(m);
            Assert.AreEqual(Sky.ShaderName, m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
            Assert.AreEqual(0f, m.GetFloat("_SunAmount"));
            Assert.AreEqual(0f, m.GetFloat("_Clouds"));
            Assert.AreEqual(0f, m.GetFloat("_Stars"));
        }

        [Test]
        public void Sky_material_do_dia_tem_sol_e_nuvens()
        {
            var theme = LevelTheme.For("forest");
            var m = Sky.Apply(theme);
            _assets.Add(m);
            Assert.AreEqual(1f, m.GetFloat("_SunAmount"));
            Assert.Greater(m.GetFloat("_Clouds"), 0f);
            Assert.AreEqual(0f, m.GetFloat("_Moon"));
            Assert.AreEqual(theme.Fog, m.GetColor("_Horizon"), "o horizonte é a neblina, para o longe sumir nele");
        }

        [UnityTest]
        public IEnumerator Sky_trocar_de_fase_troca_o_ceu_e_a_luz()
        {
            var game = TestKit.Game(out var player, out _);
            _created.Add(player.Body.gameObject);
            _created.Add(game.LevelRoot.gameObject);

            var first = new GameObject("FaseDia").transform;
            first.SetParent(game.LevelRoot, false);
            LookSetup.Apply(game, LevelTheme.For("forest"), first);
            yield return null;
            var dayDome = first.GetComponentInChildren<SkyDome>();
            Assert.IsNotNull(dayDome);
            var dayMaterial = dayDome.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(Sky.ShaderName, dayMaterial.shader.name);
            Assert.AreEqual(0f, dayMaterial.GetFloat("_Moon"));

            Object.Destroy(first.gameObject);
            var second = new GameObject("FaseNoite").transform;
            second.SetParent(game.LevelRoot, false);
            var night = LevelTheme.For("night");
            LookSetup.Apply(game, night, second);
            yield return null;
            var nightDome = second.GetComponentInChildren<SkyDome>();
            var nightMaterial = nightDome.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(1f, nightMaterial.GetFloat("_Moon"));
            Assert.AreNotSame(dayMaterial, nightMaterial);

            var sun = second.GetComponentInChildren<Light>();
            Assert.IsNotNull(sun);
            Assert.Greater(Vector3.Dot(-sun.transform.forward, night.SunDirection.normalized), 0.999f);
            Assert.AreEqual(night.Dark, Shader.GetGlobalFloat("_VrDark"), 1e-4f, "o escuro da noite vale mesmo com a fase de dia saindo no mesmo quadro");
        }
    }
}
