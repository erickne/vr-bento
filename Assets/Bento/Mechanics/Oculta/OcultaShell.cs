using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A casca das salas amarelas: junta as células de parede em caixas compridas (uma malha por cor), põe rodapé e
    /// um teto por cima de tudo. Monta sozinha no primeiro quadro, depois que todas as células se inscreveram.
    /// </summary>
    public sealed class OcultaShell : MonoBehaviour
    {
        private const float SkirtingHighM = 0.22f;   // m de altura do rodapé
        private const float SkirtingOutM = 0.04f;    // m que o rodapé sai da parede
        private const float SunkM = 0.1f;            // m da parede enterrados no chão (a quina não deixa fresta)
        private const float CeilingThickM = 0.3f;
        private const float CeilingEdgeM = 1f;       // m de teto além da última parede

        private readonly HashSet<Vector2Int> _cells = new HashSet<Vector2Int>();
        private Vector3 _origin;
        private bool _hasOrigin;
        private Vector3 _min, _max;
        private bool _built;

        /// <summary>Caixas de parede montadas (para testes).</summary>
        public int Boxes { get; private set; }
        /// <summary>Células de parede inscritas.</summary>
        public int Cells => _cells.Count;

        /// <summary>A casca do nível de root (cria na primeira vez).</summary>
        public static OcultaShell For(Transform root)
        {
            var shell = root.GetComponentInChildren<OcultaShell>();
            if (shell != null) return shell;
            var go = new GameObject("OcultaShell");
            go.transform.SetParent(root, false);
            return go.AddComponent<OcultaShell>();
        }

        /// <summary>Inscreve a célula de parede com centro em world.</summary>
        public void Add(Vector3 world)
        {
            Cover(world);
            var local = transform.InverseTransformPoint(world) - _origin;
            _cells.Add(new Vector2Int(Mathf.RoundToInt(local.x / OcultaKit.CellM), Mathf.RoundToInt(local.z / OcultaKit.CellM)));
        }

        /// <summary>O teto também cobre este ponto (pilares, luzes).</summary>
        public void Cover(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            if (!_hasOrigin) { _origin = local; _min = _max = local; _hasOrigin = true; return; }
            _min = Vector3.Min(_min, local);
            _max = Vector3.Max(_max, local);
        }

        private void Start() => Build();

        /// <summary>Monta paredes e teto agora (uma vez só).</summary>
        public void Build()
        {
            if (_built || !_hasOrigin) return;
            _built = true;
            var walls = new GameObject("Walls").transform;
            walls.SetParent(transform, false);
            foreach (var rect in Rects())
            {
                var size = new Vector3(rect.width * OcultaKit.CellM, OcultaKit.CeilingM + SunkM * 2f, rect.height * OcultaKit.CellM);
                var center = _origin + new Vector3((rect.x + (rect.width - 1) * 0.5f) * OcultaKit.CellM, OcultaKit.CeilingM * 0.5f,
                    (rect.y + (rect.height - 1) * 0.5f) * OcultaKit.CellM);
                OcultaKit.Box(walls, center, size, OcultaKit.Wall, true);
                OcultaKit.Box(walls, new Vector3(center.x, SkirtingHighM * 0.5f, center.z),
                    new Vector3(size.x + SkirtingOutM * 2f, SkirtingHighM, size.z + SkirtingOutM * 2f), OcultaKit.Skirting, false, false, 0.03f);
                Boxes++;
            }
            Art.Merge(walls);

            var span = _max - _min;
            var roof = OcultaKit.Box(transform, new Vector3((_min.x + _max.x) * 0.5f, OcultaKit.CeilingM + CeilingThickM * 0.5f, (_min.z + _max.z) * 0.5f),
                new Vector3(span.x + OcultaKit.CellM + CeilingEdgeM, CeilingThickM, span.z + OcultaKit.CellM + CeilingEdgeM), OcultaKit.Ceiling, true, false, 0.02f);
            roof.name = "Ceiling";
            roof.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Retângulos que cobrem as células: fileiras ao longo de x, depois fileiras iguais empilhadas em z.
        private List<RectInt> Rects()
        {
            var runs = new List<RectInt>();
            var left = new HashSet<Vector2Int>(_cells);
            var order = new List<Vector2Int>(_cells);
            order.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            foreach (var cell in order)
            {
                if (!left.Contains(cell)) continue;
                var w = 1;
                while (left.Contains(new Vector2Int(cell.x + w, cell.y))) w++;
                var h = 1;
                while (RowFree(left, cell.x, cell.y + h, w)) h++;
                for (var z = 0; z < h; z++)
                    for (var x = 0; x < w; x++) left.Remove(new Vector2Int(cell.x + x, cell.y + z));
                runs.Add(new RectInt(cell.x, cell.y, w, h));
            }
            return runs;
        }

        // A fileira de baixo tem as mesmas w células e nenhuma vizinha dos lados (senão a caixa cortaria outra fileira).
        private static bool RowFree(HashSet<Vector2Int> left, int x, int z, int w)
        {
            for (var i = 0; i < w; i++) if (!left.Contains(new Vector2Int(x + i, z))) return false;
            return !left.Contains(new Vector2Int(x - 1, z)) && !left.Contains(new Vector2Int(x + w, z));
        }
    }
}
