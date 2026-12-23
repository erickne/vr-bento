using System;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Anda pelo mapa como a criança andaria e confere que cada passo de cada missão dá para cumprir,
    /// na ordem. Vale só o pulo simples (sobe 1 degrau, cruza buraco de 1 célula no mesmo nível) e as
    /// molas; o pulo duplo só conta depois que o próprio mundo o entrega.
    /// </summary>
    public class ReachabilityTests
    {
        private const string Story = "nave-do-bipe";
        private const int Wall = 9;
        private const int SpringReachCells = 2;
        private const float SpringMarginM = 0.5f;

        private sealed class Piece { public string Type; public Params Args; public int R, C; }

        private static IEnumerable<string> Levels() => LevelLoader.Levels(Story);

        [Test]
        public void EveryMissionStepIsReachableInOrder([ValueSource(nameof(Levels))] string levelId)
        {
            var def = LevelLoader.Load(Story, levelId);
            var pieces = new List<Piece>();
            (int r, int c) start = (-1, -1);
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var key = def.things[r][c];
                if (key == 'S') { start = (r, c); continue; }
                var legend = Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == key);
                if (legend != null) pieces.Add(new Piece { Type = legend.type, Args = new Params(legend.args), R = r, C = c });
            }
            foreach (var e in def.entities)
                pieces.Add(new Piece
                {
                    Type = e.type, Args = new Params(e.args),
                    C = Mathf.RoundToInt(e.x / def.cell + (def.Columns - 1) * 0.5f),
                    R = Mathf.RoundToInt((def.Rows - 1) * 0.5f - e.z / def.cell),
                });
            Assert.GreaterOrEqual(start.r, 0, "sem ponto de partida");

            var jump = 1;
            var spent = new Dictionary<string, int>();
            var errors = new List<string>();
            foreach (var mission in def.missions)
            foreach (var step in mission.steps)
            {
                var reach = Reach(def, pieces, start, jump);
                var near = pieces.Where(p => reach.Contains((p.R, p.C))).ToList();
                var parts = step.goal.Split(':');
                string kind = parts[0], what = parts[1];
                var count = Mathf.Max(1, step.count);
                string problem = null;
                switch (kind)
                {
                    case "collect":
                        spent.TryGetValue(step.goal, out var before);
                        spent[step.goal] = before + count;
                        var have = Supply(near, what);
                        if (have < before + count) problem = $"só alcança {have} de {before + count}";
                        break;
                    case "checkpoint":
                        var flags = near.Count(p => p.Type == "checkpoint");
                        if (flags < count) problem = $"só alcança {flags} bandeiras de {count}";
                        break;
                    case "deliver":
                        var animals = near.Count(p => p.Type == "creature" && (what == "*" || p.Args.GetString("species") == what));
                        if (animals < count) problem = $"só alcança {animals} bichos de {count}";
                        else if (!near.Any(p => p.Type == "pen")) problem = "o cercado está fora de alcance";
                        break;
                    case "zone":
                        if (!near.Any(p => p.Type == "zone" && p.Args.GetString("id") == what)) problem = "a zona está fora de alcance";
                        break;
                    case "ability":
                        var shop = near.FirstOrDefault(p => p.Type == "workshop" && p.Args.GetString("ability") == what);
                        var pickup = near.Any(p => p.Type == "ability" && p.Args.GetString("id") == what);
                        if (shop == null && !pickup) problem = "a oficina está fora de alcance";
                        else if (shop != null && Supply(near, "nut") < shop.Args.GetInt("cost", 10)) problem = "faltam porcas ao alcance para pagar a oficina";
                        else if (what == "double_jump") jump = 2;
                        break;
                }
                if (problem != null) errors.Add($"{levelId}/{mission.id} ({step.goal}): {problem}");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private static int Supply(List<Piece> pieces, string kind) => pieces.Sum(p =>
            p.Type == kind ? Mathf.Max(1, p.Args.GetInt("amount", 1))
            : (p.Type == "collectible" || p.Type == "chest") && p.Args.GetString("kind", "nut") == kind ? Mathf.Max(1, p.Args.GetInt("amount", 1))
            : 0);

        private static bool Walkable(LevelDef def, int r, int c) => def.HeightAt(r, c) >= 0 && def.HeightAt(r, c) != Wall;

        private static HashSet<(int, int)> Reach(LevelDef def, List<Piece> pieces, (int r, int c) start, int jump)
        {
            var springs = pieces.Where(p => p.Type == "spring").ToDictionary(p => (p.R, p.C), p => p.Args.GetFloat("height", 5f));
            var seen = new HashSet<(int, int)> { start };
            var queue = new Queue<(int r, int c)>();
            queue.Enqueue(start);
            void Visit(int r, int c) { if (seen.Add((r, c))) queue.Enqueue((r, c)); }
            while (queue.Count > 0)
            {
                var (r, c) = queue.Dequeue();
                var here = def.HeightAt(r, c);
                foreach (var (dr, dc) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int r1 = r + dr, c1 = c + dc, r2 = r1 + dr, c2 = c1 + dc;
                    if (Walkable(def, r1, c1)) { if (def.HeightAt(r1, c1) - here <= jump) Visit(r1, c1); }
                    else if (def.HeightAt(r1, c1) < 0 && Walkable(def, r2, c2) && def.HeightAt(r2, c2) - here <= jump - 1) Visit(r2, c2);
                }
                if (!springs.TryGetValue((r, c), out var lift)) continue;
                for (var r1 = r - SpringReachCells; r1 <= r + SpringReachCells; r1++)
                for (var c1 = c - SpringReachCells; c1 <= c + SpringReachCells; c1++)
                    if (Walkable(def, r1, c1) && def.HeightAt(r1, c1) * def.step <= here * def.step + lift - SpringMarginM) Visit(r1, c1);
            }
            return seen;
        }
    }
}
