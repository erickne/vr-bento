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
    /// molas; o pulo duplo só conta depois que o próprio mundo o entrega. Na Viagem ao espaço, dentro de zona
    /// lowgravity e depois de pegar o jetpack o pulo sobe e cruza mais; em chão que gruda, nada sobe (ContentStories).
    /// Cartão 95: água ('~') derruba, então não se pisa; ela conta como buraco para o pulo.
    /// </summary>
    public class ReachabilityTests
    {
        private const int Wall = 9;
        private const int SpringReachCells = 2;
        private const float SpringMarginM = 0.5f;

        private sealed class Piece { public string Type; public Params Args; public int R, C; public Vector3 At; public float Yaw; }
        private sealed class Pad { public Vector3 At; public float HalfW, HalfD; }
        private sealed class Reached { public HashSet<(int, int)> Cells = new HashSet<(int, int)>(); public HashSet<int> Pads = new HashSet<int>(); }

        // "historinha/fase" de cada fase das historinhas conferidas.
        private static IEnumerable<string> Levels() =>
            ContentStories.Stories.SelectMany(story => LevelLoader.Levels(story).Select(level => story + "/" + level));

        [Test]
        public void EveryMissionStepIsReachableInOrder([ValueSource(nameof(Levels))] string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            string story = storyLevel.Substring(0, slash), levelId = storyLevel.Substring(slash + 1);
            var def = LevelLoader.Load(story, levelId);
            var pieces = new List<Piece>();
            (int r, int c) start = (-1, -1);
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var key = def.things[r][c];
                if (key == 'S') { start = (r, c); continue; }
                var legend = Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == key);
                if (legend != null) pieces.Add(new Piece { Type = legend.type, Args = new Params(legend.args), R = r, C = c, At = def.CellCenter(r, c) });
            }
            foreach (var e in def.entities)
                pieces.Add(new Piece
                {
                    Type = e.type, Args = new Params(e.args), At = new Vector3(e.x, e.y, e.z), Yaw = e.yaw,
                    C = Mathf.RoundToInt(e.x / def.cell + (def.Columns - 1) * 0.5f),
                    R = Mathf.RoundToInt((def.Rows - 1) * 0.5f - e.z / def.cell),
                });
            Assert.GreaterOrEqual(start.r, 0, "sem ponto de partida");
            _lava = LavaCells(def, pieces);
            _low = ContentStories.LowGravityCells(def);
            _sticky = ContentStories.StickyCells(def);
            _jet = false;

            var jump = 1;
            var spent = new Dictionary<string, int>();
            var errors = new List<string>();
            foreach (var mission in def.missions)
            foreach (var step in mission.steps)
            {
                var reach = Reach(def, pieces, start, jump);
                var near = pieces.Where(p => Touches(def, reach, p)).ToList();
                // A mochila a jato ao alcance fica com a criança até o fim da fase.
                if (!_jet && near.Any(p => p.Type == "jetpack"))
                {
                    _jet = true;
                    reach = Reach(def, pieces, start, jump);
                    near = pieces.Where(p => Touches(def, reach, p)).ToList();
                }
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
                    case "race": case "escape": case "chase": case "defend": case "targets": case "rescue":
                        // Desafio do cartão 123: a peça dele (onde a criança começa) precisa estar ao alcance.
                        if (!near.Any(p => p.Type == kind && p.Args.GetString("id", kind) == what)) problem = "o desafio está fora de alcance";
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

        /// <summary>
        /// As peças da fase que a criança alcança depois de cumprir todas as missões (com o pulo duplo e o jato
        /// que a fase entrega), como (tipo, argumentos). Usado para conferir itens escondidos fora das missões.
        /// </summary>
        internal static List<(string type, Params args)> ReachableAtEnd(LevelDef def) =>
            ReachableAtEnd(def, false).Select(p => (p.type, p.args)).ToList();

        /// <summary>
        /// Como o outro, mas com posição e índice de cada peça; wade = true anda na água como antes do cartão 95
        /// (serve para conferir que nada dependia de pisar na água).
        /// </summary>
        internal static List<(string type, Params args, Vector3 at, int index)> ReachableAtEnd(LevelDef def, bool wade)
        {
            _wade = wade;
            try { return ReachableAtEndInner(def); }
            finally { _wade = false; }
        }

        private static List<(string type, Params args, Vector3 at, int index)> ReachableAtEndInner(LevelDef def)
        {
            var pieces = new List<Piece>();
            (int r, int c) start = (-1, -1);
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var key = def.things[r][c];
                if (key == 'S') { start = (r, c); continue; }
                var legend = Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == key);
                if (legend != null) pieces.Add(new Piece { Type = legend.type, Args = new Params(legend.args), R = r, C = c, At = def.CellCenter(r, c) });
            }
            foreach (var e in def.entities)
                pieces.Add(new Piece
                {
                    Type = e.type, Args = new Params(e.args), At = new Vector3(e.x, e.y, e.z), Yaw = e.yaw,
                    C = Mathf.RoundToInt(e.x / def.cell + (def.Columns - 1) * 0.5f),
                    R = Mathf.RoundToInt((def.Rows - 1) * 0.5f - e.z / def.cell),
                });
            if (start.r < 0) return new List<(string, Params, Vector3, int)>();
            _lava = LavaCells(def, pieces);
            _low = ContentStories.LowGravityCells(def);
            _sticky = ContentStories.StickyCells(def);
            _jet = false;
            // O pulo duplo só vale se alguma missão o entrega; o jato, se a mochila está ao alcance.
            var jump = def.missions.Any(m => m.steps.Any(s => s.goal == "ability:double_jump")) ? 2 : 1;
            var reach = Reach(def, pieces, start, jump);
            if (pieces.Any(p => p.Type == "jetpack" && Touches(def, reach, p)))
            {
                _jet = true;
                reach = Reach(def, pieces, start, jump);
            }
            return pieces.Select((p, i) => (p, i)).Where(x => Touches(def, reach, x.p)).Select(x => (x.p.Type, x.p.Args, x.p.At, x.i)).ToList();
        }

        /// <summary>
        /// Cartão 95: pontas de peças que levam de um lugar a outro (tirolesa, escada, cama elástica, desafio...) que
        /// largam a criança em cima de água sem deck, folha ou navio embaixo. Cada uma como (tipo, ponta em metros).
        /// </summary>
        internal static List<(string type, Vector3 end)> LinkEndsOverWater(LevelDef def)
        {
            var pieces = new List<Piece>();
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var legend = Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == def.things[r][c]);
                if (legend != null) pieces.Add(new Piece { Type = legend.type, Args = new Params(legend.args), R = r, C = c, At = def.CellCenter(r, c) });
            }
            foreach (var e in def.entities)
                pieces.Add(new Piece { Type = e.type, Args = new Params(e.args), At = new Vector3(e.x, e.y, e.z), Yaw = e.yaw });
            var pads = Pads(pieces);
            var list = new List<(string, Vector3)>();
            foreach (var piece in pieces)
            {
                foreach (var (from, to, both) in Links(def, new List<Piece> { piece }))
                {
                    if (OverOpenWater(def, pads, to)) list.Add((piece.Type, to));
                    if (both && OverOpenWater(def, pads, from)) list.Add((piece.Type, from));
                }
            }
            return list;
        }

        private static bool OverOpenWater(LevelDef def, List<Pad> pads, Vector3 at)
        {
            var (r, c) = CellOf(def, at);
            return def.IsWater(r, c) && PadAt(pads, at, 0.6f) < 0;
        }

        private static int Supply(List<Piece> pieces, string kind) => pieces.Sum(p =>
            p.Type == kind ? Mathf.Max(1, p.Args.GetInt("amount", 1))
            : kind == "villain" && (p.Type == "chaser" || p.Type == "patrol") ? 1
            : p.Type == "thief" && p.Args.GetString("steal", "gear") == kind ? 1
            : (p.Type == "collectible" || p.Type == "chest") && p.Args.GetString("kind", "nut") == kind ? Mathf.Max(1, p.Args.GetInt("amount", 1))
            : 0);

        private const float PadReachM = 1.5f;   // m: quanto uma ponta de peça pode estar acima ou abaixo de um deck
        private const float PieceReachM = 2.0f; // m: quanto uma peça pode estar acima do chão e ainda ser alcançada

        private static bool Walkable(LevelDef def, int r, int c)
        {
            if (r < 0 || r >= def.Rows || c < 0 || c >= def.height[r].Length) return false;
            var h = def.HeightAt(r, c);
            if (_lava != null && _lava.Contains((r, c))) return false; // lava não se pisa
            if (!_wade && def.IsWater(r, c)) return false;             // água derruba (cartão 95)
            return h >= 0 && def.height[r][c] != '#' && !(h == Wall && IsOldWall(def));
        }

        [ThreadStatic] private static HashSet<(int, int)> _lava;
        [ThreadStatic] private static HashSet<(int, int)> _low, _sticky;
        [ThreadStatic] private static bool _jet, _wade;

        // Buraco para o pulo: sem chão, ou água (que derruba).
        private static bool Hole(LevelDef def, int r, int c) => def.HeightAt(r, c) < 0 || (!_wade && def.IsWater(r, c));

        // Quantos degraus o pulo sobe e quantas células de buraco cruza saindo desta célula.
        private static (int climb, int gap) JumpFrom(int r, int c, int jump)
        {
            if (_sticky != null && _sticky.Contains((r, c))) return (0, 0);
            int climb = jump, gap = 1;
            if (_low != null && _low.Contains((r, c))) { climb = Mathf.Max(climb, ContentStories.LunarClimb); gap = Mathf.Max(gap, ContentStories.LunarGap); }
            if (_jet) { climb = Mathf.Max(climb, ContentStories.JetClimb); gap = Mathf.Max(gap, ContentStories.JetGap); }
            return (climb, gap);
        }

        // Células cobertas por poças de lava ("size=LxC" em células, centrada na peça).
        private static HashSet<(int, int)> LavaCells(LevelDef def, List<Piece> pieces)
        {
            var cells = new HashSet<(int, int)>();
            foreach (var p in pieces)
            {
                if (!Bento.Mechanics.ChallengeReach.Hazard(p.Type, p.Args, out var hc, out var hs)) continue;
                var turn = Quaternion.Euler(0f, p.Yaw, 0f);
                for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.Columns; c++)
                {
                    var local = Quaternion.Inverse(turn) * (def.CellCenter(r, c) - p.At) - hc;
                    if (Mathf.Abs(local.x) <= hs.x * 0.5f - 0.01f && Mathf.Abs(local.z) <= hs.y * 0.5f - 0.01f) cells.Add((r, c));
                }
            }
            foreach (var p in pieces.Where(p => p.Type == "lava"))
            {
                var size = p.Args.GetString("size", "2x2").ToLowerInvariant().Split('x');
                float.TryParse(size[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w);
                float.TryParse(size.Length > 1 ? size[1] : "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var l);
                if (w <= 0f || l <= 0f) { w = 2f; l = 2f; }
                if (Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 270f)) < 45f) { var t = w; w = l; l = t; }
                for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.Columns; c++)
                {
                    var at = def.CellCenter(r, c);
                    if (Mathf.Abs(at.x - p.At.x) <= w * def.cell * 0.5f - 0.01f && Mathf.Abs(at.z - p.At.z) <= l * def.cell * 0.5f - 0.01f) cells.Add((r, c));
                }
            }
            return cells;
        }

        // Nas fases antigas o '9' é parede; nas novas (que usam '#' ou letras) é chão.
        private static bool IsOldWall(LevelDef def) => !def.height.Any(row => row.Any(ch => ch == '#' || (ch >= 'a' && ch <= 'z')));

        private static bool InMap(LevelDef def, int r, int c) => r >= 0 && r < def.Rows && c >= 0 && c < def.height[r].Length;

        private static (int r, int c) CellOf(LevelDef def, Vector3 at) =>
            (Mathf.RoundToInt((def.Rows - 1) * 0.5f - at.z / def.cell), Mathf.RoundToInt(at.x / def.cell + (def.Columns - 1) * 0.5f));

        // Deck, pedra que cai e folha de vitória-régia valem como chão na altura deles.
        private static List<Pad> Pads(List<Piece> pieces) => pieces.Where(p => p.Type == "deck" || p.Type == "crumble" || p.Type == "lilypad" || p.Type == "ship").Select(p =>
        {
            if (p.Type == "ship") return ShipDeck(p);
            float w = p.Args.GetFloat("w", p.Type == "crumble" ? 2.5f : 4f) * 0.5f, d = p.Args.GetFloat("d", p.Type == "crumble" ? 2.5f : 4f) * 0.5f;
            if (p.Type == "lilypad") w = d = p.Args.GetFloat("r", 1.2f) * 0.75f;
            var turned = Mathf.Abs(Mathf.DeltaAngle(p.Args.GetFloat("yaw", 0f) + p.Yaw, 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(p.Args.GetFloat("yaw", 0f) + p.Yaw, 270f)) < 45f;
            return new Pad { At = p.At, HalfW = turned ? d : w, HalfD = turned ? w : d };
        }).ToList();

        // Convés do navio (Ship): retângulo na altura DeckM, proa para +z da peça.
        private static Pad ShipDeck(Piece p)
        {
            var size = p.Args.GetString("size", "medium").Trim().ToLowerInvariant();
            var half = (size == "large" ? 26f : size == "small" ? 18f : 22f) * 0.5f;
            var turned = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 270f)) < 45f;
            return new Pad { At = p.At + Vector3.up * Bento.Mechanics.Ship.DeckM, HalfW = turned ? half : Bento.Mechanics.Ship.BeamM * 0.5f, HalfD = turned ? Bento.Mechanics.Ship.BeamM * 0.5f : half };
        }

        private static int PadAt(List<Pad> pads, Vector3 at, float margin)
        {
            for (var i = 0; i < pads.Count; i++)
                if (Mathf.Abs(at.x - pads[i].At.x) <= pads[i].HalfW + margin && Mathf.Abs(at.z - pads[i].At.z) <= pads[i].HalfD + margin
                    && Mathf.Abs(at.y - pads[i].At.y) <= PadReachM) return i;
            return -1;
        }

        private static bool Touches(LevelDef def, Reached reach, Piece p)
        {
            var pads = _pads;
            var pad = PadAt(pads, p.At, 0.3f);
            if (pad >= 0) return reach.Pads.Contains(pad);
            return reach.Cells.Contains((p.R, p.C)) && p.At.y - def.HeightAt(p.R, p.C) * def.step <= PieceReachM;
        }

        [ThreadStatic] private static List<Pad> _pads;

        private static Vector3 Forward(Piece p)
        {
            var yaw = (p.Args.GetFloat("yaw", 0f) + p.Yaw) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        }

        // As peças que levam de um lugar a outro: (de, para, vale nos dois sentidos).
        private static IEnumerable<(Vector3 from, Vector3 to, bool both)> Links(LevelDef def, List<Piece> pieces)
        {
            foreach (var p in pieces)
            {
                var a = p.Args;
                switch (p.Type)
                {
                    case "zipline":
                        yield return (p.At, p.At + new Vector3(a.GetFloat("dx", 12f), a.GetFloat("dy", -3f), a.GetFloat("dz", 0f)), false);
                        break;
                    case "platform":
                        yield return (p.At, p.At + new Vector3(a.GetFloat("dx", 6f), a.GetFloat("dy", 0f), a.GetFloat("dz", 0f)), true);
                        break;
                    case "bridge":
                        yield return (p.At - Forward(p) * def.cell, p.At + Forward(p) * (a.GetFloat("length", 4f) + def.cell * 0.5f), true);
                        break;
                    case "ropebridge":
                        yield return (p.At - Forward(p) * def.cell, p.At + Forward(p) * (a.GetFloat("length", 8f) + def.cell * 0.5f), true);
                        break;
                    case "stumps":
                        var n = Mathf.Max(1, a.GetInt("count", 5));
                        var gap = a.GetFloat("gap", 2.2f);
                        yield return (p.At - Forward(p) * gap, p.At + Forward(p) * (n * gap) + Vector3.up * (a.GetFloat("rise", 0f) * (n - 1)), true);
                        break;
                    case "ladder":
                        yield return (p.At - Forward(p) * (def.cell * 0.5f), p.At + Forward(p) * def.cell + Vector3.up * a.GetFloat("h", 4f), true);
                        break;
                    case "vinewall":
                        yield return (p.At - Forward(p) * (def.cell * 0.5f), p.At + Forward(p) * def.cell + Vector3.up * a.GetFloat("height", 4f), true);
                        break;
                    // Cartão 60: ponte com buraco (o vão é um pulo), fileira de lajotas que caem, caminho do lampião
                    // (depois de aceso) e as rodas que levam plataformas até o alto.
                    case "gapbridge":
                        yield return (p.At - Forward(p) * def.cell, p.At + Forward(p) * (a.GetFloat("length", 10f) + def.cell * 0.5f), true);
                        break;
                    case "droptiles":
                        yield return (p.At - Forward(p) * def.cell, p.At + Forward(p) * (a.GetInt("n", 6) * a.GetFloat("w", 2f) + def.cell * 0.5f), true);
                        break;
                    case "lantern":
                        var stones = Mathf.Max(1, a.GetInt("n", 4));
                        yield return (p.At, p.At + Forward(p) * (stones * a.GetFloat("step", 2.5f)) + Vector3.up * (stones * a.GetFloat("rise", 0.5f)), true);
                        break;
                    case "ship":
                        // Prancha a bombordo (-x): do pé, no chão ao lado do casco, até o convés.
                        var shipTurn = Quaternion.Euler(0f, p.Yaw, 0f);
                        var hb = Bento.Mechanics.Ship.BeamM * 0.5f;
                        yield return (p.At + shipTurn * new Vector3(-hb - 6.1f, 0f, 0f), p.At + shipTurn * new Vector3(-hb + 1f, Bento.Mechanics.Ship.DeckM, 0f), true);
                        break;
                    case "waterwheel":
                    case "windmill":
                        yield return (p.At, p.At + Vector3.up * (2f * a.GetFloat("r", 4f)), true);
                        break;
                    case "drift":
                        var path = a.GetString("path", "6,0,0").Split(',');
                        float Part(int i) => i < path.Length && float.TryParse(path[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0f;
                        yield return (p.At, p.At + new Vector3(Part(0), Part(1), Part(2)), true);
                        break;
                    // Cartão 67: cada desafio declara o próprio caminho (Mechanics/Challenges/ChallengeReach).
                    default:
                        if (Bento.Mechanics.ChallengeReach.Link(p.Type, a, out var lf, out var lt, out var lb))
                        {
                            var turn = Quaternion.Euler(0f, a.GetFloat("yaw", 0f) + p.Yaw, 0f);
                            yield return (p.At + turn * lf, p.At + turn * lt, lb);
                        }
                        break;
                }
            }
        }

        private static Reached Reach(LevelDef def, List<Piece> pieces, (int r, int c) start, int jump)
        {
            // Mola, nuvem-trampolim, gêiser e coluna de vento lançam para cima do mesmo jeito.
            var springs = pieces.Where(p => p.Type == "spring" || p.Type == "cloudbounce" || p.Type == "geyser" || p.Type == "updraft" || p.Type == "bouncy" || p.Type == "whirlwind")
                .ToDictionary(p => (p.R, p.C), p => p.Type == "bouncy" ? Mathf.Clamp(p.Args.GetFloat("height", ContentStories.BouncyHeight), 3f, 6f)
                    : p.Args.GetFloat("height", p.Type == "spring" ? 5f : p.Type == "cloudbounce" ? 4.5f : p.Type == "geyser" ? 7f : p.Type == "whirlwind" ? 6f : 8f));
            var pads = _pads = Pads(pieces);
            var links = Links(def, pieces).ToList();
            var seen = new Reached();
            var cells = new Queue<(int r, int c)>();
            var padQueue = new Queue<int>();
            void Visit(int r, int c) { if (Walkable(def, r, c) && seen.Cells.Add((r, c))) cells.Enqueue((r, c)); }
            void VisitPad(int i) { if (seen.Pads.Add(i)) padQueue.Enqueue(i); }
            // Chegar a um ponto do mundo: num deck, se houver um ali; senão no chão, se a altura bate.
            void Arrive(Vector3 at)
            {
                var pad = PadAt(pads, at, 1.2f);
                if (pad >= 0) { VisitPad(pad); return; }
                var (r, c) = CellOf(def, at);
                if (Walkable(def, r, c) && def.HeightAt(r, c) * def.step <= at.y + jump * def.step + 0.5f) Visit(r, c);
            }
            bool Standing(Vector3 at)
            {
                var pad = PadAt(pads, at, 1.2f);
                if (pad >= 0) return seen.Pads.Contains(pad);
                var (r, c) = CellOf(def, at);
                return seen.Cells.Contains((r, c)) && Mathf.Abs(def.HeightAt(r, c) * def.step - at.y) <= jump * def.step + 0.5f;
            }

            Visit(start.r, start.c);
            var grew = true;
            while (grew)
            {
                grew = false;
                while (cells.Count > 0)
                {
                    grew = true;
                    var (r, c) = cells.Dequeue();
                    var here = def.HeightAt(r, c);
                    var (climb, gap) = JumpFrom(r, c, jump);
                    foreach (var (dr, dc) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int r1 = r + dr, c1 = c + dc;
                        if (Walkable(def, r1, c1)) { if (def.HeightAt(r1, c1) - here <= climb) Visit(r1, c1); continue; }
                        // Buraco de até "gap" células no caminho reto, e chão do outro lado um degrau abaixo do pulo.
                        for (var k = 1; k <= gap; k++)
                        {
                            int rk = r + dr * k, ck = c + dc * k, rl = rk + dr, cl = ck + dc;
                            if (!InMap(def, rk, ck) || !Hole(def, rk, ck)) break;
                            if (Walkable(def, rl, cl)) { if (def.HeightAt(rl, cl) - here <= climb - 1) Visit(rl, cl); break; }
                        }
                    }
                    // Do chão para um deck vizinho que esteja à altura de um pulo.
                    var at = def.CellCenter(r, c);
                    for (var i = 0; i < pads.Count; i++)
                        if (Mathf.Abs(at.x - pads[i].At.x) <= pads[i].HalfW + def.cell && Mathf.Abs(at.z - pads[i].At.z) <= pads[i].HalfD + def.cell
                            && pads[i].At.y - at.y <= jump * def.step + 0.3f && pads[i].At.y - at.y >= -def.step - 0.3f) VisitPad(i);
                    if (!springs.TryGetValue((r, c), out var lift)) continue;
                    for (var r1 = r - SpringReachCells; r1 <= r + SpringReachCells; r1++)
                    for (var c1 = c - SpringReachCells; c1 <= c + SpringReachCells; c1++)
                        if (Walkable(def, r1, c1) && def.HeightAt(r1, c1) * def.step <= here * def.step + lift - SpringMarginM) Visit(r1, c1);
                    for (var i = 0; i < pads.Count; i++)
                        if (Mathf.Abs(at.x - pads[i].At.x) <= pads[i].HalfW + def.cell * SpringReachCells && Mathf.Abs(at.z - pads[i].At.z) <= pads[i].HalfD + def.cell * SpringReachCells
                            && pads[i].At.y <= at.y + lift - SpringMarginM) VisitPad(i);
                }
                while (padQueue.Count > 0)
                {
                    grew = true;
                    var i = padQueue.Dequeue();
                    var pad = pads[i];
                    // De um deck desce para qualquer chão em volta, ou sobe um pulo.
                    for (var r = 0; r < def.Rows; r++)
                    for (var c = 0; c < def.Columns; c++)
                    {
                        var at = def.CellCenter(r, c);
                        if (Mathf.Abs(at.x - pad.At.x) <= pad.HalfW + def.cell && Mathf.Abs(at.z - pad.At.z) <= pad.HalfD + def.cell
                            && at.y <= pad.At.y + jump * def.step + 0.3f) Visit(r, c);
                    }
                    // De um deck para outro encostado ou a um pulo de distância.
                    for (var j = 0; j < pads.Count; j++)
                        if (j != i && Mathf.Abs(pads[j].At.x - pad.At.x) <= pads[j].HalfW + pad.HalfW + 2.5f
                            && Mathf.Abs(pads[j].At.z - pad.At.z) <= pads[j].HalfD + pad.HalfD + 2.5f
                            && pads[j].At.y - pad.At.y <= jump * def.step + 0.3f) VisitPad(j);
                }
                foreach (var (from, to, both) in links)
                {
                    var before = seen.Cells.Count + seen.Pads.Count;
                    if (Standing(from)) Arrive(to);
                    if (both && Standing(to)) Arrive(from);
                    if (seen.Cells.Count + seen.Pads.Count != before) grew = true;
                }
            }
            return seen;
        }
    }
}
