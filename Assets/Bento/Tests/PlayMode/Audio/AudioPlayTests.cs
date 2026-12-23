using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class AudioPlayTests
    {
        [UnityTest]
        public IEnumerator CreateRegistersAndPlayCounts()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            Assert.AreSame(audio, game.Audio);
            int before = audio.PlayedCount;
            game.Audio.Play(Cue.Jump);
            yield return null;
            Assert.AreEqual(before + 1, audio.PlayedCount);
            Assert.AreEqual(Cue.Jump, audio.LastCue);
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator ManyPlaysDoNotAddSources()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            for (int i = 0; i < 20; i++) audio.Play(Cue.Step, Vector3.one * i);
            yield return null;
            Assert.AreEqual(8, audio.SfxSourceCount);
            Assert.LessOrEqual(audio.GetComponentsInChildren<AudioSource>().Length, 9);
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator UnknownCueDoesNotThrow()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("som desconhecido"));
            Assert.DoesNotThrow(() => audio.Play("nao_existe"));
            yield return null;
            Object.Destroy(audio.gameObject);
        }
    }
}
