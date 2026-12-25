using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Revisão de som (cartão 103): troca de faixa cruzada, música de luta, mistura e os sons que estavam mudos.</summary>
    public class Som103PlayTests
    {
        private static AudioClip Clip(string name, float seconds)
        {
            var data = Synth.Tone(220f, seconds, 0.1f);
            var clip = AudioClip.Create(name, data.Length, 1, Synth.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        [UnityTest]
        public IEnumerator TrocaDeFaixaCruzaEmVezDeCortar()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.MusicVolume = 1f;
            var a = Clip("a", 20f);
            var b = Clip("b", 20f);
            audio.PlayPlaylist(new[] { a, b }, 0);
            Assert.AreSame(a, audio.CurrentMusic, "começa pela faixa pedida");
            Assert.AreEqual(1f, audio.MusicCross, 1e-4f, "sem nada tocando, entra direto");
            yield return null;
            audio.NextTrack();
            Assert.AreSame(b, audio.CurrentMusic);
            float start = audio.MusicCross, last = start, maxStep = 0f;
            for (float t = 0f; t < SynthAudio.MusicCrossSeconds + 0.5f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                Assert.GreaterOrEqual(audio.MusicCross, last - 1e-4f, "a troca só anda para a frente");
                maxStep = Mathf.Max(maxStep, audio.MusicCross - last);
                last = audio.MusicCross;
            }
            Assert.AreEqual(1f, audio.MusicCross, 1e-4f, "a troca termina");
            // Com saída de som (fora do modo sem áudio), a troca começa do zero e sobe aos poucos.
            if (start < 1f) Assert.Less(maxStep, 0.5f, "a troca foi suave");
            Assert.AreEqual(SynthAudio.MusicMix, audio.MusicLevel, 1e-3f, "o volume da música não muda com a troca");
            Object.Destroy(audio.gameObject);
            Object.Destroy(a);
            Object.Destroy(b);
        }

        [UnityTest]
        public IEnumerator MusicaDeLutaEntraEDepoisADoLugarVolta()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            var level = Clip("lugar", 20f);
            audio.PlayPlaylist(new[] { level });
            yield return null;
            game.Audio.Battle(true);
            Assert.IsTrue(audio.BattleMusic);
            Assert.AreEqual("music_boss", audio.CurrentMusic.name);
            Assert.IsTrue(Music.IsGenerated(audio.CurrentMusic));
            game.Audio.Battle(true);
            Assert.AreEqual("music_boss", audio.CurrentMusic.name, "pedir de novo não recomeça");
            yield return null;
            game.Audio.Battle(false);
            Assert.IsFalse(audio.BattleMusic);
            Assert.AreSame(level, audio.CurrentMusic, "a música do lugar volta");
            // Trocar de lugar no meio da luta também tira a música de luta.
            game.Audio.Battle(true);
            audio.PlayPlaylist(new[] { level });
            Assert.IsFalse(audio.BattleMusic);
            // Com som falso (testes), o atalho não faz nada e não quebra.
            Assert.DoesNotThrow(() => new NullAudio().Battle(true));
            Object.Destroy(audio.gameObject);
            Object.Destroy(level);
        }

        [UnityTest]
        public IEnumerator SomInsistenteTemPausaEMoedaNao()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.Play(Cue.Crackle, Vector3.zero);
            int dropped = audio.DroppedCount;
            audio.Play(Cue.Crackle, new Vector3(6f, 0f, 0f));
            Assert.AreEqual(dropped + 1, audio.DroppedCount, "duas tochas estalando juntas: um estalo só");
            audio.Play(Cue.Collect, Vector3.zero);
            audio.Play(Cue.Collect, new Vector3(6f, 0f, 0f));
            Assert.AreEqual(dropped + 1, audio.DroppedCount, "duas moedas em lugares diferentes tocam as duas");
            yield return new WaitForSeconds(SynthAudio.MinGap(Cue.Crackle) + 0.1f);
            audio.Play(Cue.Crackle, Vector3.zero);
            Assert.AreEqual(dropped + 1, audio.DroppedCount, "passada a pausa, estala de novo");
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator MuitosSonsJuntosEntramMaisBaixo()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            yield return null;   // no quadro em que nasce, a fonte ainda conta como "tocando"
            audio.Play(Cue.Whoosh);
            Assert.AreEqual(1f, audio.LastGain, 1e-4f, "sozinho, volume cheio");
            foreach (var cue in new[] { Cue.Gong, Cue.Rumble, Cue.VillainCharge, Cue.Zipline, Cue.RocketLaunch, Cue.Dance1, Cue.Dance2 })
                audio.Play(cue);
            yield return null;
            int playing = audio.PlayingCount;
            audio.Play(Cue.Spring);
            // Sem saída de som (modo sem áudio) nada "toca" e o volume fica cheio; com som, a oitava voz entra mais baixo.
            if (playing >= 5) Assert.Less(audio.LastGain, 0.85f);
            else Assert.AreEqual(1f, audio.LastGain, 1e-4f);
            audio.Play(Cue.MissionDone);
            Assert.AreEqual(1f, audio.LastGain, 1e-4f, "som importante passa inteiro");
            audio.Play(Cue.ConfettiPop);
            Assert.LessOrEqual(audio.LastGain, SynthAudio.Trim(Cue.ConfettiPop) + 1e-4f, "o estouro mais forte da biblioteca sai cortado");
            audio.Duck = true;
            yield return new WaitForSeconds(0.6f);
            audio.Play(Cue.Float, Vector3.zero);
            Assert.Less(audio.LastGain, 1f, "com alguém narrando, o efeito do mundo cede");
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator PerderCoracaoEFicarSemTemSom()
        {
            var game = new GameContext();
            var audio = SynthAudio.Create(game, null);
            game.Events.Publish(new LivesChanged { Left = 3, Max = 3 });
            Assert.AreNotEqual(Cue.HeartLost, audio.LastCue, "encher os corações não faz som de perda");
            game.Events.Publish(new LivesChanged { Left = 2, Max = 3 });
            Assert.AreEqual(Cue.HeartLost, audio.LastCue);
            game.Events.Publish(new LivesChanged { Left = 3, Max = 3 });
            int played = audio.PlayedCount;
            game.Events.Publish(new LivesChanged { Left = 0, Max = 3 });
            Assert.AreEqual(played, audio.PlayedCount, "o último coração não toca o som de perda (tem o seu)");
            game.Events.Publish(new OutOfLives { Max = 3 });
            Assert.AreEqual(Cue.OutOfHearts, audio.LastCue);
            yield return null;
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator BichoTemVozAoEntrarNaBolhaENoCercadinho()
        {
            var game = TestKit.Game(out var player, out _);
            var sound = new RecordingAudio();
            game.Audio = sound;
            var floor = TestKit.Floor();
            CaptureMechanics.Register(game.Mechanics);
            var go = game.Mechanics.Spawn("creature", TestKit.At(game, new Vector3(0f, 0f, 3f), "species=duck;roam=1"));
            var creature = go.GetComponent<Creature>();
            yield return null;
            creature.Bubble(player.Body);
            Assert.AreEqual(1, sound.Count(Cue.CreatureDuckCaught));
            creature.Deliver(new Vector3(0f, 0f, 6f), 2f);
            Assert.AreEqual(1, sound.Count(Cue.CreatureDuckHappy));
            Object.Destroy(go);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator BichoLivreChamaDeVezEmQuandoSoComACriancaPerto()
        {
            var game = TestKit.Game(out var player, out _);
            var sound = new RecordingAudio();
            game.Audio = sound;
            var floor = TestKit.Floor();
            CaptureMechanics.Register(game.Mechanics);
            var near = game.Mechanics.Spawn("creature", TestKit.At(game, new Vector3(0f, 0f, 4f), "species=frog;roam=1"));
            var far = game.Mechanics.Spawn("creature", TestKit.At(game, new Vector3(25f, 0f, 25f), "species=goat;roam=1"));
            yield return null;
            // 15 s de vida de bicho sem esperar 15 s de teste (o primeiro chamado sai em no máximo 14 s).
            for (int i = 0; i < 240; i++)
            {
                near.SendMessage("UpdateFree", 0.0625f);
                far.SendMessage("UpdateFree", 0.0625f);
            }
            Assert.GreaterOrEqual(sound.Count(Cue.CreatureFrogCall), 1, "o sapo perto chama");
            Assert.AreEqual(0, sound.Count(Cue.CreatureGoatCall), "a cabra longe fica quieta");
            Object.Destroy(near);
            Object.Destroy(far);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
