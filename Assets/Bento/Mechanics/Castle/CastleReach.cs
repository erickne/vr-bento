using System.Collections.Generic;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Confere se dá para ir de um ponto a outro só andando pelos pisos e passagens anotados pelas peças.
    /// Pisos não se ligam por encostar: toda ligação é uma passagem (porta, escada, ponte, elevador).
    /// </summary>
    public static class CastleReach
    {
        private const float PadSlackM = 0.35f;   // folga na planta para a ponta de passagem cair no piso
        private const float PadHeightM = 0.6f;   // diferença de altura que ainda conta como "no piso"
        private const float JoinM = 1.0f;        // pontas soltas mais perto que isto viram o mesmo lugar
        private const float SameHeightM = 0.05f; // pisos com esta diferença de altura contam como o mesmo nível

        /// <summary>Índice do piso que contém o ponto (o de altura mais próxima; empatando, o menor), ou -1.</summary>
        public static int PadAt(IList<CastlePad> pads, Vector3 p)
        {
            var best = -1;
            var bestDy = float.MaxValue;
            var bestArea = float.MaxValue;
            for (var i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                var dy = Mathf.Abs(p.y - pad.Top.y);
                if (dy > PadHeightM) continue;
                if (pad.Radius > 0f)
                {
                    var flat = new Vector2(p.x - pad.Top.x, p.z - pad.Top.z);
                    if (flat.magnitude > pad.Radius + PadSlackM) continue;
                }
                else if (Mathf.Abs(p.x - pad.Top.x) > pad.HalfW + PadSlackM || Mathf.Abs(p.z - pad.Top.z) > pad.HalfD + PadSlackM) continue;
                // Pisos na mesma altura que se cobrem (a torre dentro do pátio): vale o menor, o mais "de dentro".
                var area = pad.HalfW * pad.HalfD;
                var better = dy < bestDy - SameHeightM || (Mathf.Abs(dy - bestDy) <= SameHeightM && area < bestArea);
                if (best < 0 || better) { bestDy = dy; bestArea = area; best = i; }
            }
            return best;
        }

        /// <summary>O piso mais alto.</summary>
        public static int Highest(IList<CastlePad> pads)
        {
            var best = -1;
            for (var i = 0; i < pads.Count; i++) if (best < 0 || pads[i].Top.y > pads[best].Top.y) best = i;
            return best;
        }

        /// <summary>Dá para ir de from até to? Com openSignals falso, passagens que pedem sinal ficam fechadas.</summary>
        public static bool CanReach(IList<CastlePad> pads, IList<CastleLink> links, Vector3 from, Vector3 to, bool openSignals = true)
        {
            var nodes = new List<Vector3>();
            var edges = new List<List<int>>();
            for (var i = 0; i < pads.Count; i++) { nodes.Add(pads[i].Top); edges.Add(new List<int>()); }
            // Ponta solta: junta com a ponta solta mais perto (até JoinM). Sem "keep", uma passagem curta não vira laço:
            // as duas pontas de uma mesma passagem nunca caem no mesmo lugar.
            int Node(Vector3 p, int keep = -1)
            {
                var pad = PadAt(pads, p);
                if (pad >= 0) return pad;
                var best = -1;
                var bestD = JoinM * JoinM;
                for (var i = pads.Count; i < nodes.Count; i++)
                {
                    var d = (nodes[i] - p).sqrMagnitude;
                    if (i != keep && d < bestD) { bestD = d; best = i; }
                }
                if (best >= 0) return best;
                nodes.Add(p);
                edges.Add(new List<int>());
                return nodes.Count - 1;
            }
            foreach (var link in links)
            {
                if (!openSignals && !string.IsNullOrEmpty(link.Signal)) continue;
                var a = Node(link.From);
                var b = Node(link.To, a);
                edges[a].Add(b);
                if (link.Both) edges[b].Add(a);
            }
            var start = Node(from);
            var goal = Node(to);
            var seen = new bool[nodes.Count];
            var queue = new Queue<int>();
            queue.Enqueue(start);
            seen[start] = true;
            while (queue.Count > 0)
            {
                var n = queue.Dequeue();
                if (n == goal) return true;
                foreach (var m in edges[n]) if (!seen[m]) { seen[m] = true; queue.Enqueue(m); }
            }
            return false;
        }
    }
}
