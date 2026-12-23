using System;
using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Zuca, o rival de corrida: espera, pulinhos, corrida disputável, vitória da criança e dele.</summary>
    public class RivalPlayTests
    {
        // Chegada 10 m à frente do começo; speed alto para os testes ficarem curtos.
        private const string RaceArgs = "path=0,10;speed=8;start=5;id=corrida";

        private sealed class CountingAudio : IAudio
        {
            public int MissionSteps;
            public void Play(string cue, Vector3? at = null, float volume = 1f)
            {
                if (cue == Cue.MissionStep) MissionSteps++;
            }
        }

        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _floor;
        private GameObject _racerObject;
        private CountingAudio _audio;
        private int _won;
        private int _lost;
        private int _collected;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(0f, 0f, 60f));
            _audio = new CountingAudio();
            _game.Audio = _audio;
            _floor = TestKit.Floor(160f);
            BasicMechanics.Register(_game.Mechanics);
            RivalMechanics.Register(_game.Mechanics);
            _won = _lost = _collected = 0;
            _game.Events.Subscribe<Signal>(s =>
            {
                if (s.Name == "corrida_won") _won++;
                if (s.Name == "corrida_lost") _lost++;
            });
            _game.Events.Subscribe<Collected>(c => _collected++);
        }

        [TearDown]
        public void TearDown()
        {
            if (_racerObject != null) UnityEngine.Object.Destroy(_racerObject);
            UnityEngine.Object.Destroy(_floor);
            UnityEngine.Object.Destroy(_game.LevelRoot.gameObject);
            UnityEngine.Object.Destroy(_player.Body.gameObject);
        }

        private Racer SpawnRacer(string args = RaceArgs)
        {
            _racerObject = _game.Mechanics.Spawn("racer", TestKit.At(_game, Vector3.zero, args));
            return _racerObject.GetComponent<Racer>();
        }

        private void PlayerAt(float x, float z) => _player.Teleport(new Vector3(x, 0f, z), 0f);

        private static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return (a - b).magnitude; }

        // Espera em tempo de jogo até a condição valer; falha se passar de maxS.
        private static IEnumerator Until(Func<bool> condition, float maxS, string what)
        {
            var end = Time.time + maxS;
            while (!condition())
            {
                Assert.Less(Time.time, end, "demorou demais: " + what);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Fica_parado_esperando_enquanto_a_crianca_esta_longe()
        {
            yield return null;
            var racer = SpawnRacer();
            var start = racer.transform.position;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(RacerState.Waiting, racer.State);
            Assert.Less(Flat(racer.transform.position, start), 0.01f);
            Assert.IsFalse(racer.Friend);
        }

        [UnityTest]
        public IEnumerator Da_tres_pulinhos_e_depois_corre_pelo_caminho()
        {
            yield return null;
            var racer = SpawnRacer("path=0,10;speed=3.6;start=5;id=corrida");
            PlayerAt(3f, 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(RacerState.Ready, racer.State);
            yield return new WaitForSeconds(1.0f);
            Assert.AreEqual(RacerState.Ready, racer.State, "ainda nos pulinhos");

            yield return Until(() => racer.State == RacerState.Racing, 1f, "começar a correr");
            Assert.AreEqual(3, _audio.MissionSteps, "um som por pulinho");
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(racer.transform.position.z, 1f, "ele corre para a chegada, em +z");
        }

        [UnityTest]
        public IEnumerator Para_e_espera_quando_a_crianca_fica_quinze_metros_atras()
        {
            yield return null;
            var racer = SpawnRacer("path=0,60;speed=8;start=5;id=corrida");
            PlayerAt(3f, 0f);
            yield return Until(() => racer.State == RacerState.Racing, 3f, "começar a correr");
            yield return new WaitForSeconds(0.3f);
            PlayerAt(0f, racer.transform.position.z - 15f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(racer.WaitingForChild);
            var stopped = racer.transform.position;
            yield return new WaitForSeconds(0.6f);
            Assert.Less(Flat(racer.transform.position, stopped), 0.05f, "esperou parado");
            Assert.AreEqual(RacerState.Racing, racer.State);

            PlayerAt(0f, racer.transform.position.z - 6f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(racer.WaitingForChild);
            Assert.Greater(racer.transform.position.z, stopped.z + 1f, "voltou a correr");
        }

        [UnityTest]
        public IEnumerator Crianca_na_chegada_primeiro_ganha_e_o_Zuca_vira_amigo_com_cinco_porcas()
        {
            yield return null;
            var racer = SpawnRacer();
            Assert.IsTrue(racer.Answers("signal:corrida_won"));
            PlayerAt(3f, 0f);
            yield return Until(() => racer.State == RacerState.Racing, 3f, "começar a correr");

            _player.Teleport(racer.GoalPosition, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(RacerState.Won, racer.State);
            Assert.AreEqual(1, _won);
            Assert.AreEqual(0, _lost);
            Assert.IsFalse(racer.Answers("signal:corrida_won"), "a seta não aponta mais depois da vitória");

            // Longe das porcas, para o imã e o toque não as pegarem antes da contagem.
            PlayerAt(8f, 0f);
            yield return Until(() => racer.Friend, 6f, "virar amigo");
            Assert.AreEqual(5, _game.LevelRoot.GetComponentsInChildren<Nut>().Length);
            Assert.AreEqual(0, _collected);

            yield return new WaitForSeconds(4f);
            var gap = Flat(racer.transform.position, _player.Body.position);
            Assert.That(gap, Is.InRange(2.5f, 3.8f), "segue a 3 m, sem encostar");
            Assert.AreEqual(1, _won, "o sinal sai uma vez só");
        }

        [UnityTest]
        public IEnumerator Zuca_na_chegada_primeiro_comemora_e_volta_ao_comeco_para_outra_corrida()
        {
            yield return null;
            var racer = SpawnRacer();
            PlayerAt(3f, 0f);
            yield return Until(() => racer.State == RacerState.Racing, 3f, "começar a correr");
            // De lado, perto o bastante para a corrida valer e longe do começo para não reiniciar sozinha.
            PlayerAt(6.5f, 0f);

            yield return Until(() => racer.State == RacerState.Lost, 4f, "chegar primeiro");
            Assert.AreEqual(1, _lost);
            Assert.AreEqual(0, _won);
            Assert.IsFalse(racer.Friend);
            Assert.IsTrue(racer.Answers("signal:corrida_won"), "a criança ainda pode ganhar");

            yield return Until(() => racer.State == RacerState.Waiting, 6f, "voltar ao começo");
            Assert.Less(Flat(racer.transform.position, Vector3.zero), 0.5f);
            Assert.AreEqual(1, _lost);
            Assert.AreEqual(0, _game.LevelRoot.GetComponentsInChildren<Nut>().Length);
        }
    }
}
