using System.Linq;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 85: todo som existe, não estoura, tem duração boa e não tem NaN; passos com versões; fundo em camadas.</summary>
    public class SonsCueTests
    {
        [Test]
        public void TodoSomTocaSemEstourarComDuracaoBoa()
        {
            int checkedCount = 0;
            foreach (var cue in CueLibrary.Names)
                for (int v = 0; v < CueLibrary.VariantCount(cue); v++)
                    foreach (var echo in new[] { false, true })
                    {
                        var d = CueLibrary.Samples(cue, v, echo);
                        var name = cue + "#" + v + (echo ? " eco" : "");
                        Assert.IsNotNull(d, name + " não tem gerador");
                        Assert.IsFalse(d.Any(float.IsNaN) || d.Any(float.IsInfinity), name + " tem NaN");
                        Assert.LessOrEqual(Synth.Peak(d), CueLibrary.Ceiling + 1e-4f, name + " estoura");
                        Assert.Greater(Synth.Peak(d), 0.02f, name + " mudo");
                        Assert.Greater(Synth.Rms(d), 0.003f, name + " quase mudo");
                        Assert.Greater(d.Length, 500, name + " curto demais");
                        Assert.Less(d.Length / (float)Synth.SampleRate, 3.5f, name + " longo demais");
                        Assert.Less(Mathf.Abs(d[d.Length - 1]), 0.05f, name + " termina com estalo");
                        checkedCount++;
                    }
            Assert.Greater(checkedCount, 600);
        }

        [Test]
        public void SomNovoNaoCaiNoClique()
        {
            var click = CueLibrary.Samples(Cue.UiTap);
            string[] fresh = { Cue.Dash, Cue.Roll, Cue.Hurt, Cue.SecretFound, Cue.VillainCaptured, Cue.BossSting, Cue.WeakOpen,
                Cue.ItemSwitch, Cue.Dive, Cue.Dance1, Cue.Slam, Cue.Zipline, Cue.LandHard, Cue.StepWood };
            foreach (var c in fresh) Assert.AreNotEqual(click, CueLibrary.Samples(c), c);
        }

        [Test]
        public void PassoTemQuatroVersoesDiferentesPorChao()
        {
            foreach (Surface s in System.Enum.GetValues(typeof(Surface)))
            {
                var cue = CueLibrary.StepFor(s);
                Assert.AreEqual(4, CueLibrary.VariantCount(cue), cue);
                for (int a = 0; a < 4; a++)
                    for (int b = a + 1; b < 4; b++)
                        Assert.AreNotEqual(CueLibrary.Samples(cue, a), CueLibrary.Samples(cue, b), cue + " " + a + "x" + b);
            }
        }

        [Test]
        public void ChaoPelaCorEPeloLugar()
        {
            Assert.AreEqual(Surface.Grass, SurfaceSense.FromColor(new Color(0.3f, 0.7f, 0.25f), Surface.Stone));
            Assert.AreEqual(Surface.Wood, SurfaceSense.FromColor(new Color(0.5f, 0.32f, 0.16f), Surface.Grass));
            Assert.AreEqual(Surface.Snow, SurfaceSense.FromColor(new Color(0.95f, 0.96f, 0.97f), Surface.Grass));
            Assert.AreEqual(Surface.Stone, SurfaceSense.FromColor(new Color(0.5f, 0.5f, 0.5f), Surface.Grass));
            Assert.AreEqual(Surface.Sand, SurfaceSense.FromColor(new Color(0.92f, 0.82f, 0.6f), Surface.Grass));
            Assert.AreEqual(Surface.Stone, SurfaceSense.ForPlace("cave"));
            Assert.AreEqual(Surface.Snow, SurfaceSense.ForPlace("ice"));
            Assert.AreEqual(Surface.Metal, SurfaceSense.ForPlace("space"));
            Assert.AreEqual(Surface.Grass, SurfaceSense.ForPlace("forest"));
        }

        [Test]
        public void CadaLugarTemSuasCamadas()
        {
            Assert.IsTrue(Ambience.LayersOf("forest").Any(l => l.Name == "birds"));
            Assert.IsTrue(Ambience.LayersOf("mountain").Any(l => l.Name == "gust"));
            Assert.IsTrue(Ambience.LayersOf("cave").Any(l => l.Name == "drips"));
            Assert.IsFalse(Ambience.LayersOf("cave").Any(l => l.Name == "birds"), "caverna sem passarinho");
            Assert.IsTrue(Ambience.LayersOf("space").Any(l => l.Name == "spacehum"));
            Assert.IsTrue(Ambience.LayersOf("volcano").Any(l => l.Name == "lava"));
            Assert.AreEqual("mars", Ambience.Normalize("mars"));
            Assert.IsTrue(Ambience.Echoes("cave") && !Ambience.Echoes("forest"));
            foreach (var s in Ambience.Sounds)
                foreach (var l in Ambience.LayersOf(s))
                    Assert.IsTrue(Ambience.LayerNames.Contains(l.Name), s + ": " + l.Name);
        }

        [Test]
        public void CamadaFechaOLacoSemDegrau()
        {
            foreach (var layer in Ambience.LayerNames)
            {
                var d = Ambience.BuildLayer(layer);
                Assert.IsFalse(d.Any(float.IsNaN), layer);
                Assert.AreEqual(Ambience.PeakVolume, Synth.Peak(d), 0.01f, layer);
                // a volta do fim para o começo não pode pular mais que o maior passo de dentro do laço
                float maxStep = 0f;
                for (int i = 1; i < d.Length; i++) maxStep = Mathf.Max(maxStep, Mathf.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Mathf.Abs(d[0] - d[d.Length - 1]), maxStep + 1e-5f, layer);
                // e o volume de perto da emenda é parecido com o do resto (sem buraco nem pico)
                int w = Ambience.LayerRate / 4;
                float edge = Rms(d, d.Length - w, w) + Rms(d, 0, w), mid = Rms(d, d.Length / 2 - w, 2 * w) * 2f;
                if (mid > 0.01f && Continuous.Contains(layer)) Assert.Less(Mathf.Abs(edge - mid) / mid, 0.9f, layer);
            }
        }

        // camadas de fundo contínuo (as de eventos soltos, como passarinho, podem ter silêncio em qualquer ponto)
        private static readonly string[] Continuous = { "wind", "gust", "water", "rumble", "lava", "icewind", "sand", "spacehum", "waterfall", "lavapool", "insects" };

        private static float Rms(float[] d, int start, int count)
        {
            double sum = 0;
            for (int i = 0; i < count; i++) { float x = d[start + i]; sum += x * x; }
            return Mathf.Sqrt((float)(sum / count));
        }
    }
}
