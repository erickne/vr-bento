using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Peças que eram mudas (cartão 97, rodada 3): esteira faz "tec-tec" com a criança perto, plataforma faz "vuum" ao sair.</summary>
    public class EfeitosSonsPlayTests
    {
        [UnityTest]
        public IEnumerator Efeitos_sons_esteira_toca_perto_e_cala_longe()
        {
            var kit = new ChallengesKit();
            var audio = new RecordingAudio();
            kit.Game.Audio = audio;
            kit.Spawn<Conveyor>("conveyor", Vector3.zero, "length=8;speed=2");
            kit.Stand(new Vector3(40f, 0.5f, 0f));
            yield return ChallengesKit.Seconds(0.8f);
            Assert.AreEqual(0, audio.Count(Cue.Conveyor), "longe: calada");
            kit.Stand(new Vector3(3f, 0.5f, 4f));
            yield return ChallengesKit.Seconds(1.3f);
            Assert.GreaterOrEqual(audio.Count(Cue.Conveyor), 2, "perto: tec-tec repetido");
            kit.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Efeitos_sons_plataforma_faz_vuum_ao_sair_da_parada()
        {
            var kit = new ChallengesKit();
            var audio = new RecordingAudio();
            kit.Game.Audio = audio;
            kit.Spawn<LiftPads>("liftpads", Vector3.zero, "n=1;height=2;period=2");
            kit.Stand(new Vector3(2f, 0.5f, 0f));
            yield return ChallengesKit.Seconds(2.2f);
            Assert.GreaterOrEqual(audio.Count(Cue.Lift), 1);
            kit.Dispose();
            yield return null;
        }
    }
}
