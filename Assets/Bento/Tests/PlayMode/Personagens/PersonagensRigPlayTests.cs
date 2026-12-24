using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 68: o jeito único de animar (Rig), os bichos, o Bipe e os vilões antigos montados nele.</summary>
    public class PersonagensRigPlayTests
    {
        private const float Dt = 1f / 60f;
        private const float LegM = 0.4f;
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        // Boneco de duas pernas com um marcador na sola de cada pé; o Rig fica parado e o teste dá os passos.
        private Rig Biped(out Transform soleL, out Transform soleR)
        {
            _root = new GameObject("RigTest");
            var rig = Rig.Create(_root.transform, RigGait.Biped, 1f, LegM);
            rig.enabled = false;
            var hips = rig.AddJoint(RigJoint.Hips, null, Vector3.zero);
            var legL = rig.AddJoint(RigJoint.LegL, hips, new Vector3(-0.1f, LegM, 0f));
            var legR = rig.AddJoint(RigJoint.LegR, hips, new Vector3(0.1f, LegM, 0f));
            soleL = new GameObject("SoleL").transform;
            soleL.SetParent(legL, false);
            soleL.localPosition = new Vector3(0f, -LegM, 0f);
            soleR = new GameObject("SoleR").transform;
            soleR.SetParent(legR, false);
            soleR.localPosition = new Vector3(0f, -LegM, 0f);
            return rig;
        }

        [Test]
        public void Curvas_tem_antecipacao_e_sobra()
        {
            Assert.That(Ease.Anticipate(0.1f), Is.LessThan(0f), "recua antes de ir");
            var peak = 0f;
            for (var t = 0f; t <= 1f; t += 0.02f) peak = Mathf.Max(peak, Ease.BackOut(t));
            Assert.That(peak, Is.GreaterThan(1.02f), "passa do ponto e volta");
            Assert.AreEqual(1f, Ease.BackOut(1f), 1e-4f);
            Assert.AreEqual(0f, Ease.Envelope(0f, 1f, 0.1f, 0.1f), 1e-4f);
        }

        [Test]
        public void Andando_o_pe_de_apoio_fica_no_chao_e_as_pernas_alternam()
        {
            var rig = Biped(out var soleL, out var soleR);
            var maxGap = 0f;
            var minPitch = 0f;
            var maxPitch = 0f;
            for (var i = 0; i < 180; i++)
            {
                _root.transform.position += Vector3.forward * (1.2f * Dt);
                rig.Step(Dt);
                if (i < 60) continue;   // espera a velocidade medida assentar
                var lowest = Mathf.Min(soleL.position.y, soleR.position.y);
                maxGap = Mathf.Max(maxGap, Mathf.Abs(lowest));
                var pitch = Mathf.DeltaAngle(0f, rig.Joint(RigJoint.LegL).localEulerAngles.x);
                minPitch = Mathf.Min(minPitch, pitch);
                maxPitch = Mathf.Max(maxPitch, pitch);
            }
            Assert.That(maxGap, Is.LessThan(0.03f), "o pé mais baixo não afunda nem flutua");
            Assert.That(minPitch, Is.LessThan(-10f), "a perna vai para a frente");
            Assert.That(maxPitch, Is.GreaterThan(10f), "e para trás");
            Assert.That(rig.StepDegrees, Is.GreaterThan(15f));
        }

        [Test]
        public void Troca_de_clipe_mistura_suave()
        {
            var rig = Biped(out _, out _);
            rig.Step(Dt);
            rig.SetMode(RigMode.Cheer);
            rig.Step(Dt);
            var w = rig.Weight(RigMode.Cheer);
            Assert.That(w, Is.InRange(0.01f, 0.5f), "não pula de uma vez");
            for (var i = 0; i < 30; i++) rig.Step(Dt);
            Assert.AreEqual(1f, rig.Weight(RigMode.Cheer), 1e-3f);
            Assert.AreEqual(0f, rig.Weight(RigMode.Normal), 1e-3f);
            Assert.AreEqual(RigFace.Happy, rig.Face);
        }

        [Test]
        public void Amassar_no_pouso_mantem_o_volume()
        {
            var rig = Biped(out _, out _);
            rig.Play(RigShot.Land);
            var squashed = false;
            for (var i = 0; i < 20; i++)
            {
                rig.Step(Dt);
                var s = rig.Root.localScale;
                Assert.AreEqual(1f, s.x * s.y * s.z, 0.01f, "volume");
                if (s.y < 0.9f) squashed = true;
            }
            Assert.IsTrue(squashed, "o pouso amassa");
        }

        [Test]
        public void Olhos_piscam_e_seguem_o_alvo()
        {
            var rig = Biped(out _, out _);
            var head = rig.AddJoint(RigJoint.Head, rig.Joint(RigJoint.Hips), new Vector3(0f, 0.9f, 0f));
            var eye = Shapes.Ball(head, new Vector3(0f, 0f, 0.1f), Vector3.one * 0.1f, Color.white).transform;
            var pupil = Shapes.Ball(eye, new Vector3(0f, 0f, 0.3f), Vector3.one * 0.6f, Color.black).transform;
            rig.AddEye(eye, pupil);
            var target = new GameObject("Alvo").transform;
            target.SetParent(_root.transform, false);
            target.position = new Vector3(3f, 0.9f, 1f);
            rig.LookTarget = target;
            for (var i = 0; i < 360; i++) rig.Step(Dt);
            Assert.That(rig.Blinks, Is.GreaterThanOrEqualTo(1));
            Assert.That(pupil.localPosition.x, Is.GreaterThan(0.05f), "pupila vai para o lado do alvo");
            Assert.That(Mathf.DeltaAngle(0f, head.localEulerAngles.y), Is.GreaterThan(20f), "a cabeça vira");
        }

        [UnityTest]
        public IEnumerator Longe_da_camera_para_de_animar()
        {
            Biped(out _, out _);
            var rig = _root.GetComponentInChildren<Rig>();
            rig.enabled = true;
            var viewer = new GameObject("Olho").transform;
            viewer.SetParent(_root.transform, false);
            viewer.position = new Vector3(0f, 0f, 100f);
            rig.Viewer = viewer;
            yield return null;
            yield return null;
            var before = rig.Animated;
            for (var i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(rig.Culled);
            Assert.AreEqual(before, rig.Animated);
            viewer.position = new Vector3(0f, 0f, 3f);
            for (var i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(rig.Culled);
            Assert.That(rig.Animated, Is.GreaterThan(before));
        }

        [UnityTest]
        public IEnumerator Bicho_preso_na_bolha_nada_no_ar_e_feliz_comemora()
        {
            _root = new GameObject("Bicho");
            var look = CreatureLook.Build(_root.transform, "fox", new Color(0.9f, 0.5f, 0.2f));
            look.SetScared(true);
            look.SetTrapped(true);
            yield return null;
            Assert.AreEqual(RigMode.Trapped, look.Rig.Mode);
            Assert.AreEqual(RigFace.Scared, look.Rig.Face);
            look.SetTrapped(false);
            look.SetScared(false);
            look.SetHappy(true);
            yield return null;
            Assert.AreEqual(RigMode.Cheer, look.Rig.Mode);
        }

        [UnityTest]
        public IEnumerator Vilao_atordoado_fica_tonto_de_olhos_fechados()
        {
            _root = new GameObject("Vilao");
            var look = VillainLook.Build(_root.transform, "deer");
            Assert.That(look.PartCount, Is.InRange(10, 18));
            yield return null;
            Assert.AreEqual(RigFace.Angry, look.Rig.Face);
            look.SetEyesClosed(true);
            yield return null;
            Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode);
            Assert.AreEqual(RigFace.Asleep, look.Rig.Face);
            look.SetEyesClosed(false);
            yield return null;
            Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
        }

        [UnityTest]
        public IEnumerator Robo_andando_pisa_no_chao_e_dobra_o_joelho()
        {
            _root = new GameObject("Robo");
            var avatar = PlayerAvatar.Create(_root.transform);
            Transform footL = null, kneeL = null;
            foreach (var t in avatar.GetComponentsInChildren<Transform>())
            {
                if (t.name == "Foot" && footL == null) footL = t;
                if (t.name == "Knee" && kneeL == null) kneeL = t;
            }
            Assert.IsNotNull(footL);
            var lowest = float.MaxValue;
            var highest = float.MinValue;
            var maxKnee = 0f;
            for (var t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                _root.transform.position += Vector3.forward * (3f * Time.deltaTime);
                yield return null;
                if (t < 0.4f) continue;
                var y = footL.position.y;
                lowest = Mathf.Min(lowest, y);
                highest = Mathf.Max(highest, y);
                maxKnee = Mathf.Max(maxKnee, Mathf.DeltaAngle(0f, kneeL.localEulerAngles.x));
            }
            Assert.That(lowest, Is.InRange(0.04f, 0.14f), "o pé desce até o chão");
            Assert.That(highest - lowest, Is.GreaterThan(0.03f), "e sobe no passo");
            Assert.That(maxKnee, Is.GreaterThan(20f), "o joelho dobra");
        }

        [Test]
        public void Todas_as_especies_e_viloes_montam_dentro_do_limite_sem_colisor()
        {
            foreach (var s in new[] { "fox", "bunny", "bird", "frog", "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin", "x" })
            {
                var go = new GameObject(s);
                var look = CreatureLook.Build(go.transform, s, Color.cyan);
                Assert.That(look.PartCount, Is.InRange(8, 22), s);
                Assert.That(look.Eyes.Length, Is.GreaterThanOrEqualTo(2), s);
                Assert.AreEqual(0, go.GetComponentsInChildren<Collider>().Length, s);
                Object.DestroyImmediate(go);
            }
            foreach (var v in new[] { "deer", "hooded", "alien", "rival" })
            {
                var go = new GameObject(v);
                Assert.That(VillainLook.Build(go.transform, v).PartCount, Is.InRange(10, 18), v);
                Object.DestroyImmediate(go);
            }
        }
    }
}
