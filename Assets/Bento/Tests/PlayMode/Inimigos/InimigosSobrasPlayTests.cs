using System.Collections.Generic;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 81: cabeça que olha, perna-de-pau de costas, batedor fugindo, poses novas, custo e sem NaN.</summary>
    public class InimigosSobrasPlayTests
    {
        private const float Dt = 1f / 30f;
        private static readonly string[] WithHead = { "hopper", "charger", "crab", "knight", "tower", "monkey", "diver", "boss", "yeti", "giant", "snowman" };

        // Peças e triângulos de cada tipo antes do cartão 81 (folha "antes"): o teto é 1,5 vez isto.
        private static readonly Dictionary<string, (int r, int t)> Before = new Dictionary<string, (int, int)>
        {
            { "giant", (20, 6732) }, { "tower", (18, 6048) }, { "hopper", (23, 7596) }, { "charger", (28, 7296) },
            { "cannon", (22, 8016) }, { "monkey", (27, 11052) }, { "bomber", (18, 5712) }, { "crab", (26, 8388) },
            { "mole", (15, 5712) }, { "ghost", (20, 7848) }, { "twins", (23, 8484) }, { "twin", (11, 4092) },
            { "roller", (27, 7488) }, { "snowman", (23, 8484) }, { "boss", (26, 7524) }, { "diver", (17, 6288) },
            { "flock", (64, 23520) }, { "owl", (20, 7320) }, { "bat", (17, 5760) }, { "bee", (17, 6072) },
            { "dragonfly", (18, 7008) }, { "gull", (17, 6180) }, { "vulture", (17, 6312) },
            { "balloonist", (14, 4800) }, { "flyfish", (15, 5952) }, { "magma", (14, 5520) },
            { "penguin", (16, 4920) }, { "sandshark", (14, 4620) }, { "stormcloud", (14, 5256) },
            { "spider", (19, 5760) }, { "puffer", (22, 6336) }, { "knight", (18, 6264) }, { "mimic", (20, 5568) },
            { "whistler", (15, 5232) }, { "medic", (17, 5808) }, { "beaver", (14, 5016) }, { "sumo", (16, 5184) },
            { "popper", (16, 6120) }, { "tossers", (24, 9072) }, { "stack", (33, 12672) }, { "blower", (18, 6240) },
            { "centipede", (15, 4944) }, { "segment", (4, 1008) }, { "octopus", (24, 9840) }, { "golem", (16, 5460) },
            { "cloudwhale", (19, 7548) }, { "yeti", (15, 4812) }, { "sandworm", (13, 4848) },
            { "firefly", (16, 5904) }, { "duo", (28, 10080) }, { "robot", (18, 5520) }, { "slime", (11, 4224) },
            { "thief", (14, 4512) },
        };

        private GameObject _root;
        private Transform _target;

        [TearDown]
        public void Clean()
        {
            if (_root != null) Object.Destroy(_root);
            if (_target != null) Object.Destroy(_target.gameObject);
        }

        private BaddieLook Make(string type, Color? color = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Inimigo");
            return BaddieLook.Build(_root.transform, type, color);
        }

        private Transform Target(Vector3 at)
        {
            if (_target == null) _target = new GameObject("Alvo").transform;
            _target.position = at;
            return _target;
        }

        private static void Run(BaddieLook look, int frames)
        {
            for (var i = 0; i < frames; i++) look.Rig.Step(Dt);
        }

        // Giro da cabeça para o lado (graus, + direita), no espaço do pai.
        private static float Yaw(Transform head)
        {
            var f = head.localRotation * Vector3.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        [Test]
        public void Inimigos_tem_junta_de_cabeca_com_os_olhos_dentro()
        {
            foreach (var type in WithHead)
            {
                var look = Make(type);
                Assert.IsNotNull(look.Head, type);
                Assert.AreSame(look.Head, look.Rig.Joint(RigJoint.Head), type);
                Assert.Greater(look.Head.GetComponentsInChildren<Renderer>(true).Length, 2, type + ": olhos e cara na cabeça");
            }
        }

        [Test]
        public void Inimigos_cabeca_vira_para_a_crianca_dentro_do_limite()
        {
            foreach (var type in new[] { "monkey", "knight", "boss", "hopper", "giant" })
            {
                var look = Make(type);
                var h = look.HeightM;
                look.Watch(Target(new Vector3(3f, h * 0.7f, 3f)), null);
                Run(look, 45);
                var right = Yaw(look.Head);
                look.Watch(Target(new Vector3(-3f, h * 0.7f, 3f)), null);
                Run(look, 45);
                var left = Yaw(look.Head);
                Assert.Greater(right - left, look.Neckless ? 8f : 30f, type + ": vira para o lado da criança");
                // Criança bem atrás: a cabeça para no limite (mais o balanço de quem está parado).
                look.Watch(Target(new Vector3(0.3f, h * 0.7f, -3f)), null);
                var most = 0f;
                for (var i = 0; i < 90; i++) { look.Rig.Step(Dt); most = Mathf.Max(most, Mathf.Abs(Yaw(look.Head))); }
                var limit = look.Neckless ? 20f : 65f;
                Assert.LessOrEqual(most, limit + 22f, type + ": nunca vira a cabeça além do limite");
                Assert.Greater(most, limit * 0.6f, type + ": vira até perto do limite");
            }
        }

        [Test]
        public void Inimigos_cabeca_de_quem_nao_tem_pescoco_vira_pouco()
        {
            var look = Make("giant");
            Assert.IsTrue(look.Neckless);
            Assert.LessOrEqual(look.Rig.LookYawLimit, 25f);
            look = Make("monkey");
            Assert.IsFalse(look.Neckless);
        }

        // Velocidade (m/s) do pé de apoio (o mais baixo) no sentido em que o corpo anda: perto de zero é pé plantado;
        // perto do dobro da velocidade do corpo é o "moonwalk" (a perna empurra para o lado errado).
        private float Slip(Vector3 dir, bool backwardFlag)
        {
            var look = Make("tower");
            var knees = new[] { look.Rig.Joint(RigJoint.KneeL), look.Rig.Joint(RigJoint.KneeR) };
            Assert.IsNotNull(knees[0], "perna-de-pau com joelho");
            const float speed = 1.2f;
            var slip = 0f;
            var count = 0;
            Vector3? last = null;
            var lastLow = -1;
            for (var i = 0; i < 150; i++)
            {
                _root.transform.position += dir * speed * Dt;
                look.Drive(speed, backwardFlag);
                look.Rig.Step(Dt);
                var a = knees[0].TransformPoint(new Vector3(0f, -0.65f, 0f));
                var b = knees[1].TransformPoint(new Vector3(0f, -0.65f, 0f));
                var low = a.y < b.y ? 0 : 1;
                var foot = low == 0 ? a : b;
                if (i > 40 && last.HasValue && low == lastLow)
                {
                    slip += Vector3.Dot(foot - last.Value, dir) / Dt;
                    count++;
                }
                last = foot;
                lastLow = low;
            }
            return slip / Mathf.Max(1, count);
        }

        [Test]
        public void Inimigos_perna_de_pau_pisa_para_o_lado_que_anda()
        {
            // De frente para +Z: andando para a frente e recuando de costas, o pé de apoio quase não escorrega.
            var forward = Slip(Vector3.forward, false);
            var back = Slip(Vector3.back, true);
            var moonwalk = Slip(Vector3.back, false);
            // De costas, o pé de apoio vai quase como de frente (o joelho dobra na fase trocada: um pouco pior); sem o passo de
            // costas, ele corre junto com o corpo.
            Assert.Less(forward, 1.2f * 0.75f, $"de frente o pé fica para trás do corpo ({forward:0.00} m/s)");
            Assert.LessOrEqual(back, forward + 0.4f, $"recuando de costas ({back:0.00} m/s; de frente {forward:0.00})");
            Assert.Greater(moonwalk, back + 0.5f, $"sem o passo de costas, o pé patinaria ({moonwalk:0.00} m/s)");
        }

        [Test]
        public void Inimigos_perna_de_pau_dobra_o_joelho_para_tras()
        {
            var look = Make("tower");
            var knee = look.Rig.Joint(RigJoint.KneeL);
            var most = 0f;
            for (var i = 0; i < 60; i++)
            {
                _root.transform.position += Vector3.forward * 1.2f * Dt;
                look.Drive(1.2f);
                look.Rig.Step(Dt);
                // Canela (para baixo do joelho) em relação à coxa: a ponta vai para trás (-Z), nunca para a frente.
                var shin = knee.localRotation * Vector3.down;
                Assert.LessOrEqual(shin.z, 0.05f, "joelho ao contrário");
                most = Mathf.Max(most, -shin.z);
            }
            Assert.Greater(most, 0.2f, "o joelho dobra andando");
        }

        private static float Lean(BaddieLook look, bool fleeing, Transform root)
        {
            look.SetFleeing(fleeing);
            look.SetCarrying(fleeing);
            var sum = 0f;
            for (var i = 0; i < 60; i++)
            {
                root.position += Vector3.forward * 3.4f * Dt;
                look.Drive(3.4f);
                look.Rig.Step(Dt);
                if (i >= 30) sum += Vector3.SignedAngle(Vector3.up, look.Rig.Joint(RigJoint.Torso).localRotation * Vector3.up, Vector3.right);
            }
            return sum / 30f;
        }

        [Test]
        public void Inimigos_batedor_fugindo_tem_pose_propria()
        {
            var look = Make("monkey", new Color(0.55f, 0.3f, 0.75f));
            var arm = look.Get("Arm");
            var armRest = arm.localRotation;
            var walk = Lean(look, false, _root.transform);
            var flee = Lean(look, true, _root.transform);
            Assert.Greater(flee - walk, 10f, "fugindo, inclinado para a frente");
            Assert.AreEqual(RigMode.Flee, look.Rig.Mode);
            Assert.Greater(Quaternion.Angle(armRest, arm.localRotation), 60f, "braço apertando o roubo");
            var sack = arm.GetComponentsInChildren<Renderer>(false);
            Assert.Greater(sack.Length, 1, "saquinho na mão");
            // Com a criança atrás, a cabeça olha para trás.
            look.Watch(Target(_root.transform.position + new Vector3(0.5f, 1f, -4f)), null);
            Run(look, 40);
            Assert.Greater(Mathf.Abs(Yaw(look.Head)), 40f, "olhando para trás");
            look.SetCarrying(false);
            look.SetFleeing(false);
            Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
            Assert.Less(Quaternion.Angle(armRest, arm.localRotation), 1f);
        }

        [Test]
        public void Inimigos_poses_novas_mexem_no_corpo()
        {
            var look = Make("boss");
            var torso = look.Rig.Joint(RigJoint.Torso);
            Run(look, 30);
            var rest = torso.localRotation;
            look.SetWindup(true);
            Run(look, 20);
            Assert.Less(look.Rig.Root.localScale.y, 0.95f, "preparo: amassado");
            look.SetWindup(false);
            look.Heavy();
            look.SetWeak(true);
            Run(look, 30);
            Assert.Greater(Quaternion.Angle(rest, torso.localRotation), 10f, "fraqueza: corpo caído");
            look.SetWeak(false);
            look.SetEyesClosed(true);
            look.SetBubble(true);
            look.SetCaptured(true);
            Run(look, 30);
            var hips = look.Rig.Joint(RigJoint.Hips).localRotation;
            Run(look, 10);
            Assert.Greater(Quaternion.Angle(hips, look.Rig.Joint(RigJoint.Hips).localRotation), 10f, "preso: gira na bolha");
        }

        [Test]
        public void Inimigos_poses_sem_NaN_em_nenhum_tipo()
        {
            foreach (var type in InimigosCusto.All)
            {
                if (type == "thief") continue;
                var look = Make(type);
                look.Watch(Target(new Vector3(1f, 1f, -2f)), null);
                look.Drive(2f, true);
                look.SetWindup(true);
                Run(look, 10);
                look.SetWinded(true);
                look.SetFleeing(true);
                look.SetCarrying(true);
                Run(look, 10);
                look.Heavy();
                look.SetWeak(true);
                Run(look, 10);
                look.SetEyesClosed(true);
                look.SetBubble(true);
                look.SetCaptured(true);
                Run(look, 10);
                foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                {
                    var p = t.localPosition;
                    var q = t.localRotation;
                    var s = t.localScale;
                    Assert.IsFalse(float.IsNaN(p.x + p.y + p.z + q.x + q.y + q.z + q.w + s.x + s.y + s.z), type + " " + t.name);
                }
            }
        }

        [Test]
        public void Inimigos_animar_nao_aloca_por_quadro()
        {
            var look = Make("tower");
            look.Watch(Target(new Vector3(2f, 1f, 2f)), null);
            look.SetWindup(true);
            look.SetWinded(true);
            look.Drive(1.5f, true);
            Run(look, 30);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            Run(look, 120);
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Test]
        public void Inimigos_custo_fica_abaixo_de_uma_vez_e_meia()
        {
            foreach (var type in InimigosCusto.All)
            {
                InimigosCusto.Of(type, out var r, out var t);
                if (!Before.TryGetValue(type, out var b)) { Assert.Fail("sem medida de antes: " + type); continue; }
                Assert.LessOrEqual(r, b.r * 1.5f, type + " peças");
                Assert.LessOrEqual(t, b.t * 1.5f, type + " triângulos");
            }
        }

        [Test]
        public void Inimigos_ladrao_assiste_a_danca_e_olha()
        {
            var root = new GameObject("Ladrao");
            try
            {
                var look = VillainLook.Build(root.transform, "hooded");
                look.SetDanceWatch(true);
                Assert.AreEqual(RigMode.Cheer, look.Rig.Mode);
                look.SetFleeing(true);
                Assert.AreEqual(RigMode.Flee, look.Rig.Mode, "correndo, foge (não para para assistir)");
                look.SetFleeing(false);
                look.SetEyesClosed(true);
                Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode);
                look.SetEyesClosed(false);
                Assert.AreEqual(RigMode.Cheer, look.Rig.Mode);
                look.SetDanceWatch(false);
                Assert.AreEqual(RigMode.Normal, look.Rig.Mode);
            }
            finally { Object.Destroy(root); }
        }
    }
}
