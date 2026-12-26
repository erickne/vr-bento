using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Desenhos repetidos dos desafios: tábua, corda, poste, disco, pedra flutuante, cor por bloco e o brilho de aviso.</summary>
    internal static class ChallengeArt
    {
        public static readonly Color Wood = new Color(0.62f, 0.42f, 0.24f);
        public static readonly Color WoodLight = new Color(0.76f, 0.56f, 0.34f);
        public static readonly Color WoodDark = new Color(0.4f, 0.26f, 0.15f);
        public static readonly Color Rope = new Color(0.86f, 0.74f, 0.5f);
        public static readonly Color Iron = new Color(0.4f, 0.42f, 0.48f);
        public static readonly Color Stone = new Color(0.64f, 0.62f, 0.6f);
        public static readonly Color StoneDark = new Color(0.45f, 0.43f, 0.43f);
        public static readonly Color Grass = new Color(0.42f, 0.72f, 0.3f);
        public static readonly Color Warn = new Color(1f, 0.82f, 0.2f);
        public static readonly Color Danger = new Color(0.95f, 0.3f, 0.22f);
        public static readonly Color Safe = new Color(0.4f, 0.85f, 0.4f);
        public static readonly Color ShadowColor = new Color(0.12f, 0.12f, 0.16f);
        public static readonly Color LavaBright = new Color(1f, 0.62f, 0.14f);
        public static readonly Color LavaDeep = new Color(0.85f, 0.2f, 0.05f);
        public static readonly Color LavaCrust = new Color(0.22f, 0.1f, 0.08f);
        public static readonly Color Ember = new Color(1f, 0.7f, 0.25f, 0.9f);

        private const float SoftBevelM = 0.05f;      // m: raio máximo da quina da tábua macia
        private const float SoftThickM = 0.14f;      // m: tábua mais grossa que isto ganha quina redonda de verdade

        private static MaterialPropertyBlock _block;

        /// <summary>Tábua com veios: uma caixa de madeira e duas listras mais escuras por cima.</summary>
        public static GameObject Plank(Transform parent, Vector3 top, Vector3 size, Color color)
        {
            var root = new GameObject("Plank");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = top;
            // Macia: mesma caixa com as quinas redondas (as finas ganham só um chanfro, para não custar mais).
            if (Vida.On) Art.Soft(RoundMesh.SoftBox(size, Mathf.Min(SoftBevelM, size.y * 0.4f), size.y >= SoftThickM ? 2 : 1), root.transform, new Vector3(0f, -size.y * 0.5f, 0f), color);
            else Art.Part(PrimitiveType.Cube, root.transform, new Vector3(0f, -size.y * 0.5f, 0f), size, color);
            var dark = Color.Lerp(color, WoodDark, 0.6f);
            for (var k = -1; k <= 1; k += 2)
                Art.Part(PrimitiveType.Cube, root.transform, new Vector3(k * size.x * 0.22f, 0.004f, 0f), new Vector3(0.04f, 0.01f, size.z * 0.8f), dark);
            return root;
        }

        /// <summary>Corda (ou corrente, ou barra) reta entre dois pontos locais.</summary>
        public static GameObject Line(Transform parent, Vector3 a, Vector3 b, float thickness, Color color)
        {
            var mid = (a + b) * 0.5f;
            var length = Mathf.Max(0.01f, (b - a).magnitude);
            var line = Art.Part(PrimitiveType.Cylinder, parent, mid, new Vector3(thickness, length * 0.5f, thickness), color);
            line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            return line;
        }

        /// <summary>Estica uma linha já criada entre dois pontos locais (cordas que balançam).</summary>
        public static void Stretch(Transform line, Vector3 a, Vector3 b, float thickness)
        {
            var length = Mathf.Max(0.01f, (b - a).magnitude);
            line.localPosition = (a + b) * 0.5f;
            line.localScale = new Vector3(thickness, length * 0.5f, thickness);
            line.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
        }

        /// <summary>Poste de madeira com bolinha no topo.</summary>
        public static void Post(Transform parent, Vector3 foot, float height, Color color)
        {
            if (Vida.On)
            {
                // Poste de torno com a bola no topo numa peça só.
                Art.Soft(PecaMesh.Rod(0.11f, height + 0.15f, 8, 0.15f), parent, foot, color);
                return;
            }
            Art.Part(PrimitiveType.Cylinder, parent, foot + Vector3.up * height * 0.5f, new Vector3(0.22f, height * 0.5f, 0.22f), color);
            Art.Part(PrimitiveType.Sphere, parent, foot + Vector3.up * height, Vector3.one * 0.3f, Color.Lerp(color, Color.white, 0.25f));
        }

        /// <summary>Disco achatado (sombra, marca no chão, tampo redondo).</summary>
        public static GameObject Disc(Transform parent, Vector3 at, float radius, Color color)
        {
            var disc = Art.Part(PrimitiveType.Cylinder, parent, at, new Vector3(radius * 2f, 0.01f, radius * 2f), color);
            BiomeArt.NoShadow(disc);
            return disc;
        }

        /// <summary>Pedra flutuante: topo de grama, corpo de pedra afinando para baixo, com o topo em (0,0,0) do pai.</summary>
        public static void FloatingRock(Transform parent, float radius, Color top)
        {
            if (Vida.On)
            {
                // Tampo de grama de beira redonda e a pedra afinando numa peça de torno só.
                Art.Soft(RoundMesh.Lathe(new[]
                {
                    new Vector2(0f, -0.16f), new Vector2(radius * 0.92f, -0.16f), new Vector2(radius, -0.1f),
                    new Vector2(radius, -0.035f), new Vector2(radius - 0.035f, 0f), new Vector2(0f, 0f),
                }), parent, Vector3.zero, top);
                Art.Soft(RoundMesh.Lathe(new[]
                {
                    new Vector2(0f, -0.5f - radius * 1.3f), new Vector2(radius * 0.3f, -0.5f - radius * 0.95f), new Vector2(radius * 0.72f, -0.62f),
                    new Vector2(radius * 0.93f, -0.4f), new Vector2(radius * 0.9f, -0.15f), new Vector2(0f, -0.15f),
                }), parent, Vector3.zero, Stone);
                return;
            }
            Art.Part(PrimitiveType.Cylinder, parent, new Vector3(0f, -0.08f, 0f), new Vector3(radius * 2f, 0.08f, radius * 2f), top);
            Art.Part(PrimitiveType.Cylinder, parent, new Vector3(0f, -0.35f, 0f), new Vector3(radius * 1.9f, 0.2f, radius * 1.9f), Stone);
            var tip = Art.Cone(parent, new Vector3(0f, -0.5f, 0f), new Vector3(radius * 1.7f, radius * 1.3f, radius * 1.7f), StoneDark);
            tip.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        }

        /// <summary>Pinta todos os desenhos do objeto com a cor, sem criar material novo (bloco de propriedades).</summary>
        public static void Tint(Renderer[] renderers, Color color)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor("_Color", color);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>Tira a cor por bloco (volta à cor do material).</summary>
        public static void Untint(Renderer[] renderers)
        {
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(null);
        }

        /// <summary>Piscar de aviso: verdadeiro e falso em ritmo que acelera conforme t vai de 0 a 1.</summary>
        public static bool Blink(float t) => Mathf.Sin(t * t * 40f + t * 12f) > 0f;

        /// <summary>Superfície de lava que ondula e brilha (mesmo material das poças de lava).</summary>
        public static GameObject LavaSheet(Transform parent, Vector3 at, Vector2 size)
        {
            var cells = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(size.x), 1, 12), Mathf.Clamp(Mathf.RoundToInt(size.y), 1, 12));
            var sheet = BiomeArt.Sheet("challenge_lava", cells.x, cells.y, parent, at, size,
                BiomeArt.Liquid("lava", LavaBright, LavaDeep, LavaCrust, 1f, 0.35f, 0.15f, 0.03f));
            BiomeArt.NoShadow(sheet);
            return sheet;
        }

        /// <summary>
        /// Vão escuro de size (x, z) com o centro do topo em at: paredes de pedra que escurecem para baixo, fundo
        /// azul-escuro e névoa. Só desenho, sem colisor: diz "aqui é fundo" sem precisar de texto.
        /// </summary>
        public static void Abyss(Transform parent, Vector3 at, Vector2 size)
        {
            const float depth = 6f;
            var bands = new[] { StoneDark, Color.Lerp(StoneDark, Deep, 0.5f), Deep };
            for (var b = 0; b < bands.Length; b++)
            {
                var y = at.y - 0.05f - (b + 0.5f) * depth / bands.Length;   // cartão 114: o topo desce 5 cm, não fica rente ao chão
                var h = depth / bands.Length;
                for (var s = -1; s <= 1; s += 2)
                {
                    Art.Part(PrimitiveType.Cube, parent, new Vector3(at.x + s * (size.x * 0.5f + 0.15f), y, at.z), new Vector3(0.36f, h, size.y + 0.6f), bands[b]);   // 3 cm a mais por lado: a face de dentro não cai no plano do barranco
                    Art.Part(PrimitiveType.Cube, parent, new Vector3(at.x, y, at.z + s * (size.y * 0.5f + 0.15f)), new Vector3(size.x + 0.6f, h, 0.36f), bands[b]);
                }
            }
            BiomeArt.NoShadow(Art.Part(PrimitiveType.Cube, parent, at + Vector3.down * depth, new Vector3(size.x, 0.1f, size.y), Deep));
            var mist = BiomeArt.Particles(parent, at + Vector3.down * (depth - 0.5f), new Color(0.7f, 0.75f, 0.95f, 0.35f), 1.2f, 3f, 3f, new Vector3(0.2f, 0.3f, 0.2f), 1f, 0f, 20);
            var shape = mist.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size.x * 0.8f, 0.1f, size.y * 0.8f);
        }

        public static readonly Color Deep = new Color(0.08f, 0.09f, 0.18f);

        /// <summary>Brasas subindo de uma caixa (a lava "parece quente" de longe).</summary>
        public static ParticleSystem Embers(Transform parent, Vector3 at, Vector2 size, float rate)
        {
            var ps = BiomeArt.Particles(parent, at, Ember, 0.1f, 1.6f, rate, new Vector3(0.2f, 1.3f, 0.2f), 1f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(size.x * 0.9f, 0.01f, size.y * 0.9f);
            return ps;
        }
    }
}
