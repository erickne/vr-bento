using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Trajeto livre para peça que anda sozinha (cartão 91): mede o chão, o cenário e as peças paradas ao longo do caminho
    /// e devolve um trajeto que não entra em nada, cortando um pedacinho das pontas ou subindo o caminho inteiro um pouco.
    /// Peça que se mexe não pode afundar no chão nem atravessar outra coisa no meio da viagem.
    /// </summary>
    public static class PathClearance
    {
        /// <summary>m que a peça pode entrar em algo sem contar (encostar).</summary>
        public const float SkinM = 0.04f;
        /// <summary>m entre duas medidas ao longo do caminho.</summary>
        public const float SampleM = 0.25f;
        /// <summary>m de cada passo de subida tentado.</summary>
        public const float LiftStepM = 0.05f;
        /// <summary>m que cada ponta pode encurtar além do meio comprimento da peça (parar rente a uma beira em vez de entrar nela).</summary>
        public const float TrimM = 2f;
        /// <summary>m mínimos de viagem que sobram depois de encurtar.</summary>
        public const float MinTravelM = 1f;

        /// <summary>Uma caixa do volume da peça, no espaço local da raiz dela.</summary>
        public struct Box { public Vector3 Center; public Vector3 Half; public Quaternion Rotation; }

        private static readonly Collider[] Hits = new Collider[64];

        /// <summary>Caixas de tudo o que a peça desenha e de todo colisor sólido dela, no espaço local de root.</summary>
        public static List<Box> BoxesOf(Transform root)
        {
            var list = new List<Box>();
            var toLocal = root.worldToLocalMatrix;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                var r = f.GetComponent<Renderer>();
                if (r == null || !r.enabled) continue;
                list.Add(ToBox(toLocal * f.transform.localToWorldMatrix, f.sharedMesh.bounds));
            }
            foreach (var c in root.GetComponentsInChildren<BoxCollider>())
                if (!c.isTrigger) list.Add(ToBox(toLocal * c.transform.localToWorldMatrix, new Bounds(c.center, c.size)));
            return list;
        }

        private static Box ToBox(Matrix4x4 m, Bounds b)
        {
            var scale = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
            return new Box
            {
                Center = m.MultiplyPoint3x4(b.center),
                Half = Vector3.Scale(b.extents, scale),
                Rotation = m.rotation,
            };
        }

        /// <summary>
        /// Acha o trajeto livre entre from e to (posições da raiz no mundo) para as caixas dadas: primeiro sem subir,
        /// encurtando no máximo TrimM em cada ponta; se não basta, sobe de LiftStepM em LiftStepM até maxLift.
        /// Devolve falso (e não mexe em nada) se nenhum jeito deixa o caminho livre.
        /// </summary>
        public static bool Clear(Transform self, List<Box> boxes, Quaternion rotation, ref Vector3 from, ref Vector3 to, float maxLift)
        {
            var travel = (to - from).magnitude;
            var n = Mathf.Max(2, Mathf.CeilToInt(travel / SampleM) + 1);
            var blocked = new bool[n];
            // Ponta posta em cima da margem: pode recuar até a peça inteira sair dela (meio comprimento) e mais TrimM.
            var trim = TrimM + Reach(boxes, rotation, travel > 0.01f ? (to - from) / travel : Vector3.zero);
            for (var lift = 0f; lift <= maxLift + 0.001f; lift += LiftStepM)
            {
                var up = Vector3.up * lift;
                for (var i = 0; i < n; i++)
                    blocked[i] = Blocked(self, boxes, rotation, Vector3.Lerp(from, to, i / (n - 1f)) + up);
                var first = System.Array.IndexOf(blocked, false);
                if (first < 0) continue;
                var last = System.Array.LastIndexOf(blocked, false);
                var ok = true;
                for (var i = first; i <= last && ok; i++) ok = !blocked[i];
                if (!ok) continue;
                var a = first / (n - 1f);
                var b = last / (n - 1f);
                if (a * travel > trim || (1f - b) * travel > trim) continue;
                if (travel > 0.01f && (b - a) * travel < Mathf.Min(MinTravelM, travel)) continue;
                var f = Vector3.Lerp(from, to, a) + up;
                var t = Vector3.Lerp(from, to, b) + up;
                from = f; to = t;
                return true;
            }
            return false;
        }

        // Meio comprimento da peça na direção dir (o quanto ela passa do centro para a frente).
        private static float Reach(List<Box> boxes, Quaternion rotation, Vector3 dir)
        {
            var reach = 0f;
            foreach (var b in boxes)
            {
                var turn = rotation * b.Rotation;
                var c = Vector3.Dot(rotation * b.Center, dir);
                var h = Mathf.Abs(Vector3.Dot(turn * Vector3.right, dir)) * b.Half.x + Mathf.Abs(Vector3.Dot(turn * Vector3.up, dir)) * b.Half.y
                    + Mathf.Abs(Vector3.Dot(turn * Vector3.forward, dir)) * b.Half.z;
                reach = Mathf.Max(reach, Mathf.Abs(c) + h);
            }
            return reach;
        }

        /// <summary>Verdadeiro se alguma caixa da peça, com a raiz em position, entra mais que SkinM em algo sólido parado.</summary>
        public static bool Blocked(Transform self, List<Box> boxes, Quaternion rotation, Vector3 position) =>
            Blocker(self, boxes, rotation, position) != null;

        /// <summary>O que trava a peça com a raiz em position (o colisor), ou nulo se está livre.</summary>
        public static Collider Blocker(Transform self, List<Box> boxes, Quaternion rotation, Vector3 position)
        {
            foreach (var box in boxes)
            {
                var center = position + rotation * box.Center;
                var half = box.Half - Vector3.one * SkinM;
                if (half.x <= 0f || half.y <= 0f || half.z <= 0f) continue;
                var turn = rotation * box.Rotation;
                var n = Physics.OverlapBoxNonAlloc(center, half, Hits, turn, ~0, QueryTriggerInteraction.Ignore);
                for (var i = 0; i < n; i++)
                    if (Solid(self, Hits[i])) return Hits[i];
                // Malha do chão é oca: a caixa inteira enterrada numa coluna não cruza face nenhuma. Olha os cantos de baixo.
                for (var k = 0; k < Corners.Length; k++)
                {
                    var by = Inside(self, center + turn * Vector3.Scale(Corners[k], half));
                    if (by != null) return by;
                }
            }
            return null;
        }

        private static readonly Vector3[] Corners =
        {
            new Vector3(0f, -1f, 0f), new Vector3(1f, -1f, 1f), new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, -1f), new Vector3(-1f, -1f, -1f),
        };

        /// <summary>m acima do ponto em que se procura a face de cima de um chão oco.</summary>
        private const float InsideReachM = 40f;

        /// <summary>Nome da malha de cima do chão que o LevelBuilder cria (a única oca que a peça pode ter atravessado inteira).</summary>
        public const string GroundTops = "Tops";

        // Ponto dentro de uma coluna do chão: subindo dele, a primeira face achada é o tampo da coluna (visto por dentro).
        // Só vale para o chão: copa de árvore ou arco aberto embaixo também mostrariam a face de cima por dentro.
        private static Collider Inside(Transform self, Vector3 point)
        {
            var backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            var n = Physics.RaycastNonAlloc(point, Vector3.up, Rays, InsideReachM, ~0, QueryTriggerInteraction.Ignore);
            Physics.queriesHitBackfaces = backfaces;
            var best = float.MaxValue;
            Collider up = null;
            for (var i = 0; i < n; i++)
            {
                var hit = Rays[i];
                if (!(hit.collider is MeshCollider) || !Solid(self, hit.collider) || hit.distance >= best) continue;
                best = hit.distance;
                up = hit.normal.y > 0.5f && hit.collider.name == GroundTops ? hit.collider : null;
            }
            return up;
        }

        /// <summary>m entre os anéis de procura de lugar livre ao lado.</summary>
        private const float SideStepM = 0.25f;

        /// <summary>
        /// Peça parada que nasceu dentro de algo (cartão 91): acha o lugar livre mais perto de at, primeiro em pé num
        /// piso entre up metros acima e 1 m abaixo, depois andando até side metros para o lado. Falso (e at intacto) se
        /// já está livre ou se não acha lugar.
        /// </summary>
        public static bool Settle(Transform self, List<Box> boxes, Quaternion rotation, ref Vector3 at, float up, float side)
        {
            if (!Blocked(self, boxes, rotation, at)) return false;
            var floors = new List<float> { at.y };
            var n = Physics.RaycastNonAlloc(at + Vector3.up * up, Vector3.down, Rays, up + 1f, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
                if (Rays[i].normal.y > 0.5f && Solid(self, Rays[i].collider)) floors.Add(Rays[i].point.y);
            var y0 = at.y;
            floors.Sort((a, b) => Mathf.Abs(a - y0).CompareTo(Mathf.Abs(b - y0)));
            for (var r = 0f; r <= side + 0.001f; r += SideStepM)
                foreach (var y in floors)
                    for (var k = 0; k < (r <= 0f ? 1 : 8); k++)
                    {
                        var dir = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r;
                        var p = new Vector3(at.x, y, at.z) + dir;
                        if (Blocked(self, boxes, rotation, p)) continue;
                        at = p;
                        return true;
                    }
            return false;
        }

        private static readonly RaycastHit[] Rays = new RaycastHit[32];

        /// <summary>
        /// Altura (y no mundo) do primeiro chão sólido parado embaixo de world, procurando de above metros acima até
        /// below metros abaixo. Falso se não há chão nesse trecho (vão).
        /// </summary>
        public static bool GroundBelow(Transform self, Vector3 world, float above, float below, out float y)
        {
            y = 0f;
            var n = Physics.RaycastNonAlloc(world + Vector3.up * above, Vector3.down, Rays, above + below, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            for (var i = 0; i < n; i++)
                if (Solid(self, Rays[i].collider) && Rays[i].distance < best) { best = Rays[i].distance; y = Rays[i].point.y; }
            return best < float.MaxValue;
        }

        // Conta o que fica parado: chão, cenário, borda e peças sem corpo de física (as com corpo também andam).
        private static bool Solid(Transform self, Collider c)
        {
            if (c == null || c.isTrigger || c is CharacterController) return false;
            if (c.transform.IsChildOf(self)) return false;
            return c.attachedRigidbody == null;
        }
    }
}
