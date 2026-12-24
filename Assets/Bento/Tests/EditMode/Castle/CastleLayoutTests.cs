using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Montagem das construções grandes: argumentos, caminhos pelos pisos e passagens, custo em objetos e colisores.</summary>
    public class CastleLayoutTests
    {
        private GameContext _game;
        private FakePlayer _fake;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _);
            CastleMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_game.LevelRoot.gameObject);
            Object.DestroyImmediate(_fake.Body.gameObject);
        }

        private T Spawn<T>(string name, string args = "", Vector3 at = default) where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args)).GetComponent<T>();

        private static void Report(string what, CastlePiece piece)
        {
            var (objects, colliders) = piece.Cost();
            TestContext.WriteLine($"CUSTO {what}: {objects} objetos, {colliders} colisores, {piece.AllPads().Count} pisos");
        }

        // Primeiro ponto do caminho de exemplo que já está num piso ou na ponta de uma passagem (o "de fora").
        private static Vector3 Start(CastlePiece piece)
        {
            var pads = piece.AllPads();
            var links = piece.AllLinks();
            foreach (var p in piece.Site.Route)
            {
                if (CastleReach.PadAt(pads, p) >= 0) return p;
                foreach (var l in links)
                    if ((l.From - p).sqrMagnitude < 0.8f || (l.To - p).sqrMagnitude < 0.8f) return p;
            }
            return piece.Site.Route[0];
        }

        private static Vector3 Top(CastlePiece piece)
        {
            var pads = piece.AllPads();
            return pads[CastleReach.Highest(pads)].Top;
        }

        [Test]
        public void CastleKit_ReadsCompassAndExits()
        {
            Assert.AreEqual(90f, CastleKit.Compass("e"));
            Assert.AreEqual(225f, CastleKit.Compass("sw"));
            Assert.AreEqual(30f, CastleKit.Compass("30"));
            Assert.IsTrue(float.IsNaN(CastleKit.Compass("")));
            var exits = CastleKit.Exits("w2,90:1");
            Assert.AreEqual(2, exits.Count);
            Assert.AreEqual((270f, 2), exits[0]);
            Assert.AreEqual((90f, 1), exits[1]);
        }

        [Test]
        public void CastleReach_PadsOnlyJoinThroughPassages()
        {
            var pads = new List<CastlePad>
            {
                new CastlePad { Top = Vector3.zero, HalfW = 2f, HalfD = 2f },
                new CastlePad { Top = new Vector3(3.9f, 0f, 0f), HalfW = 2f, HalfD = 2f },
            };
            var links = new List<CastleLink>();
            Assert.IsFalse(CastleReach.CanReach(pads, links, Vector3.zero, new Vector3(4f, 0f, 0f)), "encostar não liga");
            links.Add(new CastleLink { From = new Vector3(1f, 0f, 0f), To = new Vector3(3f, 0f, 0f), Both = true, Kind = "door", Signal = "gate" });
            Assert.IsTrue(CastleReach.CanReach(pads, links, Vector3.zero, new Vector3(4f, 0f, 0f)));
            Assert.IsFalse(CastleReach.CanReach(pads, links, Vector3.zero, new Vector3(4f, 0f, 0f), false), "sinal fechado");
        }

        [Test]
        public void CastleReach_ShortPassageBetweenLooseEndsStillJoins()
        {
            // Caminho de 1 m até a ponte, e a ponte de lá até o piso: a passagem curta não pode virar um laço.
            var pads = new List<CastlePad> { new CastlePad { Top = Vector3.zero, HalfW = 1f, HalfD = 1f } };
            var links = new List<CastleLink>
            {
                new CastleLink { From = new Vector3(0f, 0f, -9.6f), To = new Vector3(0f, 0f, -8.6000004f), Both = true, Kind = "approach" },
                new CastleLink { From = new Vector3(0f, 0f, -0.8f), To = new Vector3(0f, 0f, -8.6f), Both = true, Kind = "bridge" },
            };
            Assert.IsTrue(CastleReach.CanReach(pads, links, new Vector3(0f, 0f, -9.6f), Vector3.zero));
            Assert.IsTrue(CastleReach.CanReach(pads, links, Vector3.zero, new Vector3(0f, 0f, -9.6f)));
        }

        [TestCase("small")]
        [TestCase("medium")]
        [TestCase("large")]
        public void Castle_EachSizeHasAPathFromOutsideOverTheBridgeToTheTop(string size)
        {
            var castle = Spawn<Castle>("castle", "size=" + size);
            Report("castle " + size, castle);
            var pads = castle.AllPads();
            var links = castle.AllLinks();
            Assert.IsTrue(CastleReach.CanReach(pads, links, castle.Outside, Top(castle)), "de fora até o alto: " + Top(castle));
            var court = pads.Find(p => p.Name == "courtyard").Top;
            Assert.IsTrue(CastleReach.CanReach(pads, links, castle.Outside, court));
            Assert.IsFalse(CastleReach.CanReach(pads, links, castle.Outside, court, false), "com a ponte erguida e a grade descida não se entra");
            foreach (var tower in castle.Towers)
            {
                var top = tower.transform.TransformPoint(Vector3.up * tower.TopY);
                Assert.IsTrue(CastleReach.CanReach(pads, links, court, top), tower.name + " tem caminho até o alto");
                Assert.IsTrue(CastleReach.CanReach(pads, links, top, court), tower.name + " tem caminho de volta");
            }
            Assert.AreEqual(size == "large" ? 7 : 4, castle.Towers.Count);
        }

        [TestCase("light")]
        [TestCase("dark")]
        [TestCase("wood")]
        [TestCase("ice")]
        [TestCase("sand")]
        public void Castle_LooksChangeColorsButNotTheShape(string look)
        {
            var plain = Spawn<Castle>("castle", "size=small");
            var other = Spawn<Castle>("castle", "size=small;look=" + look, new Vector3(80f, 0f, 0f));
            Assert.AreEqual(look, other.Site.Style.Name);
            if (look != "ice") Assert.AreEqual(plain.AllPads().Count, other.AllPads().Count);
            Assert.IsTrue(CastleReach.CanReach(other.AllPads(), other.AllLinks(), other.Outside, Top(other)));
        }

        [Test]
        public void Dungeon_CellsOpenOnlyWithTheSignal()
        {
            var dungeon = Spawn<Dungeon>("dungeon", "roof=1;access=stairs");
            Report("dungeon", dungeon);
            Assert.AreEqual(6, dungeon.Cells);
            var pads = dungeon.AllPads();
            var links = dungeon.AllLinks();
            var cell = pads.Find(p => p.Name == "cell").Top;
            var plaza = pads.Find(p => p.Name == "plazaS").Top;
            var outside = dungeon.Site.Route[0];
            Assert.IsTrue(CastleReach.CanReach(pads, links, outside, plaza), "de fora sobe a escada até a praça");
            Assert.IsTrue(CastleReach.CanReach(pads, links, plaza, cell), "da praça desce até as celas abertas");
            Assert.IsFalse(CastleReach.CanReach(pads, links, plaza, cell, false), "cela fechada sem o sinal");
        }

        [Test]
        public void Hall_MezzanineBalconyAndSecretRoomAreReachable()
        {
            var hall = Spawn<Hall>("hall", "balcony=1;secret=1;roof=walk");
            Report("hall", hall);
            var pads = hall.AllPads();
            var links = hall.AllLinks();
            var from = Start(hall);
            foreach (var name in new[] { "mezzN", "secretroom", "hall" })
                Assert.IsTrue(CastleReach.CanReach(pads, links, from, pads.Find(p => p.Name == name).Top), name);
            Assert.IsTrue(CastleReach.CanReach(pads, links, from, Top(hall)), "telhado andável");
            Assert.IsFalse(CastleReach.CanReach(pads, links, from, pads.Find(p => p.Name == "secretroom").Top, false), "sala secreta só pela estante");
        }

        [TestCase("lighthouse", "floors=5")]
        [TestCase("windmill", "floors=3")]
        [TestCase("pyramid", "size=small")]
        [TestCase("pyramid", "size=large")]
        [TestCase("ship", "size=medium")]
        [TestCase("ship", "wreck=1;size=small")]
        [TestCase("treevillage", "size=small")]
        [TestCase("treevillage", "size=large")]
        [TestCase("mine", "size=medium")]
        [TestCase("factory", "size=small")]
        [TestCase("factory", "size=large")]
        public void Building_HasAPathFromTheGroundToItsHighestFloorAndBack(string name, string args)
        {
            var piece = (CastlePiece)_game.Mechanics.Spawn(name, TestKit.At(_game, Vector3.zero, args)).GetComponent<CastlePiece>();
            Report(name + " " + args, piece);
            var pads = piece.AllPads();
            var links = piece.AllLinks();
            var from = Start(piece);
            Assert.Less(from.y, 0.5f, "começa no chão");
            Assert.IsTrue(CastleReach.CanReach(pads, links, from, Top(piece)), "até o alto: " + Top(piece));
            Assert.IsTrue(CastleReach.CanReach(pads, links, Top(piece), from), "e de volta");
            Assert.Greater(Top(piece).y, 3f);
        }

        [Test]
        public void Pyramid_HiddenRoomNeedsTheFalseWall()
        {
            var pyramid = Spawn<Pyramid>("pyramid", "size=medium");
            var pads = pyramid.AllPads();
            var links = pyramid.AllLinks();
            var hidden = pads.Find(p => p.Name == "hidden").Top;
            Assert.IsTrue(CastleReach.CanReach(pads, links, Start(pyramid), hidden));
            Assert.IsFalse(CastleReach.CanReach(pads, links, Start(pyramid), hidden, false));
            Assert.AreEqual(4, pyramid.Tiers);
        }

        [TestCase("small")]
        [TestCase("medium")]
        [TestCase("large")]
        public void Cave_EveryPartIsReachableFromTheMouth(string size)
        {
            var cave = Spawn<Cave>("cave", "size=" + size);
            Report("cave " + size, cave);
            var pads = cave.AllPads();
            var links = cave.AllLinks();
            var parts = cave.GetComponentsInChildren<CavePart>();
            Assert.AreEqual(size == "small" ? 5 : size == "medium" ? 7 : 9, parts.Length);
            foreach (var part in parts)
            {
                var own = part.Site.Pads[0].Top;
                Assert.IsTrue(CastleReach.CanReach(pads, links, cave.Outside, own), part.name + " " + part.Kind);
                Assert.IsTrue(CastleReach.CanReach(pads, links, own, cave.Outside), part.name + " volta");
                Assert.IsNotNull(part.GetComponentInChildren<MoodZone>(), part.name + " muda o clima");
            }
            if (size != "small")
                Assert.IsTrue(CastleReach.CanReach(pads, links, cave.Outside, pads.Find(p => p.Name == "island").Top), "ilha do lago");
            if (size == "large")
                Assert.IsTrue(CastleReach.CanReach(pads, links, cave.Outside, pads.Find(p => p.Name == "rim").Top), "sai pela chaminé");
        }

        [Test]
        public void MoodZone_KnowsItsBoxAndSize()
        {
            var big = Spawn<MoodZone>("mood", "theme=cave;w=20;h=6;d=20");
            var small = Spawn<MoodZone>("mood", "theme=ice;w=4;h=3;d=4;music=none", new Vector3(2f, 0f, 2f));
            Assert.IsTrue(big.Contains(new Vector3(2f, 1f, 2f)));
            Assert.IsTrue(small.Contains(new Vector3(2f, 1f, 2f)));
            Assert.IsFalse(small.Contains(new Vector3(6f, 1f, 2f)));
            Assert.IsFalse(big.Contains(new Vector3(0f, 7f, 0f)), "acima da caixa");
            Assert.Less(small.Volume, big.Volume);
            Assert.IsNull(small.Music);
            Assert.AreEqual("cave", big.Music);
            Assert.Greater(big.Dark, 0f);
            Assert.AreSame(_game.LevelRoot.GetComponent<MoodDirector>(), _game.LevelRoot.GetComponent<MoodDirector>());
        }
    }
}
