using System.IO;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Revisão de som (cartão 103): sons novos, nada alto demais, músicas geradas e gravações da Kenney com licença.</summary>
    public class Som103SoundTests
    {
        private const float LoudestPeak = 0.8f;      // pico máximo de qualquer som depois do corte da mistura
        private const float LoudestRms = 0.28f;      // média máxima de qualquer som depois do corte da mistura

        private static readonly string[] NewCues =
        {
            Cue.RocketLaunch, Cue.Float, Cue.HeartLost, Cue.OutOfHearts, Cue.SceneOpen, Cue.SceneClose, Cue.ScenePop,
            Cue.ScenePuff, Cue.SceneMove, Cue.SceneScurry, Cue.SceneWave, Cue.ArenaStart
        };

        [Test]
        public void SonsNovosExistemESaoCurtos()
        {
            foreach (var cue in NewCues)
            {
                var d = CueLibrary.Samples(cue);
                Assert.IsNotNull(d, cue);
                Assert.Greater(Synth.Rms(d), 0.01f, cue + " quase mudo");
                Assert.Less(d.Length, Synth.SampleRate * 2, cue + " longo demais");
            }
        }

        [Test]
        public void TodoBichoTemVoz()
        {
            var species = CueLibrary.CreatureSpecies.ToArray();
            Assert.AreEqual(12, species.Length);
            foreach (var s in species)
                foreach (var kind in new[] { "call", "caught", "happy" })
                {
                    var name = Cue.CreatureVoice(s, kind);
                    CollectionAssert.Contains(CueLibrary.Names.ToArray(), name, "falta a constante em Cue");
                    var d = CueLibrary.Samples(name);
                    Assert.IsNotNull(d, name);
                    Assert.Less(d.Length, Synth.SampleRate, name + ": voz de bicho é curta");
                    Assert.Less(Synth.Peak(d), 0.5f, name + ": voz de bicho é baixinha");
                }
            // Cada bicho soa diferente dos outros.
            var calls = species.Select(s => CueLibrary.Samples(Cue.CreatureVoice(s, "call"))).ToArray();
            for (int a = 0; a < calls.Length; a++)
                for (int b = a + 1; b < calls.Length; b++)
                    Assert.IsFalse(calls[a].SequenceEqual(calls[b]), species[a] + " igual a " + species[b]);
            // Bicho novo que ninguém cadastrou ainda tem voz (não cai no "som desconhecido").
            Assert.IsNotNull(CueLibrary.Samples(Cue.CreatureVoice("capivara", "call")));
            Assert.IsNull(CueLibrary.Samples("creature_fox_grito"));
        }

        [Test]
        public void NenhumSomSaiAltoDemais()
        {
            foreach (var cue in CueLibrary.Names)
            {
                var d = CueLibrary.Samples(cue);
                Assert.IsNotNull(d, cue);
                float trim = SynthAudio.Trim(cue);
                Assert.LessOrEqual(trim, 1f);
                Assert.LessOrEqual(Synth.Peak(d) * trim, LoudestPeak, cue + ": pico");
                Assert.LessOrEqual(Synth.Rms(d) * trim, LoudestRms, cue + ": média");
            }
        }

        [Test]
        public void SoInsistentesTemPausa()
        {
            Assert.AreEqual(0f, SynthAudio.MinGap(Cue.Collect), "moeda em fila toca todas");
            Assert.AreEqual(0f, SynthAudio.MinGap(Cue.Jump));
            Assert.AreEqual(0f, SynthAudio.MinGap(Cue.CreatureEscape));
            Assert.Greater(SynthAudio.MinGap(Cue.Crackle), 0f);
            Assert.Greater(SynthAudio.MinGap(Cue.VoiceChaserIdle), 0f);
            Assert.Greater(SynthAudio.MinGap(Cue.CreatureFoxCall), 0f);
        }

        private static readonly string[] Chefao113Bosses =
        {
            "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird", "boss_eagle", "boss_magma", "boss_yeti",
            "boss_worm", "boss_glow", "boss_shadow", "boss_storm", "boss_duo", "boss_robot", "boss_slime"
        };

        [Test]
        public void MusicasGeradasEmendamETemOVolumeDasGravadas()
        {
            var names = Music.GeneratedNames.ToArray();
            CollectionAssert.AreEquivalent(new[] { "space", "mars", "candy", Music.Boss }.Concat(Chefao113Bosses).ToArray(), names);
            float[] before = null;
            foreach (var name in names)
            {
                var d = Music.BuildTune(name);
                Assert.IsNotNull(d, name);
                float seconds = d.Length / (float)Synth.SampleRate;
                Assert.Greater(seconds, 25f, name);
                Assert.Less(seconds, 70f, name);
                Assert.AreEqual(Music.TargetRms, Synth.Rms(d), 0.006f, name + ": volume médio");
                Assert.LessOrEqual(Synth.Peak(d), Music.PeakCeiling + 1e-3f, name + ": pico");
                // O fim encosta no começo: o salto da emenda não é maior que o maior salto do meio da música.
                float inside = 0f;
                for (int i = 1; i < d.Length; i++) inside = Mathf.Max(inside, Mathf.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Mathf.Abs(d[0] - d[d.Length - 1]), inside, name + ": emenda do laço");
                if (before != null) Assert.AreNotEqual(before.Length, d.Length, name + ": cada música tem o seu andamento");
                before = d;
            }
            Assert.IsNull(Music.BuildTune("forest"), "tema com faixa gravada não tem gerada");
        }

        [Test]
        public void LuaMarteEDoceTemMusicaPropria()
        {
            // A pasta sem gravação toca a gerada; o tema registrado (Lua, Marte, Doce) começa por ela e segue com as emprestadas.
            foreach (var pair in new[] { ("moon", "space"), ("mars", "mars"), ("candy", "candy") })
            {
                var own = Music.Generated(pair.Item2);
                Assert.IsNotNull(own, pair.Item2);
                Assert.IsTrue(Music.IsGenerated(own));
                Assert.AreSame(own, Music.Generated(pair.Item2), "fica em cache");
                if (!ThemeRegistry.TryGet(pair.Item1, out var def)) continue;
                Assert.AreEqual(pair.Item2, def.Music[0], pair.Item1 + ": a música própria vem primeiro");
                var list = Music.PlaylistFor(pair.Item1);
                Assert.AreSame(own, list[0], pair.Item1);
                Assert.Greater(list.Length, 1, pair.Item1 + ": as emprestadas continuam no rodízio");
            }
            Assert.AreSame(Music.Generated("space"), Music.PlaylistFor("space")[0]);
            Assert.IsFalse(Music.IsGenerated(Music.PlaylistFor("forest")[0]));
            var themes = Resources.Load<TextAsset>("Stories/espaco/themes");
            Assert.IsNotNull(themes);
            foreach (var name in new[] { "\"space\"", "\"mars\"", "\"candy\"" }) StringAssert.Contains(name, themes.text);
            Assert.AreEqual(10, Music.Themes.Length, "os temas gravados continuam os mesmos");
        }

        [Test]
        public void GravacoesDaKenneyExistemComLicenca()
        {
            var docs = Path.Combine(Application.dataPath, "..", "docs", "licenses");
            var table = File.ReadAllText(Path.Combine(docs, "sons-kenney.md"));
            foreach (var pack in new[] { "impact-sounds", "interface-sounds", "rpg-audio" })
            {
                var license = Path.Combine(docs, "kenney-" + pack + "-license.txt");
                Assert.IsTrue(File.Exists(license), license);
                StringAssert.Contains("Creative Commons Zero", File.ReadAllText(license));
                StringAssert.Contains("kenney-" + pack + "-license.txt", table);
            }
            int files = 0;
            foreach (var pair in CueLibrary.RecordedCues)
            {
                StringAssert.Contains(pair.Key + "_", table, "falta na tabela de origem: " + pair.Key);
                Assert.IsNotNull(CueLibrary.Samples(pair.Key), pair.Key + ": continua existindo o gerado, de reserva");
                for (int i = 0; i < pair.Value; i++)
                {
                    var clip = Resources.Load<AudioClip>(CueLibrary.RecordedPath(pair.Key, i));
                    Assert.IsNotNull(clip, CueLibrary.RecordedPath(pair.Key, i));
                    Assert.AreEqual(1, clip.channels, clip.name);
                    Assert.AreEqual(Synth.SampleRate, clip.frequency, clip.name);
                    Assert.Less(clip.length, 1.5f, clip.name);
                    files++;
                }
            }
            // Nenhum arquivo sobrando na pasta sem estar na lista (e na tabela de origem).
            var dir = Path.Combine(Application.dataPath, "Bento", "Resources", "Sfx");
            Assert.AreEqual(files, Directory.GetFiles(dir, "*.wav").Length);
            Assert.AreSame(CueLibrary.Get(Cue.StepGrass, 0, false), Resources.Load<AudioClip>(CueLibrary.RecordedPath(Cue.StepGrass, 0)));
        }
    }
}
