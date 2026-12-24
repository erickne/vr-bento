using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Robô articulado (cartão 80): juntas, pés no chão por IK, mãos na alça, nada de NaN, encaixes e primeira pessoa.</summary>
    public class RoboArticuladoPlayTests
    {
        private GameObject _floor;
        private Transform _body;
        private PlayerAvatar _avatar;

        [SetUp]
        public void SetUp()
        {
            _floor = TestKit.Floor();
            _body = new GameObject("RoboBody").transform;
            _avatar = PlayerAvatar.Create(_body);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_body.gameObject);
            Object.Destroy(_floor);
        }

        private IEnumerator Run(float seconds, Vector3 velocity, System.Action each = null)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                _body.position += velocity * Time.deltaTime;
                each?.Invoke();
                yield return null;
            }
        }

        [Test]
        public void Robo_tem_as_juntas_novas()
        {
            for (var i = 0; i < 4; i++)
            {
                Assert.IsNotNull(_avatar.LimbRoot(i));
                Assert.IsNotNull(_avatar.LimbMid(i));
                Assert.IsNotNull(_avatar.LimbEnd(i));
                Assert.IsTrue(_avatar.LimbEnd(i).IsChildOf(_avatar.LimbMid(i)) && _avatar.LimbMid(i).IsChildOf(_avatar.LimbRoot(i)));
            }
            Assert.AreEqual("Elbow", _avatar.LimbMid(0).name);
            Assert.AreEqual("Hand", _avatar.LimbEnd(1).name);
            Assert.AreEqual("Knee", _avatar.LimbMid(2).name);
            Assert.AreEqual("Foot", _avatar.LimbEnd(3).name);
            foreach (var t in new[] { _avatar.Neck, _avatar.Waist, _avatar.Hips, _avatar.Antenna, _avatar.Backpack })
                Assert.IsTrue(t != null && t.IsChildOf(_avatar.transform));
            Assert.AreEqual(5, _avatar.SuitParts.Count, "o macacão clássico continua com 5 peças pintadas");
        }

        [UnityTest]
        public IEnumerator Robo_andando_pisa_no_chao_sem_esticar_a_perna_alem_do_que_tem()
        {
            yield return Run(0.4f, Vector3.zero);
            var lowest = 9f;
            var highest = -9f;
            var reach = PlayerAvatar.ThighM + PlayerAvatar.ShinM;
            yield return Run(1.2f, Vector3.forward * 3f, () =>
            {
                for (var f = 0; f < 2; f++)
                {
                    var y = _avatar.SoleWorld(f).y;
                    lowest = Mathf.Min(lowest, y);
                    highest = Mathf.Max(highest, y);
                    var leg = Vector3.Distance(_avatar.LimbRoot(2 + f).position, _avatar.LimbEnd(2 + f).position);
                    Assert.LessOrEqual(leg, reach * 1.03f, "a perna não estica além do tamanho");
                    Assert.GreaterOrEqual(y, -0.03f, "a sola não afunda no chão");
                }
            });
            Assert.LessOrEqual(lowest, 0.02f, "algum pé encosta no chão");
            Assert.Greater(highest, 0.03f, "o pé sobe no passo");
            Assert.Less(highest, 0.2f);
            Assert.Greater(_avatar.LegIkWeight, 0.9f);
        }

        [UnityTest]
        public IEnumerator Robo_parado_num_degrau_poe_cada_pe_na_sua_altura()
        {
            // Degrau de 15 cm só embaixo do pé esquerdo.
            var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.transform.position = new Vector3(-0.35f, 0.075f, 0f);
            step.transform.localScale = new Vector3(0.5f, 0.15f, 1f);
            yield return Run(0.8f, Vector3.zero);
            Assert.AreEqual(0.15f, _avatar.SoleWorld(0).y, 0.035f, "pé esquerdo em cima do degrau");
            Assert.AreEqual(0f, _avatar.SoleWorld(1).y, 0.035f, "pé direito no chão");
            Object.Destroy(step);
        }

        [UnityTest]
        public IEnumerator Robo_segura_a_alca_com_as_duas_maos_e_solta_sozinho()
        {
            _body.position = new Vector3(0f, 1.5f, 0f);
            yield return Run(0.6f, Vector3.forward, () => _avatar.HoldAt(_body.position + Vector3.up * 1.1f));
            Assert.IsTrue(_avatar.Gripping);
            var handle = _body.position + Vector3.up * 1.1f;
            for (var a = 0; a < 2; a++)
            {
                Assert.Greater(_avatar.ArmIkWeight(a), 0.9f);
                Assert.Less(Vector3.Distance(_avatar.LimbEnd(a).position, handle), 0.2f, "a mão chega na alça");
            }
            yield return null;
            yield return null;
            yield return null;
            yield return null;
            Assert.IsFalse(_avatar.Gripping, "sem ninguém segurando, solta");
        }

        [UnityTest]
        public IEnumerator Robo_nenhum_jeito_gera_pose_invalida()
        {
            void Check(string state)
            {
                foreach (var t in _avatar.GetComponentsInChildren<Transform>(true))
                {
                    var p = t.localPosition; var q = t.localRotation; var s = t.localScale;
                    var ok = !(float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z)
                        || float.IsNaN(q.x + q.y + q.z + q.w) || float.IsNaN(s.x + s.y + s.z));
                    Assert.IsTrue(ok, $"{state}: {t.name} inválido");
                }
            }
            yield return Run(0.3f, Vector3.zero); Check("parado");
            yield return Run(0.4f, Vector3.forward * 7f); Check("correndo");
            _avatar.OnJump(); yield return Run(0.2f, new Vector3(0f, 4f, 2f)); Check("pulo");
            _avatar.OnJump(); _avatar.Spin(); yield return Run(0.2f, new Vector3(0f, 3f, 2f)); Check("pulo duplo");
            yield return Run(0.3f, new Vector3(0f, -6f, 0f)); Check("caindo");
            _body.position = Vector3.zero; _avatar.OnLand(); yield return Run(0.2f, Vector3.zero); Check("pouso");
            foreach (var m in new[] { "dive", "slide", "roll", "dash", "pound" })
            {
                _avatar.SetMove(m); yield return Run(0.15f, Vector3.forward * 5f); Check(m);
            }
            _avatar.SetMove("");
            _avatar.Twist(); yield return Run(0.15f, Vector3.zero); Check("parede");
            for (var d = 1; d <= 4; d++)
            {
                var t0 = 0f;
                yield return Run(0.5f, Vector3.zero, () => { t0 += Time.deltaTime; _avatar.SetDance(d, t0); });
                Check("dança " + d);
            }
            _avatar.SetDance(0, 0f);
            _avatar.Hit(); yield return Run(0.2f, Vector3.zero); Check("susto");
            _avatar.Aim(Vector3.forward); yield return Run(0.1f, Vector3.zero); Check("bolha");
            Assert.IsTrue(_avatar.Pointing(1), "aponta com o dedo ao soltar a bolha");
            _avatar.Carrying = true; yield return Run(0.3f, Vector3.forward * 3f); Check("carregando");
            yield return Run(0.4f, Vector3.up * 0.5f, () => _avatar.HoldAt(_body.position, true)); Check("escada");
            _avatar.Appear(); _body.position = new Vector3(5f, 0f, 5f); yield return Run(0.4f, Vector3.zero); Check("voltou");
            // Parado muito tempo: as mexidas também não quebram nada.
            _avatar.Carrying = false;
            yield return Run(4.5f, Vector3.zero); Check("mexidas");
        }

        [UnityTest]
        public IEnumerator Robo_encaixes_continuam_e_bota_segue_o_pe()
        {
            var heroes = new System.Collections.Generic.List<CharacterDef>(CharacterRoster.Builtin());
            heroes.AddRange(CharacterRoster.For("espaco"));
            foreach (var c in heroes)
            {
                _avatar.SetCharacter(c);
                foreach (var a in new[] { _avatar.HeadAnchor, _avatar.BackAnchor, _avatar.FeetAnchor })
                    Assert.IsTrue(a != null && a.IsChildOf(_avatar.transform), c.Id);
            }
            _avatar.SetCharacter(null);
            // Uma bota no pé direito, como o guarda-roupa põe: no encaixe dos pés, perto do chão.
            var boot = new GameObject("BootR").transform;
            boot.SetParent(_avatar.FeetAnchor, false);
            boot.localPosition = new Vector3(0.1f, 0.03f, 0.04f);
            yield return Run(0.4f, Vector3.zero);
            yield return Run(0.8f, Vector3.forward * 3f, () =>
                Assert.Less(Vector3.Distance(boot.position, _avatar.SoleWorld(1)), 0.12f, "a bota vai com o pé"));
            Assert.AreEqual(_avatar.FeetAnchor, boot.parent, "a bota continua no encaixe (o guarda-roupa limpa por ele)");
        }

        [UnityTest]
        public IEnumerator Robo_primeira_pessoa_esconde_tudo()
        {
            yield return null;
            Assert.Greater(RoboCusto.Renderers(_avatar.gameObject), 0);
            _avatar.SetVisible(false);
            Assert.AreEqual(0, _body.GetComponentsInChildren<Renderer>(false).Length, "no óculos nenhuma peça fica na frente da câmera");
            _avatar.SetVisible(true);
            yield return null;
            Assert.Greater(RoboCusto.Renderers(_avatar.gameObject), 0);
        }

        [Test]
        public void Robo_custa_menos_que_o_dobro()
        {
            // Antes do cartão 80: 25 peças e 8088 triângulos.
            Assert.Less(RoboCusto.Renderers(_avatar.gameObject), 50);
            Assert.Less(RoboCusto.Triangles(_avatar.gameObject), 2 * 8088);
        }
    }
}
