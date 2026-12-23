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

            var theme = LevelTheme.For(def.theme);
            var meshes = TerrainMesher.Build(def);
            AddSurface(root, "Tops", meshes[0], Art.Ground(), true); // cor vem dos vértices
            AddSurface(root, "Sides", meshes[1], Art.Ground(), true);
            AddSurface(root, "Water", meshes[2], Art.Paint(theme.Water), false);
            SceneryBuilder.Build(def, root, SceneryBuilder.StableSeed(def.id));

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

            var guard = root.gameObject.AddComponent<FallGuard>();
            guard.Init(game, MinTop(def));

            if (game.Player != null)
            {
                level.SpawnYaw = def.spawnYaw;
                game.Player.Teleport(level.SpawnPoint, level.SpawnYaw);
                game.Player.RespawnPoint = level.SpawnPoint;
            }
            return level;
        }

        /// <summary>Destrói o nível e esquece a raiz.</summary>
        public static void Unload(GameContext game, LevelInstance level)
        {
            if (level?.Root != null) Object.Destroy(level.Root.gameObject);
            game.LevelRoot = null;
        }

        private static void AddSurface(Transform root, string name, Mesh mesh, Material material, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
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
                    if (spawned != null) level.Spawned.Add(spawned);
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
                if (spawned != null) level.Spawned.Add(spawned);
            }
        }
    }
}
