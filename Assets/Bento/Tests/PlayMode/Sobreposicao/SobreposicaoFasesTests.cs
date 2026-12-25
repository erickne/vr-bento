using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 91: toda fase das duas historinhas, montada pelo carregador de verdade; cada peça que se mexe sozinha roda
    /// o próprio movimento por um ciclo inteiro e não pode entrar no chão, no cenário, na borda nem em outra peça
    /// (fora os contatos de desenho de SobreposicaoRegras). Peças paradas não podem nascer uma dentro da outra nem com o
    /// tampo rente ao chão.
    /// </summary>
    public class SobreposicaoFasesTests
    {
        private const int Batch = 8;                 // fases por teste
        private static readonly Vector3 Away = new Vector3(0f, 500f, 0f); // m: a criança fica longe, fora do caminho

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private float _capture;
        private SimulationMode _mode;

        [SetUp]
        public void SetUp()
        {
            _capture = Time.captureDeltaTime;
            Time.captureDeltaTime = SobreposicaoRegras.StepS;
            _mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = _capture;
            Physics.simulationMode = _mode;
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player is FakePlayer f && f.Body != null) Object.Destroy(f.Body.gameObject);
            }
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear();
        }

        private LevelInstance Build(string story, string id, Dictionary<GameObject, string> kinds)
        {
            var game = TestKit.Game(out var player, out _);
            _games.Add(game);
            // Registro embrulhado: cada objeto nascido guarda o nome da mecânica que o criou.
            var raw = new MechanicRegistry();
            MechanicPacks.RegisterAll(raw, typeof(BasicMechanics).Assembly);
            foreach (var name in raw.Names.ToList())
            {
                var n = name;
                game.Mechanics.Register(n, c =>
                {
                    var go = raw.Spawn(n, c);
                    if (go != null) kinds[go] = n;
                    return go;
                });
            }
            Object.Destroy(game.LevelRoot.gameObject);
            var parent = new GameObject("Fase");
            _extra.Add(parent);
            var def = LevelLoader.Load(story, id);
            var level = LevelBuilder.Build(game, def, parent.transform);
            player.RespawnPoint = Away;
            player.Teleport(Away, 0f);
            // Peças que esperam um sinal (ponte, porta) também andam: o sinal é dado logo no começo.
            foreach (var args in def.legend.Select(l => l.args).Concat(def.entities.Select(e => e.args)))
            {
                var s = new Params(args).GetString("signal", "");
                if (s != "") game.Events.Publish(new Signal { Name = s });
            }
            Physics.SyncTransforms();
            return level;
        }

        private static IEnumerable<TestCaseData> Batches()
        {
            var all = ColisaoCenario.Stories.SelectMany(s => LevelLoader.Levels(s).Select(id => s + "/" + id)).ToList();
            for (var i = 0; i < all.Count; i += Batch)
                yield return new TestCaseData(i, all.Skip(i).Take(Batch).ToArray()).SetName($"Sobreposicao_Fases_{i:000}").Returns(null);
        }

        /// <summary>Defeitos que contam: peça que se mexe atravessando algo, ou paradas uma dentro da outra.</summary>
        public static bool Counts(SobreposicaoSweep.Hit h)
        {
            if (h.Depth <= SobreposicaoRegras.ToleranceM) return false;
            if (h.Ai || h.TargetAi) return false;
            if (SobreposicaoRegras.ContactExempt(h.Kind, h.Target, h.Depth)) return false;
            if (h.Moving) return true;
            // Parada: só conta peça dentro de peça (o resto parado no chão é desenho, conferido pela varredura do cartão 83).
            return h.Target != "chão" && h.Target != "cenário" && h.Target != "borda";
        }

        [UnityTest, TestCaseSource(nameof(Batches))]
        public IEnumerator Fases(int first, string[] levels)
        {
            var problems = new List<string>();
            foreach (var sl in levels)
            {
                var slash = sl.IndexOf('/');
                var kinds = new Dictionary<GameObject, string>();
                var level = Build(sl.Substring(0, slash), sl.Substring(slash + 1), kinds);
                yield return null; // Start das peças
                var sweep = new SobreposicaoSweep(level, kinds);
                sweep.Run();
                Log(sl, sweep);
                foreach (var h in sweep.Hits.Where(Counts).OrderByDescending(h => h.Depth).Take(8)) problems.Add(sl + ": " + h);
                foreach (var c in sweep.Coplanar.Where(c => !SobreposicaoRegras.CoplanarExempted(c)).Take(4)) problems.Add(sl + ": z-fighting " + c);
                Object.DestroyImmediate(level.Root.gameObject);
                Physics.SyncTransforms();
            }
            Assert.IsEmpty(problems, ColisaoProbe.Report(problems, 60));
        }

        // Uma linha por peça e por encontro, com prefixo fixo, para contar fora do Unity.
        private static void Log(string level, SobreposicaoSweep sweep)
        {
            var sb = new StringBuilder();
            foreach (var p in sweep.Pieces)
                sb.Append($"[sobreposicao] PECA {level} {p.Kind} {p.Id} moved={(p.Moved ? 1 : 0)} ai={(p.Ai ? 1 : 0)} errors={p.Errors}\n");
            foreach (var h in sweep.Hits)
                sb.Append($"[sobreposicao] HIT {level} {h.Kind} {h.Piece} target={h.Target.Replace(' ', '_')} depth={h.Depth:F3} moving={(h.Moving ? 1 : 0)} ai={(h.Ai || h.TargetAi ? 1 : 0)} static={(h.Static ? 1 : 0)} counts={(Counts(h) ? 1 : 0)} | {h}\n");
            foreach (var c in sweep.Coplanar) sb.Append($"[sobreposicao] COPLANAR {level} {c}\n");
            foreach (var e in sweep.Errors) sb.Append($"[sobreposicao] ERRO {level} {e.Key}: {e.Value}\n");
            Debug.Log(sb.ToString());
        }
    }
}
