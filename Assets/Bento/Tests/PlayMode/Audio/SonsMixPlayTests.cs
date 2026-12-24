using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 85: limite de vozes, música mais baixa, abaixar música e troca de fundo sem degrau.</summary>
    public class SonsMixPlayTests
    {
        [UnityTest]
        public IEnumerator NuncaPassaDeOitoVozes()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            for (int i = 0; i < 30; i++) audio.Play(i % 2 == 0 ? Cue.Hammer : Cue.Saw, new Vector3(i * 0.5f, 0f, 0f), 0.2f + 0.02f * i);
            Assert.LessOrEqual(audio.PlayingCount, 8);
            Assert.Greater(audio.DroppedCount + 0, -1);
            yield return null;
            Assert.LessOrEqual(audio.PlayingCount, 8);
            // um som importante sempre acha lugar
            audio.Play(Cue.MissionDone);
            Assert.AreEqual(Cue.MissionDone, audio.LastResolved);
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator MesmoSomNoMesmoInstanteTocaUmaVez()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.Play(Cue.Collect, Vector3.zero);
            int dropped = audio.DroppedCount;
            audio.Play(Cue.Collect, Vector3.zero);
            Assert.AreEqual(dropped + 1, audio.DroppedCount);
            yield return null;
            Object.Destroy(audio.gameObject);
        }

        [Test]
        public void MusicaFicaMaisBaixa()
        {
            Assert.LessOrEqual(SynthAudio.MusicMix, 0.5f);
            var go = new GameObject("x");
            var audio = SynthAudio.Create(new GameContext(), go.transform);
            audio.MusicVolume = 1f;
            Assert.AreEqual(1f, audio.MusicVolume, 1e-4f, "o controle dos pais continua igual");
            Assert.AreEqual(SynthAudio.MusicMix, audio.MusicLevel, 1e-4f);
            Assert.IsFalse(float.IsNaN(audio.MusicLevel));
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator SomImportanteAbaixaAMusicaEVolta()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.MusicVolume = 1f;
            audio.Play(Cue.MissionDone);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(audio.DuckLevel, 0.6f);
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(1f, audio.DuckLevel, 0.01f);
            audio.DuckFor(0.3f, 0.2f);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(audio.DuckLevel, 0.6f);
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator TrocaDeLugarCruzaAsCamadasSemDegrau()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.SetAmbience("forest");
            float lastBirds = 0f, lastDrips = 0f, maxJump = 0f;
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                maxJump = Mathf.Max(maxJump, Mathf.Abs(audio.LayerLevel("birds") - lastBirds));
                lastBirds = audio.LayerLevel("birds");
            }
            Assert.AreEqual(Ambience.LayersOf("forest")[1].Gain, audio.LayerLevel("birds"), 0.02f);
            Assert.Greater(audio.AudibleLayers, 1);
            audio.SetAmbience("cave");
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                maxJump = Mathf.Max(maxJump, Mathf.Abs(audio.LayerLevel("birds") - lastBirds), Mathf.Abs(audio.LayerLevel("drips") - lastDrips));
                lastBirds = audio.LayerLevel("birds");
                lastDrips = audio.LayerLevel("drips");
                Assert.IsFalse(float.IsNaN(lastBirds) || float.IsNaN(lastDrips));
            }
            Assert.AreEqual(0f, audio.LayerLevel("birds"), 0.001f, "passarinho sumiu na caverna");
            Assert.Greater(audio.LayerLevel("drips"), 0.5f);
            Assert.Less(maxJump, 0.2f, "a troca foi suave, quadro a quadro");
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator FonteDeLugarTocaPertoESomeLonge()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            var fire = new GameObject("fogueira");
            audio.Loop("fire", fire.transform);
            Assert.AreEqual(1, audio.LoopCount);
            yield return null;
            Object.Destroy(fire);
            yield return null;
            yield return null;
            Assert.AreEqual(0, audio.LoopCount, "fonte destruída sai da lista");
            Object.Destroy(audio.gameObject);
        }
    }
}
