using System.IO;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Cartão 124: grava em WAV todo som sintetizado (efeitos, camadas de fundo, músicas geradas) para medir chiado. Só roda com BENTO_CHIADO=pasta.</summary>
    public class Chiado124CaptureTests
    {
        [Test]
        public void Chiado124_captura_todos_os_sons()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CHIADO");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BENTO_CHIADO não definido");
            Directory.CreateDirectory(Path.Combine(dir, "cue"));
            Directory.CreateDirectory(Path.Combine(dir, "layer"));
            Directory.CreateDirectory(Path.Combine(dir, "tune"));
            foreach (var cue in CueLibrary.Names)
                for (int v = 0; v < CueLibrary.VariantCount(cue); v++)
                {
                    var d = CueLibrary.Samples(cue, v, false);
                    if (d != null) WriteWav(Path.Combine(dir, "cue", cue + "__v" + v + ".wav"), d, Synth.SampleRate);
                }
            foreach (var layer in Ambience.LayerNames)
                WriteWav(Path.Combine(dir, "layer", layer + ".wav"), Ambience.BuildLayer(layer), Ambience.LayerRate);
            foreach (var tune in Music.GeneratedNames)
                WriteWav(Path.Combine(dir, "tune", tune + ".wav"), Music.BuildTune(tune), Synth.SampleRate);
            WriteWav(Path.Combine(dir, "tune", "calm.wav"), Music.BuildCalm(), Synth.SampleRate);
        }

        /// <summary>Grava WAV de 16 bits, mono.</summary>
        public static void WriteWav(string path, float[] data, int rate)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var f in data) w.Write((short)(System.Math.Max(-1f, System.Math.Min(1f, f)) * 32767f));
            }
        }
    }
}
