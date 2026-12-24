using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bento.Tests
{
    /// <summary>
    /// Jogo a dois com anfitrião e convidado no mesmo processo, só por 127.0.0.1 (nada de rede de verdade).
    /// Os dois "aparelhos" ficam no mesmo lugar da cena; cada um tem o seu GameContext e a sua raiz de nível.
    /// </summary>
    public class NetPlayTests
    {
        private const float WaitS = 5f;
        private static readonly Vector3 FarAway = new Vector3(40f, 0f, 40f);

        private sealed class Device
        {
            public GameContext Game;
            public FakePlayer Player;
            public GameObject Root;
            public NetBridge Bridge;
            public MissionRunner Missions;
            public int Deliveries;
        }

        private readonly List<Object> _trash = new List<Object>();
        private Device _a, _b;

        [TearDown]
        public void TearDown()
        {
            foreach (var d in new[] { _a, _b })
            {
                if (d == null) continue;
                d.Missions?.Dispose();
                if (d.Bridge != null) Object.Destroy(d.Bridge.gameObject);
                Object.Destroy(d.Game.LevelRoot.gameObject);
                Object.Destroy(d.Player.Body.gameObject);
                Object.Destroy(d.Root);
            }
            foreach (var o in _trash) if (o != null) Object.Destroy(o);
            _trash.Clear();
            _a = _b = null;
        }

        private Device NewDevice(string name, Vector3 playerAt)
        {
            var d = new Device { Game = TestKit.Game(out var player, out _, playerAt), Root = new GameObject(name) };
            d.Player = player;
            BasicMechanics.Register(d.Game.Mechanics);
            CaptureMechanics.Register(d.Game.Mechanics);
            // O álbum mora no inventário, como no GameApp.
            d.Game.Events.Subscribe<CreatureDelivered>(e => { d.Deliveries++; d.Game.Inventory.Add("album:" + e.Species, 1); });
            return d;
        }

        private static IEnumerator Until(Func<bool> condition, float seconds = WaitS)
        {
            var waited = 0f;
            while (!condition() && waited < seconds)
            {
                yield return new WaitForSeconds(0.02f);
                waited += 0.02f;
            }
        }

        // A (anfitrião) e B (convidado) conectados.
        private IEnumerator Connect()
        {
            _a = NewDevice("DeviceA", Vector3.zero);
            _b = NewDevice("DeviceB", FarAway);
            var host = NetSession.Host(NetMessage.Hello("s", 0, ""), 0, IPAddress.Loopback);
            _a.Bridge = NetBridge.Create(_a.Game, host, _a.Root.transform);
            var guest = NetSession.Join(new IPEndPoint(IPAddress.Loopback, host.Port), NetMessage.Hello("s", 1, ""));
            _b.Bridge = NetBridge.Create(_b.Game, guest, _b.Root.transform);
            yield return Until(() => host.IsConnected && guest.IsConnected);
            Assert.IsTrue(host.IsConnected, "anfitrião conectado");
            Assert.IsTrue(guest.IsConnected, "convidado conectado");
        }

        private static LevelDef Level(string goal, int count) => new LevelDef
        {
            id = "w1",
            missions = new[] { new MissionDef { id = "m", steps = new[] { new StepDef { goal = goal, count = count, icon = "nut" } } } },
        };

        // Monta as mesmas peças nos dois lados e liga cada ponte à fase.
        private void Bind(LevelDef def, Func<Device, List<GameObject>> spawn)
        {
            foreach (var d in new[] { _a, _b })
            {
                var pieces = spawn(d);
                d.Missions = new MissionRunner(d.Game, def.id, def.missions);
                d.Missions.Start();
                d.Bridge.BindLevel(def.id, pieces, def, d.Missions);
            }
        }

        private static GameObject Spawn(Device d, string type, Vector3 at, string args = "") =>
            d.Game.Mechanics.Spawn(type, TestKit.At(d.Game, at, args));

        [UnityTest]
        public IEnumerator Net_PoseOfOneAppearsOnTheOther()
        {
            yield return Connect();
            Bind(Level("collect:nut", 5), d => new List<GameObject>());
            yield return Until(() => _b.Bridge.FriendLevel == "w1" && _a.Bridge.FriendLevel == "w1");
            _a.Player.Teleport(new Vector3(3f, 0f, 4f), 90f);
            yield return Until(() => _b.Bridge.Friend.Shown && (_b.Bridge.Friend.Target - new Vector3(3f, 0f, 4f)).sqrMagnitude < 0.01f);
            Assert.IsTrue(_b.Bridge.Friend.Shown, "robô do amigo aparece");
            Assert.AreEqual(3f, _b.Bridge.Friend.Target.x, 0.01f);
            Assert.AreEqual(4f, _b.Bridge.Friend.Target.z, 0.01f);
            Assert.IsTrue(_b.Bridge.Badge.IsOnline);
            // O robô do amigo não é a criança daqui e não tem colisor.
            Assert.AreEqual(0, _b.Bridge.Friend.GetComponentsInChildren<Collider>().Length);
        }

        [UnityTest]
        public IEnumerator Net_CollectedOnOneSideVanishesOnTheOtherAndCountsOnce()
        {
            yield return Connect();
            var nutAt = new Vector3(0f, 0f, 2f);
            var nuts = new Dictionary<Device, GameObject>();
            Bind(Level("collect:nut", 2), d =>
            {
                nuts[d] = Spawn(d, "nut", nutAt);
                return new List<GameObject> { nuts[d] };
            });
            yield return Until(() => _b.Bridge.FriendLevel == "w1");

            _a.Player.Teleport(nutAt, 0f);
            yield return Until(() => nuts[_b] == null);
            Assert.IsTrue(nuts[_a] == null, "pegou aqui");
            Assert.IsTrue(nuts[_b] == null, "sumiu do outro lado");
            yield return new WaitForSeconds(0.3f); // tempo para um eco, se houvesse
            Assert.AreEqual(1, _a.Game.Inventory.Get("nut"));
            Assert.AreEqual(1, _b.Game.Inventory.Get("nut"));
            Assert.AreEqual(1, _a.Missions.Done, "missão de A contou uma vez");
            Assert.AreEqual(1, _b.Missions.Done, "missão de B contou uma vez");
        }

        [UnityTest]
        public IEnumerator Net_SameNutTakenOnBothSides_CountsOnceEach()
        {
            yield return Connect();
            var nutAt = new Vector3(0f, 0f, 2f);
            Bind(Level("collect:nut", 2), d => new List<GameObject> { Spawn(d, "nut", nutAt) });
            yield return Until(() => _b.Bridge.FriendLevel == "w1");
            _a.Player.Teleport(nutAt, 0f);
            _b.Player.Teleport(nutAt, 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, _a.Game.Inventory.Get("nut"));
            Assert.AreEqual(1, _b.Game.Inventory.Get("nut"));
        }

        [UnityTest]
        public IEnumerator Net_DeliveredCreatureEntersBothAlbums()
        {
            yield return Connect();
            var floor = TestKit.Floor();
            _trash.Add(floor);
            var creatures = new Dictionary<Device, Creature>();
            Bind(Level("deliver:fox", 1), d =>
            {
                var go = Spawn(d, "creature", new Vector3(5f, 0f, 0f), "species=fox;behavior=sleepy");
                creatures[d] = go.GetComponent<Creature>();
                return new List<GameObject> { go };
            });
            yield return Until(() => _b.Bridge.FriendLevel == "w1");

            creatures[_a].Bubble(_a.Player.Body);
            yield return Until(() => creatures[_b].State == CreatureState.Bubbled);
            Assert.AreEqual(CreatureState.Bubbled, creatures[_b].State, "no outro lado o bicho segue o robô do amigo");
            creatures[_a].Deliver(new Vector3(-3f, 0f, 0f), 1f);
            yield return Until(() => creatures[_b].State == CreatureState.Delivered);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(CreatureState.Delivered, creatures[_b].State);
            Assert.AreEqual(1, _a.Game.Inventory.Get("album:fox"), "álbum de A");
            Assert.AreEqual(1, _b.Game.Inventory.Get("album:fox"), "álbum de B");
            Assert.AreEqual(1, _b.Deliveries);
            Assert.IsTrue(_a.Missions.Finished && _b.Missions.Finished, "missão dos dois terminou");
        }

        [UnityTest]
        public IEnumerator Net_WhenFriendLeaves_GameGoesOnAlone()
        {
            yield return Connect();
            var nutAt = new Vector3(0f, 0f, 2f);
            var nuts = new Dictionary<Device, GameObject>();
            Bind(Level("collect:nut", 2), d =>
            {
                nuts[d] = Spawn(d, "nut", nutAt);
                return new List<GameObject> { nuts[d] };
            });
            yield return Until(() => _b.Bridge.FriendLevel == "w1");

            // O anfitrião sai (fecha o app): o convidado fica sozinho, sem travar.
            Object.Destroy(_a.Bridge.gameObject);
            _a.Bridge = null;
            yield return Until(() => !_b.Bridge.Session.IsConnected);
            Assert.IsFalse(_b.Bridge.Session.IsConnected);
            Assert.IsFalse(_b.Bridge.Friend.Shown, "o robô do amigo some");
            Assert.IsFalse(_b.Bridge.Badge.IsOnline, "o ícone mostra que caiu");

            var frames = 0;
            _b.Player.Teleport(nutAt, 0f);
            for (var t = 0f; t < 0.5f; t += Time.deltaTime) { frames++; yield return null; }
            Assert.Greater(frames, 3, "os quadros continuam");
            Assert.IsTrue(nuts[_b] == null);
            Assert.AreEqual(1, _b.Game.Inventory.Get("nut"), "pegar sozinho continua valendo");
        }

        [UnityTest]
        public IEnumerator Net_OtherProtocolVersion_IsRefused()
        {
            _a = NewDevice("DeviceA", Vector3.zero);
            _b = NewDevice("DeviceB", FarAway);
            var host = NetSession.Host(NetMessage.Hello("s", 0, ""), 0, IPAddress.Loopback);
            _a.Bridge = NetBridge.Create(_a.Game, host, _a.Root.transform);
            var guest = NetSession.Join(new IPEndPoint(IPAddress.Loopback, host.Port),
                NetMessage.Hello("s", 1, "", NetMessage.ProtocolVersion + 1));
            _b.Bridge = NetBridge.Create(_b.Game, guest, _b.Root.transform);
            yield return Until(() => guest.State == NetState.Lost, 4f);
            Assert.AreEqual(NetState.Lost, guest.State, "o convidado desiste");
            Assert.IsFalse(host.IsConnected, "o anfitrião não aceitou");
        }

        [UnityTest]
        public IEnumerator Net_HostFinder_FindsHostOnLoopback()
        {
            // A varredura da sub-rede de verdade não roda em teste: aqui a lista de candidatos é só o loopback.
            _a = NewDevice("DeviceA", Vector3.zero);
            var host = NetSession.Host(NetMessage.Hello("s", 2, "w9"), 0, IPAddress.Loopback);
            _a.Bridge = NetBridge.Create(_a.Game, host, _a.Root.transform);
            var finder = new HostFinder(host.Port, new[] { IPAddress.Loopback });
            try
            {
                finder.Start();
                yield return Until(() => finder.Found != null);
                Assert.IsNotNull(finder.Found, "achou o anfitrião");
                Assert.AreEqual(host.Port, finder.Found.Port);
                Assert.AreEqual(2, finder.HostHello.Slot);
                Assert.AreEqual("w9", finder.HostHello.Level);
                yield return new WaitForSeconds(0.2f);
                Assert.IsFalse(host.IsConnected, "a sondagem não vira convidado");
            }
            finally { finder.Dispose(); }
        }

        [UnityTest]
        public IEnumerator Net_HostFinder_NothingThere_KeepsLooking()
        {
            var finder = new HostFinder(1, new[] { IPAddress.Loopback }); // porta 1: ninguém escuta
            try
            {
                finder.Start();
                yield return new WaitForSeconds(0.8f);
                Assert.IsNull(finder.Found);
            }
            finally { finder.Dispose(); }
        }
    }
}
