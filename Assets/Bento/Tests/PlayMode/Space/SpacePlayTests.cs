using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>As peças da Viagem ao espaço pedem ao jogador o que prometem, e só quando devem (criança de mentira).</summary>
    public class SpacePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            SpaceMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private void Stand(Vector3 at) => _player.Teleport(at, 0f);

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        [Test]
        public void SpacePecasEstaoRegistradas()
        {
            foreach (var name in new[] { "lowgravity", "jetpack", "fuelpad", "sticky", "bouncy", "crystal", "firestone", "candy" })
                Assert.IsTrue(_game.Mechanics.Has(name), name);
        }

        [UnityTest]
        public IEnumerator SpaceLowGravity_PedeGravidadeDaLuaSoDentro()
        {
            Spawn("lowgravity", Vector3.zero, "size=4x4");
            Stand(new Vector3(2f, 3f, -2f)); // dentro (meio-lado 4 m), no ar
            yield return Frames(3);
            Assert.AreEqual(0.3f, _player.GravityScale, 0.001f);
            Assert.Greater(_player.GravityRequests, 0);

            Stand(new Vector3(5f, 0f, 0f));
            yield return Frames(1);
            var seen = _player.GravityRequests;
            yield return Frames(3);
            Assert.AreEqual(seen, _player.GravityRequests, "fora da zona ninguém pede gravidade");
        }

        [UnityTest]
        public IEnumerator SpaceLowGravity_ZonaRedondaEGravidadePropria()
        {
            Spawn("lowgravity", Vector3.zero, "radius=3;g=0.5");
            Stand(new Vector3(2.5f, 0f, 0f));
            yield return Frames(2);
            Assert.AreEqual(0.5f, _player.GravityScale, 0.001f);
            Stand(new Vector3(2.5f, 0f, 2.5f)); // 3,5 m do centro
            yield return Frames(1);
            var seen = _player.GravityRequests;
            yield return Frames(2);
            Assert.AreEqual(seen, _player.GravityRequests);
        }

        [UnityTest]
        public IEnumerator SpaceJetpack_SoEmpurraDepoisDePegoENoAr()
        {
            var go = Spawn("jetpack", new Vector3(4f, 0f, 0f));
            var pack = go.GetComponent<Jetpack>();
            var collected = "";
            _game.Events.Subscribe<Collected>(e => collected = e.Kind);
            Assert.IsTrue(pack.Answers("collect:jetpack"));

            // Antes de pegar: no ar com pulo segurado, nada.
            _player.Grounded = false;
            _input.Held = new InputFrame { JumpHeld = true };
            yield return Frames(3);
            Assert.AreEqual(0, _player.ThrustRequests);

            Stand(new Vector3(4f, 0f, 0f));
            yield return Frames(2);
            Assert.IsTrue(pack.Taken);
            Assert.AreEqual("jetpack", collected);
            Assert.IsFalse(pack.Answers("collect:jetpack"));
            Assert.AreEqual(0, go.transform.childCount, "a mochila foi para as costas");

            yield return Frames(3);
            Assert.Greater(_player.ThrustRequests, 0);
            Assert.AreEqual(22f, _player.Thrust, 0.001f);
            Assert.IsTrue(pack.Firing, "chama acesa com o pulo segurado no ar");

            // No chão, o jato não pede nada.
            _player.Grounded = true;
            yield return Frames(1);
            var seen = _player.ThrustRequests;
            yield return Frames(3);
            Assert.AreEqual(seen, _player.ThrustRequests);
            Assert.IsFalse(pack.Firing);
        }

        [UnityTest]
        public IEnumerator SpaceJetpack_TanqueAcabaEEncheNoChao()
        {
            var pack = Spawn("jetpack", Vector3.zero, "tank=0.3").GetComponent<Jetpack>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Assert.IsTrue(pack.Taken);

            _player.Grounded = false;
            _input.Held = new InputFrame { JumpHeld = true };
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, pack.Fuel, 0.001f, "tanque vazio depois de 0,3 s de jato");
            var seen = _player.ThrustRequests;
            yield return Frames(3);
            Assert.AreEqual(seen, _player.ThrustRequests, "sem combustível, sem empuxo");
            Assert.IsFalse(pack.Firing);

            // Encostar no chão um instante não basta; meio segundo enche.
            _player.Grounded = true;
            yield return Frames(2);
            Assert.AreEqual(0f, pack.Fuel, 0.001f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(pack.TankSeconds, pack.Fuel, 0.001f);
        }

        [UnityTest]
        public IEnumerator SpaceJetpack_SubindoRapidoNaoGastaTanque()
        {
            var pack = Spawn("jetpack", Vector3.zero, "tank=1").GetComponent<Jetpack>();
            Stand(Vector3.zero);
            yield return Frames(2);
            _player.Grounded = false;
            _player.Velocity = new Vector3(0f, 9f, 0f); // começo do pulo, acima do teto do jato
            _input.Held = new InputFrame { JumpHeld = true };
            yield return Frames(5);
            Assert.AreEqual(1f, pack.Fuel, 0.001f);
            Assert.IsFalse(pack.Firing);
        }

        [UnityTest]
        public IEnumerator SpaceFuelPad_EncheOTanqueNaHora()
        {
            var pack = Spawn("jetpack", new Vector3(-6f, 0f, 0f), "tank=0.2").GetComponent<Jetpack>();
            var pad = Spawn("fuelpad", new Vector3(6f, 0f, 0f)).GetComponent<FuelPad>();
            Stand(new Vector3(-6f, 0f, 0f));
            yield return Frames(2);
            _player.Grounded = false;
            _input.Held = new InputFrame { JumpHeld = true };
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(0f, pack.Fuel, 0.001f);

            Stand(new Vector3(6f, 0f, 0f)); // pousa no pad, ainda "no ar" para o tanque do chão não contar
            yield return Frames(2);
            Assert.Greater(pad.Refills, 0);
            Assert.AreEqual(pack.TankSeconds, pack.Fuel, 0.001f);
        }

        [UnityTest]
        public IEnumerator SpaceSticky_LentoEPuloBaixoSoEmCima()
        {
            Spawn("sticky", Vector3.zero, "size=2x2");
            Stand(Vector3.zero);
            yield return Frames(3);
            Assert.AreEqual(0.4f, _player.TerrainSpeed, 0.001f);
            Assert.AreEqual(0.45f, _player.TerrainJump, 0.001f);
            Stand(new Vector3(3f, 0f, 0f));
            yield return Frames(1);
            var seen = _player.TerrainRequests;
            yield return Frames(3);
            Assert.AreEqual(seen, _player.TerrainRequests);
        }

        [UnityTest]
        public IEnumerator SpaceBouncy_QuicaSozinhoNaAlturaFixa()
        {
            var jelly = Spawn("bouncy", Vector3.zero, "size=2x2;height=5").GetComponent<Bouncy>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Assert.AreEqual(1, jelly.Bounces, "quica sem apertar nada");
            Assert.AreEqual(Mathf.Sqrt(2f * 25f * 5f), _player.LastLaunch.y, 0.01f);

            // Subindo (depois do quique) não quica de novo.
            _player.Grounded = false;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, jelly.Bounces);
            // Pousou: quica outra vez, na mesma altura.
            _player.Velocity = new Vector3(0f, -3f, 0f);
            yield return Frames(2);
            Assert.AreEqual(2, jelly.Bounces);
            Assert.AreEqual(Mathf.Sqrt(2f * 25f * 5f), _player.LastLaunch.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator SpaceBouncy_AlturaFicaEntreTresESeis()
        {
            var low = Spawn("bouncy", Vector3.zero, "height=1").GetComponent<Bouncy>();
            var high = Spawn("bouncy", new Vector3(10f, 0f, 0f), "height=20").GetComponent<Bouncy>();
            Assert.AreEqual(3f, low.Height);
            Assert.AreEqual(6f, high.Height);
            Stand(new Vector3(20f, 0f, 0f));
            yield return Frames(2);
            Assert.AreEqual(0, low.Bounces + high.Bounces, "longe ninguém quica");
        }

        [UnityTest]
        public IEnumerator SpaceTesouros_SaoColetaveisDoTipoCerto()
        {
            var kinds = new System.Collections.Generic.List<string>();
            _game.Events.Subscribe<Collected>(e => kinds.Add(e.Kind));
            var names = new[] { "crystal", "firestone", "candy" };
            for (var i = 0; i < names.Length; i++)
            {
                var go = Spawn(names[i], new Vector3(i * 6f, 0f, 0f));
                Assert.IsTrue(go.GetComponent<Collectible>().Answers("collect:" + names[i]), names[i]);
            }
            yield return null;
            for (var i = 0; i < names.Length; i++)
            {
                Stand(new Vector3(i * 6f, 0f, 0f));
                yield return Frames(3);
            }
            CollectionAssert.AreEqual(names, kinds);
        }
    }
}
