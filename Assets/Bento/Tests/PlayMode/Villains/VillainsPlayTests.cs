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
    /// <summary>Vilões do pega-pega: perseguidor, ronda e ladrão. Ninguém se machuca.</summary>
    public class VillainsPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _floor;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(0f, 0f, 60f));
            _floor = TestKit.Floor(160f);
            VillainMechanics.Register(_game.Mechanics);
            NightMechanics.Register(_game.Mechanics);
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

        private void PlayerAt(float x, float z) => _player.Teleport(new Vector3(x, 0f, z), 0f);

        private static float Dist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return (a - b).magnitude; }

        [UnityTest]
        public IEnumerator Chaser_ignora_de_longe_e_corre_atras_depois_do_aviso()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero);
            PlayerAt(0f, 20f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(VillainState.Idle, villain.State);

            PlayerAt(0f, 6f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(VillainState.Idle, villain.State, "ainda no aviso");
            Assert.IsTrue(villain.Warning);

            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(VillainState.Chase, villain.State);
            var before = Dist(villain.transform.position, _player.Body.position);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Dist(villain.transform.position, _player.Body.position), before);
        }

        [UnityTest]
        public IEnumerator Pega_tira_tres_porcas_e_manda_a_crianca_de_volta()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero);
            _player.RespawnPoint = new Vector3(0f, 0f, 60f);
            PlayerAt(0f, 3f);
            _game.Inventory.Add("nut", 5);
            var caught = 0;
            var by = "";
            _game.Events.Subscribe<PlayerCaught>(e => { caught++; by = e.By; });

            yield return new WaitForSeconds(3f);

            Assert.AreEqual(1, caught);
            Assert.AreEqual("deer", by);
            Assert.AreEqual(1, _player.Respawns);
            Assert.AreEqual(2, _game.Inventory.Get("nut"));
            Assert.AreNotEqual(VillainState.Chase, villain.State);
        }

        [UnityTest]
        public IEnumerator Pega_com_duas_porcas_zera()
        {
            yield return null;
            Spawn<Villain>("chaser", Vector3.zero, "look=alien");
            _player.RespawnPoint = new Vector3(0f, 0f, 60f);
            PlayerAt(0f, 3f);
            _game.Inventory.Add("nut", 2);

            yield return new WaitForSeconds(3f);

            Assert.AreEqual(1, _player.Respawns);
            Assert.AreEqual(0, _game.Inventory.Get("nut"));
        }

        [UnityTest]
        public IEnumerator Bolha_encolhe_e_manda_para_a_mochila()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "hp=1");   // vida de um golpe só: aqui o assunto é a mochila
            PlayerAt(0f, 20f);
            var captured = 0;
            _game.Events.Subscribe<VillainCaptured>(e => captured++);
            Assert.IsTrue(villain.Answers("collect:villain"));
            ((IBubbleTarget)villain).OnBubbleHit();
            Assert.AreEqual(VillainState.Captured, villain.State);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, captured);
            Assert.IsTrue(villain == null, "some depois de encolher");
            Assert.AreEqual(1, _game.Inventory.Get("villain"));
            Assert.AreEqual(1, _game.Inventory.Get("villain:deer"));
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Pisao_na_cabeca_captura_e_da_quique()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "hp=1");   // vida de um golpe só: aqui o assunto é o pisão
            yield return null;
            // Caindo em cima da cabeça dele.
            _player.Grounded = false;
            _player.Velocity = new Vector3(0f, -6f, 0f);
            _player.Teleport(new Vector3(0f, 1.6f, 0f), 0f);
            _player.Velocity = new Vector3(0f, -6f, 0f);
            for (var y = 2.2f; y > 0.6f && villain != null && villain.State != VillainState.Captured; y -= 0.1f)
            {
                _player.Body.position = new Vector3(0f, y, 0f);
                yield return null;
            }
            Assert.AreEqual(VillainState.Captured, villain.State);
            Assert.Greater(_player.LastLaunch.y, 5f, "quique para cima");
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Bolha_prende_por_quatro_segundos_e_nao_pega()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "hp=2");
            PlayerAt(0f, 20f);
            yield return null;
            ((IBubbleTarget)villain).OnBubbleHit();
            Assert.AreEqual(VillainState.Stunned, villain.State);

            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(VillainState.Stunned, villain.State);
            yield return new WaitForSeconds(1f);
            Assert.AreNotEqual(VillainState.Stunned, villain.State);

            PlayerAt(0f, 6f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(VillainState.Chase, villain.State);
            Assert.Greater(villain.transform.position.z, 0.5f, "voltou a se mexer");
        }

        [UnityTest]
        public IEnumerator Bolha_de_verdade_acerta_o_vilao()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "hp=2");
            PlayerAt(0f, 40f);
            BubbleProjectile.Launch(_game, null, new Vector3(0f, 0.9f, 6f), Vector3.back, null);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(VillainState.Stunned, villain.State);
        }

        [UnityTest]
        public IEnumerator Atordoado_nao_pega()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "hp=2");
            PlayerAt(0f, 0.5f);
            var caught = 0;
            _game.Events.Subscribe<PlayerCaught>(e => caught++);
            ((IBubbleTarget)villain).OnBubbleHit();

            yield return new WaitForSeconds(3f);

            Assert.AreEqual(VillainState.Stunned, villain.State);
            Assert.AreEqual(0, caught);
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Barrigada_perto_atordoa_e_longe_nao()
        {
            yield return null;
            var near = Spawn<Villain>("chaser", Vector3.zero, "hp=2");
            var far = Spawn<Villain>("chaser", new Vector3(30f, 0f, 0f), "hp=2");
            _game.Events.Publish(new ActionMove { Kind = "pound", Position = new Vector3(0f, 0f, 2f), Power = 1f });
            _game.Events.Publish(new ActionMove { Kind = "pound", Position = new Vector3(35f, 0f, 0f), Power = 1f });
            Assert.AreEqual(VillainState.Stunned, near.State);
            Assert.AreNotEqual(VillainState.Stunned, far.State);

            yield return new WaitForSeconds(2.3f);
            Assert.AreNotEqual(VillainState.Stunned, near.State, "barrigada prende só 2 s");
        }

        [UnityTest]
        public IEnumerator Luz_segura_impede_a_perseguicao()
        {
            yield return null;
            Spawn<Campfire>("campfire", new Vector3(0f, 0f, 6f));
            var villain = Spawn<Villain>("chaser", Vector3.zero, "sight=12");
            PlayerAt(0f, 6f);

            yield return new WaitForSeconds(1.5f);

            Assert.AreEqual(VillainState.Idle, villain.State);
            Assert.IsFalse(villain.Warning);
        }

        [UnityTest]
        public IEnumerator Vilao_para_na_borda_da_luz()
        {
            yield return null;
            var fire = Spawn<Campfire>("campfire", new Vector3(0f, 0f, 5f));
            var villain = Spawn<Villain>("chaser", Vector3.zero, "sight=12");
            PlayerAt(0f, 9f);
            var closest = float.MaxValue;
            for (var t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                closest = Mathf.Min(closest, Dist(villain.transform.position, fire.transform.position));
                yield return null;
            }

            Assert.GreaterOrEqual(closest, fire.LightRadius - 0.01f, "nunca entra na luz");
            Assert.AreEqual(VillainState.Chase, villain.State);
            Assert.Less(Dist(villain.transform.position, fire.transform.position), fire.LightRadius + 0.5f, "parou na borda");
        }

        [UnityTest]
        public IEnumerator Crianca_que_entra_na_luz_faz_o_vilao_desistir()
        {
            yield return null;
            var fire = Spawn<Campfire>("campfire", new Vector3(0f, 0f, 12f));
            var villain = Spawn<Villain>("chaser", Vector3.zero, "sight=14");
            PlayerAt(0f, 8f);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(VillainState.Chase, villain.State);

            PlayerAt(0f, 12f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(VillainState.Return, villain.State);
            Assert.GreaterOrEqual(Dist(villain.transform.position, fire.transform.position), fire.LightRadius);
        }

        [UnityTest]
        public IEnumerator Leash_manda_o_vilao_de_volta_para_casa()
        {
            yield return null;
            var villain = Spawn<Villain>("chaser", Vector3.zero, "leash=5");
            PlayerAt(0f, 8f);
            var returned = false;
            for (var t = 0f; t < 4f && !returned; t += Time.deltaTime)
            {
                returned = villain.State == VillainState.Return;
                yield return null;
            }
            Assert.IsTrue(returned, "passou do leash e desistiu");
            Assert.Greater(Dist(villain.transform.position, villain.Home), 4.5f);

            var home = false;
            for (var t = 0f; t < 5f && !home; t += Time.deltaTime)
            {
                home = Dist(villain.transform.position, villain.Home) < 0.5f;
                yield return null;
            }
            Assert.IsTrue(home, "voltou para casa");
        }

        [UnityTest]
        public IEnumerator Patrol_percorre_os_pontos_em_ordem()
        {
            yield return null;
            var villain = Spawn<Villain>("patrol", Vector3.zero, "path=4,0|4,4|0,4");
            var points = new[] { new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 4f), new Vector3(0f, 0f, 4f) };
            var visited = new List<int>();
            for (var t = 0f; t < 7.5f; t += Time.deltaTime)
            {
                for (var i = 0; i < points.Length; i++)
                    if (Dist(villain.transform.position, points[i]) < 0.4f && (visited.Count == 0 || visited[visited.Count - 1] != i))
                        visited.Add(i);
                yield return null;
            }
            Assert.GreaterOrEqual(visited.Count, 3);
            Assert.AreEqual(new[] { 0, 1, 2 }, visited.GetRange(0, 3).ToArray());
            Assert.AreEqual(VillainState.Idle, villain.State);
        }

        [UnityTest]
        public IEnumerator Ladrao_foge_larga_a_peca_e_a_crianca_recupera()
        {
            yield return null;
            var thief = Spawn<Thief>("thief", Vector3.zero, "steal=gear;camp=0,-20");
            var collected = 0;
            _game.Events.Subscribe<Collected>(e => { if (e.Kind == "gear") collected++; });
            PlayerAt(0f, 20f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(ThiefState.Guard, thief.State);
            Assert.IsTrue(thief.Answers("collect:gear"));

            PlayerAt(0f, 5f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(ThiefState.Flee, thief.State);
            Assert.Less(thief.transform.position.z, -1.5f, "fugiu para o acampamento");

            _game.Events.Publish(new ActionMove { Kind = "pound", Position = thief.transform.position, Power = 1f });
            Assert.AreEqual(ThiefState.Stunned, thief.State);
            Assert.IsTrue(thief.Dropped);
            Assert.IsFalse(thief.Recovered);
            Assert.AreEqual(0, collected);

            _player.Teleport(thief.LootPosition, 0f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, collected);
            Assert.IsTrue(thief.Recovered);
            Assert.IsFalse(thief.Answers("collect:gear"));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, collected, "só uma vez");
        }

        [UnityTest]
        public IEnumerator Ladrao_para_para_descansar_a_cada_oito_metros()
        {
            yield return null;
            var thief = Spawn<Thief>("thief", Vector3.zero, "camp=0,-30");
            PlayerAt(0f, 5f);
            yield return new WaitForSeconds(2.6f);   // corre ~8 m em 2,3 s e para
            var stoppedAt = thief.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(ThiefState.Flee, thief.State);
            Assert.Less(Dist(stoppedAt, thief.transform.position), 0.3f, "parado descansando");
        }

        [UnityTest]
        public IEnumerator Nenhuma_peca_de_vilao_tem_colisor()
        {
            yield return null;
            foreach (var look in new[] { "deer", "hooded", "alien", "rival" })
            {
                var villain = Spawn<Villain>("chaser", new Vector3(10f, 0f, 0f), "look=" + look);
                Assert.AreEqual(0, villain.GetComponentsInChildren<Collider>(true).Length, look);

                var root = new GameObject("LookRoot").transform;
                _extra.Add(root.gameObject);
                var built = VillainLook.Build(root, look);
                Assert.That(built.PartCount, Is.InRange(10, 18), look);
            }
            var thief = Spawn<Thief>("thief", new Vector3(-10f, 0f, 0f));
            Assert.AreEqual(0, thief.GetComponentsInChildren<Collider>(true).Length);
        }
    }
}
