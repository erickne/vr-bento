using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 102, robô: a tela e os olhos ficam na frente da caixa quando ele olha de lado e no jeito fraco.</summary>
    public class Fracos102RoboPlayTests
    {
        private const int CrateMaxTriangles = 500;
        private const float InsideSlackM = 0.005f;   // m: folga da conta da caixa do desenho
        private const float SameM = 0.0005f;         // m: colisor no mesmo lugar

        private GameContext _game;
        private FakePlayer _player;
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff, _keepToy;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off; _keepToy = ToyLook.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            ToyLook.Off = false;
            Objetos.Off = false;
            _game = TestKit.Game(out _player, out _, new Vector3(50f, 0f, 50f));
            MoveMechanics.Register(_game.Mechanics);
            StructureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff; ToyLook.Off = _keepToy;
        }

        private GameObject Spawn(string name, Vector3 at, string args, bool soft = true)
        {
            Objetos.Off = !soft;
            Assert.AreEqual(soft, Vida.On, "Vida.On não acompanhou Objetos.Off");
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            Assert.IsNotNull(go, name);
            return go;
        }

        [UnityTest]
        public IEnumerator Fracos102_cara_do_robo_fica_na_frente_da_caixa_olhando_de_lado_e_fraco([Values(true, false)] bool soft)
        {
            Objetos.Off = !soft;
            var root = new GameObject("Fracos102Robo");
            root.transform.SetParent(_game.LevelRoot, false);
            root.transform.localScale = Vector3.one * 2f;   // tamanho de chefe
            var look = BaddieLook.Build(root.transform, "robot");
            look.Heavy();
            look.AddCrown(0.55f);
            yield return null;

            var face = look.Get("Face");
            Assert.IsNotNull(face, "o robô tem o pivô Face");
            Assert.IsNull(look.Head, "sem junta de cabeça: a tela não gira em volta do pescoço");
            var body = face.parent;
            Assert.GreaterOrEqual(face.GetComponentsInChildren<Renderer>().Length, 3, "tela e dois olhos moram na cara");

            var target = new GameObject("Fracos102Alvo").transform;
            target.SetParent(_game.LevelRoot, false);
            target.position = new Vector3(-10f, 3f, 1f);   // bem de lado
            look.Watch(target, null);
            for (var i = 0; i < 60; i++) look.Rig.Step(1f / 60f);
            AssertOnFront(face, body, "olhando de lado");

            look.SetWeak(true);
            for (var i = 0; i < 90; i++) look.Rig.Step(1f / 60f);
            AssertOnFront(face, body, "fraco");
        }

        // A cara continua colada na face da frente da caixa (z = 0,45 no corpo) e dentro da altura dela (0,45 a 1,45).
        private static void AssertOnFront(Transform face, Transform body, string when)
        {
            Assert.AreSame(body, face.parent, when);
            Assert.AreEqual(0.45f, face.localPosition.z, 0.001f, when);
            Assert.AreEqual(0f, face.localPosition.x, 0.001f, when);
            Assert.Less(Quaternion.Angle(Quaternion.identity, face.localRotation), 0.1f, when + ": a cara não gira sozinha");
            foreach (var r in face.GetComponentsInChildren<Renderer>())
            {
                if (r.name == "Shine") continue;
                var at = body.InverseTransformPoint(r.bounds.center);
                Assert.Greater(at.z, 0.44f, $"{when}: {r.name} afundou na caixa");
                Assert.Greater(at.y, 0.45f, $"{when}: {r.name} caiu abaixo da caixa");
                Assert.Less(at.y, 1.45f, $"{when}: {r.name} subiu acima da caixa");
                Assert.Less(Mathf.Abs(at.x), 0.6f, $"{when}: {r.name} saiu pelo lado da caixa");
            }
        }
    }
}
