using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Medidas comuns das construções grandes e contas pequenas (direção por guinada, rumos, sorteio fixo).</summary>
    public static class CastleKit
    {
        /// <summary>Altura de um andar, de piso a piso, em metros.</summary>
        public const float StoreyM = 3.5f;
        /// <summary>Espessura de laje de piso, em metros.</summary>
        public const float SlabM = 0.3f;
        /// <summary>Degrau de escada: subida (m). O corpo da criança sobe até 0,35 m sem pular.</summary>
        public const float StepRiseM = 0.25f;
        /// <summary>Altura das portas, em metros.</summary>
        public const float DoorHeightM = 2.6f;
        /// <summary>Altura da mureta (parapeito) que se vê, em metros.</summary>
        public const float ParapetM = 0.9f;
        /// <summary>Altura da parede invisível que segura a criança na beira (mais que o pulo de 2,2 m).</summary>
        public const float GuardM = 2.7f;
        /// <summary>Espessura do parapeito, em metros.</summary>
        public const float ParapetThickM = 0.4f;
        /// <summary>Inclinação das escadas retas (rampa por baixo dos degraus), em graus.</summary>
        public const float StairSlopeDeg = 32f;

        /// <summary>Direção no chão para uma guinada em graus (0 = norte/+z, 90 = leste/+x).</summary>
        public static Vector3 Dir(float yaw)
        {
            var r = yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
        }

        /// <summary>Guinada de um rumo ("n", "ne", "e", "se", "s", "sw", "w", "nw") ou número em graus; NaN se vazio ou inválido.</summary>
        public static float Compass(string text)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "n": return 0f;
                case "ne": return 45f;
                case "e": case "l": return 90f;
                case "se": return 135f;
                case "s": return 180f;
                case "sw": case "so": return 225f;
                case "w": case "o": return 270f;
                case "nw": case "no": return 315f;
                case "": case "none": return float.NaN;
            }
            return float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : float.NaN;
        }

        /// <summary>Lista "w2,s2,90:1" em pares (guinada, andar). Sem número, andar 1.</summary>
        public static List<(float yaw, int storey)> Exits(string text)
        {
            var list = new List<(float, int)>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (var raw in text.Split(','))
            {
                var token = raw.Trim().ToLowerInvariant();
                if (token.Length == 0) continue;
                string dir, floor;
                var colon = token.IndexOf(':');
                if (colon >= 0) { dir = token.Substring(0, colon); floor = token.Substring(colon + 1); }
                else
                {
                    var cut = token.Length;
                    while (cut > 0 && char.IsDigit(token[cut - 1])) cut--;
                    dir = token.Substring(0, cut); floor = token.Substring(cut);
                }
                var yaw = Compass(dir);
                if (float.IsNaN(yaw)) continue;
                list.Add((yaw, int.TryParse(floor, out var f) ? f : 1));
            }
            return list;
        }

        /// <summary>Menor distância entre duas guinadas, em graus (0 a 180).</summary>
        public static float YawGap(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));

        /// <summary>Sorteio que dá sempre o mesmo resultado para a mesma semente (pedras, rachaduras).</summary>
        public static float Hash(int seed, int i)
        {
            unchecked
            {
                var h = (uint)(seed * 73856093) ^ (uint)(i * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>Número com ponto decimal, para montar argumentos de peças filhas.</summary>
        public static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Um piso andável (o topo de uma laje), no espaço do mundo, para o teste de alcance.</summary>
    public struct CastlePad
    {
        public Vector3 Top;
        public float HalfW, HalfD;
        /// <summary>Raio, para piso redondo (torre); 0 = retangular.</summary>
        public float Radius;
        public string Name;
    }

    /// <summary>Uma passagem que leva de um ponto a outro (escada, elevador, ponte), no espaço do mundo.</summary>
    public struct CastleLink
    {
        public Vector3 From, To;
        public bool Both;
        public string Kind;
        /// <summary>Sinal que abre a passagem (vazio = sempre aberta).</summary>
        public string Signal;
    }

    /// <summary>
    /// O canteiro de obras de uma peça: monta visual (Art) e colisores (caixas juntadas em poucos objetos),
    /// anota pisos, passagens e o caminho de exemplo, e conta o que criou.
    /// </summary>
    public sealed class CastleBuild
    {
        public readonly Transform Root;
        public readonly GameContext Game;
        public CastleStyle Style;
        /// <summary>Peças visuais paradas (sem esmaecer).</summary>
        public readonly Transform Art;
        /// <summary>Coisas que se mexem (bandeiras, fogo, pás), fora do esmaecer.</summary>
        public readonly Transform Live;
        private readonly Transform _solids;
        private readonly Dictionary<int, GameObject> _byYaw = new Dictionary<int, GameObject>();
        public readonly List<Vector3> Route = new List<Vector3>();
        public readonly List<CastlePad> Pads = new List<CastlePad>();
        public readonly List<CastleLink> Links = new List<CastleLink>();
        /// <summary>Quantas paredes já saíram neste prédio (cada uma engrossa um pouco, para as dos cantos não ficarem coplanares).</summary>
        public int WallSeq;
        /// <summary>Postes de corrimão já desenhados (posição em 5 cm), para o poste de canto não sair duas vezes.</summary>
        public readonly HashSet<Vector3Int> Posts = new HashSet<Vector3Int>();
        public CastleSeeThrough Fader;
        public int Colliders;

        public CastleBuild(Transform root, GameContext game, CastleStyle style)
        {
            Root = root; Game = game; Style = style;
            Art = Child(root, "Art");
            Live = Child(root, "Live");
            _solids = Child(root, "Solid");
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>Grupo vazio com a base (pivô) em basePos, para esmaecer junto.</summary>
        public Transform Group(string name, Vector3 basePos)
        {
            var t = Child(Root, name);
            t.localPosition = basePos;
            return t;
        }

        /// <summary>Peça visual sem colisor. c é o centro no espaço da peça; parent é um grupo (ou Art).</summary>
        public GameObject Shape(PrimitiveType type, Vector3 c, Vector3 size, Color color, float yaw = 0f, Transform parent = null)
        {
            parent = parent != null ? parent : Art;
            var local = parent == Root ? c : parent.InverseTransformPoint(Root.TransformPoint(c));
            var part = Bento.Core.Art.Part(type, parent, local, size, color);
            if (yaw != 0f) part.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return part;
        }

        /// <summary>Caixa visual.</summary>
        public GameObject Cube(Vector3 c, Vector3 size, Color color, float yaw = 0f, Transform parent = null) =>
            Shape(PrimitiveType.Cube, c, size, color, yaw, parent);

        /// <summary>Colisor de caixa sem visual. Caixas com a mesma guinada moram no mesmo objeto.</summary>
        public void Solid(Vector3 c, Vector3 size, float yaw = 0f)
        {
            var key = Mathf.RoundToInt(Mathf.Repeat(yaw, 360f) * 10f);
            if (!_byYaw.TryGetValue(key, out var holder))
            {
                holder = new GameObject("Solid" + key);
                holder.transform.SetParent(_solids, false);
                holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                _byYaw[key] = holder;
            }
            var box = holder.AddComponent<BoxCollider>();
            box.center = Quaternion.Euler(0f, -yaw, 0f) * c;
            box.size = size;
            Colliders++;
        }

        /// <summary>
        /// Colisor convexo com a forma exata de uma peça visual (cone, cilindro), morando no Solid e não no grupo:
        /// o esmaecer encolhe o desenho, nunca o colisor.
        /// </summary>
        public void Hull(GameObject visual)
        {
            var filter = visual != null ? visual.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null) return;
            var go = new GameObject("Hull_" + visual.name);
            go.transform.SetParent(_solids, false);
            go.transform.SetPositionAndRotation(visual.transform.position, visual.transform.rotation);
            var lossy = visual.transform.lossyScale;
            var parent = _solids.lossyScale;
            go.transform.localScale = new Vector3(lossy.x / parent.x, lossy.y / parent.y, lossy.z / parent.z);
            var hull = go.AddComponent<MeshCollider>();
            hull.sharedMesh = filter.sharedMesh;
            hull.convex = true;
            Colliders++;
        }

        /// <summary>Caixa sólida do tamanho da malha de visual (vezes fill), com a mesma posição, giro e escala; para pedras.</summary>
        public void BoxLike(GameObject visual, float fill)
        {
            var filter = visual != null ? visual.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null) return;
            var go = new GameObject("Box_" + visual.name);
            go.transform.SetParent(_solids, false);
            go.transform.SetPositionAndRotation(visual.transform.position, visual.transform.rotation);
            var lossy = visual.transform.lossyScale;
            var parent = _solids.lossyScale;
            go.transform.localScale = new Vector3(lossy.x / parent.x, lossy.y / parent.y, lossy.z / parent.z);
            var box = go.AddComponent<BoxCollider>();
            var bounds = filter.sharedMesh.bounds;
            box.center = bounds.center;
            box.size = bounds.size * fill;
            Colliders++;
        }

        /// <summary>Disco sólido (centro c, raio r, espessura t): duas caixas giradas, um octógono que cobre o círculo todo.</summary>
        public void SolidDisc(Vector3 center, float r, float t)
        {
            var side = 2f * r;
            Solid(center, new Vector3(side, t, side));
            Solid(center, new Vector3(side, t, side), 45f);
        }

        /// <summary>Caixa visual com colisor igual.</summary>
        public GameObject Block(Vector3 c, Vector3 size, Color color, float yaw = 0f, Transform parent = null)
        {
            Solid(c, size, yaw);
            return Cube(c, size, color, yaw, parent);
        }

        /// <summary>Rampa: colisor inclinado de 'from' (embaixo) a 'to' (em cima), com largura w. Sem visual.</summary>
        public void Ramp(Vector3 from, Vector3 to, float w)
        {
            var go = new GameObject("Ramp");
            go.transform.SetParent(_solids, false);
            var along = to - from;
            var flat = new Vector3(along.x, 0f, along.z);
            go.transform.localRotation = Quaternion.LookRotation(along.normalized, Vector3.Cross(along, Vector3.Cross(Vector3.up, flat)).normalized);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(w, 0.3f, along.magnitude);
            go.transform.localPosition = (from + to) * 0.5f - go.transform.localRotation * new Vector3(0f, 0.15f, 0f);
            Colliders++;
        }

        /// <summary>Anota um piso andável (topo em top, no espaço da peça).</summary>
        public void Pad(Vector3 top, float w, float d, string name = "")
        {
            var world = Root.TransformPoint(top);
            var turned = Mathf.Abs(Mathf.Sin(Root.eulerAngles.y * Mathf.Deg2Rad)) > 0.7f;
            Pads.Add(new CastlePad { Top = world, HalfW = (turned ? d : w) * 0.5f, HalfD = (turned ? w : d) * 0.5f, Name = name });
        }

        /// <summary>
        /// Chão de fora em volta de uma planta retangular (centro c, meias medidas hx e hz, faixa de largura w), como quatro
        /// pisos ligados nos cantos. Só para prédios soltos: dentro de um castelo, o chão de fora é o do próprio castelo.
        /// </summary>
        public void Apron(Vector3 c, float hx, float hz, float w)
        {
            var ox = hx + w; var oz = hz + w;
            Pad(c + new Vector3(0f, 0.02f, -hz - w * 0.5f), 2f * ox, w, "apronS");
            Pad(c + new Vector3(0f, 0.02f, hz + w * 0.5f), 2f * ox, w, "apronN");
            Pad(c + new Vector3(hx + w * 0.5f, 0.02f, 0f), w, 2f * hz, "apronE");
            Pad(c + new Vector3(-hx - w * 0.5f, 0.02f, 0f), w, 2f * hz, "apronW");
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var corner = c + new Vector3(sx * (hx + w * 0.5f), 0f, sz * (hz + w * 0.5f));
                    Link(corner, corner - new Vector3(0f, 0f, sz * (w * 0.5f + 0.6f)), true, "apron");
                }
        }

        /// <summary>Anota um piso redondo de raio r (o de dentro de uma torre redonda).</summary>
        public void PadRound(Vector3 top, float r, string name = "") =>
            Pads.Add(new CastlePad { Top = Root.TransformPoint(top), HalfW = r, HalfD = r, Radius = r, Name = name });

        /// <summary>Anota uma passagem entre dois pontos da peça.</summary>
        public void Link(Vector3 from, Vector3 to, bool both, string kind, string signal = "") =>
            Links.Add(new CastleLink { From = Root.TransformPoint(from), To = Root.TransformPoint(to), Both = both, Kind = kind, Signal = signal ?? "" });

        /// <summary>Ponto do caminho de exemplo (espaço da peça).</summary>
        public void Walk(Vector3 p) => Route.Add(Root.TransformPoint(p));

        /// <summary>Esmaecedor da peça (criado na primeira vez).</summary>
        public CastleSeeThrough See()
        {
            if (Fader == null) Fader = CastleSeeThrough.Attach(Root.gameObject, Game);
            return Fader;
        }

        /// <summary>Tocha na parede: suporte, chama que tremula e luz quente para os lugares escuros.</summary>
        public void Torch(Vector3 at, float yaw)
        {
            var back = CastleKit.Dir(yaw);
            Cube(at - back * 0.1f + Vector3.up * -0.15f, new Vector3(0.12f, 0.45f, 0.12f), Style.Wood, yaw);
            var flame = new GameObject("Torch").transform;
            flame.SetParent(Live, false);
            flame.localPosition = at + Vector3.up * 0.2f;
            flame.gameObject.AddComponent<CastleFire>().Build(0.35f);
            flame.gameObject.AddComponent<GlowSource>().As(GlowSource.FireTint, 1f).Radius = 6f;
        }
    }
}
