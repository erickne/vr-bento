using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Miudezas leves dos seres vivos (cartão 101): bola de poucos triângulos para olho, brilho, nariz e conta.</summary>
    public static class SoftBits
    {
        /// <summary>Lados da bola miúda (brilho do olho, bochecha): 80 triângulos, contra 432 da bola lisa.</summary>
        public const int TinySides = 8;
        /// <summary>Lados da bola pequena (olho, pupila, nariz): 120 triângulos.</summary>
        public const int SmallSides = 12;
        private const int Rings = 6;

        private static readonly Vector2[][] Profiles = new Vector2[1][];

        /// <summary>Bola de diâmetro size (por eixo) com centro em localPosition, como Shapes.Ball, com sides lados.</summary>
        public static GameObject Ball(Transform parent, Vector3 localPosition, Vector3 size, Color color, int sides = SmallSides)
        {
            var go = Art.Soft(RoundMesh.Lathe(Profile(), sides), parent, localPosition, color);
            go.name = "Ball";
            go.transform.localScale = size;
            return go;
        }

        // Meia volta de raio 0,5 de baixo para cima; feita uma vez (a malha fica no cache do RoundMesh).
        private static Vector2[] Profile()
        {
            if (Profiles[0] != null) return Profiles[0];
            var points = new Vector2[Rings + 1];
            for (var k = 0; k <= Rings; k++)
            {
                var a = Mathf.PI * k / Rings;
                points[k] = new Vector2(Mathf.Sin(a) * 0.5f, -Mathf.Cos(a) * 0.5f);
            }
            points[0].x = 0f; points[Rings].x = 0f;
            return Profiles[0] = points;
        }
    }
}
