using System.IO;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 120: zumbido, XR na abertura e sombras. Escritos sem rodar (o pai proibiu testes por enquanto).</summary>
    public class Som120Tests
    {
        private static float Rms(float[] d) { double s = 0; foreach (var v in d) s += v * v; return (float)System.Math.Sqrt(s / d.Length); }

        [Test]
        public void Som120_camadas_de_ambiente_ficam_abaixo_do_teto_de_volume()
        {
            foreach (var name in Ambience.LayerNames)
            {
                var d = Ambience.BuildLayer(name);
                Assert.LessOrEqual(Rms(d), Ambience.LayerMaxRms + 0.005f, name + " alto demais");
                Assert.Less(Mathf.Abs(d.Average()), 0.002f, name + " com nível DC");
            }
        }

        [Test]
        public void Som120_insetos_nao_pulsam_a_30_hz()
        {
            var d = Ambience.BuildLayer("insects");
            // Modulação de amplitude em janelas de ~33 ms (30 Hz): o brrrr de antes oscilava forte entre janelas vizinhas.
            var win = Synth.SampleRate / 2 / 60;
            var env = new System.Collections.Generic.List<float>();
            for (var i = 0; i + win <= d.Length; i += win) env.Add(Rms(d.Skip(i).Take(win).ToArray()));
            var mean = env.Average();
            var dev = env.Select(e => Mathf.Abs(e - mean)).Average() / mean;
            Assert.Less(dev, 0.25f, "os insetos ainda pulsam");
        }

        [Test]
        public void Som120_baixos_da_musica_sobem_de_oitava_abaixo_do_piso()
        {
            Assert.GreaterOrEqual(Music.AudibleBass(40f), Music.BassFloorHz);
            Assert.AreEqual(110f, Music.AudibleBass(110f), 0.001f);
        }

        [Test]
        public void Som120_xr_nao_inicia_na_abertura_no_asset()
        {
            var text = File.ReadAllText(Path.Combine(Application.dataPath, "XR/XRGeneralSettingsPerBuildTarget.asset"));
            Assert.IsFalse(text.Contains("m_InitManagerOnStart: 1"), "o XR iniciaria sozinho e a tela abriria dividida");
        }

        [Test]
        public void Som120_sombra_das_fases_e_do_titulo_e_macia_e_justa()
        {
            SombraSetup.Quality(SombraSetup.TitleDistanceM);
            Assert.AreEqual(ShadowQuality.All, QualitySettings.shadows);
            Assert.AreEqual(ShadowProjection.CloseFit, QualitySettings.shadowProjection);
            Assert.AreEqual(SombraSetup.TitleDistanceM, QualitySettings.shadowDistance, 0.01f);
            var go = new GameObject("sol");
            var sun = go.AddComponent<Light>();
            SombraSetup.Sun(sun, 1f);
            Assert.AreEqual(LightShadows.Soft, sun.shadows);
            Assert.AreEqual(SombraSetup.Bias, sun.shadowBias, 0.0001f);
            Object.DestroyImmediate(go);
        }
    }
}
