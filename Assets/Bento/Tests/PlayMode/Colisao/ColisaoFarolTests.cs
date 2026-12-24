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
    /// O farol da fase lago-4 (nave-do-bipe, fase 25), na mesma posição e com os mesmos argumentos, com o corpo de verdade:
    /// nada visível sem colisor, o embasamento segura, a porta deixa entrar, a escada sobe até o alto e o chapéu segura.
    /// </summary>
    public class ColisaoFarolTests
    {
        private static readonly Vector3 At = new Vector3(-47f, 1f, 23f);   // como em lago-4.json
        private const string Args = "floors=5;door=s";

        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private GameObject _floor;
        private Lighthouse _farol;

        private FakeCamera Cam => (FakeCamera)_game.Camera;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            CastleMechanics.Register(_game.Mechanics);
            _floor = TestKit.Floor(80f, At.y);
            _floor.transform.position += new Vector3(At.x, 0f, At.z);
            _farol = _game.Mechanics.Spawn("lighthouse", TestKit.At(_game, At, Args)).GetComponent<Lighthouse>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            Object.Destroy(_floor);
        }

        private PlayerMotor Body(Vector3 at)
        {
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            motor.Teleport(at, 0f);
            return motor;
        }

        [UnityTest]
        public IEnumerator Colisao_Farol_NadaVisivelSemColisor()
        {
            yield return null;
            var holes = ColisaoProbe.Uncovered(_farol.transform);
            Assert.IsEmpty(holes, "partes do farol sem colisor:" + ColisaoProbe.Report(holes));
        }

        [UnityTest]
        public IEnumerator Colisao_Farol_EmbasamentoSeguraQuemCorreContraEle()
        {
            yield return null;
            // Do leste (longe da porta, que fica no sul), correndo e arrancando contra a torre.
            var motor = Body(At + new Vector3(8f, 0.05f, 0f));
            yield return null;
            Cam.PlanarForward = Vector3.left;
            _input.Held.Move = new Vector2(0f, 1f);
            var end = Time.time + 2.5f;
            string inside = null;
            while (Time.time < end)
            {
                _input.Held.ActionPressed = Mathf.Repeat(Time.time, 0.8f) < 0.05f;   // arrancada de vez em quando
                inside = inside ?? ColisaoProbe.Inside(motor, _farol.transform);
                yield return null;
            }
            _input.Held = default;
            var flat = motor.Body.position - At;
            var radius = new Vector2(flat.x, flat.z).magnitude;
            Assert.IsNull(inside, "o corpo entrou num colisor");
            // Ou parou fora do embasamento, ou subiu nele: nunca fica dentro do desenho do degrau.
            Assert.IsTrue(radius >= CastleTower.OuterRM + 0.4f + 0.2f || flat.y > 0.7f,
                $"o corpo atravessou o embasamento: raio {radius:0.00} m, altura {flat.y:0.00} m");
        }

        [UnityTest]
        public IEnumerator Colisao_Farol_EntraPelaPortaESobeOsPrimeirosAndares()
        {
            yield return Climb(0, 2f);
        }

        [UnityTest]
        public IEnumerator Colisao_Farol_SobeDoTerceiroAndarAteAGaleria()
        {
            yield return Climb(2, 9f);
        }

        // Anda o caminho de exemplo do andar 'from' até onde der em 'seconds' (ou até o fim) e confere que não entrou em nada.
        private IEnumerator Climb(int from, float toStorey)
        {
            yield return null;
            var route = _farol.Site.Route;
            var h = CastleKit.StoreyM;
            var first = 0;
            if (from > 0)
                for (var i = 0; i < route.Count; i++)
                    if (route[i].y - At.y >= from * h - 0.01f) { first = Mathf.Max(0, i - 1); break; }
            var goalY = Mathf.Min(toStorey, _farol.FloorCount) * h;
            var motor = Body(route[first] + Vector3.up * 0.05f);
            yield return null;
            var end = Time.time + 9f;
            var i2 = first;
            string inside = null;
            while (i2 < route.Count && Time.time < end && motor.Body.position.y - At.y < goalY - 0.1f)
            {
                var flat = route[i2] - motor.Body.position;
                flat.y = 0f;
                if (flat.magnitude < 0.4f) { i2++; continue; }
                Cam.PlanarForward = flat.normalized;
                _input.Held.Move = new Vector2(0f, 1f);
                _input.Held.Run = true;
                inside = inside ?? ColisaoProbe.Inside(motor, _farol.transform);
                yield return null;
            }
            _input.Held = default;
            for (var k = 0; k < 5; k++) yield return null;
            Assert.IsNull(inside, "o corpo entrou num colisor: " + inside);
            Assert.Greater(motor.Body.position.y - At.y, goalY - 0.4f, "não subiu até o andar pedido: " + motor.Body.position);
        }

        [UnityTest]
        public IEnumerator Colisao_Farol_QuemCaiNoChapeuFicaEmCima()
        {
            yield return null;
            var top = At.y + _farol.TopY;
            var motor = Body(At + new Vector3(1.5f, _farol.TopY + 7f, 0f));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(motor.Body.position.y, top + 2.6f, "caiu através do chapéu da lanterna: " + motor.Body.position);
            Assert.IsNull(ColisaoProbe.Inside(motor, _farol.transform));
        }
    }
}
