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
        /// <summary>m entre as medidas ao longo do caminho de uma peça que viaja.</summary>
        public const float TravelStepM = 1f;
        /// <summary>m além do raio de uma peça redonda (as plataformas penduradas na roda).</summary>
        public const float RimM = 1.5f;
        /// <summary>m além do raio do anel da arena (o muro e um respiro).</summary>
        public const float ArenaWallM = 0.5f;
        private const string ArenaType = "arena";          // nome registrado do anel do chefão
        private const float ArenaDefaultRadiusM = 9f;       // raio da arena sem "radius=" (o mesmo da mecânica)
        private const int WallHeight = 9;           // parede de cenário: ninguém anda em cima
        private const int ClimbSteps = 1;           // degraus que o pulo simples sobe

        private readonly LevelDef _def;
        private readonly Transform _space;
        private readonly bool[,] _blocked;
        private readonly HashSet<Vector2Int> _pieceCells = new HashSet<Vector2Int>();
        private readonly List<Vector2> _pieces = new List<Vector2>();
        private readonly List<float> _reach = new List<float>();     // m que cada peça ocupa em volta do centro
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
                    if (k == 'S') _spawns.Add(new Vector2(at.x, at.z));
                    else { _pieces.Add(new Vector2(at.x, at.z)); _reach.Add(0f); }
                }
            foreach (var e in def.entities)
            {
                // Cartão 91: peça redonda que gira (roda d'água, moinho) ocupa o raio r dela mais o que pendura na beira.
                _pieces.Add(new Vector2(e.x, e.z));
                var args = new Params(e.args);
                var r = args.GetFloat("r", 0f);
                // Cartão 99: dentro do anel da arena nada firme (pedra ou árvore no anel vira chão do chefão).
                _reach.Add(r > 0f ? r + RimM : e.type == ArenaType ? args.GetFloat("radius", ArenaDefaultRadiusM) + ArenaWallM : 0f);
                // Peça que viaja (plataforma, nuvem): o caminho inteiro fica livre, não só o ponto de partida.
                var travel = Travel(args);
                var half = Mathf.Max(args.GetFloat("w", 3f), args.GetFloat("d", 3f)) * 0.5f;
                var steps = Mathf.CeilToInt(travel.magnitude / TravelStepM);
                for (var k = 1; k <= steps; k++)
                {
                    _pieces.Add(new Vector2(e.x, e.z) + travel * (k / (float)steps));
                    _reach.Add(half);
                }
                // Peça grande (deque 6x6): o afastamento conta da borda, não do meio; senão um enfeite firme fica colado
                // na borda e tampa a entrada do deque (cartão 76).
                var w = args.GetFloat("w", 0f); var d = args.GetFloat("d", 0f);
                if (w <= 0f || d <= 0f) continue;
                var turned = Mathf.Abs(Mathf.Sin(args.GetFloat("yaw", e.yaw) * Mathf.Deg2Rad)) > 0.7f;
                var hw = (turned ? d : w) * 0.5f; var hd = (turned ? w : d) * 0.5f;
                _footprints.Add(Rect.MinMaxRect(e.x - hw, e.z - hd, e.x + hw, e.z + hd));
            }
        }

        // Deslocamento no chão (x, z) de quem anda sozinho: dx/dz da plataforma ou path da nuvem (no mundo, como a
        // plataforma usa).
        private static Vector2 Travel(Params args)
        {
            var d = new Vector3(args.GetFloat("dx", 0f), 0f, args.GetFloat("dz", 0f));
            var path = args.GetString("path", "");
            if (path.Length > 0)
            {
                var parts = path.Split(',');
                if (parts.Length >= 3
                    && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var px)
                    && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pz))
                    d = new Vector3(px, 0f, pz);
            }
            return new Vector2(d.x, d.z);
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
                for (var i = 0; i < _pieces.Count; i++) if (Distance(rect, _pieces[i]) < PieceM + _reach[i]) { Refused++; return false; }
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
