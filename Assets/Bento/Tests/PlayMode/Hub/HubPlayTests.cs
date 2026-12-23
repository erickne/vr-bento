using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>A nave como base: santuário dos bichos salvos e espelho do guarda-roupa.</summary>
    public class HubPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _made;
        private int _wardrobe;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(50f, 0f, 50f));
            HubMechanics.Register(_game.Mechanics);
            _wardrobe = 0;
            _game.Events.Subscribe<Signal>(s => { if (s.Name == "wardrobe") _wardrobe++; });
        }

        [TearDown]
        public void TearDown()
        {
            if (_made != null) Object.Destroy(_made);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string type, string args = "")
        {
            _made = _game.Mechanics.Spawn(type, TestKit.At(_game, Vector3.zero, args));
            return _made;
        }

        [UnityTest]
        public IEnumerator Duas_especies_e_um_vilao_viram_dois_bichos_e_um_vilao()
        {
            _game.Inventory.Set("album:bunny", 1);
            _game.Inventory.Set("album:goat", 3);
            _game.Inventory.Set("album:fox", 0);
            _game.Inventory.Set("villain:alien", 1);
            var sanctuary = Spawn("sanctuary", "radius=8").GetComponent<Sanctuary>();
            yield return null;
            Assert.AreEqual(2, sanctuary.Animals);
            Assert.AreEqual(1, sanctuary.Villains);
            // Os bichos não têm colisor: não atrapalham a criança nem a captura.
            Assert.AreEqual(0, sanctuary.GetComponentsInChildren<Collider>().Length);
        }

        [UnityTest]
        public IEnumerator Sem_nada_no_inventario_fica_vazio_sem_erro()
        {
            var sanctuary = Spawn("sanctuary").GetComponent<Sanctuary>();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, sanctuary.Animals);
            Assert.AreEqual(0, sanctuary.Villains);
        }

        [UnityTest]
        public IEnumerator Bichos_passeiam_dentro_do_raio()
        {
            _game.Inventory.Set("album:duck", 1);
            var sanctuary = Spawn("sanctuary", "radius=4").GetComponent<Sanctuary>();
            for (var i = 0; i < 60; i++)
            {
                yield return null;
                foreach (Transform child in sanctuary.transform)
                    if (child.name.StartsWith("Animal_"))
                        Assert.LessOrEqual(new Vector3(child.localPosition.x, 0f, child.localPosition.z).magnitude, 4f);
            }
        }

        [UnityTest]
        public IEnumerator Espelho_so_publica_com_a_crianca_perto_e_o_botao_apertado()
        {
            var mirror = Spawn("mirror").GetComponent<Mirror>();
            // Longe: apertar não faz nada e a estrela fica escondida.
            _input.Held.UsePressed = true;
            yield return null;
            yield return null;
            Assert.AreEqual(0, _wardrobe);
            Assert.IsFalse(mirror.StarVisible);

            // Perto, sem apertar: só a estrela aparece.
            _input.Held.UsePressed = false;
            _player.Teleport(new Vector3(0f, 0f, 1f), 0f);
            yield return null;
            yield return null;
            Assert.IsTrue(mirror.StarVisible);
            Assert.AreEqual(0, _wardrobe);

            // Perto e apertando: uma vez por aperto, mesmo que o botão fique valendo vários quadros.
            _input.Held.UsePressed = true;
            yield return null;
            yield return null;
            Assert.AreEqual(1, _wardrobe);
            _input.Held.UsePressed = false;
            yield return null;
            _input.Held.UsePressed = true;
            yield return null;
            Assert.AreEqual(2, _wardrobe);
        }
    }
}
