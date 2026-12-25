using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 102, câmera das cenas: a panorâmica fica ao lado da criança mesmo com o alvo atrás de um morro, e
    /// closeup e volta não deixam o Bipe nem outro ator colado na lente.
    /// </summary>
    public class Fracos102CutscenePlayTests
    {
        private const float MaxWaitSeconds = 8f;
        private GameContext _game;
        private FakePlayer _player;
        private GameObject _root;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _, Vector3.zero);
            _root = new GameObject("Fracos102Cena");
            _made.Add(TestKit.Floor());
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private CutsceneDirector Director(params CutsceneShot[] shots)
        {
            var seconds = 0f;
            foreach (var s in shots) seconds += s.seconds;
            var book = new CutsceneBook
            {
                story = "teste",
                scenes = new[]
                {
                    new CutsceneDef
                    {
                        id = "s1", level = "t", trigger = Cutscene.MissionEnd, mission = "m", seconds = seconds, shots = shots,
                        actions = new[]
                        {
                            new CutsceneAction { at = 0f, act = Cutscene.ActSpawn, prop = "x", target = "hero", offset = new Vector3(0f, 0f, 5f), name = "g", ground = true },
                        }
                    }
                }
            };
            var d = CutsceneDirector.Create(_game, _root.transform);
            d.TextLoader = _ => null;
            d.ClipLoader = _ => null;
            d.IsSeen = _ => false;
            d.MarkSeen = _ => { };
            d.StageBipe = (at, look) => { };
            d.UseBook(book, "teste");
            d.UseLevel("t", null);
            return d;
        }

        private IEnumerator Until(CutsceneDirector d, float elapsed)
        {
            for (var t = 0f; (!d.Playing || d.Elapsed < elapsed) && t < MaxWaitSeconds; t += Time.deltaTime) yield return null;
            Assert.IsTrue(d.Playing, "a cena não está tocando");
        }

        private GameObject Wall(Vector3 center, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = center;
            wall.transform.localScale = size;
            _made.Add(wall);
            Physics.SyncTransforms();
            return wall;
        }

        [UnityTest]
        public IEnumerator Fracos102_panoramica_fica_ao_lado_da_crianca_com_o_alvo_atras_do_morro()
        {
            // Morro entre a criança e o ponto para onde a panorâmica vira (20 m adiante).
            Wall(new Vector3(0f, 5f, 10f), new Vector3(40f, 10f, 2f));
            var d = Director(new CutsceneShot { type = Cutscene.ShotPan, target = "hero:0,2,20", seconds = 3f });
            Assert.IsTrue(d.Play("s1"));
            yield return Until(d, 1.6f);
            var away = d.CameraPose.position - _player.Center;
            Assert.Less(away.magnitude, 5.5f, "a câmera da panorâmica não sai de perto da criança");
            Assert.Less(d.CameraPose.position.z, 8.5f, "nem atravessa para o lado do morro");
        }

        [UnityTest]
        public IEnumerator Fracos102_panoramica_com_parede_atras_chega_para_perto_da_crianca()
        {
            // Parede logo atrás da criança, onde a câmera da panorâmica ficaria (2,8 m para trás).
            Wall(new Vector3(0f, 5f, -2.2f), new Vector3(40f, 10f, 0.6f));
            var d = Director(new CutsceneShot { type = Cutscene.ShotPan, target = "hero:0,2,20", seconds = 3f });
            Assert.IsTrue(d.Play("s1"));
            yield return Until(d, 1.6f);
            Assert.Greater(d.CameraPose.position.z, -1.9f, "a câmera fica do lado de cá da parede");
        }

        [UnityTest]
        public IEnumerator Fracos102_closeup_e_volta_nao_deixam_o_bipe_colado_na_lente()
        {
            foreach (var type in new[] { Cutscene.ShotCloseup, Cutscene.ShotOrbit })
            {
                var d = Director(new CutsceneShot { type = type, target = "prop:g", seconds = 3f, dist = 3f, lift = 1.2f });
                // O Bipe paira entre a criança e o adereço, bem onde a câmera dessas tomadas olha.
                var bipe = new GameObject("Bipe").transform;
                _made.Add(bipe.gameObject);
                bipe.position = new Vector3(0.35f, 1.3f, 3f);
                d.Bipe = () => bipe;
                Assert.IsTrue(d.Play("s1"));
                foreach (var at in new[] { 1.2f, 1.8f, 2.6f })   // depois que a câmera saiu da criança (0,9 s)
                {
                    yield return Until(d, at);
                    var cam = d.CameraPose.position;
                    var line = d.CameraPose.rotation * Vector3.forward;
                    var along = Vector3.Dot(bipe.position - cam, line);
                    var off = (bipe.position - (cam + line * along)).magnitude;
                    Assert.IsTrue(along < 0f || along > 2.4f || off >= 0.7f, $"{type} em {at} s: o Bipe está a {off:0.00} m da linha da câmera, {along:0.00} m à frente dela");
                }
                Object.Destroy(d.gameObject);
                yield return null;
            }
        }
    }
}
