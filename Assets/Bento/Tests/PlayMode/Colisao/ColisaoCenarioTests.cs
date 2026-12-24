using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cenário sólido (cartão 83): cada tipo de enfeite, pedra, árvore e modelo de "prop" das fases, sozinho: o que se
    /// vê segura (varredura), o corpo de verdade não entra correndo, arrancando e pulando de oito lados, e fica de pé
    /// em cima do que parece chão.
    /// </summary>
    public class ColisaoCenarioTests
    {
        private const float StepS = 0.05f;          // s: maior passo do motor, o pior caso
        private const float ChargeS = 2f;           // s de jogo correndo contra a peça
        private const int Bodies = 8;               // um por rumo
        private const float StandS = 1.5f;          // s parado em cima depois de cair
        private const float SinkM = 0.2f;           // m que o corpo pode ficar abaixo do topo achado
        private static readonly Vector3 Away = new Vector3(900f, 0f, 900f);

        /// <summary>Tipos que parecem chão e precisam aguentar a criança em pé (os outros só são conferidos de lado).</summary>
        public static readonly string[] Standable =
        {
            "@stall", "@hut", "@giantlog", "@mesa", "@charstump", "@mossstump", "@tower", "@pot", "@iceblock",
            "@bigshroom", "@statue", "@bigstatue", "@rover", "@lander", "@cupcake",
            "rock_largeA", "rock_tallA", "stump_round", "barrel", "log_stack", "Pirate/crate", "Pirate/chest",
        };

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private float _capture;

        [SetUp]
        public void SetUp()
        {
            _capture = Time.captureDeltaTime;
            Time.captureDeltaTime = StepS;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = _capture;
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player is FakePlayer f && f.Body != null) Object.Destroy(f.Body.gameObject);
            }
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear();
        }

        private static IEnumerable<TestCaseData> Kinds() =>
            ColisaoCenario.All().Select(k => new TestCaseData(k.Name, k.Size).SetName($"Colisao_Cenario_{k.Name.Replace('/', '_')}").Returns(null));

        private static IEnumerable<TestCaseData> SolidKinds() =>
            ColisaoCenario.All().Where(k => !ScenerySolid.IsWalkThrough(k.Name))
                .Select(k => new TestCaseData(k.Name, k.Size).SetName($"Colisao_CenarioCorpo_{k.Name.Replace('/', '_')}").Returns(null));

        private static IEnumerable<TestCaseData> StandKinds() =>
            ColisaoCenario.All().Where(k => Standable.Contains(k.Name))
                .Select(k => new TestCaseData(k.Name, k.Size).SetName($"Colisao_CenarioEmCima_{k.Name.Replace('/', '_')}").Returns(null));

        private GameObject Make(string name, float size, Vector3 at, float yaw = 0f)
        {
            var root = new GameObject("CenarioTeste");
            _extra.Add(root);
            var floor = TestKit.Floor(40f, at.y);
            floor.transform.position = new Vector3(at.x, floor.transform.position.y, at.z);
            _extra.Add(floor);
            var made = SceneryBuilder.Make(name, root.transform, at, size, yaw, 7);
            Assert.IsNotNull(made, name + " não montou");
            return made;
        }

        private PlayerMotor NewBody(Vector3 at, out ScriptedInput input, out FakeCamera cam)
        {
            var game = TestKit.Game(out var fake, out input);
            _games.Add(game);
            fake.Teleport(new Vector3(-5000f, 0f, -5000f), 0f);
            var motor = PlayerMotor.Create(game, game.LevelRoot);
            motor.Teleport(at, 0f);
            motor.RespawnPoint = at;
            cam = (FakeCamera)game.Camera;
            return motor;
        }

        [UnityTest, TestCaseSource(nameof(Kinds))]
        public IEnumerator Varredura(string name, float size)
        {
            var made = Make(name, size, Away);
            yield return null;
            var holes = ColisaoCenario.Holes(name, made.transform);
            var thin = ColisaoProbe.Thin(made.transform);
            Assert.IsEmpty(holes, $"{name}: desenhado sem colisor:" + ColisaoProbe.Report(holes));
            Assert.IsEmpty(thin, $"{name}: colisor fino demais:" + ColisaoProbe.Report(thin));
        }

        [UnityTest, TestCaseSource(nameof(SolidKinds))]
        public IEnumerator Corrida(string name, float size)
        {
            var made = Make(name, size, Away);
            yield return null;
            // Sem colisor: a varredura (Varredura) já disse que nada desenhado ficou de fora.
            if (ColisaoCenario.Colliders(made.transform) == 0) yield break;
            var box = new Bounds(made.transform.position, Vector3.one * 0.5f);
            foreach (var c in made.GetComponentsInChildren<Collider>()) box.Encapsulate(c.bounds);
            var bodies = new List<(PlayerMotor motor, ScriptedInput input, FakeCamera cam, Vector3 dir)>();
            for (var i = 0; i < Bodies; i++)
            {
                var dir = Quaternion.Euler(0f, i * 360f / Bodies, 0f) * Vector3.forward;
                var reach = Mathf.Max(box.extents.x, box.extents.z) * 1.5f + 2f;
                var m = NewBody(new Vector3(box.center.x, Away.y + 0.05f, box.center.z) + dir * reach, out var input, out var cam);
                bodies.Add((m, input, cam, -dir));
            }
            for (var i = 0; i < bodies.Count; i++)
                for (var j = i + 1; j < bodies.Count; j++)
                    Physics.IgnoreCollision(bodies[i].motor.GetComponent<CharacterController>(), bodies[j].motor.GetComponent<CharacterController>());
            var problems = new List<string>();
            var frames = Mathf.RoundToInt(ChargeS / StepS);
            for (var f = 0; f < frames; f++)
            {
                foreach (var b in bodies)
                {
                    b.cam.PlanarForward = b.dir;
                    b.input.Held.Move = new Vector2(0f, 1f);
                    b.input.Held.Run = true;
                    b.input.Held.ActionPressed = f % 20 == 5;
                    b.input.Held.JumpPressed = f % 20 == 12;
                    b.input.Held.JumpHeld = f % 20 >= 12 && f % 20 < 18;
                }
                yield return null;
                foreach (var b in bodies)
                {
                    var inside = ColisaoProbe.Inside(b.motor, made.transform);
                    if (inside != null && problems.Count < 8) problems.Add($"rumo {b.dir:F1}: dentro de {inside} (quadro {f})");
                }
            }
            // Contornar a peça escorregando pelo lado vale; entrar nela não (conferido a cada quadro acima).
            Assert.IsEmpty(problems, $"{name}: o corpo entrou:" + ColisaoProbe.Report(problems));
        }

        [UnityTest, TestCaseSource(nameof(StandKinds))]
        public IEnumerator EmCima(string name, float size)
        {
            var made = Make(name, size, Away);
            yield return null;
            Physics.SyncTransforms();
            Assert.IsTrue(Top(made.transform, out var top), name + ": sem topo para ficar de pé");
            var motor = NewBody(top + Vector3.up * 1.2f, out _, out _);
            for (var t = 0f; t < StandS; t += StepS) yield return null;
            var p = motor.Body.position;
            Assert.Greater(p.y, top.y - SinkM, $"{name}: caiu do topo ({top - Away:F2}) para {p - Away:F2}");
            Assert.IsTrue(StandsOn(motor, made.transform), $"{name}: não está em cima ({p - Away:F2})");
        }

        [UnityTest]
        public IEnumerator Colisao_Cenario_BarraquinhaSobePulando()
        {
            // Barraquinha do maior tamanho que o lago sorteia: o pulo duplo chega no toldo vindo correndo de frente.
            var size = DecorProps.MidSize * 1.2f;
            var made = Make("@stall", size, Away);
            yield return null;
            Physics.SyncTransforms();
            Assert.IsTrue(Top(made.transform, out var top));
            var start = Away + new Vector3(0f, 0.05f, -4f);
            var motor = NewBody(start, out var input, out var cam);
            motor.Abilities.Grant(Ability.DoubleJump);
            cam.PlanarForward = Vector3.forward;
            var jumped = 0;
            for (var f = 0; f < 80; f++)
            {
                var z = motor.Body.position.z - Away.z;
                input.Held = default;
                input.Held.Move = z < 0.1f ? new Vector2(0f, 1f) : Vector2.zero;
                if (jumped == 0 && z > -2.2f) { input.Held.JumpPressed = true; input.Held.JumpHeld = true; jumped = 1; }
                else if (jumped == 1 && motor.Velocity.y < 1f && !motor.Grounded) { input.Held.JumpPressed = true; input.Held.JumpHeld = true; jumped = 2; }
                else if (jumped >= 1) input.Held.JumpHeld = true;
                yield return null;
            }
            Assert.Greater(motor.Body.position.y, top.y - SinkM, $"não subiu na barraquinha (topo {top.y - Away.y:F2}, ficou em {motor.Body.position - Away:F2})");
            Assert.IsTrue(StandsOn(motor, made.transform), "não ficou em cima da barraquinha");
        }

        // Topo do objeto: raio de cima no meio dele (ou perto) que bate num colisor dele com chão quase reto.
        private static bool Top(Transform root, out Vector3 top)
        {
            var box = new Bounds(root.position, Vector3.zero);
            foreach (var c in root.GetComponentsInChildren<Collider>()) box.Encapsulate(c.bounds);
            top = default;
            var best = float.MinValue;
            for (var dx = -1; dx <= 1; dx++)
                for (var dz = -1; dz <= 1; dz++)
                {
                    var from = new Vector3(box.center.x + dx * box.extents.x * 0.3f, box.max.y + 2f, box.center.z + dz * box.extents.z * 0.3f);
                    foreach (var hit in Physics.RaycastAll(from, Vector3.down, box.size.y + 4f, ~(1 << ColisaoProbe.ShadowLayer), QueryTriggerInteraction.Ignore))
                        if (hit.collider.transform.IsChildOf(root) && hit.normal.y > 0.7f && hit.point.y > best) { best = hit.point.y; top = hit.point; }
                }
            return best > float.MinValue;
        }

        private static bool StandsOn(PlayerMotor motor, Transform root)
        {
            Physics.SyncTransforms();
            var from = motor.Body.position + Vector3.up * 0.3f;
            foreach (var hit in Physics.SphereCastAll(from, 0.25f, Vector3.down, 0.65f, ~(1 << ColisaoProbe.ShadowLayer), QueryTriggerInteraction.Ignore))
                if (hit.collider.transform.IsChildOf(root) && !(hit.collider is CharacterController)) return true;
            return false;
        }
    }
}
