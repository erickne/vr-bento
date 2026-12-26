using System;
using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Cartão 124: nenhum som sintetizado vira chiado. Mede a planura do espectro (1 = ruído branco, 0 = tom puro).</summary>
    public class Chiado124RuidoTests
    {
        // Antes do cartão os chiados mediam 0,28 a 0,98; tudo o que sobrou fica abaixo de 0,04. Folga grande em cima do medido.
        private const float MaxFlatness = 0.1f;
        private const int Frame = 1024;
        private static readonly string[] Removed = { "insects", "sand", "icewind" };

        [Test]
        public void Chiado124_nenhum_efeito_sintetizado_e_ruido()
        {
            foreach (var cue in CueLibrary.Names)
                for (var v = 0; v < CueLibrary.VariantCount(cue); v++)
                {
                    var d = CueLibrary.Samples(cue, v, false);
                    if (d == null || d.Length < Frame) continue;
                    Assert.Less(Flatness(d), MaxFlatness, cue + " v" + v + " ainda soa a chiado");
                }
        }

        [Test]
        public void Chiado124_nenhuma_camada_de_ambiente_e_ruido()
        {
            foreach (var layer in Ambience.LayerNames)
                Assert.Less(Flatness(Ambience.BuildLayer(layer), Ambience.LayerRate), MaxFlatness, layer + " ainda soa a chiado");
        }

        [Test]
        public void Chiado124_camadas_de_vento_areia_e_inseto_nao_existem_mais_nos_lugares()
        {
            foreach (var gone in Removed) CollectionAssert.DoesNotContain(Ambience.LayerNames, gone);
            foreach (var place in Ambience.Sounds)
                foreach (var l in Ambience.LayersOf(place))
                    CollectionAssert.DoesNotContain(Removed, l.Name, place);
        }

        [Test]
        public void Chiado124_troca_de_tela_toca_duas_notinhas_e_nao_o_chiado_gravado()
        {
            Assert.IsNotNull(CueLibrary.Samples(Cue.TransitionClose));
            Assert.IsNotNull(CueLibrary.Samples(Cue.TransitionOpen));
            Assert.Less(Flatness(CueLibrary.Samples(Cue.TransitionClose)), 0.05f);
            Assert.IsFalse(CueLibrary.RecordedCues.ContainsKey(Cue.UiOpen), "ui_open gravado era só agudo");
            Assert.IsFalse(CueLibrary.RecordedCues.ContainsKey(Cue.UiClose), "ui_close gravado era só agudo");
        }

        // Média da planura espectral (média geométrica / aritmética do espectro de potência, acima de 60 Hz) dos quadros com som.
        private static float Flatness(float[] d, int rate = 0)
        {
            if (rate == 0) rate = Synth.SampleRate;
            var frames = new List<float>();
            for (var start = 0; start + Frame <= d.Length && frames.Count < 40; start += Frame / 2)
            {
                double energy = 0;
                for (var i = 0; i < Frame; i++) energy += d[start + i] * d[start + i];
                if (energy / Frame < 1e-6) continue;   // quadro mudo não conta
                frames.Add(FrameFlatness(d, start, rate));
            }
            if (frames.Count == 0) return 0f;
            var sum = 0f;
            foreach (var f in frames) sum += f;
            return sum / frames.Count;
        }

        private static float FrameFlatness(float[] d, int start, int rate)
        {
            var re = new double[Frame];
            var im = new double[Frame];
            for (var i = 0; i < Frame; i++) re[i] = d[start + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (Frame - 1)));
            Fft(re, im);
            double logSum = 0, sum = 0;
            var n = 0;
            var from = Math.Max(1, (int)(60.0 / rate * Frame));
            for (var k = from; k < Frame / 2; k++)
            {
                var p = re[k] * re[k] + im[k] * im[k] + 1e-18;
                logSum += Math.Log(p); sum += p; n++;
            }
            return (float)(Math.Exp(logSum / n) / (sum / n));
        }

        // FFT radix-2 no lugar.
        private static void Fft(double[] re, double[] im)
        {
            var n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                var bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
            }
            for (var len = 2; len <= n; len <<= 1)
            {
                var ang = -2 * Math.PI / len;
                for (var i = 0; i < n; i += len)
                    for (var k = 0; k < len / 2; k++)
                    {
                        double c = Math.Cos(ang * k), s = Math.Sin(ang * k);
                        int a = i + k, b = i + k + len / 2;
                        var tr = re[b] * c - im[b] * s; var ti = re[b] * s + im[b] * c;
                        re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                    }
            }
        }
    }
}
