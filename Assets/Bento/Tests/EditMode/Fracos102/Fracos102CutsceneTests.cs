using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 102: a tomada pode pedir quanto da tela o alvo ocupa (fill), e a passarona pede.</summary>
    public class Fracos102CutsceneTests
    {
        private const float Fov = 60f;
        private static readonly float Half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);

        private static Pose From(Vector3 at) => CutsceneCamera.Aim(at, Vector3.zero);

        [Test]
        public void Fracos102_sem_fill_o_enquadramento_e_o_de_antes()
        {
            var pose = From(new Vector3(0f, 2f, -5f));
            foreach (var type in new[] { Cutscene.ShotCloseup, Cutscene.ShotOrbit, Cutscene.ShotLook, Cutscene.ShotPan })
            {
                var old = CutsceneCamera.Frame(pose, type, Vector3.zero, 2f, Fov);
                var same = CutsceneCamera.Frame(pose, type, Vector3.zero, 2f, Fov, 0f);
                Assert.Less((old.position - same.position).magnitude, 1e-4f, type);
            }
            // Closeup de sempre: o alvo enche 45% da tela.
            var close = CutsceneCamera.Frame(pose, Cutscene.ShotCloseup, Vector3.zero, 2f, Fov);
            Assert.AreEqual(2f / (2f * 0.45f * Half), close.position.magnitude, 0.01f);
        }

        [Test]
        public void Fracos102_fill_manda_no_tamanho_do_alvo_na_tela()
        {
            // Pássaro de asa aberta: 6,4 m de "altura" para a conta (0,6 da largura). Com fill 0,8 a câmera chega bem mais perto.
            var pose = From(new Vector3(0f, 2f, -7f));
            foreach (var type in new[] { Cutscene.ShotCloseup, Cutscene.ShotOrbit, Cutscene.ShotLook })
            {
                var plain = CutsceneCamera.Frame(pose, type, Vector3.zero, 6.4f, Fov);
                var asked = CutsceneCamera.Frame(pose, type, Vector3.zero, 6.4f, Fov, 0.8f);
                Assert.AreEqual(6.4f / (2f * 0.8f * Half), asked.position.magnitude, 0.01f, type);
                Assert.Less(asked.position.magnitude, plain.position.magnitude - 2f, type + ": mais perto que o padrão");
                // Continua olhando o meio do alvo.
                Assert.Less(Vector3.Angle(asked.rotation * Vector3.forward, -asked.position), 0.5f, type);
            }
            // Tomadas que não enquadram ignoram o pedido.
            var pan = CutsceneCamera.Frame(pose, Cutscene.ShotPan, Vector3.zero, 6.4f, Fov, 0.8f);
            Assert.Less((pan.position - pose.position).magnitude, 1e-4f);
        }

        [Test]
        public void Fracos102_fill_tem_teto_e_nunca_cola_no_alvo()
        {
            var pose = From(new Vector3(0f, 1f, -5f));
            var huge = CutsceneCamera.Frame(pose, Cutscene.ShotCloseup, Vector3.zero, 4f, Fov, 9f);
            Assert.AreEqual(4f / (2f * 1.2f * Half), huge.position.magnitude, 0.01f, "pedido maior que o teto vale o teto");
            var tiny = CutsceneCamera.Frame(pose, Cutscene.ShotCloseup, Vector3.zero, 0.3f, Fov, 1f);
            Assert.GreaterOrEqual(tiny.position.magnitude, 1.6f - 0.001f, "nunca mais perto que a distância mínima");
        }

        [Test]
        public void Fracos102_a_passarona_pede_a_rainha_grande_na_tela()
        {
            var asset = Resources.Load<TextAsset>(Cutscene.Path("nave-do-bipe"));
            Assert.IsNotNull(asset);
            var scene = CutsceneBook.FromJson(asset.text).Find("cena-passarona");
            Assert.IsNotNull(scene);
            var queen = scene.shots.Where(s => s.target == "prop:rainha").ToArray();
            Assert.Greater(queen.Length, 0);
            foreach (var shot in queen) Assert.GreaterOrEqual(shot.fill, 0.6f, shot.type);
            // Fora a passarona e a fabriquinha, ninguém pede nada: o enquadramento das outras cenas não mudou.
            foreach (var other in CutsceneBook.FromJson(asset.text).scenes)
                if (other.id != "cena-passarona" && other.id != "cena-fabriquinha")
                    foreach (var shot in other.shots) Assert.AreEqual(0f, shot.fill, other.id);
        }

        [Test]
        public void Fracos102_a_fabriquinha_abre_na_engrenagem_e_nao_embaixo_da_passarela()
        {
            // A criança termina a missão dentro da fábrica, embaixo da passarela: olhar "a fábrica" do ombro dela
            // enchia a tela de tábuas. A primeira tomada agora acompanha a engrenagem que entra na máquina.
            var asset = Resources.Load<TextAsset>(Cutscene.Path("nave-do-bipe"));
            var scene = CutsceneBook.FromJson(asset.text).Find("cena-fabriquinha");
            Assert.IsNotNull(scene);
            var first = scene.shots[0];
            Assert.AreEqual(Cutscene.ShotCloseup, first.type);
            Assert.AreEqual("prop:engrenagem", first.target);
            Assert.Greater(first.fill, 0f);
            Assert.Less(first.fill, 0.35f, "aberta: a engrenagem pequena, a oficina em volta");
            // A engrenagem nasce no começo da cena, antes da tomada precisar dela.
            Assert.IsTrue(scene.actions.Any(a => a.act == Cutscene.ActSpawn && a.name == "engrenagem" && a.at <= 0f));
            Assert.AreEqual(scene.seconds, scene.shots.Sum(s => s.seconds), 0.001f, "a soma das tomadas continua a duração da cena");
        }
    }
}
