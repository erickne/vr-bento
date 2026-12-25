using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Regra de afastamento do cenário sólido (cartão 83): enfeite com colisor fica longe das peças e do ponto de
    /// partida e nunca fecha passagem. Célula cujo centro o colisor cobre (com a folga do corpo) fica bloqueada; o
    /// enfeite só entra se as vizinhas dessas células continuam ligadas entre si por chão andável.
    /// </summary>
    public sealed class SceneryKeepOut
    {
        /// <summary>m de folga entre o colisor e qualquer peça do mapa.</summary>
        public const float PieceM = 1f;
        /// <summary>m de folga entre o colisor e o ponto de partida.</summary>
        public const float SpawnM = 2.5f;
        /// <summary>m: raio do corpo da criança (célula coberta até aqui não dá passagem).</summary>
        public const float BodyM = 0.3f;
        private const int WallHeight = 9;           // parede de cenário: ninguém anda em cima
        private const int ClimbSteps = 1;           // degraus que o pulo simples sobe

        private readonly LevelDef _def;
        private readonly Transform _space;
        private readonly bool[,] _blocked;
        private readonly HashSet<Vector2Int> _pieceCells = new HashSet<Vector2Int>();
        private readonly List<Vector2> _pieces = new List<Vector2>();
        private readonly List<Vector2> _spawns = new List<Vector2>();
        private readonly List<Rect> _footprints = new List<Rect>();   // peças com tamanho (deque: w por d), deitadas no chão

        /// <summary>Quantos enfeites sólidos a regra recusou.</summary>
        public int Refused;

        /// <summary>Regra para o nível def; space é o objeto em que as posições das células valem (o Scenery).</summary>
        public SceneryKeepOut(LevelDef def, Transform space)
        {
            _def = def;
            _space = space;
            _blocked = new bool[def.Rows, Mathf.Max(1, def.Columns)];
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                {
                    var k = def.things[r][c];
                    if (k == '.') continue;
                    _pieceCells.Add(new Vector2Int(r, c));
                    var at = def.CellCenter(r, c);
                    (k == 'S' ? _spawns : _pieces).Add(new Vector2(at.x, at.z));
                }
            foreach (var e in def.entities)
            {
                _pieces.Add(new Vector2(e.x, e.z));
                // Peça grande (deque 6x6): o afastamento conta da borda, não do meio; senão um enfeite firme fica colado
                // na borda e tampa a entrada do deque (cartão 76).
                var args = new Params(e.args);
                var w = args.GetFloat("w", 0f); var d = args.GetFloat("d", 0f);
                if (w <= 0f || d <= 0f) continue;
                var turned = Mathf.Abs(Mathf.Sin(args.GetFloat("yaw", e.yaw) * Mathf.Deg2Rad)) > 0.7f;
                var hw = (turned ? d : w) * 0.5f; var hd = (turned ? w : d) * 0.5f;
                _footprints.Add(Rect.MinMaxRect(e.x - hw, e.z - hd, e.x + hw, e.z + hd));
            }
        }

        /// <summary>Andável: dentro do mapa, com chão, sem água e sem ser parede de cenário.</summary>
        public bool Walkable(int r, int c)
        {
            if (r < 0 || c < 0 || r >= _def.Rows || c >= _def.height[r].Length) return false;
            var h = _def.HeightAt(r, c);
            return h >= 0 && h != WallHeight && !_def.IsWater(r, c);
        }

        /// <summary>Confere o objeto já com colisores; se fecha passagem ou encosta numa peça, devolve falso.</summary>
        public bool Accept(GameObject made)
        {
            var cover = new HashSet<Vector2Int>();
            foreach (var col in made.GetComponentsInChildren<Collider>())
            {
                if (col.isTrigger) continue;
                var b = col.bounds;
                var lo = _space.InverseTransformPoint(b.min);
                var hi = _space.InverseTransformPoint(b.max);
                var rect = Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.z, hi.z), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.z, hi.z));
                foreach (var p in _pieces) if (Distance(rect, p) < PieceM) { Refused++; return false; }
                foreach (var f in _footprints) if (Gap(rect, f) < PieceM) { Refused++; return false; }
                foreach (var p in _spawns) if (Distance(rect, p) < SpawnM) { Refused++; return false; }
                var grown = Rect.MinMaxRect(rect.xMin - BodyM, rect.yMin - BodyM, rect.xMax + BodyM, rect.yMax + BodyM);
                for (var r = 0; r < _def.Rows; r++)
                    for (var c = 0; c < _def.height[r].Length; c++)
                    {
                        if (_blocked[r, c] || !Walkable(r, c)) continue;
                        var at = _def.CellCenter(r, c);
                        if (!grown.Contains(new Vector2(at.x, at.z))) continue;
                        if (!Blocks(_def, r, c, Mathf.Min(lo.y, hi.y), Mathf.Max(lo.y, hi.y))) continue;
                        if (_pieceCells.Contains(new Vector2Int(r, c))) { Refused++; return false; }
                        cover.Add(new Vector2Int(r, c));
                    }
            }
            if (cover.Count > 0 && !StaysConnected(new List<Vector2Int>(cover))) { Refused++; return false; }
            foreach (var cell in cover) _blocked[cell.x, cell.y] = true;
            return true;
        }

        /// <summary>
        /// Colisor de altura lo..hi (m, no espaço do nível) atrapalha andar na célula? Só se fica entre o degrau que o
        /// corpo sobe e a cabeça: lá em cima (arco, telhado de marco na parede) a criança passa por baixo.
        /// </summary>
        public static bool Blocks(LevelDef def, int r, int c, float lo, float hi)
        {
            var floor = TerrainMesher.TopY(def, r, c);
            return hi > floor + StepM && lo < floor + HeadM;
        }

        /// <summary>m acima do chão: até aqui o corpo sobe sem pular (passo do motor).</summary>
        public const float StepM = 0.35f;
        /// <summary>m acima do chão: a cabeça da criança, com folga.</summary>
        public const float HeadM = 1.4f;

        /// <summary>Célula já fechada por um enfeite sólido.</summary>
        public bool Blocked(int r, int c) => r >= 0 && c >= 0 && r < _def.Rows && c < _blocked.GetLength(1) && _blocked[r, c];

        private static float Gap(Rect a, Rect b)
        {
            var dx = Mathf.Max(a.xMin - b.xMax, 0f, b.xMin - a.xMax);
            var dy = Mathf.Max(a.yMin - b.yMax, 0f, b.yMin - a.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Distance(Rect rect, Vector2 p)
        {
            var dx = Mathf.Max(rect.xMin - p.x, 0f, p.x - rect.xMax);
            var dy = Mathf.Max(rect.yMin - p.y, 0f, p.y - rect.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        // Ligação entre duas células vizinhas andáveis: sobe até ClimbSteps, desce qualquer coisa (vale ida e volta
        // só quando sobe pouco; aqui basta dizer se há passagem nos dois sentidos).
        private bool Link(Vector2Int a, Vector2Int b) => Mathf.Abs(_def.HeightAt(a.x, a.y) - _def.HeightAt(b.x, b.y)) <= ClimbSteps;

        // As vizinhas (ligadas) das células cobertas continuam se alcançando umas às outras sem passar por elas?
        private bool StaysConnected(List<Vector2Int> cover)
        {
            var covered = new HashSet<Vector2Int>(cover);
            var targets = new HashSet<Vector2Int>();
            foreach (var cell in cover)
                foreach (var s in Steps)
                {
                    var n = cell + s;
                    if (covered.Contains(n) || !Walkable(n.x, n.y) || _blocked[n.x, n.y] || !Link(cell, n)) continue;
                    targets.Add(n);
                }
            if (targets.Count <= 1) return true;
            var start = default(Vector2Int);
            foreach (var t in targets) { start = t; break; }
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            var found = 1;
            while (queue.Count > 0 && found < targets.Count)
            {
                var cell = queue.Dequeue();
                foreach (var s in Steps)
                {
                    var n = cell + s;
                    if (seen.Contains(n) || covered.Contains(n) || !Walkable(n.x, n.y) || _blocked[n.x, n.y] || !Link(cell, n)) continue;
                    seen.Add(n);
                    if (targets.Contains(n)) found++;
                    queue.Enqueue(n);
                }
            }
            return found >= targets.Count;
        }
    }
}
