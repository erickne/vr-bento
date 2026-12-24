using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// O corpo de verdade contra as construções (cartão 73): oito corpos correm, arrancam e pulam contra cada uma, vindo de
    /// oito lados, com o passo de quadro mais comprido que o motor aceita; nenhum pode acabar dentro de um colisor.
    /// Também mede a espessura mínima que segura o corpo na velocidade máxima.
    /// </summary>
    public class ColisaoMotorTests
    {
        private const float StepS = 0.05f;          // s: o maior passo do motor (MaxDeltaTime), o pior caso
        private const float ChargeS = 3f;           // s de jogo correndo contra a peça
        private const int Bodies = 8;               // um por rumo

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private float _capture;

        [SetUp]
        public void SetUp()
        {
            _capture = Time.captureDeltaTime;
            Time.captureDeltaTime = StepS;
            _extra.Add(TestKit.Floor(200f));
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = _capture;
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player is FakePlayer f) Object.Destroy(f.Body.gameObject);
            }
            foreach (var g in _fakes) Object.Destroy(g);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear(); _fakes.Clear();
        }

        private readonly List<GameObject> _fakes = new List<GameObject>();

        // Uma partida por corpo: cada um tem seus comandos e sua câmera.
        private (PlayerMotor motor, ScriptedInput input, FakeCamera cam) NewBody(Vector3 at)
        {
            var game = TestKit.Game(out var fake, out var input);
            _fakes.Add(fake.Body.gameObject);
            _games.Add(game);
            var motor = PlayerMotor.Create(game, game.LevelRoot);
            motor.Teleport(at, 0f);
            return (motor, input, (FakeCamera)game.Camera);
        }

        private static IEnumerable<TestCaseData> Cases() => ColisaoSweepTests.CasesNamed("Colisao_Corrida_", ColisaoSweepTests.Built);

        [UnityTest, TestCaseSource(nameof(Cases))]
        public IEnumerator Charge(string type, string args)
        {
            var game = TestKit.Game(out var fake, out _);
            _games.Add(game);
            fake.Teleport(new Vector3(500f, 0f, 500f), 0f);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            var piece = game.Mechanics.Spawn(type, TestKit.At(game, Vector3.zero, args));
            yield return null;
            var box = new Bounds(piece.transform.position, Vector3.one);
            foreach (var r in piece.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
            var bodies = new List<(PlayerMotor motor, ScriptedInput input, FakeCamera cam, Vector3 dir)>();
            for (var i = 0; i < Bodies; i++)
            {
                var dir = CastleKit.Dir(i * 360f / Bodies);
                // Começa fora do retângulo da peça também na diagonal: anda pela direção até sair dele, mais 2 m.
                var dx = Mathf.Abs(dir.x) > 0.01f ? box.extents.x / Mathf.Abs(dir.x) : float.MaxValue;
                var dz = Mathf.Abs(dir.z) > 0.01f ? box.extents.z / Mathf.Abs(dir.z) : float.MaxValue;
                var start = new Vector3(box.center.x, 0.05f, box.center.z) + dir * (Mathf.Min(dx, dz) + 2f);
                var b = NewBody(start);
                bodies.Add((b.motor, b.input, b.cam, -dir));
            }
            // Os corpos não se esbarram: cada um é um teste à parte.
            for (var i = 0; i < bodies.Count; i++)
                for (var j = i + 1; j < bodies.Count; j++)
                    Physics.IgnoreCollision(bodies[i].motor.GetComponent<CharacterController>(), bodies[j].motor.GetComponent<CharacterController>());
            var problems = new List<string>();
            var frames = Mathf.RoundToInt(ChargeS / StepS);
            var last = new Vector3[bodies.Count];
            for (var i = 0; i < bodies.Count; i++) last[i] = bodies[i].motor.Body.position;
            for (var f = 0; f < frames; f++)
            {
                foreach (var b in bodies)
                {
                    b.cam.PlanarForward = b.dir;
                    b.input.Held.Move = new Vector2(0f, 1f);
                    // Corre o tempo todo; de vez em quando arranca (escorregão correndo) e pula (mergulho correndo).
                    b.input.Held.Run = true;
                    b.input.Held.ActionPressed = f % 20 == 5;
                    b.input.Held.JumpPressed = f % 20 == 12;
                    b.input.Held.JumpHeld = f % 20 >= 12 && f % 20 < 18;
                }
                yield return null;
                for (var i = 0; i < bodies.Count; i++)
                {
                    var b = bodies[i];
                    var now = b.motor.Body.position;
                    var inside = ColisaoProbe.Inside(b.motor, piece.transform);
                    if (inside != null && problems.Count < 12)
                        problems.Add($"rumo {b.dir}: dentro de {inside} em {now:F2} (quadro {f}, antes {last[i]:F2})");
                    last[i] = now;
                }
            }
            Assert.IsEmpty(problems, $"{type}({args}): o corpo entrou em colisor:" + ColisaoProbe.Report(problems));
        }

        [UnityTest]
        public IEnumerator Colisao_Motor_ParedeNaEspessuraMinimaSeguraAArrancada()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extra.Add(wall);
            wall.transform.position = new Vector3(0f, 1.5f, 3f);
            wall.transform.localScale = new Vector3(6f, 3f, ColisaoProbe.MinThickM);
            var b = NewBody(new Vector3(0f, 0.05f, 0f));
            b.cam.PlanarForward = Vector3.forward;
            for (var f = 0; f < 40; f++)
            {
                b.input.Held.Move = new Vector2(0f, 1f);
                b.input.Held.ActionPressed = f % 12 == 0;   // arrancada a 11 m/s, de novo e de novo
                yield return null;
            }
            Assert.Less(b.motor.Body.position.z, 3f, "atravessou a parede fina: " + b.motor.Body.position);
        }

        [UnityTest]
        public IEnumerator Colisao_Motor_PisoNaEspessuraMinimaSeguraAQuedaMaisRapida()
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extra.Add(slab);
            slab.transform.position = new Vector3(0f, 6f, 0f);
            slab.transform.localScale = new Vector3(4f, ColisaoProbe.MinThickM, 4f);
            var b = NewBody(new Vector3(0f, 26f, 0f));
            yield return null;
            b.motor.Launch(Vector3.down * 25f);   // mais rápido que a barrigada (22 m/s) e que a queda máxima (20 m/s)
            for (var f = 0; f < 40; f++)
            {
                b.input.Held.ActionPressed = f == 3;   // barrigada no ar
                yield return null;
            }
            Assert.Greater(b.motor.Body.position.y, 5.9f, "atravessou o piso fino: " + b.motor.Body.position);
        }
    }
}
