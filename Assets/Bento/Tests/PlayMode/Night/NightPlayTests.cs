using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Peças da Noite na Floresta: fogueira, cervo, encapuzado e disco voador.</summary>
    public class NightPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _floor;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(0f, 0f, 30f));
            _floor = TestKit.Floor(120f);
            NightMechanics.Register(_game.Mechanics);
            CaptureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private T Spawn<T>(string name, Vector3 at, string args = "") where T : MechanicBehaviour
        {
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            _extra.Add(go);
            return go.GetComponent<T>();
        }

        [UnityTest]
        public IEnumerator Fogueira_gasta_lenha_e_cresce()
        {
            yield return null;
            var fire = Spawn<Campfire>("campfire", Vector3.zero);
            var before = fire.LightRadius;
            var collected = 0;
            _game.Events.Subscribe<Collected>(e => { if (e.Kind == "fire") collected++; });
            _game.Inventory.Add("wood", 3);
            _player.Teleport(new Vector3(1f, 0f, 0f), 0f);

            yield return new WaitForSeconds(1.5f);

            Assert.AreEqual(3, fire.Fed);
            Assert.AreEqual(0, _game.Inventory.Get("wood"));
            Assert.AreEqual(3, collected);
            Assert.Greater(fire.LightRadius, before);
        }

        [UnityTest]
        public IEnumerator Fogueira_forte_avisa_uma_vez()
        {
            yield return null;
            var fire = Spawn<Campfire>("campfire", Vector3.zero, "need=2");
            var signals = 0;
            _game.Events.Subscribe<Signal>(e => { if (e.Name == "fire_strong") signals++; });
            _game.Inventory.Add("wood", 5);
            _player.Teleport(new Vector3(1f, 0f, 0f), 0f);

            yield return new WaitForSeconds(1.5f);

            Assert.IsTrue(fire.Strong);
            Assert.AreEqual(2, fire.Fed);
            Assert.AreEqual(1, signals);
            Assert.AreEqual(3, _game.Inventory.Get("wood"));
        }

        [UnityTest]
        public IEnumerator Fogueira_guia_depende_da_lenha()
        {
            yield return null;
            var fire = Spawn<Campfire>("campfire", Vector3.zero);
            Assert.IsFalse(fire.Answers("collect:fire"));
            Assert.AreEqual("collect:wood", fire.NeedsFirst("collect:fire"));
            _game.Inventory.Add("wood", 1);
            Assert.IsTrue(fire.Answers("collect:fire"));
            Assert.IsNull(fire.NeedsFirst("collect:fire"));
        }

        [UnityTest]
        public IEnumerator Cervo_foge_para_o_esconderijo()
        {
            yield return null;
            var deer = Spawn<Hider>("hider", Vector3.zero, "spots=6:0|6:6");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, deer.Found);

            _player.Teleport(new Vector3(0f, 0f, 1f), 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(1, deer.Found);
            Assert.IsTrue(deer.Running);

            _player.Teleport(new Vector3(0f, 0f, 30f), 0f);
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(deer.Running);
            Assert.Less(Vector3.Distance(deer.transform.position, new Vector3(6f, 0f, 0f)), 0.5f);
        }

        [UnityTest]
        public IEnumerator Cervo_vira_amigo_no_ultimo_esconderijo()
        {
            yield return null;
            var deer = Spawn<Hider>("hider", Vector3.zero, "spots=6:0|6:6;speed=20");
            var friends = 0;
            _game.Events.Subscribe<Signal>(e => { if (e.Name == "deer_friend") friends++; });

            var guard = 0;
            while (!deer.Friend && guard++ < 10)
            {
                _player.Teleport(deer.transform.position + new Vector3(0f, 0f, 1f), 0f);
                yield return null;
                yield return null;
                _player.Teleport(new Vector3(0f, 0f, 30f), 0f);
                yield return new WaitForSeconds(0.8f);
            }

            Assert.IsTrue(deer.Friend);
            Assert.AreEqual(3, deer.Found);
            Assert.AreEqual(2, deer.SpotCount);
            Assert.AreEqual(1, friends);
        }

        [UnityTest]
        public IEnumerator Encapuzado_vira_coelho_uma_vez()
        {
            yield return null;
            var ghost = Spawn<Hooded>("hooded", Vector3.zero);
            var masks = 0;
            _game.Events.Subscribe<Collected>(e => { if (e.Kind == "mask") masks++; });
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(ghost.Unmasked);

            _player.Teleport(new Vector3(0f, 0f, 0.5f), 0f);
            yield return new WaitForSeconds(1f);

            Assert.IsTrue(ghost.Unmasked);
            Assert.AreEqual(1, masks);
        }

        [UnityTest]
        public IEnumerator Disco_voador_recebe_so_alienigena()
        {
            yield return null;
            var saucer = Spawn<Saucer>("saucer", Vector3.zero, "radius=3");
            var alien = Spawn<Creature>("creature", new Vector3(20f, 0f, 0f), "species=alien;behavior=sleepy");
            var fox = Spawn<Creature>("creature", new Vector3(-20f, 0f, 0f), "species=fox;behavior=sleepy");
            string delivered = null;
            var count = 0;
            _game.Events.Subscribe<CreatureDelivered>(e => { delivered = e.Species; count++; });
            alien.Bubble(_player.Body);
            fox.Bubble(_player.Body);
            Assert.IsTrue(saucer.Answers("deliver:alien"));

            // Bichos na bolha seguem a criança: ela os leva até o disco.
            _player.Teleport(new Vector3(0f, 0f, 1f), 0f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1, saucer.Received);
            Assert.AreEqual("alien", delivered);
            Assert.AreEqual(1, count);
            Assert.AreEqual(CreatureState.Bubbled, fox.State);
        }

        [UnityTest]
        public IEnumerator Pecas_nao_tem_colisor()
        {
            yield return null;
            foreach (var name in new[] { "campfire", "hider", "hooded" })
            {
                var go = _game.Mechanics.Spawn(name, TestKit.At(_game, new Vector3(40f, 0f, 40f)));
                _extra.Add(go);
                Assert.AreEqual(0, go.GetComponentsInChildren<Collider>().Length, name);
            }
            // Cartão 62: o disco voador ganhou um só colisor, o topo de pisar (e nada mais).
            var saucer = _game.Mechanics.Spawn("saucer", TestKit.At(_game, new Vector3(40f, 0f, 40f)));
            _extra.Add(saucer);
            var colliders = saucer.GetComponentsInChildren<Collider>();
            Assert.AreEqual(1, colliders.Length, "saucer");
            Assert.IsFalse(colliders[0].isTrigger);
            Assert.Greater(colliders[0].bounds.min.y, 2f, "só lá em cima: embaixo do disco a criança passa");
        }
    }
}
