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
    /// <summary>Os elementos novos do cartão 60 (desafios, fogo, vento, objetos de mexer) fazem o que prometem.</summary>
    public class BiomesElementsPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private readonly List<string> _signals = new List<string>();
        private System.IDisposable _sub;
        private GameObject _floor;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            BiomeMechanics.Register(_game.Mechanics);
            _signals.Clear();
            _sub = _game.Events.Subscribe<Signal>(e => _signals.Add(e.Name));
        }

        [TearDown]
        public void TearDown()
        {
            _sub.Dispose();
            if (_floor != null) Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private T Spawn<T>(string name, Vector3 at, string args = "", float yaw = 0f) where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args, yaw)).GetComponent<T>();

        private void Stand(Vector3 at) => _player.Teleport(at, 0f);

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        // Aperta usar por um quadro (o objeto só conta a borda: solto, apertado).
        private IEnumerator Use()
        {
            _input.Held = default;
            yield return null;
            _input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            _input.Held = default;
            yield return null;
        }

        [Test]
        public void ElementsAreAllRegistered()
        {
            foreach (var name in ElementMechanics.Names) Assert.IsTrue(_game.Mechanics.Has(name), name);
        }

        [UnityTest]
        public IEnumerator Boulder_RollsOverWhoStaysOnTheTrack()
        {
            var ball = Spawn<Boulder>("boulder", Vector3.zero, "length=8;speed=8;period=4;r=1.2");
            Stand(new Vector3(0f, 0f, 5f));
            _player.RespawnPoint = new Vector3(0f, 0f, 5f); // volta para o mesmo lugar: conta quantas vezes
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(ball.Warning, "avisa antes de rolar");
            Assert.AreEqual(0, _player.Respawns, "o aviso não machuca");
            yield return new WaitForSeconds(2.1f);
            Assert.AreEqual(1, _player.Respawns, "a bola pega quem fica no trilho");
        }

        [UnityTest]
        public IEnumerator Boulder_MissesWhoHidesBesideThePillar()
        {
            Spawn<Boulder>("boulder", Vector3.zero, "length=8;speed=8;period=4;r=1.2;hide=5");
            Stand(new Vector3(-3.4f, 0f, 6f));
            yield return new WaitForSeconds(3.6f);
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator FallingTiles_ShakeDropAndComeBack()
        {
            var tiles = Spawn<FallingTiles>("droptiles", Vector3.zero, "n=3;w=2;delay=0.4;respawn=1");
            Stand(new Vector3(0f, 0f, 1f));
            yield return Frames(2);
            Assert.IsTrue(tiles.Shaking(0), "pisou, treme");
            Assert.IsFalse(tiles.Shaking(1));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(tiles.Fallen(0));
            Assert.IsFalse(tiles.Solid(0), "caída não segura");
            Stand(new Vector3(10f, 0f, 1f));
            yield return new WaitForSeconds(1.9f);
            Assert.IsTrue(tiles.Solid(0), "volta depois de respawn");
            Assert.IsTrue(tiles.Solid(2), "quem não foi pisada não caiu");
        }

        [UnityTest]
        public IEnumerator GapBridge_HasFloorOnBothHalvesAndAHoleInTheMiddle()
        {
            var bridge = Spawn<GapBridge>("gapbridge", new Vector3(0f, 3f, 0f), "length=10;gap=2");
            yield return null;
            Physics.SyncTransforms();
            Assert.AreEqual(new Vector2(4f, 6f), bridge.GapRange);
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 6f, 2f), Vector3.down, 5f), "primeira metade");
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 6f, 8f), Vector3.down, 5f), "segunda metade");
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 6f, 5f), Vector3.down, 5f), "buraco para pular");
        }

        [UnityTest]
        public IEnumerator FlameJets_WarnThenBurnWhoStandsOnTheJet()
        {
            var jets = Spawn<FlameJets>("flameline", Vector3.zero, "n=2;on=1;off=1.2");
            Stand(Vector3.zero);
            _player.RespawnPoint = Vector3.zero;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(jets.Warning(0), "brilha e solta faísca antes");
            Assert.IsFalse(jets.Burning(0));
            Assert.AreEqual(0, _player.Respawns);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(jets.Burning(0));
            Assert.AreEqual(1, _player.Respawns, "a chama acesa manda ao ponto seguro");
        }

        [UnityTest]
        public IEnumerator Torch_LightsWhenTheSignalArrives()
        {
            var torch = Spawn<Torch>("torch", Vector3.zero, "signal=porta");
            var brazier = Spawn<Brazier>("brazier", new Vector3(3f, 0f, 0f));
            yield return null;
            Assert.IsFalse(torch.Lit);
            Assert.IsTrue(brazier.Lit, "sem signal começa aceso");
            _game.Events.Publish(new Signal { Name = "porta" });
            yield return null;
            Assert.IsTrue(torch.Lit);
        }

        [UnityTest]
        public IEnumerator Gust_PushesSidewaysOnlyWhileBlowing()
        {
            var gust = Spawn<Gust>("gust", Vector3.zero, "length=8;width=4;force=4;on=1;off=1.5");
            Stand(new Vector3(0f, 0f, 4f));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(gust.Blowing);
            Assert.Greater(_player.Body.position.x, 1f, "empurra para +x");
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(gust.Blowing);
            var x = _player.Body.position.x;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(x, _player.Body.position.x, 0.001f, "parado não empurra");
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(gust.Warning, "avisa antes da próxima rajada");
        }

        [UnityTest]
        public IEnumerator SideWind_NeverStops()
        {
            var wind = Spawn<SideWind>("sidewind", Vector3.zero, "length=6;force=2");
            Stand(new Vector3(-1f, 0f, 3f));
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(wind.Blowing);
        }

        [UnityTest]
        public IEnumerator Whirlwind_CarriesUpAndAround()
        {
            var whirl = Spawn<Whirlwind>("whirlwind", Vector3.zero, "r=1.6;height=6;rise=5;spin=3");
            Stand(new Vector3(1f, 0f, 0f));
            yield return Frames(3);
            Assert.IsTrue(whirl.Inside);
            Assert.AreEqual(5f, _player.RiseSpeed, 0.001f, "sobe");
            Assert.Greater(Mathf.Abs(_player.Body.position.z), 0.001f, "gira em volta");
        }

        [UnityTest]
        public IEnumerator WindTunnels_SlowAgainstAndPushWithTheJump()
        {
            Spawn<HeadWind>("headwind", Vector3.zero, "length=6;width=3");
            Spawn<TailWind>("tailwind", new Vector3(10f, 0f, 0f), "length=6;width=3;force=4");
            Stand(new Vector3(0f, 0f, 3f));
            yield return Frames(3);
            Assert.AreEqual(0.6f, _player.TerrainSpeed, 0.001f, "vento contra deixa lento");
            Assert.Less(_player.Body.position.z, 3f, "e empurra para trás");
            Stand(new Vector3(10f, 1f, 2f));
            _player.Grounded = false;
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(_player.Body.position.z, 2.5f, "vento a favor empurra no ar");
        }

        [UnityTest]
        public IEnumerator Lever_OpensTheGate()
        {
            var lever = Spawn<Lever>("lever", Vector3.zero, "signal=porta");
            var gate = Spawn<Gate>("gate", new Vector3(0f, 0f, 5f), "signal=porta");
            Stand(new Vector3(0f, 0f, -1f));
            Assert.IsTrue(lever.Answers("signal:porta"));
            yield return Use();
            Assert.IsTrue(lever.Pulled);
            CollectionAssert.Contains(_signals, "porta");
            Assert.IsTrue(gate.Open);
            Assert.IsFalse(gate.GetComponent<BoxCollider>().enabled, "a grade sai do caminho");
            Assert.IsFalse(lever.Answers("signal:porta"));
        }

        [UnityTest]
        public IEnumerator Lever_FarAwayDoesNothing()
        {
            var lever = Spawn<Lever>("lever", Vector3.zero, "signal=porta");
            Stand(new Vector3(0f, 0f, -6f));
            yield return Use();
            Assert.IsFalse(lever.Pulled);
        }

        [UnityTest]
        public IEnumerator Crank_HoldingFillsAndSignals()
        {
            var crank = Spawn<Crank>("crank", Vector3.zero, "signal=ponte;seconds=0.6");
            Stand(new Vector3(0f, 0f, -1f));
            _input.Held = default;
            yield return null;
            _input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            _input.Held = new InputFrame { UseHeld = true };
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(crank.Progress, 0.2f);
            Assert.IsFalse(crank.Done);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(crank.Done);
            CollectionAssert.Contains(_signals, "ponte");
        }

        [UnityTest]
        public IEnumerator Button_PressedByChildOrPushedCrate()
        {
            _floor = TestKit.Floor();
            var button = Spawn<BigButton>("button", new Vector3(0f, 0f, 4f), "signal=porta");
            var crate = Spawn<PushCrate>("pushcrate", new Vector3(0f, 0f, 2f));
            Stand(new Vector3(0f, 0f, 4f));
            yield return Frames(2);
            Assert.IsTrue(button.Pressed);
            CollectionAssert.Contains(_signals, "porta");
            Stand(new Vector3(0f, 0f, 0.9f)); // encostada na caixa
            yield return Frames(2);
            Assert.IsFalse(button.Pressed);
            CollectionAssert.Contains(_signals, "porta:off");
            // Andar contra a caixa (sem apertar nada) empurra.
            _input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            yield return new WaitForSeconds(0.5f);
            _input.Held = default;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, crate.Pushes);
            Assert.AreEqual(4f, crate.transform.position.z, 0.01f, "anda uma casa para longe da criança");
            Assert.IsTrue(button.Pressed, "a caixa segura o botão");
        }

        [UnityTest]
        public IEnumerator Gong_RingsAndSignals()
        {
            var gong = Spawn<Gong>("gong", Vector3.zero);
            Stand(new Vector3(0f, 0f, -1.2f));
            yield return Use();
            Assert.AreEqual(1, gong.Rings);
            CollectionAssert.Contains(_signals, "gong");
        }

        [UnityTest]
        public IEnumerator Cannon_LoadFireAndHitTheTarget()
        {
            var cannon = Spawn<Cannon>("cannon", Vector3.zero, "signal=muro;aim=0,0,8");
            Stand(new Vector3(-1f, 0f, -0.5f));
            yield return Use();
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(cannon.Loaded);
            yield return Use();
            Assert.IsFalse(cannon.Loaded);
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(1, cannon.Hits);
            CollectionAssert.Contains(_signals, "muro");
        }

        [UnityTest]
        public IEnumerator Wheel_WaitsForTheSignalThenCarriesPlatforms()
        {
            var wheel = Spawn<Windmill>("windmill", Vector3.zero, "r=3;rpm=10;signal=vento");
            yield return null;
            var before = wheel.PlatformTop(0);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(wheel.Turning);
            Assert.AreEqual(before, wheel.PlatformTop(0));
            _game.Events.Publish(new Signal { Name = "vento" });
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(wheel.Turning);
            Assert.Greater((wheel.PlatformTop(0) - before).magnitude, 0.2f);
        }

        [UnityTest]
        public IEnumerator Wheel_RiderGoesAlong()
        {
            var wheel = Spawn<WaterWheel>("waterwheel", Vector3.zero, "r=3;rpm=10");
            yield return null;
            Stand(wheel.PlatformTop(0));
            var start = _player.Body.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater((_player.Body.position - start).magnitude, 0.2f);
            Assert.AreEqual(wheel.PlatformTop(0).y, _player.Body.position.y, 0.05f, "continua em cima da plataforma");
        }

        [UnityTest]
        public IEnumerator Lantern_RevealsTheHiddenPath()
        {
            var lantern = Spawn<Lantern>("lantern", Vector3.zero, "n=3;signal=luz");
            Stand(new Vector3(0f, 0f, -1f));
            yield return null;
            Assert.AreEqual(0, lantern.Solid);
            yield return Use();
            Assert.IsTrue(lantern.Lit);
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(3, lantern.Solid);
            CollectionAssert.Contains(_signals, "luz");
        }

        [UnityTest]
        public IEnumerator Quicksand_SinksTheDollAndJumpsPullItOut()
        {
            var sand = Spawn<Quicksand>("quicksand", Vector3.zero, "size=2x2");
            var doll = new GameObject("Doll").transform;
            doll.SetParent(_player.Body, false);
            Stand(Vector3.zero);
            yield return new WaitForSeconds(1f);
            Assert.Greater(sand.SinkDepth, 0.2f, "afunda devagar");
            Assert.Less(doll.localPosition.y, -0.2f, "o desenho desce");
            var deep = sand.SinkDepth;
            _player.Grounded = false;
            yield return Frames(2);
            Assert.Less(sand.SinkDepth, deep - 0.1f, "o pulo puxa para cima");
            _player.Grounded = true;
            Stand(new Vector3(8f, 0f, 0f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, sand.SinkDepth, 0.001f);
            Assert.AreEqual(0f, doll.localPosition.y, 0.001f, "fora da areia volta inteiro");
        }
    }
}
