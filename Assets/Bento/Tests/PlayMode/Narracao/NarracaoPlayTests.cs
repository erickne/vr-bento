using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Narração do Bipe: convenção, silêncio, fila, pulo, abaixar a música, ouvida uma vez só, vitória ganha.</summary>
    public class NarracaoPlayTests
    {
        private const string Story = "teste";
        private const float ClipSeconds = 1f;

        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private NarrationPlayer _narration;
        private Dictionary<string, AudioClip> _clips;
        private List<string> _asked;
        private List<string> _started;
        private string _manifest;
        private readonly List<AudioClip> _made = new List<AudioClip>();

        // Áudio gerado no código (um "bip" de 1 s): nada de arquivo binário no repositório.
        private AudioClip Tone(string name, float seconds = ClipSeconds)
        {
            const int rate = 8000;
            var samples = new float[Mathf.RoundToInt(rate * seconds)];
            for (var i = 0; i < samples.Length; i++) samples[i] = 0.1f * Mathf.Sin(i * 0.2f);
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            _made.Add(clip);
            return clip;
        }

        private void Has(string clip, float seconds = ClipSeconds) => _clips[Narration.ClipPath(Story, clip)] = Tone(clip, seconds);

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("NarracaoTestRoot");
            _clips = new Dictionary<string, AudioClip>();
            _asked = new List<string>();
            _started = new List<string>();
            _manifest = null;
            _narration = NarrationPlayer.Create(_game, _root.transform);
            _narration.ClipLoader = path =>
            {
                _asked.Add(path);
                return _clips.TryGetValue(path, out var c) ? c : null;
            };
            _narration.TextLoader = _ => _manifest;
            _narration.LineStarted += _started.Add;
            _narration.UseStory(Story);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var clip in _made) Object.Destroy(clip);
            _made.Clear();
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private void StartMission(string id) =>
            _game.Events.Publish(new MissionStepStarted { Mission = id, Step = 0, Icon = "star", Count = 1, Goal = "collect:nut" });

        [UnityTest]
        public IEnumerator LooksUpClipsByConvention()
        {
            yield return null;
            Has("f1-intro");
            Has("f1-mjuntar");
            Assert.IsTrue(_narration.LevelStarted("f1"));
            CollectionAssert.Contains(_asked, "Stories/teste/narration/f1-intro");
            _narration.Advance(0.01f);
            Assert.IsTrue(_narration.Busy);
            Assert.AreEqual("f1-intro", _narration.CurrentLine);

            StartMission("juntar");
            CollectionAssert.Contains(_asked, "Stories/teste/narration/f1-mjuntar");
            Assert.IsTrue(_narration.HasQueued);
        }

        [UnityTest]
        public IEnumerator MissingClipIsSilenceWithoutDelay()
        {
            yield return null;
            Assert.IsFalse(_narration.LevelStarted("f2"), "sem áudio de começo");
            _narration.Advance(0.01f);
            Assert.IsFalse(_narration.Busy);
            Assert.IsFalse(_narration.HasQueued);
            Assert.IsFalse(_player.Frozen, "sem fala a criança não espera nada");
            Assert.AreEqual(0f, _narration.LevelFinished("f2"));

            Has("f2-mjuntar");
            StartMission("juntar");
            _narration.Advance(0.01f);
            Assert.IsTrue(_narration.Busy, "a fala que existe começa logo");
        }

        [UnityTest]
        public IEnumerator LinesQueueWithoutOverlapAndOutroGoesFirst()
        {
            yield return null;
            Has("f1-intro");
            Has("f1-ma");
            Has("f1-mb");
            Has("f1-outro");
            _narration.LevelStarted("f1");
            _narration.Advance(0.01f);
            StartMission("a");
            StartMission("b");
            _narration.Advance(0.5f);
            Assert.AreEqual("f1-intro", _narration.CurrentLine, "a fila espera a fala atual");
            _narration.Advance(0.6f);   // acaba a intro
            Assert.IsFalse(_narration.Busy, "respiro entre falas");
            _narration.Advance(NarrationPlayer.GapSeconds + 0.01f);
            Assert.AreEqual("f1-ma", _narration.CurrentLine, "mesma prioridade: quem chegou primeiro");

            Assert.Greater(_narration.LevelFinished("f1"), 0f);
            _narration.Advance(ClipSeconds + 0.01f);
            _narration.Advance(NarrationPlayer.GapSeconds + 0.01f);
            Assert.AreEqual("f1-outro", _narration.CurrentLine, "o fim da fase passa na frente do que sobrou");
            _narration.Advance(ClipSeconds + 0.01f);
            _narration.Advance(NarrationPlayer.GapSeconds + 0.01f);
            Assert.IsFalse(_narration.Busy);
            CollectionAssert.AreEqual(new[] { "f1-intro", "f1-ma", "f1-outro" }, _started);
        }

        [UnityTest]
        public IEnumerator MissionDoneSoundWins()
        {
            yield return null;
            Has("f1-ma");
            Has("f1-mb");
            _narration.LevelStarted("f1");
            StartMission("a");
            _narration.Advance(0.01f);
            Assert.AreEqual("f1-ma", _narration.CurrentLine);
            _game.Events.Publish(new MissionCompleted { Mission = "a" });
            Assert.IsFalse(_narration.Busy, "a vitória corta a fala");
            StartMission("b");
            _narration.Advance(NarrationPlayer.MissionDoneHoldSeconds * 0.5f);
            Assert.IsFalse(_narration.Busy, "o som de vitória toca sozinho");
            _narration.Advance(NarrationPlayer.MissionDoneHoldSeconds);
            Assert.AreEqual("f1-mb", _narration.CurrentLine);
        }

        [UnityTest]
        public IEnumerator JumpSkipsAndControlComesBack()
        {
            yield return null;
            Has("f1-intro", 5f);
            _narration.LevelStarted("f1");
            _narration.Advance(0.01f);
            Assert.IsTrue(_player.Frozen, "a criança para e escuta o começo");

            _input.Held.JumpPressed = true;
            _narration.Advance(0.1f);
            Assert.IsTrue(_narration.Busy, "pulo logo no começo não corta");
            _input.Held.JumpPressed = false;
            _narration.Advance(NarrationPlayer.JumpSkipAfterSeconds);
            _input.Held.JumpPressed = true;
            _narration.Advance(0.01f);
            Assert.IsFalse(_narration.Busy, "pulou a fala");
            Assert.IsFalse(_player.Frozen, "o controle volta na hora");

            Has("f1-ma");
            StartMission("a");
            _input.Held.JumpPressed = false;
            _narration.Advance(NarrationPlayer.GapSeconds + 0.01f);
            Assert.IsTrue(_narration.Busy);
            Assert.IsFalse(_player.Frozen, "fala de missão não segura a criança");
            _narration.Skip();
            Assert.IsFalse(_narration.Busy);
        }

        [UnityTest]
        public IEnumerator IntroHoldsControlAtMostItsLength()
        {
            yield return null;
            Has("f1-intro", 2f);
            _narration.LevelStarted("f1");
            _narration.Advance(0.01f);
            Assert.IsTrue(_player.Frozen);
            _narration.Advance(1.98f);
            Assert.IsTrue(_player.Frozen);
            _narration.Advance(0.05f);
            Assert.IsFalse(_player.Frozen);
        }

        [UnityTest]
        public IEnumerator MusicDucksWhileTalking()
        {
            yield return null;
            var audio = SynthAudio.Create(_game, _root.transform);
            var calls = new List<bool>();
            _narration.DuckChanged += v => { calls.Add(v); audio.Duck = v; };
            Has("f1-intro");
            _narration.LevelStarted("f1");
            _narration.Advance(0.01f);
            Assert.IsTrue(audio.Duck);
            _narration.Advance(ClipSeconds);
            Assert.IsFalse(audio.Duck);
            CollectionAssert.AreEqual(new[] { true, false }, calls);
        }

        [UnityTest]
        public IEnumerator HeardLineDoesNotPlayAgain()
        {
            yield return null;
            var heard = new HashSet<string>();
            _narration.IsHeard = heard.Contains;
            _narration.MarkHeard = k => heard.Add(k);
            Has("f1-intro");
            Assert.IsTrue(_narration.LevelStarted("f1"));
            _narration.Advance(0.01f);
            CollectionAssert.Contains(heard, "f1-intro", "marca ao começar");
            _narration.Advance(ClipSeconds);
            Assert.IsFalse(_narration.LevelStarted("f1"), "jogando de novo a fase: não repete");

            // Outro narrador (o app aberto de novo) com o mesmo save também não repete.
            var other = NarrationPlayer.Create(_game, _root.transform);
            other.ClipLoader = _narration.ClipLoader;
            other.TextLoader = _ => null;
            other.IsHeard = heard.Contains;
            other.UseStory(Story);
            Assert.IsFalse(other.LevelStarted("f1"));
        }

        [UnityTest]
        public IEnumerator IntroThatWaitedWhileTheChildPlaysDoesNotFreeze()
        {
            yield return null;
            var bipeTalking = true;
            _narration.OtherVoiceBusy = () => bipeTalking;
            Has("f1-intro", 3f);
            _narration.LevelStarted("f1");
            // O Bipe fala e a criança já brinca: a fala do começo espera mais que o limite.
            _narration.Advance(NarrationPlayer.IntroHoldMaxWaitSeconds * 0.6f);
            _narration.Advance(NarrationPlayer.IntroHoldMaxWaitSeconds * 0.6f);
            bipeTalking = false;
            _narration.Advance(0.01f);
            Assert.IsTrue(_narration.Busy, "a fala do começo toca mesmo assim");
            Assert.IsFalse(_player.Frozen, "não para a criança no meio da brincadeira");
        }

        [UnityTest]
        public IEnumerator IntroThatWaitedALittleStillHolds()
        {
            yield return null;
            var bipeTalking = true;
            _narration.OtherVoiceBusy = () => bipeTalking;
            Has("f1-intro", 3f);
            _narration.LevelStarted("f1");
            _narration.Advance(NarrationPlayer.IntroHoldMaxWaitSeconds * 0.5f);
            bipeTalking = false;
            _narration.Advance(0.01f);
            Assert.IsTrue(_player.Frozen, "espera curta: a criança ainda para e escuta");
        }

        [UnityTest]
        public IEnumerator WaitsForTheShortBipeLinesAndShowsIcons()
        {
            yield return null;
            _manifest = "{\"lines\":[{\"level\":\"f1\",\"kind\":\"intro\",\"text\":\"x\",\"icons\":[\"gear\",\"star\"]}]}";
            _narration.UseStory(Story);
            var bipeTalking = true;
            _narration.OtherVoiceBusy = () => bipeTalking;
            Has("f1-intro");
            _narration.LevelStarted("f1");
            _narration.Advance(0.5f);
            Assert.IsFalse(_narration.Busy, "não fala por cima do Bipe");
            bipeTalking = false;
            _narration.Advance(0.01f);
            Assert.IsTrue(_narration.Busy);
            Assert.AreEqual("gear", _narration.CurrentIcon);
            _narration.Advance(0.6f);
            Assert.AreEqual("star", _narration.CurrentIcon);
        }
    }
}
