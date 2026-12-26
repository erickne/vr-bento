using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 124: a fala que ensina toca uma vez por perfil e fica salva ao COMEÇAR; não volta ao tentar de novo.</summary>
    public class Chiado124FalasTests
    {
        [UnityTest]
        public IEnumerator Chiado124_fala_de_ensino_toca_uma_vez_e_fica_salva_ao_comecar()
        {
            var game = TestKit.Game(out var player, out _);
            var heard = new System.Collections.Generic.HashSet<string>();
            var voice = BipeVoice.Attach(game, null);
            voice.IsHeard = heard.Contains;
            voice.MarkHeard = k => heard.Add(k);
            voice.Say("start", true);
            Assert.AreEqual(1, voice.SpokenCount);
            Assert.IsTrue(heard.Contains("voice:start"), "ficou salva assim que começou");
            // outra visita à fase (o relógio de repetição já passou): não fala de novo
            var again = BipeVoice.Attach(game, null);
            again.IsHeard = heard.Contains;
            again.MarkHeard = k => heard.Add(k);
            again.Say("start", true);
            Assert.AreEqual(0, again.SpokenCount);
            // fala que só reage ao que a criança fez continua tocando
            Assert.IsFalse(BipeVoice.IsTeaching("caught"));
            Assert.IsTrue(BipeVoice.IsTeaching("nuts"));
            yield return null;
            Object.Destroy(voice.gameObject);
            Object.Destroy(again.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
