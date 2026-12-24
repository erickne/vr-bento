using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 72: os vilões do BaddieLook montados no Rig (peças, juntas, estados).</summary>
    public class InimigosRigPlayTests
    {
        private static readonly string[] All =
        {
            "giant", "tower", "hopper", "charger", "cannon", "monkey", "bomber", "crab", "mole", "ghost", "twins", "twin",
            "roller", "snowman", "boss", "diver", "flock", "owl", "bat", "bee", "dragonfly", "gull", "vulture", "balloonist",
            "flyfish", "magma", "penguin", "sandshark", "stormcloud", "spider", "puffer", "knight", "mimic", "whistler",
            "medic", "beaver", "sumo", "popper", "tossers", "stack", "blower", "centipede", "segment", "octopus", "golem",
            "cloudwhale", "yeti", "sandworm", "firefly", "duo", "robot", "slime",
        };

        private GameObject _root;

        [TearDown]
        public void Clean() { if (_root != null) Object.Destroy(_root); }

        private BaddieLook Make(string type)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Inimigo");
            return BaddieLook.Build(_root.transform, type);
        }

        [Test]
        public void Inimigos_todos_no_rig_sem_colisor_e_dentro_do_limite()
        {
            foreach (var type in All)
            {
                var look = Make(type);
                Assert.IsNotNull(look.Rig, type);
                Assert.IsNotNull(look.Rig.Joint(RigJoint.Hips), type);
                Assert.That(look.PartCount, Is.InRange(4, BaddieLook.PartLimit), type);
                Assert.AreEqual(0, _root.GetComponentsInChildren<Collider>(true).Length, type);
            }
        }

        [Test]
        public void Inimigos_pecas_com_nome_nao_sao_juntas_do_rig()
        {
            // Os tipos giram essas peças à mão: se fossem juntas, o Rig apagaria o movimento a cada quadro.
            var look = Make("bomber");
            var wing = look.Get("WingL");
            Assert.IsNotNull(wing);
            for (var j = 0; j < (int)RigJoint.Count; j++) Assert.AreNotSame(wing, look.Rig.Joint((RigJoint)j));
            look = Make("crab");
            Assert.IsNotNull(look.Get("ClawL"));
            Assert.AreNotSame(look.Get("ClawL"), look.Rig.Joint(RigJoint.ArmL));
        }

        [Test]
        public void Inimigos_quem_tem_pe_anda_com_perna_do_rig()
        {
            foreach (var type in new[] { "giant", "tower", "monkey", "boss", "knight", "golem", "penguin", "sumo" })
                Assert.IsNotNull(Make(type).Rig.Joint(RigJoint.LegL), type);
            Assert.IsNotNull(Make("charger").Rig.Joint(RigJoint.FrontR));
            var giant = Make("giant");
            Assert.AreSame(giant.Rig.Joint(RigJoint.LegR), giant.Get("FootR").parent, "o pé erguido fica dentro da perna");
        }

        [Test]
        public void Inimigos_andando_a_perna_balanca()
        {
            var look = Make("giant");
            var leg = look.Rig.Joint(RigJoint.LegL);
            var rest = leg.localRotation;
            look.Drive(1.2f);
            var most = 0f;
            for (var i = 0; i < 60; i++)
            {
                look.Rig.Step(1f / 30f);
                most = Mathf.Max(most, Quaternion.Angle(rest, leg.localRotation));
            }
            Assert.Greater(most, 10f);
        }

        [Test]
        public void Inimigos_estados_trocam_o_modo_do_rig()
        {
            var look = Make("hopper");
            Assert.AreEqual(RigFace.Angry, look.Rig.DefaultFace);
            look.SetEyesClosed(true);
            Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode);
            Assert.IsTrue(look.Rig.EyesClosed);
            look.SetBubble(true);
            Assert.AreEqual(RigMode.Trapped, look.Rig.Mode);
            look.SetEyesClosed(false);
            Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
            Assert.IsFalse(look.Rig.EyesClosed);
            look.Warn();
            Assert.IsTrue(look.Rig.Playing(RigShot.Attack));
            look.Flinch();
            Assert.IsTrue(look.Rig.Playing(RigShot.Hit));
            look.SetAsleep(true);
            Assert.IsTrue(look.Rig.EyesClosed);
            Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
        }

        [Test]
        public void Inimigos_chefao_mais_pesado_e_janela_visivel()
        {
            var normal = Make("boss").Rig.WalkSpeed;
            var look = Make("boss");
            look.Heavy();
            Assert.Less(look.Rig.WalkSpeed, normal);
            Assert.Greater(look.Rig.Size, look.HeightM);
            look.SetWeak(true);
            Assert.Greater(look.Rig.EyeScale, 1f);
            Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode);
            Assert.AreEqual(RigFace.Dizzy, look.Rig.FaceOverride);
            look.SetWeak(false);
            Assert.AreEqual(1f, look.Rig.EyeScale);
            Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
        }
    }
}
