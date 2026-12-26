using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 84: cada escada, rede, corda e parede de cipó das fases, na fase de verdade e com o corpo de verdade.
    /// Sobe até em cima e fica de pé no patamar; pula para a frente perto do topo e fica em cima; pula para trás e desce.
    /// </summary>
    public class TopoEscadasTests
    {
        private const string Story = "nave-do-bipe";
        private const string First = "lago-4";      // fase 25: três redes e o farol
        private const float LoadS = 0.5f;           // s para a fase assentar
        private const float GrabS = 1f;             // s para agarrar
        private const float ClimbMps = 2.2f;        // m/s (Ladder.ClimbSpeed)
        private const float SettleS = 0.6f;         // s parado no fim para ver onde ficou
        private const float EdgeM = 0.5f;           // m de chão em volta de onde ficou
        private const float TopSlackM = 0.15f;      // m abaixo do topo que ainda conta como em cima

        private static readonly string[] Climbables = { "ladder", "vinewall" };

        /// <summary>Entrada da criança: direcional cru (como na escada) e pulo de um quadro.</summary>
        private sealed class Pad : IInput
        {
            public Vector2 Move;
            public bool Jump;
            public InputDeviceKind Device => InputDeviceKind.Touch;
            public InputFrame Frame => new InputFrame { Move = Move, JumpPressed = Jump, JumpHeld = Jump };
        }

        // lago-4 primeiro, depois as fases seguintes na ordem do story.json, depois as anteriores.
        private static List<string> Ordered()
        {
            var all = LevelLoader.Levels(Story).ToList();
            var at = Mathf.Max(0, all.IndexOf(First));
            return all.Skip(at).Concat(all.Take(at)).ToList();
        }

        private static List<EntityDef> Entities(string level)
        {
            var def = LevelLoader.Load(Story, level);
            return def?.entities?.Where(e => Climbables.Contains(e.type)).ToList() ?? new List<EntityDef>();
        }

        private static IEnumerable<TestCaseData> Cases(string what)
        {
            foreach (var level in Ordered())
            {
                var list = Entities(level);
                for (var k = 0; k < list.Count; k++)
                    yield return new TestCaseData(level, k).Returns(null).SetName($"Topo_{what}({level},{k},{list[k].type})");
            }
        }

        private static IEnumerable<TestCaseData> ClimbCases() => Cases("SobeEFicaEmCima");
        private static IEnumerable<TestCaseData> JumpCases() => Cases("PulaFrenteETras");
        private static IEnumerable<TestCaseData> LevelCases() =>
            Ordered().Select(l => new TestCaseData(l).Returns(null).SetName($"Topo_Patamares({l})"));

        private GameApp _app;
        private Pad _pad;
        private int _respawns;
        private System.IDisposable _sub;

        [TearDown]
        public void TearDown()
        {
            _sub?.Dispose();
            if (_app != null) Object.Destroy(_app.gameObject);
            _app = null;
        }

        private IEnumerator Open(string level)
        {
            _app = GameApp.Create(new MemorySaveStore());
            yield return null;
            _app.Play(0, ViewMode.Screen);
            _app.Enter(level);
            _app.Story.Advance(999f); _app.Opening.Advance(999f);
            yield return new WaitForSeconds(LoadS);
            _pad = new Pad();
            _app.Game.Input = _pad;
            _sub = _app.Game.Events.Subscribe<PlayerRespawned>(_ => _respawns++);
        }

        private Ladder Find(string level, int k)
        {
            var e = Entities(level)[k];
            var at = new Vector3(e.x, e.y, e.z);
            return _app.Game.LevelRoot.GetComponentsInChildren<Ladder>()
                .OrderBy(l => (l.transform.position - at).sqrMagnitude).First();
        }

        private IPlayer P => _app.Game.Player;

        private void Put(Ladder ladder, Vector3 local)
        {
            P.Teleport(ladder.transform.TransformPoint(local), ladder.transform.eulerAngles.y);
            P.Frozen = false;
            _app.Game.Camera?.Snap(); // a câmera atrás da criança, como quando ela chega andando
        }

        // Altura da escada, como a fase a escreveu.
        private static float TopOf(Ladder l, string level, int k)
        {
            var e = Entities(level)[k];
            var a = new Params(e.args);
            return a.GetFloat("h", a.GetFloat("height", 4f));
        }

        private IEnumerator WaitGrab(Ladder ladder, List<string> problems, string when)
        {
            for (var t = 0f; t < GrabS && !ladder.Climbing; t += Time.deltaTime) yield return null;
            if (!ladder.Climbing) problems.Add($"{when}: não agarrou ({Local(ladder):F2})");
        }

        private Vector3 Local(Ladder l) => l.transform.InverseTransformPoint(P.Body.position);

        // Chão em volta (EdgeM para cada lado) na altura dos pés: não está na beirada.
        private bool AwayFromEdge(Ladder l)
        {
            Physics.SyncTransforms();
            var feet = P.Body.position;
            foreach (var d in new[] { l.transform.forward, -l.transform.forward, l.transform.right, -l.transform.right })
            {
                var from = feet + d * EdgeM + Vector3.up * 0.5f;
                var ok = Physics.RaycastAll(from, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(h => !(h.collider is CharacterController));
                if (!ok) return false;
            }
            return true;
        }

        private void OnTop(Ladder l, float h, List<string> problems, string when)
        {
            var local = Local(l);
            if (!P.Grounded) problems.Add($"{when}: não está de pé ({local:F2})");
            if (local.y < h - TopSlackM) problems.Add($"{when}: não ficou em cima: altura {local.y:F2} de {h:F2} ({local:F2})");
            if (local.z < 0.3f) problems.Add($"{when}: não ficou à frente da escada ({local:F2})");
            if (!AwayFromEdge(l)) problems.Add($"{when}: ficou a menos de {EdgeM} m da beirada ({local:F2})");
            if (l.Climbing || P.Held) problems.Add($"{when}: ainda segurado");
        }

        [UnityTest, TestCaseSource(nameof(ClimbCases))]
        public IEnumerator SobeEFicaEmCima(string level, int k)
        {
            yield return Open(level);
            var ladder = Find(level, k);
            var h = TopOf(ladder, level, k);
            var problems = new List<string>();
            Put(ladder, new Vector3(0f, 0.1f, -0.45f));
            _pad.Move = Vector2.up;
            yield return WaitGrab(ladder, problems, "no pé");
            var end = Time.time + h / ClimbMps + 1.5f;
            while (Time.time < end && (ladder.Climbing || P.Held || !P.Grounded)) yield return null;
            _pad.Move = Vector2.zero;
            yield return new WaitForSeconds(SettleS);
            OnTop(ladder, h, problems, "subindo");
            if (_respawns > 0) problems.Add($"voltou ao ponto seguro {_respawns}x");
            Debug.Log($"TOPO {level} #{k} {ladder.name} h={h} patamar={ladder.Landing} ficou em {Local(ladder):F2}");
            Assert.IsEmpty(problems, $"{level} #{k} ({ladder.Landing}):\n" + string.Join("\n", problems));
        }

        [UnityTest, TestCaseSource(nameof(JumpCases))]
        public IEnumerator PulaFrenteETras(string level, int k)
        {
            yield return Open(level);
            var ladder = Find(level, k);
            var h = TopOf(ladder, level, k);
            var problems = new List<string>();

            // Perto do topo, pula com o direcional para a frente: sai em cima, de pé.
            Put(ladder, new Vector3(0f, h - 0.5f, -0.25f));
            yield return WaitGrab(ladder, problems, "perto do topo");
            _pad.Move = Vector2.up; _pad.Jump = true;
            yield return null;
            _pad.Jump = false;
            yield return new WaitForSeconds(0.25f);
            _pad.Move = Vector2.zero;
            yield return new WaitForSeconds(1f);
            OnTop(ladder, h, problems, "pulo para a frente");

            // Embaixo, pula com o direcional para trás: solta e cai atrás, de pé, sem prender.
            Put(ladder, new Vector3(0f, Mathf.Min(1.6f, h - 0.4f), -0.25f));
            yield return WaitGrab(ladder, problems, "embaixo");
            _pad.Move = Vector2.down; _pad.Jump = true;
            yield return null;
            _pad.Jump = false;
            _pad.Move = Vector2.zero;
            yield return new WaitForSeconds(1.2f);
            var local = Local(ladder);
            if (ladder.Climbing || P.Held) problems.Add($"pulo para trás: ainda segurado ({local:F2})");
            if (!P.Grounded) problems.Add($"pulo para trás: não está de pé ({local:F2})");
            if (local.y > h - 1f) problems.Add($"pulo para trás: não desceu ({local:F2})");
            if (local.z > -0.3f) problems.Add($"pulo para trás: não saiu da escada ({local:F2})");
            if (_respawns > 0) problems.Add($"voltou ao ponto seguro {_respawns}x");
            Assert.IsEmpty(problems, $"{level} #{k} ({ladder.Landing}):\n" + string.Join("\n", problems));
        }

        /// <summary>Toda escada da fase (inclusive as das construções) tem onde ficar de pé em cima.</summary>
        [UnityTest, TestCaseSource(nameof(LevelCases))]
        public IEnumerator Patamares(string level)
        {
            yield return Open(level);
            yield return null;
            var ladders = _app.Game.LevelRoot.GetComponentsInChildren<Ladder>();
            var counts = ladders.GroupBy(l => l.Landing).ToDictionary(g => g.Key, g => g.Count());
            var summary = string.Join(", ", counts.Select(c => $"{c.Key}={c.Value}"));
            Debug.Log($"TOPO PATAMARES {level}: {ladders.Length} escadas: {summary}");
            var blocked = ladders.Where(l => l.Landing == "blocked")
                .Select(l => $"{l.name} em {l.transform.position:F1}").ToList();
            Assert.IsEmpty(blocked, $"{level}: escadas que chegam numa parede:\n" + string.Join("\n", blocked));
        }
    }
}
