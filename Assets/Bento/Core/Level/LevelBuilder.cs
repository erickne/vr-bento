using UnityEngine;

namespace Bento.Core
{
    /// <summary>Monta o chão e as entidades de um LevelDef.</summary>
    public static class LevelBuilder
    {
        /// <summary>Cria o nível sob parent e o liga ao jogo (LevelRoot, neblina, câmera, criança).</summary>
        public static LevelInstance Build(GameContext game, LevelDef def, Transform parent)
        {
            var level = new LevelInstance { Def = def };
            var root = new GameObject("Level:" + def.id).transform;
            root.SetParent(parent, false);
            level.Root = root;
            game.LevelRoot = root;
            game.Items.AllowForLevel(def.items);

            var theme = LevelTheme.For(def.theme);
            var meshes = TerrainMesher.Build(def);
            var ground = Art.Ground(def.theme);
            AddSurface(root, PathClearance.GroundTops, meshes[0], ground, true); // cor vem dos vértices
            AddSurface(root, "Sides", meshes[1], ground, true);
            AddWater(game, def, theme, root, meshes[2]);
            AbyssBuilder.Build(def, theme, def.theme, root);
            SceneryBuilder.Build(def, root, SceneryBuilder.StableSeed(def.id));
            Border.Build(def, def.theme, root);

            Shader.SetGlobalColor("_VrFogColor", theme.Fog);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(theme.FogStart, theme.FogEnd, 0, 0));
            LookSetup.Apply(game, theme, root);
            var cam = game.Camera?.Camera;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = theme.Sky;
            }

            MeasureGround(def, level);
            SpawnThings(game, def, level);
            SpawnEntities(game, def, level);
            FlushLift.Apply(def, level);

            var guard = root.gameObject.AddComponent<FallGuard>();
            guard.Init(game, MinTop(def));
            // Cartão 95: cair na água manda de volta ao ponto seguro.
            if (WaterGuard.Deadly(def)) root.gameObject.AddComponent<WaterGuard>().Init(game, def, level.SpawnPoint);

            if (game.Player != null)
            {
                level.SpawnYaw = def.spawnYaw;
                game.Player.Teleport(level.SpawnPoint, level.SpawnYaw);
                game.Player.RespawnPoint = level.SpawnPoint;
            }
            // Gráfico novo (cartão 90): no nível Off não liga nada e o visual é o de antes.
            Grafico.Apply(game, theme, root, level.Bounds);
            // Terreno novo (cartão 96): só troca malhas de desenho; os colisores acima ficam como estão.
            Terreno.Apply(game, def, root);
            // Objetos com volume (cartão 98): só troca malhas e materiais de desenho do cenário.
            Objetos.Apply(game, def, root);
            return level;
        }

        /// <summary>Destrói o nível e esquece a raiz.</summary>
        public static void Unload(GameContext game, LevelInstance level)
        {
            if (level?.Root != null) Object.Destroy(level.Root.gameObject);
            game.LevelRoot = null;
        }

        private static GameObject AddSurface(Transform root, string name, Mesh mesh, Material material, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Cor da água da caverna: verde-escuro de gruta, no lugar do azul do tema.</summary>
        public static readonly Color CaveWater = new Color(0.16f, 0.42f, 0.36f, 1f);
        /// <summary>Quanto o vale da onda escurece a cor da água, em fração.</summary>
        public const float WaterDeepDarken = 0.45f;

        /// <summary>Quanto o meio do lago escurece a cor da beira, em fração (cartão 95).</summary>
        public const float LakeDeepDarken = 0.6f;
        /// <summary>Quanto sobra da cor no lago sem fundo, em fração, e quanto ela puxa para a neblina do tema.</summary>
        public const float LakeAbyssKeep = 0.22f, LakeAbyssFog = 0.15f;
        /// <summary>Quanto a beira clara do lago clareia a cor de água do tema, em fração (pouco: senão vira vidro).</summary>
        public const float LakeShallowLighten = 0.04f;
        /// <summary>Quanto a beirada molhada escurece a lateral do chão, em fração.</summary>
        public const float WetShoreDarken = 0.25f;

        // Lava (tema que brilha) fica com a malha e o shader antigos; água de verdade usa WaterMesher e Bento/Lake,
        // com o espelho de reflexo.
        private static void AddWater(GameContext game, LevelDef def, LevelTheme theme, Transform root, Mesh cells)
        {
            var shallow = ThemeRegistry.Get(def.theme).Water ?? theme.Water;
            if (theme.WaterGlow > 0.5f)
            {
                var deep = new Color(shallow.r * (1f - WaterDeepDarken), shallow.g * (1f - WaterDeepDarken), shallow.b * (1f - WaterDeepDarken), 1f);
                MarkShores(def, cells);
                AddSurface(root, "Water", cells, Art.Water(shallow, deep), false);
                return;
            }
            var lakeDeep = Color.Lerp(shallow, Color.black, LakeDeepDarken);
            var abyss = Color.Lerp(Color.Lerp(shallow, Color.black, 1f - LakeAbyssKeep), theme.Fog, LakeAbyssFog);
            var sand = Color.Lerp(theme.Side, Color.black, WetShoreDarken);
            var mesh = WaterMesher.Build(def);
            var surface = AddSurface(root, "Water", mesh, Art.Lake(Color.Lerp(shallow, Color.white, LakeShallowLighten), lakeDeep, abyss, sand), false);
            if (mesh.vertexCount > 0) surface.AddComponent<WaterMirror>().Init(game);
        }

        // Para a espuma: uv = posição dentro da célula (0..1) e cor = quais lados da célula dão em terra
        // (r oeste, g leste, b sul, a norte). A malha de água tem 4 vértices por célula.
        private static void MarkShores(LevelDef def, Mesh water)
        {
            var vertices = water.vertices;
            var uvs = new Vector2[vertices.Length];
            var colors = new Color32[vertices.Length];
            for (var q = 0; q + 3 < vertices.Length; q += 4)
            {
                var center = (vertices[q] + vertices[q + 1] + vertices[q + 2] + vertices[q + 3]) * 0.25f;
                var column = Mathf.RoundToInt(center.x / def.cell + (def.Columns - 1) * 0.5f);
                var row = Mathf.RoundToInt((def.Rows - 1) * 0.5f - center.z / def.cell);
                byte Land(int r, int c) => def.IsWater(r, c) ? (byte)0 : (byte)255;
                var shore = new Color32(Land(row, column - 1), Land(row, column + 1), Land(row + 1, column), Land(row - 1, column));
                for (var k = q; k < q + 4; k++)
                {
                    uvs[k] = new Vector2((vertices[k].x - center.x) / def.cell + 0.5f, (vertices[k].z - center.z) / def.cell + 0.5f);
                    colors[k] = shore;
                }
            }
            water.uv = uvs;
            water.colors32 = colors;
        }

        private static float MinTop(LevelDef def)
        {
            var min = float.MaxValue;
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                    if (def.HeightAt(r, c) >= 0) min = Mathf.Min(min, TerrainMesher.TopY(def, r, c));
            return min == float.MaxValue ? 0f : min;
        }

        private static void MeasureGround(LevelDef def, LevelInstance level)
        {
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            var first = true;
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    if (def.HeightAt(r, c) < 0) continue;
                    var center = def.CellCenter(r, c);
                    var top = TerrainMesher.TopY(def, r, c);
                    var cellBox = new Bounds(new Vector3(center.x, (top + TerrainMesher.BottomY) * 0.5f, center.z),
                        new Vector3(def.cell, top - TerrainMesher.BottomY, def.cell));
                    if (first) { bounds = cellBox; first = false; } else bounds.Encapsulate(cellBox);
                }
            level.Bounds = bounds;
        }

        // Topo do chão da célula, no ponto onde as coisas ficam (água usa o chão sob ela).
        private static Vector3 Ground(LevelDef def, int row, int column)
        {
            var p = def.CellCenter(row, column);
            p.y = TerrainMesher.TopY(def, row, column);
            return p;
        }

        private static void SpawnThings(GameContext game, LevelDef def, LevelInstance level)
        {
            var haveSpawn = false;
            for (var r = 0; r < def.things.Length; r++)
            {
                var line = def.things[r];
                for (var c = 0; c < line.Length; c++)
                {
                    var key = line[c];
                    if (key == '.') continue;
                    var at = Ground(def, r, c);
                    if (key == 'S')
                    {
                        if (!haveSpawn) { level.SpawnPoint = at; haveSpawn = true; }
                        continue;
                    }
                    var entry = FindLegend(def, key);
                    if (entry == null)
                    {
                        Debug.LogWarning($"Bento: letra '{key}' sem legenda no nível '{def.id}'.");
                        continue;
                    }
                    var spawned = game.Mechanics.Spawn(entry.type, new SpawnContext
                    {
                        Game = game, Parent = level.Root, Position = at, Args = new Params(entry.args)
                    });
                    if (spawned != null) { level.Spawned.Add(spawned); level.SpawnedTypes.Add(entry.type); level.SpawnedArgs.Add(entry.args ?? ""); }
                }
            }

            if (haveSpawn) return;
            for (var r = 0; r < def.Rows && !haveSpawn; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                    if (def.HeightAt(r, c) >= 0) { level.SpawnPoint = Ground(def, r, c); haveSpawn = true; break; }
            Debug.LogWarning($"Bento: nível '{def.id}' sem 'S'; começando na primeira célula com chão.");
        }

        private static LegendDef FindLegend(LevelDef def, char key)
        {
            foreach (var entry in def.legend)
                if (!string.IsNullOrEmpty(entry.key) && entry.key[0] == key) return entry;
            return null;
        }

        private static void SpawnEntities(GameContext game, LevelDef def, LevelInstance level)
        {
            foreach (var e in def.entities)
            {
                var spawned = game.Mechanics.Spawn(e.type, new SpawnContext
                {
                    Game = game, Parent = level.Root, Position = new Vector3(e.x, e.y, e.z), Yaw = e.yaw, Args = new Params(e.args)
                });
                if (spawned != null) { level.Spawned.Add(spawned); level.SpawnedTypes.Add(e.type); level.SpawnedArgs.Add(e.args ?? ""); }
            }
        }
    }
}
