using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Espalha árvores, pedras, flores e nuvens num nível, de forma determinística pelo seed.</summary>
    public static class SceneryBuilder
    {
        private const int WallHeight = 9;             // degraus: parede de cenário, ninguém sobe

        private const float MaxOffset = 0.3f;        // fração do lado da célula
        private const float SizeVariation = 0.2f;    // ±20% no tamanho
        private const int CloudCount = 12;
        private const float CloudMinHeight = 25f;    // m
        private const float CloudMaxHeight = 40f;    // m
        private const float CloudSpread = 1.5f;      // vezes o tamanho do nível
        private const int SpawnClearCells = 1;       // células vizinhas do S que ficam vazias

        /// <summary>Seed estável a partir do id (string.GetHashCode muda entre execuções).</summary>
        public static int StableSeed(string id)
        {
            var sum = 17;
            if (id != null) foreach (var ch in id) sum = unchecked(sum * 31 + ch);
            return sum;
        }

        /// <summary>Cria o filho "Scenery" de root com os enfeites do tema e devolve o Transform dele.</summary>
        public static Transform Build(LevelDef def, Transform root, int seed)
        {
            var go = new GameObject("Scenery");
            go.transform.SetParent(root, false);
            var info = go.AddComponent<SceneryInfo>();
            var set = ScenerySet.For(def.theme);
            var rng = new System.Random(seed);

            var spawns = SpawnCells(def);
            var hasWalls = false;
            for (var r = 0; r < def.Rows && !hasWalls; r++) hasWalls = def.height[r].IndexOf('9') >= 0;
            var free = new List<Vector2Int>();
            var edge = new List<Vector2Int>();
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    if (def.HeightAt(r, c) < 0 || def.IsWater(r, c)) continue;
                    if (ThingAt(def, r, c) != '.' || NearSpawn(spawns, r, c)) continue;
                    var cell = new Vector2Int(r, c);
                    // Nível com paredes de cenário (altura 9): as árvores ficam em cima delas, fora do
                    // caminho e da câmera. Sem paredes, ficam na borda do mapa.
                    if (hasWalls)
                    {
                        if (def.HeightAt(r, c) == WallHeight) edge.Add(cell); else free.Add(cell);
                        continue;
                    }
                    free.Add(cell);
                    var border = Mathf.Min(Mathf.Min(r, c), Mathf.Min(def.Rows - 1 - r, def.Columns - 1 - c));
                    if (border <= 1) edge.Add(cell);
                }

            var total = def.Rows * def.Columns;
            var used = new HashSet<Vector2Int>();
            info.Trees = Scatter(def, go.transform, rng, edge, used, set.Trees, WantedCount(set.TreesPer100Cells, total), set.TreeSize, true);
            info.Rocks = Scatter(def, go.transform, rng, free, used, set.Rocks, WantedCount(set.RocksPer100Cells, total), set.RockSize, true);
            info.Small = Scatter(def, go.transform, rng, free, used, set.Small, WantedCount(set.SmallPer100Cells, total), set.SmallSize, false);
            if (set.Clouds) info.Clouds = MakeClouds(def, go.transform, rng);
            return go.transform;
        }

        private static int WantedCount(int per100, int cells) => Mathf.RoundToInt(per100 * cells / 100f);

        private static char ThingAt(LevelDef def, int r, int c) =>
            r < def.things.Length && c < def.things[r].Length ? def.things[r][c] : '.';

        private static List<Vector2Int> SpawnCells(LevelDef def)
        {
            var list = new List<Vector2Int>();
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                    if (def.things[r][c] == 'S') list.Add(new Vector2Int(r, c));
            return list;
        }

        private static bool NearSpawn(List<Vector2Int> spawns, int r, int c)
        {
            foreach (var s in spawns)
                if (Mathf.Abs(s.x - r) <= SpawnClearCells && Mathf.Abs(s.y - c) <= SpawnClearCells) return true;
            return false;
        }

        // Sorteia células de candidates ainda não usadas e põe um modelo em cada uma.
        private static int Scatter(LevelDef def, Transform parent, System.Random rng, List<Vector2Int> candidates,
            HashSet<Vector2Int> used, string[] names, int wanted, float size, bool solid)
        {
            if (names.Length == 0 || wanted <= 0) return 0;
            var pool = new List<Vector2Int>();
            foreach (var cell in candidates) if (!used.Contains(cell)) pool.Add(cell);
            Shuffle(pool, rng);

            var placed = 0;
            for (var i = 0; i < pool.Count && placed < wanted; i++)
            {
                var cell = pool[i];
                var dx = (float)(rng.NextDouble() * 2 - 1) * MaxOffset * def.cell;
                var dz = (float)(rng.NextDouble() * 2 - 1) * MaxOffset * def.cell;
                var yaw = (float)rng.NextDouble() * 360f;
                var scale = 1f + (float)(rng.NextDouble() * 2 - 1) * SizeVariation;
                var name = names[rng.Next(names.Length)];
                var at = def.CellCenter(cell.x, cell.y);
                at.y = TerrainMesher.TopY(def, cell.x, cell.y);
                at += new Vector3(dx, 0f, dz);
                used.Add(cell);
                if (Art.Model(name, parent, at, size * scale, yaw, null, solid) != null) placed++;
            }
            return placed;
        }

        private static void Shuffle(List<Vector2Int> list, System.Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                var tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        private static int MakeClouds(LevelDef def, Transform parent, System.Random rng)
        {
            var halfX = def.Columns * def.cell * CloudSpread * 0.5f;
            var halfZ = def.Rows * def.cell * CloudSpread * 0.5f;
            for (var i = 0; i < CloudCount; i++)
            {
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(parent, false);
                cloud.localPosition = new Vector3(
                    (float)(rng.NextDouble() * 2 - 1) * halfX,
                    CloudMinHeight + (float)rng.NextDouble() * (CloudMaxHeight - CloudMinHeight),
                    (float)(rng.NextDouble() * 2 - 1) * halfZ);
                var puffs = 3 + rng.Next(3);
                for (var p = 0; p < puffs; p++)
                {
                    var w = 5f + (float)rng.NextDouble() * 4f;
                    var puff = Art.Part(PrimitiveType.Sphere, cloud,
                        new Vector3(p * 3.5f - puffs * 1.75f, (float)rng.NextDouble() * 1.2f, (float)(rng.NextDouble() - 0.5) * 2f),
                        new Vector3(w, w * 0.4f, w * 0.8f), Color.white);
                    // Nuvem não faz sombra: a mancha escura cobria o chão onde a criança joga.
                    var puffRenderer = puff.GetComponent<Renderer>();
                    if (puffRenderer != null) puffRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            return CloudCount;
        }
    }
}
