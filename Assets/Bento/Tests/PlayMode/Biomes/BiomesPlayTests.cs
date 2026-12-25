using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cada peça dos biomas faz o que promete, com criança de mentira.</summary>
    public class BiomesPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            BiomeMechanics.Register(_game.Mechanics);
            StructureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "", float yaw = 0f) =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args, yaw));

        private void Stand(Vector3 at) => _player.Teleport(at, 0f);

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        [Test]
        public void AllBiomePiecesAreRegistered()
        {
            foreach (var name in new[] { "quicksand", "cactus", "sandwind", "lava", "geyser", "crumble", "ice", "icicle", "snowball",
                "mud", "lilypad", "vinewall", "cloudbounce", "updraft", "drift" })
                Assert.IsTrue(_game.Mechanics.Has(name), name);
        }

        [UnityTest]
        public IEnumerator Quicksand_SlowsAndLowersJumpOnlyInside()
        {
            Spawn("quicksand", Vector3.zero, "size=3x2");
            Stand(new Vector3(1f, 0f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0.4f, _player.TerrainSpeed, 0.001f);
            Assert.Less(_player.TerrainJump, 0.7f);
            Assert.Greater(_player.TerrainRequests, 0);

            Stand(new Vector3(5f, 0f, 0f)); // 3 células = 6 m de largura: meio-lado é 3 m
            yield return Frames(1);
            var seen = _player.TerrainRequests;
            yield return Frames(3);
            Assert.AreEqual(seen, _player.TerrainRequests, "fora da areia ninguém pede nada");
        }

        [UnityTest]
        public IEnumerator Quicksand_JumpingOverIsFree()
        {
            Spawn("quicksand", Vector3.zero);
            Stand(new Vector3(0f, 1.5f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.TerrainRequests);
        }

        [UnityTest]
        public IEnumerator Mud_IsSlowerThanNormalButFasterThanQuicksand()
        {
            Spawn("mud", Vector3.zero);
            Stand(Vector3.zero);
            yield return Frames(3);
            Assert.AreEqual(0.55f, _player.TerrainSpeed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Ice_AsksForLowGripWithoutChangingSpeed()
        {
            Spawn("ice", Vector3.zero, "size=2x2");
            Stand(Vector3.zero);
            yield return Frames(3);
            Assert.Less(_player.TerrainGrip, 0.3f);
            Assert.AreEqual(1f, _player.TerrainSpeed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Lava_SendsTheChildBackToTheSafePoint()
        {
            _player.RespawnPoint = new Vector3(30f, 0f, 20f);
            Spawn("lava", Vector3.zero, "size=2x1");
            yield return Frames(3);
            Assert.AreEqual(0, _player.Respawns, "longe da lava nada acontece");
            Stand(new Vector3(1f, 0f, 0f));
            yield return Frames(3);
            Assert.AreEqual(1, _player.Respawns);
            Assert.AreEqual(20f, _player.Body.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator Lava_JumpingOverIsSafe()
        {
            Spawn("lava", Vector3.zero, "size=2x1");
            Stand(new Vector3(0f, 1.5f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Cactus_PushesBackWithAHopAndNoRespawn()
        {
            Spawn("cactus", Vector3.zero);
            Stand(new Vector3(0.5f, 0f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.Respawns);
            Assert.Greater(_player.LastLaunch.x, 2f, "empurrada para longe do cacto");
            Assert.Greater(_player.LastLaunch.y, 2f, "com um pulinho");
        }

        [UnityTest]
        public IEnumerator Cactus_HurtOneRespawns()
        {
            Spawn("cactus", Vector3.zero, "hurt=1");
            Stand(new Vector3(0.4f, 0f, 0f));
            yield return Frames(3);
            Assert.AreEqual(1, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator SandWind_PushesOnlyWhileBlowing()
        {
            var wind = Spawn("sandwind", Vector3.zero, "dir=1,0;length=8;force=4;on=0.4;off=3").GetComponent<SandWind>();
            Stand(new Vector3(2f, 0f, 0f));
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(wind.Blowing);
            Assert.Greater(_player.Body.position.x, 2.3f, "foi empurrada para o lado do vento");

            yield return new WaitForSeconds(0.4f); // a rajada acabou
            Assert.IsFalse(wind.Blowing);
            var x = _player.Body.position.x;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(x, _player.Body.position.x, 0.001f, "parado não empurra");
        }

        [UnityTest]
        public IEnumerator SandWind_OutsideTheCorridorNothingHappens()
        {
            Spawn("sandwind", Vector3.zero, "dir=1,0;length=8;force=4;on=3;off=0");
            Stand(new Vector3(2f, 0f, 6f)); // fora, de lado
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2f, _player.Body.position.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator Geyser_LaunchesOnlyWhileErupting()
        {
            // Ciclo de 2 s com jato no último segundo; começa em 0: tremor, depois jato.
            var geyser = Spawn("geyser", Vector3.zero, "period=2;on=1;height=7").GetComponent<Geyser>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Assert.IsFalse(geyser.Erupting);
            Assert.IsTrue(geyser.Warning, "avisa antes");
            Assert.AreEqual(0f, _player.LastLaunch.y, "desligado é só um buraco");

            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(geyser.Erupting);
            Assert.AreEqual(Mathf.Sqrt(2f * 25f * 7f), _player.LastLaunch.y, 0.1f);
        }

        [UnityTest]
        public IEnumerator Crumble_ShakesFallsAndComesBack()
        {
            var crumble = Spawn("crumble", Vector3.zero, "w=3;d=3;delay=0.3;respawn=1.2").GetComponent<Crumble>();
            var box = crumble.GetComponent<BoxCollider>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Assert.IsTrue(crumble.Shaking);
            Assert.IsTrue(box.enabled);

            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(crumble.Fallen);
            Assert.IsFalse(box.enabled, "sem chão");

            Stand(new Vector3(20f, 0f, 20f));
            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(crumble.Fallen);
            Assert.IsFalse(box.enabled, "ainda subindo: sem chão");
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(box.enabled, "voltou");
        }

        [UnityTest]
        public IEnumerator Crumble_NobodyOnTopStaysSolid()
        {
            var crumble = Spawn("crumble", Vector3.zero, "delay=0.2").GetComponent<Crumble>();
            Stand(new Vector3(20f, 0f, 20f));
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(crumble.Shaking);
            Assert.IsFalse(crumble.Fallen);
        }

        [UnityTest]
        public IEnumerator Icicle_ShakesThenFallsAndHitsTheChildBelow()
        {
            var icicle = Spawn("icicle", Vector3.zero, "h=3").GetComponent<Icicle>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Assert.IsTrue(icicle.Shaking);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(icicle.Shaking, "ainda não caiu: dá tempo de sair");
            Assert.AreEqual(0, _player.Respawns);

            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, _player.Respawns, "acertou quem ficou");
            Assert.IsTrue(icicle.Broken);
        }

        [UnityTest]
        public IEnumerator Icicle_ChildWhoWalksAwayIsSafeAndIcicleRenews()
        {
            var icicle = Spawn("icicle", Vector3.zero, "h=3").GetComponent<Icicle>();
            Stand(Vector3.zero);
            yield return Frames(2);
            Stand(new Vector3(6f, 0f, 0f));
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(0, _player.Respawns);
            Assert.IsTrue(icicle.Broken, "caiu e quebrou no chão");

            yield return new WaitForSeconds(3.2f);
            Assert.IsFalse(icicle.Broken, "renasceu");
        }

        [UnityTest]
        public IEnumerator Snowball_RollsBackAndForth()
        {
            var ball = Spawn("snowball", Vector3.zero, "path=4,0;speed=4").GetComponent<Snowball>();
            Stand(new Vector3(20f, 0f, 20f));
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(ball.transform.position.x, 1f);
            Assert.LessOrEqual(ball.transform.position.x, 4.01f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(ball.transform.position.x, 4f, "voltou");
        }

        [UnityTest]
        public IEnumerator Snowball_PushesFromTheSideWithoutHurting()
        {
            Spawn("snowball", Vector3.zero, "path=0,0");
            Stand(new Vector3(1f, 0f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.Respawns);
            Assert.Greater(_player.LastLaunch.x, 2f);
        }

        [UnityTest]
        public IEnumerator Snowball_BouncesTheChildStandingOnTop()
        {
            Spawn("snowball", Vector3.zero, "path=0,0;r=0.8");
            _player.Velocity = new Vector3(0f, -2f, 0f);
            Stand(new Vector3(0f, 1.6f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.Respawns);
            Assert.Greater(_player.LastLaunch.y, 8f, "quicou para cima");
            Assert.AreEqual(0f, _player.LastLaunch.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator LilyPad_DipsWithTheChildButNeverSinks()
        {
            // Cartão 95: a água derruba, então a folha dá só uma afundadinha e continua chão.
            var pad = Spawn("lilypad", Vector3.zero, "sink=0.5").GetComponent<LilyPad>();
            var box = pad.GetComponent<BoxCollider>();
            Stand(Vector3.zero);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(pad.Sunk, 0.2f, "afunda aos poucos");
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(pad.Submerged);
            Assert.IsTrue(box.enabled, "continua chão");
            Assert.Greater(pad.transform.position.y, -0.1f, "os pés ficam acima da água");

            Stand(new Vector3(20f, 0f, 20f));
            yield return new WaitForSeconds(2.8f);
            Assert.IsTrue(box.enabled);
            Assert.AreEqual(0f, pad.transform.position.y, 0.02f);
        }

        [UnityTest]
        public IEnumerator LilyPad_WithoutTheChildStaysUp()
        {
            var pad = Spawn("lilypad", Vector3.zero, "sink=0.3").GetComponent<LilyPad>();
            Stand(new Vector3(20f, 0f, 20f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, pad.Sunk, 0.001f);
        }

        [UnityTest]
        public IEnumerator VineWall_IsClimbedLikeALadder()
        {
            var wall = Spawn("vinewall", Vector3.zero, "height=5");
            var ladder = wall.GetComponent<Ladder>();
            Assert.IsNotNull(ladder, "reaproveita a escada");
            _input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            Stand(new Vector3(0f, 0f, -0.4f));
            yield return Frames(3);
            Assert.IsTrue(ladder.Climbing);
            Assert.IsTrue(_player.Held);
            var y = _player.Body.position.y;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(_player.Body.position.y, y + 0.5f, "sobe");
        }

        [UnityTest]
        public IEnumerator CloudBounce_HoldingJumpBouncesHigher()
        {
            var cloud = Spawn("cloudbounce", Vector3.zero, "height=4").GetComponent<CloudBounce>();
            Stand(new Vector3(0f, 0.5f, 0f));
            yield return Frames(3);
            Assert.AreEqual(4f, cloud.LastHeight, 0.001f);
            Assert.AreEqual(Mathf.Sqrt(2f * 25f * 4f), _player.LastLaunch.y, 0.1f);
            Object.Destroy(cloud.gameObject);
            yield return null;

            _input.Held = new InputFrame { JumpHeld = true };
            var held = Spawn("cloudbounce", Vector3.zero, "height=4").GetComponent<CloudBounce>();
            Stand(new Vector3(0f, 0.5f, 0f));
            yield return Frames(3);
            Assert.AreEqual(6f, held.LastHeight, 0.001f);
        }

        [UnityTest]
        public IEnumerator Updraft_LiftsSlowlyAndFasterWhenGliding()
        {
            Spawn("updraft", Vector3.zero, "height=8;radius=1.5");
            _player.Grounded = false;
            Stand(new Vector3(0.5f, 1f, 0f));
            yield return Frames(3);
            Assert.AreEqual(2.5f, _player.RiseSpeed, 0.01f);

            _player.Abilities.Grant(Ability.Glide);
            _input.Held = new InputFrame { JumpHeld = true };
            yield return Frames(3);
            Assert.AreEqual(6.5f, _player.RiseSpeed, 0.01f);
        }

        [UnityTest]
        public IEnumerator Updraft_OnlyInsideTheColumn()
        {
            Spawn("updraft", Vector3.zero, "height=8;radius=1.5");
            _player.Grounded = false;
            Stand(new Vector3(3f, 1f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.RiseRequests, "fora do raio");
            Stand(new Vector3(0f, 9f, 0f));
            yield return Frames(3);
            Assert.AreEqual(0, _player.RiseRequests, "acima da coluna");
        }

        [UnityTest]
        public IEnumerator Drift_CarriesTheChildAlongThePath()
        {
            Spawn("drift", Vector3.zero, "path=6,0,0;seconds=1;wait=0");
            Stand(Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(_player.Body.position.x, 1.5f, "foi junto com a nuvem");
        }
    }
}
