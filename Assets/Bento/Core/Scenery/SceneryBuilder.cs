using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Espalha árvores, pedras, flores e nuvens num nível, de forma determinística pelo seed.</summary>
    public static class SceneryBuilder
    {
        private const int WallHeight = 9;             // degraus: parede de cenário, ninguém sobe

        private const float GroundSinkM = 0.03f;     // m que o enfeite afunda no chão (cartão 114)
        private const float MaxOffset = 0.3f;        // fração do lado da célula
        private const float SizeVariation = 0.2f;    // ±20% no tamanho
        // O dono achou o chão poluído de coisinhas brilhantes: bem menos enfeite pequeno e menos pedra.
        private const float SmallDensity = 0.3f;     // fração dos enfeites pequenos pedidos pelo tema
        // Enfeite sobre a água (folhinha), em vezes o tamanho do enfeite pequeno. Cartão 95: era 1,6 e parecia a folha
        // de pisar; agora a água derruba, então o enfeite fica pequeno demais para alguém achar que segura.
        private const float OnWaterScale = 0.7f;
        private const float RockDensity = 0.6f;      // fração das pedras pedidas pelo tema
        private const float SmallFade = 0.45f;       // quanto a cor do enfeite pequeno vai para o cinza (0 a 1)
        private const float SmallDim = 0.85f;        // brilho do enfeite pequeno
        private const int CloudCount = 12;
        private const float CloudMinHeight = 25f;    // m
        private const float CloudMaxHeight = 40f;    // m
        private const float CloudSpread = 1.5f;      // vezes o tamanho do nível
        private const int SpawnClearCells = 1;       // células vizinhas do S que ficam vazias
        private const int DecorOpenNeighbours = 5;   // vizinhas andáveis para pôr enfeite junto da parede (corredor largo)
        private const int BelowCloudCount = 10;      // nuvens embaixo do chão (ilhas no céu)
        private const float BelowMinHeight = -24f;   // m
        private const float BelowMaxHeight = -10f;   // m
        private const float LilyLift = 0.05f;        // m acima da água: as ondinhas não cobrem a folha
        private const float RainbowRadius = 34f;     // m, do centro do arco à faixa de fora
        private const float RainbowBand = 1.8f;      // m, largura de cada cor
        private const int RainbowSegments = 14;      // pedaços retos por faixa
        private const float RainbowBehind = 18f;     // m além da borda norte do nível
        private const float UnderShare = 0.33f;      // fração do UnderFill do tema que vira planta de baixo
        private const int CliffSteps = 2;            // degraus a mais na vizinha para contar como barranco
        private const int ExtraSeed = 0x6969;        // sorteio das camadas do cartão 69 (pedras da parede, mato de baixo)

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
            var keep = new SceneryKeepOut(def, go.transform);

            var spawns = SpawnCells(def);
            var hasWalls = false;
            for (var r = 0; r < def.Rows && !hasWalls; r++) hasWalls = def.height[r].IndexOf('9') >= 0;
            var free = new List<Vector2Int>();
            var edge = new List<Vector2Int>();
            var water = new List<Vector2Int>();
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    if (def.HeightAt(r, c) >= 0 && def.IsWater(r, c) && ThingAt(def, r, c) == '.') water.Add(new Vector2Int(r, c));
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
            info.Trees = Scatter(def, keep, go.transform, rng, edge, used, set.Trees, WantedCount(set.TreesPer100Cells, total), set.TreeSize, true, set.TreeTint, tints: set.TreeTints);
            var trees = new HashSet<Vector2Int>(used); // pés de árvore: o mato de baixo encosta neles
            info.Rocks = Scatter(def, keep, go.transform, rng, free, used, set.Rocks, WantedCount(set.RocksPer100Cells * RockDensity, total), set.RockSize, true, set.RockTint);
            info.Small = Scatter(def, keep, go.transform, rng, free, used, set.Small, WantedCount(set.SmallPer100Cells * SmallDensity, total), set.SmallSize, false, set.SmallTint);
            info.Small += Scatter(def, keep, go.transform, rng, water, used, set.OnWater, WantedCount(set.WaterPer100Cells, water.Count), set.SmallSize * OnWaterScale, false, null, true);
            if (set.Clouds) info.Clouds = MakeClouds(def, go.transform, rng, CloudCount, CloudMinHeight, CloudMaxHeight, set.CloudTint);
            if (set.CloudsBelow) info.Clouds += MakeClouds(def, go.transform, rng, BelowCloudCount, BelowMinHeight, BelowMaxHeight, set.CloudTint);
            if (set.Rainbow) MakeRainbow(def, go.transform);
            // Cartão 60: enfeites animados novos, sem colisor, encostados na borda ou nas paredes de cenário e longe
            // de qualquer peça: não tapam caminho, coletável nem a seta. Vêm por último para não mudar o sorteio dos outros.
            var decor = ClearOfPieces(def, hasWalls ? BesideWalls(def, free, used) : BesideScenery(free, edge, used));
            var sets = DecorProps.For(def.theme);
            // Marcos grandes primeiro (poucos, vistos de longe), depois os médios e as moitas pequenas.
            // Só as moitas pequenas ficam apagadas (Calm): pontinho claro no chão parece coisa de pegar.
            var landmarks = Mathf.Clamp(Mathf.RoundToInt(DecorProps.LandmarksPer100Cells * total / 100f), DecorProps.MinLandmarks, DecorProps.MaxLandmarks);
            if (sets.Landmarks.Length > 0)
            {
                var placed = Scatter(def, keep, go.transform, rng, decor, used, sets.Landmarks, landmarks, DecorProps.LandmarkSize, false, null, calm: false);
                if (placed < landmarks && hasWalls) placed += Scatter(def, keep, go.transform, rng, ClearOfPieces(def, edge), used, sets.Landmarks, landmarks - placed, DecorProps.LandmarkSize, false, null, calm: false);
                info.Small += placed;
            }
            info.Small += Scatter(def, keep, go.transform, rng, decor, used, sets.Mid, WantedCount(DecorProps.MidPer100Cells, total), DecorProps.MidSize, false, null, calm: false);
            info.Small += Scatter(def, keep, go.transform, rng, decor, used, sets.Small, WantedCount(DecorProps.SmallPer100Cells, total), DecorProps.SmallSize, false, null);
            // Cartão 69: camadas novas com sorteio próprio, depois de tudo: não mexem onde nada do que já existia fica.
            var extra = new System.Random(seed ^ ExtraSeed);
            if (set.WallRock.HasValue && hasWalls) info.WallRocks = WallRocks.Build(def, go.transform, set.WallRock.Value, extra);
            if (set.Under.Length > 0)
            {
                var under = new List<Vector2Int>();
                // Só encostado em parede, barranco, tronco ou fim do mapa: o chão aberto e os caminhos ficam limpos
                // (a criança lê o caminho de relance). E só um terço do que o tema pede.
                foreach (var cell in edge)
                    if (!used.Contains(cell) && Hugs(def, cell, trees) && extra.NextDouble() < set.UnderFill * UnderShare) under.Add(cell);
                under = ClearOfPieces(def, under);
                info.Small += Scatter(def, keep, go.transform, extra, under, used, set.Under, under.Count, set.UnderSize, false, set.UnderTint ?? set.SmallTint, calm: false);
            }
            return go.transform;
        }

        // Tira as células a uma vizinha ou menos de uma peça do mapa (letra) ou de uma entidade solta (x, z).
        private static List<Vector2Int> ClearOfPieces(LevelDef def, List<Vector2Int> cells)
        {
            var near = new HashSet<Vector2Int>();
            void Mark(int r0, int c0) { for (var dr = -1; dr <= 1; dr++) for (var dc = -1; dc <= 1; dc++) near.Add(new Vector2Int(r0 + dr, c0 + dc)); }
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                    if (def.things[r][c] != '.') Mark(r, c);
            foreach (var e in def.entities)
                Mark(Mathf.RoundToInt((def.Rows - 1) * 0.5f - e.z / def.cell), Mathf.RoundToInt(e.x / def.cell + (def.Columns - 1) * 0.5f));
            var list = new List<Vector2Int>();
            foreach (var cell in cells) if (!near.Contains(cell)) list.Add(cell);
            return list;
        }

        // Células livres coladas numa parede de cenário, num lugar largo (5+ vizinhas andáveis) e sem peça por perto.
        // Fase sem paredes: a borda do mapa e as células livres encostadas numa árvore ou pedra (moitas em volta
        // do que já está fora do caminho), para os enfeites aparecerem também no meio da fase.
        private static List<Vector2Int> BesideScenery(List<Vector2Int> free, List<Vector2Int> edge, HashSet<Vector2Int> used)
        {
            var list = new List<Vector2Int>();
            var border = new HashSet<Vector2Int>(edge);
            foreach (var cell in free)
            {
                if (used.Contains(cell)) continue;
                var near = border.Contains(cell);
                for (var dr = -1; dr <= 1 && !near; dr++)
                    for (var dc = -1; dc <= 1 && !near; dc++)
                        near = (dr != 0 || dc != 0) && used.Contains(new Vector2Int(cell.x + dr, cell.y + dc));
                if (near) list.Add(cell);
            }
            return list;
        }

        private static List<Vector2Int> BesideWalls(LevelDef def, List<Vector2Int> free, HashSet<Vector2Int> used)
        {
            var list = new List<Vector2Int>();
            foreach (var cell in free)
            {
                if (used.Contains(cell)) continue;
                int walls = 0, open = 0;
                var nearThing = false;
                for (var dr = -1; dr <= 1; dr++)
                    for (var dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int r = cell.x + dr, c = cell.y + dc;
                        if (r < 0 || c < 0 || r >= def.Rows || c >= def.height[r].Length) continue;
                        var h = def.HeightAt(r, c);
                        if (h == WallHeight) { if (dr == 0 || dc == 0) walls++; }
                        else if (h >= 0 && !def.IsWater(r, c)) open++;
                        if (ThingAt(def, r, c) != '.') nearThing = true;
                    }
                if (walls > 0 && open >= DecorOpenNeighbours && !nearThing) list.Add(cell);
            }
            return list;
        }

        // Enfeite pequeno não disputa atenção com o que se pega: sem contorno e com a cor mais apagada.
        private static void Calm(GameObject made)
        {
            foreach (var renderer in made.GetComponentsInChildren<Renderer>())
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetFloat("_Outline", 0f);
                var color = renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Color") ? renderer.sharedMaterial.color : Color.white;
                var grey = color.grayscale;
                block.SetColor("_Color", Color.Lerp(color, new Color(grey, grey, grey, color.a), SmallFade) * SmallDim);
                renderer.SetPropertyBlock(block);
            }
        }

        private static int WantedCount(float per100, int cells) => Mathf.RoundToInt(per100 * cells / 100f);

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
        private static int Scatter(LevelDef def, SceneryKeepOut keep, Transform parent, System.Random rng, List<Vector2Int> candidates,
            HashSet<Vector2Int> used, string[] names, int wanted, float size, bool solid, Color? tint, bool onWater = false, bool calm = true,
            Color[] tints = null)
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
                at.y = onWater ? TerrainMesher.WaterSurfaceY + LilyLift : TerrainMesher.TopY(def, cell.x, cell.y);
                at += new Vector3(dx, 0f, dz);
                // Cartão 114: a base lisa das pedras/crateras fica 3 cm dentro do chão: rente, ela brigava com o topo do terreno.
                if (!onWater) at.y -= GroundSinkM;
                used.Add(cell);
                // Tom e tamanho variam pela célula (sem sorteio a mais): as posições ficam as mesmas de antes.
                var varied = tints != null && tints.Length > 0;
                var look = varied ? tints[Mathf.Abs(cell.x * 7 + cell.y * 13) % tints.Length] : tint;
                var made = name.StartsWith("@")
                    ? Prop(name, parent, at, size * scale, yaw, rng, solid)
                    : Art.Model(name, parent, at, size * scale * (varied ? SizeOf(name) : 1f), yaw, look, solid && ScenerySolid.Off);
                if (made != null && !name.StartsWith("@")) ScenerySolid.Model(name, made);
                // Cartão 83: o que ficou sólido não pode tapar caminho nem encostar em peça; se tapa, sai.
                if (made != null && !ScenerySolid.Off && !keep.Accept(made))
                {
                    UnityEngine.Object.DestroyImmediate(made);
                    made = null;
                }
                if (made != null)
                {
                    placed++;
                    if (!solid && calm) Calm(made);
                }
            }
            return placed;
        }

        // A célula encosta (8 vizinhas) em tronco de árvore, parede ou barranco mais alto, ou no fim do mapa?
        private static bool Hugs(LevelDef def, Vector2Int cell, HashSet<Vector2Int> trees)
        {
            var own = def.HeightAt(cell.x, cell.y);
            for (var dr = -1; dr <= 1; dr++)
                for (var dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int r = cell.x + dr, c = cell.y + dc;
                    if (r < 0 || c < 0 || r >= def.Rows || c >= def.height[r].Length) return true;
                    if (trees.Contains(new Vector2Int(r, c))) return true;
                    if (def.HeightAt(r, c) >= own + CliffSteps) return true;
                }
            return false;
        }

        // Tamanho relativo de cada modelo, para a mata ter alturas diferentes (pinheiro alto, arvoreta, moita).
        private static float SizeOf(string name)
        {
            if (name.Contains("Small") || name.Contains("small")) return 0.7f;
            if (name.Contains("pineTall") || name.Contains("_tall")) return 1.25f;
            if (name.Contains("plateau") || name.Contains("detailed")) return 1.1f;
            if (name.Contains("thin")) return 0.95f;
            return 1f;
        }

        private static void Shuffle(List<Vector2Int> list, System.Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                var tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        private static int MakeClouds(LevelDef def, Transform parent, System.Random rng, int count, float minY, float maxY, Color tint)
        {
            var halfX = def.Columns * def.cell * CloudSpread * 0.5f;
            var halfZ = def.Rows * def.cell * CloudSpread * 0.5f;
            for (var i = 0; i < count; i++)
            {
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(parent, false);
                cloud.localPosition = new Vector3(
                    (float)(rng.NextDouble() * 2 - 1) * halfX,
                    minY + (float)rng.NextDouble() * (maxY - minY),
                    (float)(rng.NextDouble() * 2 - 1) * halfZ);
                var puffs = 3 + rng.Next(3);
                for (var p = 0; p < puffs; p++)
                {
                    var w = 5f + (float)rng.NextDouble() * 4f;
                    var puff = Art.Part(PrimitiveType.Sphere, cloud,
                        new Vector3(p * 3.5f - puffs * 1.75f, (float)rng.NextDouble() * 1.2f, (float)(rng.NextDouble() - 0.5) * 2f),
                        new Vector3(w, w * 0.4f, w * 0.8f), tint);
                    // Nuvem não faz sombra: a mancha escura cobria o chão onde a criança joga.
                    var puffRenderer = puff.GetComponent<Renderer>();
                    if (puffRenderer != null) puffRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            return count;
        }
            // ---- Enfeites montados por código (cartão 44) ----
        // Cada um é desenhado com altura perto de 1 e escalado por size; colisor só nos grandes (solid).

        private static readonly Color Bone = new Color(0.96f, 0.93f, 0.84f);
        private static readonly Color DryWood = new Color(0.60f, 0.46f, 0.30f);
        private static readonly Color Charcoal = new Color(0.17f, 0.14f, 0.13f);
        private static readonly Color HotCrystal = new Color(1.00f, 0.55f, 0.16f);
        private static readonly Color IceCrystal = new Color(0.62f, 0.90f, 1.00f);
        private static readonly Color IceBlock = new Color(0.74f, 0.90f, 1.00f);
        private static readonly Color PineGreen = new Color(0.16f, 0.40f, 0.34f);
        private static readonly Color SnowWhite = new Color(0.95f, 0.97f, 1.00f);
        private static readonly Color Bark = new Color(0.32f, 0.25f, 0.18f);
        private static readonly Color MossLeaf = new Color(0.26f, 0.40f, 0.20f);
        private static readonly Color Vine = new Color(0.34f, 0.54f, 0.24f);
        private static readonly Color Reed = new Color(0.42f, 0.60f, 0.26f);
        private static readonly Color Cattail = new Color(0.44f, 0.27f, 0.14f);
        private static readonly Color Lily = new Color(0.30f, 0.62f, 0.28f);
        private static readonly Color Gold = new Color(1.00f, 0.86f, 0.26f);
        private static readonly Color[] ShroomCaps = { new Color(0.62f, 0.36f, 0.72f), new Color(0.26f, 0.62f, 0.62f), new Color(0.86f, 0.42f, 0.30f) };
        private static readonly Color[] PuffColors = { new Color(1f, 1f, 1f), new Color(1f, 0.90f, 0.95f), new Color(0.94f, 0.95f, 1f) };
        private static readonly Color[] BalloonColors =
        {
            new Color(1f, 0.36f, 0.42f), new Color(1f, 0.80f, 0.22f), new Color(0.36f, 0.70f, 1f),
            new Color(0.56f, 0.86f, 0.40f), new Color(0.82f, 0.50f, 1f)
        };
        private static readonly Color[] RainbowColors =
        {
            new Color(1f, 0.38f, 0.38f), new Color(1f, 0.66f, 0.30f), new Color(1f, 0.92f, 0.36f),
            new Color(0.46f, 0.86f, 0.46f), new Color(0.40f, 0.66f, 1f), new Color(0.66f, 0.48f, 0.96f)
        };

        /// <summary>Enfeites montados por código (nome com "@") que um tema pode citar.</summary>
        public static readonly string[] Props =
        {
            "@bones", "@drybush", "@burnt", "@crystal_hot", "@crystal_ice", "@iceblock", "@snowpine", "@igloo",
            "@twisted", "@bigshroom", "@reeds", "@lilypad", "@puff", "@star", "@balloon",
        };

        /// <summary>Verdadeiro se o nome é um enfeite "@" daqui ou um modelo do Kenney que existe.</summary>
        public static bool Exists(string name) =>
            !string.IsNullOrEmpty(name) && (name.StartsWith("@") ? System.Array.IndexOf(Props, name) >= 0 || DecorProps.Has(name) : Art.HasModel(name));

        /// <summary>Um enfeite ou modelo do cenário sozinho, montado e com colisores como no nível (para testes).</summary>
        public static GameObject Make(string name, Transform parent, Vector3 at, float size, float yaw, int seed, bool solid = true)
        {
            var rng = new System.Random(seed);
            if (name.StartsWith("@")) return Prop(name, parent, at, size, yaw, rng, solid);
            var made = Art.Model(name, parent, at, size, yaw, null, solid && ScenerySolid.Off);
            if (made != null) ScenerySolid.Model(name, made);
            return made;
        }

        // Enfeite pelo nome com "@"; null (com aviso) se o nome não existe.
        private static GameObject Prop(string name, Transform parent, Vector3 at, float size, float yaw, System.Random rng, bool solid)
        {
            var root = new GameObject(name.Substring(1));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = at;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localScale = Vector3.one * size;
            var t = root.transform;
            var radius = 0.25f; // raio do colisor, em fração do tamanho
            switch (name)
            {
                case "@bones": Bones(t); radius = 0.3f; break;
                case "@drybush": DryBush(t, rng); break;
                case "@burnt": Burnt(t, rng); radius = 0.08f; break;
                case "@crystal_hot": Crystals(t, rng, HotCrystal); break;
                case "@crystal_ice": Crystals(t, rng, IceCrystal); break;
                case "@iceblock": IceBlocks(t, rng); radius = 0.4f; break;
                case "@snowpine": SnowPine(t); radius = 0.08f; break;
                case "@igloo": Igloo(t); radius = 0.42f; break;
                case "@twisted": Twisted(t); radius = 0.08f; break;
                case "@bigshroom": BigShroom(t, rng); radius = 0.1f; break;
                case "@reeds": Reeds(t, rng); break;
                case "@lilypad": LilyPad(t, rng); break;
                case "@puff": Puff(t, rng); radius = 0.4f; break;
                case "@star": Star(t); break;
                case "@balloon": Balloon(t, rng); solid = false; break; // balão é ar: ninguém tromba nele
                default:
                    if (DecorProps.Build(name, t, rng)) { solid = false; break; } // enfeite novo: colisor pelas partes (abaixo)
                    Debug.LogWarning($"Bento: enfeite '{name}' não existe.");
                    UnityEngine.Object.Destroy(root);
                    return null;
            }
            if (!ScenerySolid.Off)
            {
                // Cartão 83: colisor do tamanho de cada parte desenhada, não mais uma cápsula fina no meio.
                ScenerySolid.Decor(name, t);
            }
            else if (solid)
            {
                var body = root.AddComponent<CapsuleCollider>();
                body.radius = radius;
                body.height = 1f;
                body.center = new Vector3(0f, 0.5f, 0f);
            }
            return root;
        }

        private static GameObject Tilted(GameObject go, float x, float y, float z)
        {
            go.transform.localRotation = Quaternion.Euler(x, y, z);
            return go;
        }

        private static void NoShadow(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Esqueleto grande deitado na areia: espinha, costelas em arco e o crânio.
        private static void Bones(Transform t)
        {
            Tilted(Art.Part(PrimitiveType.Capsule, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.09f, 0.6f, 0.09f), Bone), 0f, 0f, 90f);
            for (var i = 0; i < 4; i++)
            {
                var x = -0.42f + i * 0.24f;
                var h = 0.36f - i * 0.04f;
                Tilted(Art.Part(PrimitiveType.Capsule, t, new Vector3(x, h * 0.9f, 0.16f), new Vector3(0.06f, h, 0.06f), Bone), -28f, 0f, 0f);
                Tilted(Art.Part(PrimitiveType.Capsule, t, new Vector3(x, h * 0.9f, -0.16f), new Vector3(0.06f, h, 0.06f), Bone), 28f, 0f, 0f);
            }
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0.68f, 0.14f, 0f), new Vector3(0.34f, 0.26f, 0.28f), Bone);
        }

        // Arbusto seco: galhos finos abertos em leque.
        private static void DryBush(Transform t, System.Random rng)
        {
            for (var i = 0; i < 5; i++)
            {
                var a = i * 72f + (float)rng.NextDouble() * 30f;
                Tilted(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.34f, 0.05f), DryWood), 34f, a, 0f);
            }
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.16f, 0.36f), DryWood * 0.8f);
        }

        // Árvore queimada: tronco preto e galhos sem folha.
        private static void Burnt(Transform t, System.Random rng)
        {
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.42f, 0f), new Vector3(0.08f, 0.42f, 0.08f), Charcoal);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 120f + (float)rng.NextDouble() * 40f;
                var y = 0.5f + i * 0.13f;
                var go = Art.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.04f, 0.16f, 0.04f), Charcoal);
                go.transform.localRotation = Quaternion.Euler(0f, a, 50f);
                go.transform.localPosition = new Vector3(0f, y, 0f) + go.transform.localRotation * new Vector3(0f, 0.15f, 0f);
            }
        }

        // Cristais: pontas compridas saindo do chão, inclinadas.
        private static void Crystals(Transform t, System.Random rng, Color color)
        {
            var count = 3 + rng.Next(2);
            for (var i = 0; i < count; i++)
            {
                var a = i * 360f / count + (float)rng.NextDouble() * 40f;
                var h = i == 0 ? 1f : 0.45f + (float)rng.NextDouble() * 0.35f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Tilted(Art.Cone(t, dir * (i == 0 ? 0f : 0.12f), new Vector3(0.26f, h, 0.26f), color), i == 0 ? 0f : 22f, a, 0f);
            }
        }

        // Blocos de gelo empilhados, meio tortos.
        private static void IceBlocks(Transform t, System.Random rng)
        {
            Tilted(Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.32f, 0f), new Vector3(0.8f, 0.64f, 0.7f), IceBlock), 0f, (float)rng.NextDouble() * 30f, 4f);
            Tilted(Art.Part(PrimitiveType.Cube, t, new Vector3(0.12f, 0.8f, 0.05f), new Vector3(0.46f, 0.36f, 0.42f), Color.Lerp(IceBlock, Color.white, 0.4f)), 0f, 25f, -6f);
        }

        // Pinheiro com neve: três andares de cone verde, cada um com chapéu branco.
        private static void SnowPine(Transform t)
        {
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.08f, 0.08f), Bark);
            for (var i = 0; i < 3; i++)
            {
                var w = 0.62f - i * 0.16f;
                var y = 0.14f + i * 0.24f;
                Art.Cone(t, new Vector3(0f, y, 0f), new Vector3(w, 0.42f, w), PineGreen);
                Art.Cone(t, new Vector3(0f, y + 0.2f, 0f), new Vector3(w * 0.56f, 0.24f, w * 0.56f), SnowWhite);
            }
        }

        // Iglu pequeno: meia bola (a outra metade fica sob o chão) e a entradinha.
        private static void Igloo(Transform t)
        {
            Art.Part(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(1f, 0.9f, 1f), SnowWhite);
            Tilted(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.14f, 0.48f), new Vector3(0.36f, 0.16f, 0.36f), SnowWhite), 90f, 0f, 0f);
            Tilted(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.12f, 0.64f), new Vector3(0.24f, 0.01f, 0.24f), new Color(0.22f, 0.32f, 0.48f)), 90f, 0f, 0f);
        }

        // Árvore torta do pântano: tronco em zigue-zague, copa baixa e cipós pendurados.
        private static void Twisted(Transform t)
        {
            Tilted(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.04f, 0.2f, 0f), new Vector3(0.12f, 0.21f, 0.12f), Bark), 0f, 0f, -12f);
            Tilted(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.04f, 0.56f, 0f), new Vector3(0.1f, 0.2f, 0.1f), Bark), 0f, 0f, 16f);
            Art.Part(PrimitiveType.Sphere, t, new Vector3(-0.08f, 0.82f, 0f), new Vector3(0.7f, 0.3f, 0.62f), MossLeaf);
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0.18f, 0.9f, 0.1f), new Vector3(0.46f, 0.24f, 0.44f), MossLeaf * 1.15f);
            for (var i = 0; i < 3; i++)
            {
                var x = -0.3f + i * 0.28f;
                var go = Art.Part(PrimitiveType.Cylinder, t, new Vector3(x, 0.58f, i == 1 ? -0.22f : 0.18f), new Vector3(0.025f, 0.18f, 0.025f), Vine);
                NoShadow(go);
            }
        }

        // Cogumelo gigante: pé claro, chapéu colorido com bolinhas.
        private static void BigShroom(Transform t, System.Random rng)
        {
            var cap = ShroomCaps[rng.Next(ShroomCaps.Length)];
            Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.32f, 0f), new Vector3(0.14f, 0.32f, 0.14f), new Color(0.92f, 0.90f, 0.80f));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.7f, 0f), new Vector3(0.8f, 0.34f, 0.8f), cap);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 2.1f;
                NoShadow(Art.Part(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * 0.22f, 0.83f, Mathf.Sin(a) * 0.22f), Vector3.one * 0.1f, Color.white));
            }
        }

        // Juncos: talos finos de alturas diferentes, dois com a pontinha marrom.
        private static void Reeds(Transform t, System.Random rng)
        {
            for (var i = 0; i < 5; i++)
            {
                var h = 0.5f + (float)rng.NextDouble() * 0.5f;
                var p = new Vector3((float)(rng.NextDouble() - 0.5) * 0.3f, h * 0.5f, (float)(rng.NextDouble() - 0.5) * 0.3f);
                NoShadow(Art.Part(PrimitiveType.Cylinder, t, p, new Vector3(0.03f, h * 0.5f, 0.03f), Reed));
                if (i < 2) NoShadow(Art.Part(PrimitiveType.Capsule, t, new Vector3(p.x, h * 0.9f, p.z), new Vector3(0.06f, 0.1f, 0.06f), Cattail));
            }
        }

        // Vitória-régia: folha redonda chata e, às vezes, uma flor rosa.
        private static void LilyPad(Transform t, System.Random rng)
        {
            NoShadow(Art.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(1f, 0.02f, 1f), Lily));
            if (rng.Next(2) == 0) NoShadow(Art.Part(PrimitiveType.Sphere, t, new Vector3(0.15f, 0.08f, 0.1f), new Vector3(0.24f, 0.16f, 0.24f), new Color(1f, 0.62f, 0.80f)));
        }

        // Nuvenzinha fofa: bolas brancas e rosadas juntas.
        private static void Puff(Transform t, System.Random rng)
        {
            var count = 3 + rng.Next(2);
            for (var i = 0; i < count; i++)
            {
                var a = i * 6.28f / count;
                var w = 0.45f + (float)rng.NextDouble() * 0.25f;
                Art.Part(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * 0.25f, 0.3f + (float)rng.NextDouble() * 0.15f, Mathf.Sin(a) * 0.25f),
                    new Vector3(w, w * 0.8f, w), PuffColors[rng.Next(PuffColors.Length)]);
            }
        }

        // Estrela de enfeite: cinco pontas douradas em pé, boiando um pouco acima do chão.
        private static void Star(Transform t)
        {
            var center = new Vector3(0f, 0.65f, 0f);
            Art.Part(PrimitiveType.Sphere, t, center, new Vector3(0.26f, 0.26f, 0.14f), Gold);
            for (var i = 0; i < 5; i++)
                Tilted(Art.Cone(t, center, new Vector3(0.2f, 0.34f, 0.1f), Gold), 0f, 0f, i * 72f);
        }

        // Balão preso por um fio: bola colorida no alto, fio fino até o chão.
        private static void Balloon(Transform t, System.Random rng)
        {
            NoShadow(Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.36f, 0f), new Vector3(0.012f, 0.36f, 0.012f), new Color(0.9f, 0.9f, 0.9f)));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.86f, 0f), new Vector3(0.3f, 0.36f, 0.3f), BalloonColors[rng.Next(BalloonColors.Length)]);
        }

        // Arco-íris ao fundo, ao norte: seis faixas de pedaços retos, sem sombra.
        private static void MakeRainbow(LevelDef def, Transform parent)
        {
            var arc = new GameObject("Rainbow").transform;
            arc.SetParent(parent, false);
            arc.localPosition = new Vector3(0f, -6f, def.Rows * def.cell * 0.5f + RainbowBehind);
            for (var band = 0; band < RainbowColors.Length; band++)
            {
                var r = RainbowRadius - band * RainbowBand;
                var piece = Mathf.PI * r / RainbowSegments * 1.08f; // um pouco mais: sem fresta entre os pedaços
                for (var i = 0; i < RainbowSegments; i++)
                {
                    var a = Mathf.PI * (i + 0.5f) / RainbowSegments;
                    var go = Art.Part(PrimitiveType.Cube, arc, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f),
                        new Vector3(RainbowBand, piece, 0.4f + (i % 2) * 0.04f), RainbowColors[band]);   // cartão 114: pedaços vizinhos se cruzam; os ímpares são 2 cm mais grossos por face
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    NoShadow(go);
                    go.GetComponent<Renderer>().receiveShadows = false;
                }
            }
        }
    }
}
