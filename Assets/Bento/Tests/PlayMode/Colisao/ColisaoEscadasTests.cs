using System.Collections;
using System.Collections.Generic;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Toda escada e escada de mão das construções, subida pelo corpo de verdade (cartão 76): cada passagem anotada pela
    /// peça ("stairs", "ladder") ganha uma cópia da peça e um corpo, que sobe do pé até em cima e (escada) desce de volta,
    /// sem entrar em colisor nem voltar ao ponto seguro. Também anda o caminho de exemplo inteiro de cada peça.
    /// </summary>
    public class ColisaoEscadasTests
    {
        private const float UpS = 4.5f;            // s de jogo para subir uma passagem
        private const float DownS = 3.5f;          // s para descer
        private const float DownMps = 3f;          // m/s descendo (a escada da muralha do castelo médio tem 12,5 m)

        // Escada comprida: 3,5 s não davam para descer 12,5 m; o corpo era parado ainda andando a 3,5 m/s, a 0,5 m do pé.
        private static float DownTime(CastleLink link)
        {
            var flat = link.To - link.From; flat.y = 0f;
            return Mathf.Max(DownS, flat.magnitude / DownMps + 1f);
        }
        private const float RouteS = 9f;           // s para o caminho de exemplo inteiro
        private const float ArriveYM = 0.45f;
        private const float LadderMps = 2.2f;      // m/s que a escada de mão sobe (Ladder.ClimbSpeed)      // m de diferença de altura que ainda conta como chegou

        /// <summary>Construções que anotam passagens e caminho de exemplo.</summary>
        public static readonly string[] Pieces =
        {
            "castle", "castletower", "castlewall", "castlegate", "drawbridge", "secretdoor", "balcony", "castleroof",
            "courtyard", "hall", "dungeon", "lighthouse", "mill", "pyramid", "ship", "treevillage", "mine", "factory",
            "cave", "cavepart",
        };

        private readonly List<ColisaoRig> _rigs = new List<ColisaoRig>();

        [TearDown]
        public void TearDown() => ColisaoRig.DisposeAll(_rigs);

        private static IEnumerable<TestCaseData> StairCases() => ColisaoSweepTests.CasesNamed("Colisao_Escada_", Pieces);
        private static IEnumerable<TestCaseData> RouteCases() => ColisaoSweepTests.CasesNamed("Colisao_Caminho_", Pieces);

        private static bool Climbable(CastleLink l) => l.Kind == "stairs" || l.Kind == "ladder";

        private sealed class Leg
        {
            public ColisaoRig Rig;
            public CastleLink Link;
            public int Index;
            public int Phase;              // 0 subindo, 1 descendo, 2 pronto
            public float Until;
            public string Fail;
            public bool Moved;             // a ponta de baixo foi trazida para o primeiro degrau
        }

        // Cabe o corpo (raio 0,3 m) de pé neste ponto, sem encostar em nada?
        private static bool Free(Vector3 feet) =>
            !Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 0.95f, 0.28f, ~(1 << ColisaoProbe.ShadowLayer), QueryTriggerInteraction.Ignore);

        [UnityTest, TestCaseSource(nameof(StairCases))]
        public IEnumerator Escada(string type, string args)
        {
            var first = ColisaoRig.Make(0, type, args);
            _rigs.Add(first);
            var piece = first.Piece.GetComponent<CastlePiece>();
            Assert.IsNotNull(piece, "não é construção");
            var links = piece.AllLinks().FindAll(Climbable);
            if (links.Count == 0) yield break;   // sem escada: nada a subir
            var legs = new List<Leg>();
            for (var i = 0; i < links.Count; i++)
            {
                var rig = i == 0 ? first : ColisaoRig.Make(i, type, args);
                if (i > 0) _rigs.Add(rig);
                var shift = rig.Offset - first.Offset;
                var link = links[i];
                link.From += shift; link.To += shift;
                legs.Add(new Leg { Rig = rig, Link = link, Index = i });
            }
            yield return null;
            foreach (var leg in legs)
            {
                // Pé de escada encostado numa parede: a ponta anotada fica dentro dela; o corpo começa (e termina a
                // descida) no primeiro degrau.
                if (!Free(leg.Link.From))
                {
                    var flat = leg.Link.To - leg.Link.From; flat.y = 0f;
                    leg.Link.From += flat.normalized * 0.6f;
                    leg.Moved = true;
                }
                leg.Rig.Body(leg.Link.From + Vector3.up * (leg.Moved ? 0.3f : 0.05f));
                // Escada de mão alta (a chaminé da caverna grande tem 12 m): sobe a 2,2 m/s, mais a ida até o pé.
                var rise = Mathf.Abs(leg.Link.To.y - leg.Link.From.y);
                leg.Until = Time.time + (leg.Link.Kind == "ladder" ? Mathf.Max(UpS, rise / LadderMps + 2f) : UpS);
            }
            yield return null;
            var busy = true;
            while (busy)
            {
                busy = false;
                foreach (var leg in legs)
                {
                    if (leg.Phase == 2) continue;
                    busy = true;
                    var goal = leg.Phase == 0 ? leg.Link.To : leg.Link.From;
                    var near = leg.Rig.Steer(goal);
                    // Perto mas ainda na quina de um degrau (sem chão): continua andando um pouco para assentar.
                    if (near && !leg.Rig.Motor.Grounded) leg.Rig.Input.Held.Move = Vector2.up;
                    var p = leg.Rig.Motor.Body.position;
                    if (near && Mathf.Abs(p.y - goal.y) < ArriveYM && leg.Rig.Motor.Grounded)
                    {
                        leg.Rig.Stop();
                        if (leg.Phase == 0 && leg.Link.Kind == "stairs" && leg.Link.Both) { leg.Phase = 1; leg.Until = Time.time + DownTime(leg.Link); }
                        else leg.Phase = 2;
                    }
                    else if (Time.time > leg.Until)
                    {
                        leg.Fail = $"{(leg.Phase == 0 ? "subindo" : "descendo")}: não chegou a {goal - leg.Rig.Offset:F2}, parou em {p - leg.Rig.Offset:F2}" +
                            $" (chão={leg.Rig.Motor.Grounded}; encostado em: {Touching(leg.Rig, goal)})";
                        leg.Rig.Stop();
                        leg.Phase = 2;
                    }
                }
                yield return null;
                foreach (var leg in legs) leg.Rig.Check($"passagem {leg.Index}");
            }
            var problems = new List<string>();
            foreach (var leg in legs)
            {
                var name = $"passagem {leg.Index} ({leg.Link.Kind} de {leg.Link.From - leg.Rig.Offset:F1} a {leg.Link.To - leg.Rig.Offset:F1})";
                if (leg.Fail != null) problems.Add($"{name} {leg.Fail}");
                if (leg.Rig.Inside != null) problems.Add($"{name} {leg.Rig.Inside}");
                if (leg.Rig.Respawns > 0) problems.Add($"{name} voltou ao ponto seguro {leg.Rig.Respawns}x");
            }
            Assert.IsEmpty(problems, $"{type}({args}):" + ColisaoProbe.Report(problems, 20));
        }

        // O que segura o corpo parado: colisores a 0,15 m do corpo, na direção do alvo, com o caminho na peça.
        private static string Touching(ColisaoRig rig, Vector3 goal)
        {
            var body = rig.Motor.Body.position;
            var flat = goal - body; flat.y = 0f;
            var ahead = body + (flat.sqrMagnitude > 1e-4f ? flat.normalized * 0.15f : Vector3.zero);
            var names = new List<string>();
            foreach (var c in Physics.OverlapCapsule(ahead + Vector3.up * 0.3f, ahead + Vector3.up * 0.9f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c is CharacterController || c.transform.IsChildOf(rig.Motor.Body)) continue;
                var b = c.bounds;
                names.Add($"{ColisaoProbe.PathOf(c.transform, rig.Piece.transform)}[{c.GetType().Name} {b.min - rig.Offset:F2}..{b.max - rig.Offset:F2}]");
            }
            var below = Physics.Raycast(body + Vector3.up * 0.5f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore)
                ? $"{ColisaoProbe.PathOf(hit.collider.transform, rig.Piece.transform)} a {hit.point.y - rig.Offset.y:F2} m, normal {hit.normal:F2}" : "nada";
            var move = rig.Motor.Velocity;
            var ahead2 = move.sqrMagnitude > 1e-4f && Physics.CapsuleCast(body + Vector3.up * 0.31f, body + Vector3.up * 0.89f, 0.29f, move.normalized, out var block, 0.6f, ~0, QueryTriggerInteraction.Ignore)
                ? $"{ColisaoProbe.PathOf(block.collider.transform, rig.Piece.transform)}[{block.collider.GetType().Name}] a {block.distance:F2} m, ponto {block.point - rig.Offset:F2}, normal {block.normal:F2}" : "nada";
            return (names.Count == 0 ? "nada" : string.Join("; ", names)) + $"; no caminho: {ahead2}" +
                   $"; embaixo: {below}; segura={rig.Motor.Held} parado={rig.Motor.Frozen} vel={rig.Motor.Velocity:F2} comando={rig.Input.Held.Move:F2}";
        }

        private const int LegPoints = 4;           // pontos do caminho por corpo (pirâmide: com mais, o tempo acabava ainda andando)
        private const float LegM = 18f;            // m de caminho por corpo
        private const float SignalWaitS = 3.3f;
        private const float StuckS = 0.5f;         // s parado que conta como empacado
        private const float StuckM = 0.15f;        // m andados em StuckS abaixo dos quais empacou
        private const float SideS = 0.6f;          // s desviando de lado    // s para portão e ponte levadiça abrirem depois do sinal

        private sealed class Walker
        {
            public ColisaoRig Rig;
            public List<Vector3> Points;
            public int First;
            public int Next = 1;
            public Vector3 Mark;           // onde estava na última conferência de "empacou"
            public float MarkAt;
            public float SideUntil;        // até quando desvia de lado (contornando um tronco, um poste)
            public float Side = 1f;        // para que lado desvia; troca a cada vez que empaca
            public int Stalls;             // quantas vezes empacou
            public float ReachedAt;        // quando chegou ao último ponto alcançado
        }

        // Corta o caminho em pedaços curtos que se andam ao mesmo tempo, cada um na sua cópia da peça: o caminho inteiro
        // de um farol alto não cabe nos 10 s de um teste.
        private static List<List<Vector3>> Legs(List<Vector3> route, out List<int> firsts)
        {
            var legs = new List<List<Vector3>>();
            firsts = new List<int>();
            var start = 0;
            while (start < route.Count - 1)
            {
                var leg = new List<Vector3> { route[start] };
                var length = 0f;
                var k = start;
                while (k < route.Count - 1 && leg.Count <= LegPoints && (length < LegM || leg.Count < 2))
                {
                    length += Vector3.Distance(route[k], route[k + 1]);
                    leg.Add(route[++k]);
                }
                legs.Add(leg);
                firsts.Add(start);
                start = k;
            }
            return legs;
        }

        [UnityTest, TestCaseSource(nameof(RouteCases))]
        public IEnumerator Caminho(string type, string args)
        {
            var first = ColisaoRig.Make(0, type, args);
            _rigs.Add(first);
            var piece = first.Piece.GetComponent<CastlePiece>();
            var route = piece.Site.Route;
            if (route.Count < 2) yield break;   // sem caminho de exemplo
            // Portão, ponte levadiça: o caminho de exemplo é o de quem já puxou a alavanca.
            var signals = new HashSet<string>();
            foreach (var l in piece.AllLinks()) if (!string.IsNullOrEmpty(l.Signal)) signals.Add(l.Signal);
            var walkers = new List<Walker>();
            var legs = Legs(route, out var firsts);
            for (var j = 0; j < legs.Count; j++)
            {
                var rig = j == 0 ? first : ColisaoRig.Make(j, type, args);
                if (j > 0) _rigs.Add(rig);
                var shift = rig.Offset - first.Offset;
                walkers.Add(new Walker { Rig = rig, Points = legs[j].ConvertAll(p => p + shift), First = firsts[j] });
            }
            yield return null;
            foreach (var w in walkers)
                foreach (var name in signals) w.Rig.Game.Events.Publish(new Bento.Core.Signal { Name = name });
            if (signals.Count > 0) yield return new WaitForSeconds(SignalWaitS);
            // Um pouco acima do ponto: um ponto de caminho no meio de uma escada não pode nascer dentro do degrau.
            foreach (var w in walkers) w.Rig.Body(w.Points[0] + Vector3.up * 0.3f);
            yield return null;
            foreach (var w in walkers) { w.ReachedAt = Time.time; w.MarkAt = Time.time; w.Mark = w.Rig.Motor.Body.position; }
            var end = Time.time + RouteS - (signals.Count > 0 ? SignalWaitS : 0f);
            var busy = true;
            while (busy && Time.time < end)
            {
                busy = false;
                foreach (var w in walkers)
                {
                    if (w.Next >= w.Points.Count) { w.Rig.Stop(); continue; }
                    busy = true;
                    // Empacou meio segundo (o caminho de exemplo é em linha reta e passa rente a troncos e postes):
                    // desvia de lado um pouco, como a criança faz.
                    var now = w.Rig.Motor.Body.position;
                    if (Time.time - w.MarkAt > StuckS)
                    {
                        if (Vector3.Distance(now, w.Mark) < StuckM) { w.SideUntil = Time.time + SideS; w.Side = -w.Side; w.Stalls++; }
                        w.Mark = now; w.MarkAt = Time.time;
                    }
                    if (w.Rig.Steer(w.Points[w.Next], true, Time.time < w.SideUntil ? w.Side : 0f)) { w.Next++; w.ReachedAt = Time.time; }
                }
                yield return null;
                foreach (var w in walkers) w.Rig.Check($"indo ao ponto {w.First + w.Next}");
            }
            foreach (var w in walkers) w.Rig.Stop();
            for (var k = 0; k < 10; k++) yield return null;
            var problems = new List<string>();
            foreach (var w in walkers)
            {
                var rig = w.Rig;
                var at = rig.Motor.Body.position - rig.Offset;
                var last = w.Points[w.Points.Count - 1];
                if (w.Next < w.Points.Count)
                    problems.Add($"parou antes do ponto {w.First + w.Next} de {route.Count} ({w.Points[w.Next] - rig.Offset:F2}), em {at:F2}" +
                        $" [empacou {w.Stalls}x; último ponto há {Time.time - w.ReachedAt:0.0} s; mexeu {Vector3.Distance(rig.Motor.Body.position, w.Mark):0.00} m nos últimos {Time.time - w.MarkAt:0.0} s]");
                else if (Mathf.Abs(rig.Motor.Body.position.y - last.y) > ArriveYM)
                    problems.Add($"chegou ao ponto {w.First + w.Points.Count - 1} em outra altura: {at:F2} em vez de {last - rig.Offset:F2}");
                if (rig.Inside != null) problems.Add(rig.Inside);
                if (rig.Respawns > 0) problems.Add($"trecho do ponto {w.First}: voltou ao ponto seguro {rig.Respawns}x");
            }
            Assert.IsEmpty(problems, $"{type}({args}):" + ColisaoProbe.Report(problems));
        }

        /// <summary>As casas de dois andares das fases (e a padrão com a escada do outro lado).</summary>
        private static IEnumerable<TestCaseData> HouseCases()
        {
            var list = new List<string> { "floors=2;door=o", "floors=2" };
            foreach (var c in ColisaoSweepTests.CasesNamed("", new[] { "house" }))
            {
                var a = (string)c.Arguments[1];
                if (a.Contains("floors=2") && !list.Contains(a)) list.Add(a);
            }
            foreach (var a in list) yield return new TestCaseData(a).Returns(null).SetName($"Colisao_Casa_SobeAoAndar({a})");
        }

        [UnityTest, TestCaseSource(nameof(HouseCases))]
        public IEnumerator Casa(string args)
        {
            var rig = ColisaoRig.Make(0, "house", args);
            _rigs.Add(rig);
            var ladder = rig.Piece.GetComponentInChildren<Ladder>();
            Assert.IsNotNull(ladder, "casa de dois andares sem escada");
            var h = new Bento.Core.Params(args).GetFloat("h", 3f);
            yield return null;
            // Começa dentro da sala, de frente para a escada, como a criança chega: anda até ela, agarra e sobe.
            var motor = rig.Body(ladder.transform.TransformPoint(new Vector3(0f, 0.05f, 1.3f)));
            var foot = ladder.transform.TransformPoint(new Vector3(0f, 0f, -0.6f));
            var goal = ladder.transform.TransformPoint(new Vector3(0f, h, 1.2f));
            yield return null;
            var grab = Time.time + 3f;
            while (Time.time < grab && !ladder.Climbing)
            {
                rig.Steer(foot, false);
                yield return null;
                rig.Check("indo até a escada da casa");
            }
            Assert.IsTrue(ladder.Climbing, "não agarrou a escada da casa: " + (motor.Body.position - rig.Offset));
            var end = Time.time + 5f;
            while (Time.time < end && !(rig.Steer(goal, false) && motor.Grounded && motor.Body.position.y > goal.y - 0.3f))
            {
                yield return null;
                rig.Check("subindo a escada da casa");
            }
            rig.Stop();
            yield return new WaitForSeconds(1f);
            Assert.IsNull(rig.Inside, rig.Inside);
            Assert.Greater(motor.Body.position.y - rig.Offset.y, h - 0.25f, "não ficou no andar de cima: " + (motor.Body.position - rig.Offset));
            Assert.IsTrue(motor.Grounded && rig.StandsOnPiece(), "não está de pé no piso de cima: " + (motor.Body.position - rig.Offset));
        }
    }
}
