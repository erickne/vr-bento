using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 102, casinha: o enfeite (telhas, cumeeira, janelas) some aos poucos junto com o telhado, sem apagar de uma vez.</summary>
    public class Fracos102CasaPlayTests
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
        public IEnumerator Fracos102_enfeite_do_telhado_some_aos_poucos_junto_com_o_telhado_e_volta()
        {
            var eye = new GameObject("Fracos102Olho").AddComponent<Camera>();
            eye.transform.position = new Vector3(6f, 3f, -8f);
            ((FakeCamera)_game.Camera).Camera = eye;
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3").GetComponent<House>();
            yield return null; yield return null;
            Assert.IsNotNull(house.RoofTrim, "a casa macia tem enfeite no telhado");
            Assert.IsTrue(house.RoofTrim.activeSelf);
            Assert.AreEqual(1f, house.RoofTrimAmount, 0.001f);
            Assert.IsFalse(house.RoofTrimFading);
            var renderer = house.RoofTrim.GetComponentInChildren<MeshRenderer>();
            var opaque = renderer.sharedMaterial;

            _player.Teleport(Vector3.zero, 0f);
            var before = house.RoofTrimAmount;
            var mid = false;
            for (var t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                yield return null;
                var now = house.RoofTrimAmount;
                Assert.LessOrEqual(now, before + 0.001f, "sumindo, o enfeite não volta");
                Assert.LessOrEqual(before - now, Time.deltaTime / 0.25f + 0.02f, "o enfeite apagou de uma vez");
                // O enfeite acompanha o telhado: inteiro com ele inteiro, sumido com ele no vidro.
                Assert.AreEqual(Mathf.InverseLerp(0.25f, 1f, house.RoofAlpha), now, 0.02f);
                if (now > 0.05f && now < 0.95f)
                {
                    mid = true;
                    Assert.IsTrue(house.RoofTrim.activeSelf, "no meio do caminho o enfeite ainda aparece");
                    if (house.RoofTrimFading)
                    {
                        Assert.AreNotSame(opaque, renderer.sharedMaterial);
                        Assert.AreEqual(TrimFade.ShaderName, renderer.sharedMaterial.shader.name);
                        Assert.AreEqual(now, renderer.sharedMaterial.GetFloat("_Fade"), 0.001f);
                    }
                }
                before = now;
            }
            Assert.IsTrue(mid, "houve pelo menos um quadro de meio do caminho");
            Assert.AreEqual(0f, house.RoofTrimAmount, 0.001f);
            Assert.IsFalse(house.RoofTrim.activeSelf, "sumido, o enfeite desliga (fumaça e placa param)");
            Assert.AreSame(opaque, renderer.sharedMaterial, "desligado, já está com o material de sempre");

            _player.Teleport(new Vector3(50f, 0f, 50f), 0f);
            for (var t = 0f; t < 0.6f; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1f, house.RoofTrimAmount, 0.001f);
            Assert.IsTrue(house.RoofTrim.activeSelf);
            Assert.IsFalse(house.RoofTrimFading);
            Assert.AreSame(opaque, renderer.sharedMaterial, "de volta, o material é o de todo mundo (sem cópia)");
            Object.Destroy(eye.gameObject);
        }

        [UnityTest]
        public IEnumerator Fracos102_trimfade_troca_e_devolve_os_materiais()
        {
            var trim = new GameObject("Fracos102Enfeite");
            trim.transform.SetParent(_game.LevelRoot, false);
            var a = Art.Soft(RoundMesh.SoftBox(Vector3.one, 0.1f), trim.transform, Vector3.zero, Color.red);
            var b = Art.Soft(RoundMesh.SoftBox(Vector3.one, 0.1f), trim.transform, Vector3.right * 2f, Color.red);
            var ra = a.GetComponent<MeshRenderer>();
            var rb = b.GetComponent<MeshRenderer>();
            var opaque = ra.sharedMaterial;
            var fade = new TrimFade(trim);
            yield return null;

            fade.Set(0.5f);
            Assert.IsTrue(fade.Fading);
            Assert.AreNotSame(opaque, ra.sharedMaterial);
            Assert.AreSame(ra.sharedMaterial, rb.sharedMaterial, "uma cópia só por material");
            Assert.AreEqual(0.5f, ra.sharedMaterial.GetFloat("_Fade"), 0.001f);
            Assert.AreEqual(opaque.color, ra.sharedMaterial.color, "a cópia guarda a cor");
            Assert.Greater(ra.sharedMaterial.renderQueue, 2999, "desenha na fila transparente");

            // Peça nova no meio do sumiço (tampa da chaminé): Refresh devolve, o próximo Set pega todas.
            var c = Art.Soft(RoundMesh.SoftBox(Vector3.one, 0.1f), trim.transform, Vector3.up * 2f, Color.red).GetComponent<MeshRenderer>();
            fade.Refresh();
            Assert.AreSame(opaque, ra.sharedMaterial);
            fade.Set(0.3f);
            Assert.AreNotSame(opaque, c.sharedMaterial);

            fade.Set(0f);
            Assert.IsFalse(trim.activeSelf);
            Assert.AreSame(opaque, ra.sharedMaterial);
            fade.Set(1f);
            Assert.IsTrue(trim.activeSelf);
            Assert.IsFalse(fade.Fading);
            Assert.AreSame(opaque, rb.sharedMaterial);
            fade.Set(0.5f);
            fade.Dispose();
            Assert.AreSame(opaque, c.sharedMaterial, "Dispose devolve os materiais antes de destruir as cópias");
        }
    }
}
