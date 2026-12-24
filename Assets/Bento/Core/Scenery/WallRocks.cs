using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Pedras facetadas na face das paredes de cenário (altura 9): a parede lisa vira um paredão de rocha.
    /// Uma malha só, sem colisor (a parede já segura); saem no máximo Protrude metros da face.
    /// </summary>
    public static class WallRocks
    {
        private const int WallHeight = 9;          // degraus: a mesma parede de cenário do SceneryBuilder
        private const float Protrude = 0.3f;       // m que a pedra passa da face, sobre a célula da frente
        private const float MinSize = 0.55f;       // fração da célula (largura da pedra)
        private const float MaxSize = 1.05f;
        private const float ColorJitter = 0.09f;   // variação de brilho de cada pedra
        private const float YawJitter = 8f;        // graus: virada pequena, a pedra não avança sobre o caminho
        private const int MaxRocks = 900;          // teto de pedras: a malha fica leve no iPad

        /// <summary>Cria as pedras sob parent com a cor color e devolve quantas pôs.</summary>
        public static int Build(LevelDef def, Transform parent, Color color, System.Random rng)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var normals = new List<Vector3>();
            var count = 0;
            var steps = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            // Primeiro as faces todas, para repartir o teto de pedras igual pela fase inteira.
            var faces = new List<(int r, int c, Vector2Int s, float floor)>();
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    if (def.HeightAt(r, c) != WallHeight) continue;
                    foreach (var s in steps)
                    {
                        var h = def.HeightAt(r + s.x, c + s.y);
                        if (h < 0 || h >= WallHeight) continue;
                        faces.Add((r, c, s, def.IsWater(r + s.x, c + s.y) ? 0f : h * def.step));
                    }
                }
            if (faces.Count == 0) return 0;
            var budget = Mathf.Max(1, MaxRocks / faces.Count);
            var top = WallHeight * def.step;
            foreach (var (r, c, s, floor) in faces)
            {
                // Para fora da parede, rumo à célula da frente (linha cresce para -z).
                var outward = new Vector3(s.y, 0f, -s.x);
                var along = new Vector3(outward.z, 0f, -outward.x);
                var baseYaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
                var center = def.CellCenter(r, c);
                var face = center + outward * (def.cell * 0.5f);
                var height = top - floor;
                // Fileiras de blocos pela altura, duas colunas por célula quando o teto deixa (senão uma, mais larga).
                var columns = budget >= 4 ? 2 : 1;
                var rows = Mathf.Clamp(Mathf.RoundToInt(height / (def.cell * 0.9f)), 1, Mathf.Max(1, budget / columns));
                var widen = columns == 1 ? 1.5f : 1f;
                for (var k = 0; k < rows; k++)
                    for (var j = 0; j < columns; j++)
                    {
                        float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
                        var w = def.cell * R(MinSize, MaxSize) * widen;
                        var tall = height / rows * R(0.9f, 1.4f);
                        var deep = def.cell * R(0.45f, 0.7f);
                        var slot = columns == 1 ? 0f : (j - 0.5f) * 0.55f;
                        var at = face + along * (def.cell * slot + R(-0.15f, 0.15f))
                                 + Vector3.up * (floor + (k + 0.5f) * height / rows - center.y)
                                 + outward * (Protrude - deep * 0.5f);
                        var shade = 1f + R(-ColorJitter, ColorJitter);
                        Add(vertices, normals, colors, Art.RockMesh(rng.Next(Art.RockShapes), true), at,
                            new Vector3(w, tall, deep), baseYaw + R(-YawJitter, YawJitter), color * shade);
                        count++;
                    }
            }
            if (count == 0) return 0;
            var mesh = new Mesh { name = "WallRocks", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            var tris = new int[vertices.Count];
            for (var i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("WallRocks", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            // A cor vem dos vértices. No estilo (cartão 70): pedra fosca, sem contorno.
            renderer.sharedMaterial = ToyLook.Off ? Art.Paint(Color.white) : ToyLook.Paint(Color.white, ToyLook.Finish.Matte, ToyLook.Kind.Stone, false);
            renderer.shadowCastingMode = ShadowCastingMode.Off; // a parede já faz sombra
            return count;
        }

        private static void Add(List<Vector3> vertices, List<Vector3> normals, List<Color32> colors, Mesh rock,
            Vector3 at, Vector3 size, float yaw, Color color)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var v = rock.vertices;
            var n = rock.normals;
            var k = rock.colors32;
            for (var i = 0; i < v.Length; i++)
            {
                vertices.Add(at + turn * Vector3.Scale(v[i], size));
                normals.Add(turn * new Vector3(n[i].x / size.x, n[i].y / size.y, n[i].z / size.z).normalized);
                var f = k[i].r / 255f;
                colors.Add(new Color(Mathf.Clamp01(color.r * f), Mathf.Clamp01(color.g * f), Mathf.Clamp01(color.b * f), 1f));
            }
        }
    }
}
