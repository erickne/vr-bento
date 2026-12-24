using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Todos os temas pelo nome: os do jogo (BuiltinThemes) e os que as historinhas trazem em themes.json.
    /// Montado uma vez, na primeira consulta. Nome desconhecido devolve o "playground", como sempre.
    /// </summary>
    public static class ThemeRegistry
    {
        private static Dictionary<string, ThemeDef> _byId;
        private static List<ThemeDef> _all;
        private static HashSet<string> _builtin;

        /// <summary>Todos os temas, os do jogo primeiro e na ordem de BuiltinThemes.</summary>
        public static IReadOnlyList<ThemeDef> All { get { Ensure(); return _all; } }

        /// <summary>O tema pelo nome (sem diferença de maiúsculas); desconhecido ou vazio vira o "playground".</summary>
        public static ThemeDef Get(string name) =>
            TryGet(name, out var def) ? def : _byId[BuiltinThemes.Fallback];

        /// <summary>Verdadeiro se existe um tema com esse nome.</summary>
        public static bool TryGet(string name, out ThemeDef def)
        {
            Ensure();
            return _byId.TryGetValue((name ?? "").Trim().ToLowerInvariant(), out def);
        }

        /// <summary>Verdadeiro se o tema vem com o jogo (não pode ser trocado por uma historinha).</summary>
        public static bool IsBuiltin(string name) { Ensure(); return _builtin.Contains((name ?? "").ToLowerInvariant()); }

        /// <summary>Acrescenta um tema. Falso (com aviso) se não tem id ou se o nome já existe.</summary>
        public static bool Register(ThemeDef def)
        {
            Ensure();
            return Add(def);
        }

        private static bool Add(ThemeDef def)
        {
            if (def == null || string.IsNullOrWhiteSpace(def.Id)) return false;
            def.Id = def.Id.Trim().ToLowerInvariant();
            if (_byId.ContainsKey(def.Id))
            {
                Debug.LogWarning($"Bento: tema '{def.Id}' já existe; o novo foi ignorado.");
                return false;
            }
            _byId[def.Id] = def;
            _all.Add(def);
            return true;
        }

        private static void Ensure()
        {
            if (_byId != null) return;
            _byId = new Dictionary<string, ThemeDef>();
            _all = new List<ThemeDef>();
            _builtin = new HashSet<string>();
            foreach (var def in BuiltinThemes.All()) { Add(def); _builtin.Add(def.Id); }
            // Temas de pacote: cada historinha pode trazer um themes.json na pasta dela.
            foreach (var story in StoryCatalog.All)
            {
                var json = LevelLoader.StoryFile(story.Id, "themes");
                if (json == null) continue;
                foreach (var def in Parse(json, story.Id)) Add(def);
            }
        }

        /// <summary>
        /// Lê um themes.json ({"themes":[...]}) sem registrar. Cada tema parte de outro ("from", padrão "playground")
        /// e troca só o que diz. Peça de cenário, partícula, som ou borda que não existe é ignorada com aviso.
        /// </summary>
        public static ThemeDef[] Parse(string json, string source)
        {
            ThemesFile file;
            try { file = JsonUtility.FromJson<ThemesFile>(json); }
            catch (ArgumentException) { file = null; }
            if (file?.themes == null)
            {
                Debug.LogWarning($"Bento: themes.json de '{source}' não pôde ser lido.");
                return Array.Empty<ThemeDef>();
            }
            var list = new List<ThemeDef>();
            foreach (var raw in file.themes)
            {
                if (raw == null || string.IsNullOrWhiteSpace(raw.id)) continue;
                if (IsBuiltin(raw.id))
                {
                    Debug.LogWarning($"Bento: '{source}' tenta trocar o tema '{raw.id}' do jogo; ignorado.");
                    continue;
                }
                list.Add(Build(raw, $"{source}/{raw.id}"));
            }
            return list.ToArray();
        }

        private static ThemeDef Build(ThemeJson raw, string where)
        {
            var from = string.IsNullOrWhiteSpace(raw.from) ? BuiltinThemes.Fallback : raw.from;
            if (!TryGet(from, out var start))
            {
                Debug.LogWarning($"Bento: {where} parte do tema '{from}', que não existe; vale o playground.");
                start = Get(BuiltinThemes.Fallback);
            }
            var look = start.Look.Clone();
            if (!string.IsNullOrEmpty(raw.hour))
            {
                if (Enum.TryParse<SkyHour>(raw.hour, true, out var hour)) LevelTheme.WithHour(look, hour);
                else Debug.LogWarning($"Bento: {where} usa a hora '{raw.hour}', que não existe.");
            }
            Paint(raw.top, ref look.Top); Paint(raw.side, ref look.Side); Paint(raw.water, ref look.Water);
            Paint(raw.sky, ref look.Sky); Paint(raw.fog, ref look.Fog); Paint(raw.zenith, ref look.Zenith);
            Paint(raw.sun, ref look.SunColor); Paint(raw.light, ref look.LightTint);
            Paint(raw.cloudColor, ref look.CloudColor); Paint(raw.cloudShade, ref look.CloudShade);
            Paint(raw.waterFoam, ref look.WaterFoam);
            Number(raw.fogStart, ref look.FogStart); Number(raw.fogEnd, ref look.FogEnd); Number(raw.dark, ref look.Dark);
            Number(raw.clouds, ref look.Clouds); Number(raw.stars, ref look.Stars); Number(raw.sunScale, ref look.SunScale);
            Number(raw.waterGlow, ref look.WaterGlow); Number(raw.waterWaves, ref look.WaterWaves); Number(raw.waterGlint, ref look.WaterGlint);

            var scenery = start.Scenery.Clone();
            if (Given(raw.trees)) scenery.Trees = Pieces(raw.trees, where);
            if (Given(raw.rocks)) scenery.Rocks = Pieces(raw.rocks, where);
            if (Given(raw.small)) scenery.Small = Pieces(raw.small, where);
            if (Given(raw.onWater)) scenery.OnWater = Pieces(raw.onWater, where);
            Number(raw.treeSize, ref scenery.TreeSize); Number(raw.rockSize, ref scenery.RockSize); Number(raw.smallSize, ref scenery.SmallSize);
            Count(raw.treesPer100, ref scenery.TreesPer100Cells); Count(raw.rocksPer100, ref scenery.RocksPer100Cells);
            Count(raw.smallPer100, ref scenery.SmallPer100Cells); Count(raw.waterPer100, ref scenery.WaterPer100Cells);
            if (!float.IsNaN(raw.skyClouds)) scenery.Clouds = raw.skyClouds > 0f;
            Paint(raw.cloudTint, ref scenery.CloudTint);
            Tint(raw.treeTint, ref scenery.TreeTint); Tint(raw.rockTint, ref scenery.RockTint); Tint(raw.smallTint, ref scenery.SmallTint);

            var def = new ThemeDef
            {
                Id = raw.id,
                Look = look,
                Scenery = scenery,
                Ground = Borrow(raw.ground, start, where, t => t.Ground).Clone(),
                Border = Borrow(raw.border, start, where, t => t.Border).Clone(),
                Particles = start.Particles,
                Ambience = start.Ambience,
                Music = start.Music,
                Water = start.Water,
                // Tema de pacote: a água segue o jeito do tema (brilho, ondas), como os biomas.
                OwnsWater = true,
            };
            Paint(raw.borderLow, ref def.Border.Low);
            Paint(raw.borderHigh, ref def.Border.High);
            if (Given(raw.particles))
            {
                var kept = new List<string>();
                var known = new List<string>(Ambient.Layers);
                foreach (var p in raw.particles)
                    if (known.Contains(p)) kept.Add(p);
                    else if (p == NoParticles) continue;
                    else Debug.LogWarning($"Bento: {where} pede as partículas '{p}', que não existem.");
                def.Particles = kept.ToArray();
            }
            if (!string.IsNullOrEmpty(raw.ambience))
            {
                if (Array.IndexOf(Bento.Core.Ambience.Sounds, raw.ambience) >= 0) def.Ambience = raw.ambience;
                else Debug.LogWarning($"Bento: {where} pede o som '{raw.ambience}', que não existe.");
            }
            if (Given(raw.music)) def.Music = raw.music;
            return def;
        }

        // O chão ou a borda de outro tema, pelo nome; vazio fica com o do tema de partida.
        private static T Borrow<T>(string name, ThemeDef start, string where, Func<ThemeDef, T> pick)
        {
            if (string.IsNullOrEmpty(name)) return pick(start);
            if (TryGet(name, out var other)) return pick(other);
            Debug.LogWarning($"Bento: {where} copia '{name}', que não é um tema.");
            return pick(start);
        }

        private static string[] Pieces(string[] names, string where)
        {
            var kept = new List<string>();
            foreach (var n in names)
                if (SceneryBuilder.Exists(n)) kept.Add(n);
                else Debug.LogWarning($"Bento: {where} cita a peça de cenário '{n}', que não existe.");
            return kept.ToArray();
        }

        // O Unity lê lista ausente como lista vazia: as duas querem dizer "fica com a do tema de partida".
        private static bool Given(string[] list) => list != null && list.Length > 0;

        /// <summary>Partícula "none": o tema não tem partícula nenhuma (lista vazia herdaria as do tema de partida).</summary>
        public const string NoParticles = "none";

        private static void Paint(string text, ref Color color)
        {
            if (StoryCatalog.TryColor(text, out var c)) color = c;
        }

        // Tom que multiplica a cor das peças de cenário; vazio fica com o do tema de partida.
        private static void Tint(string text, ref Color? tint)
        {
            if (StoryCatalog.TryColor(text, out var c)) tint = c;
        }

        private static void Number(float value, ref float field)
        {
            if (!float.IsNaN(value)) field = value;
        }

        private static void Count(int value, ref int field)
        {
            if (value >= 0) field = value;
        }

        [Serializable]
        private sealed class ThemesFile
        {
            public ThemeJson[] themes;
        }

        // Campo ausente não muda nada: cor vazia, número NaN e contagem -1 ficam com o tema de partida.
        [Serializable]
        private sealed class ThemeJson
        {
            public string id, from, hour;
            public string top, side, water, sky, fog, zenith, sun, light, cloudColor, cloudShade, waterFoam;
            public float fogStart = float.NaN, fogEnd = float.NaN, dark = float.NaN, clouds = float.NaN, stars = float.NaN;
            public float sunScale = float.NaN, waterGlow = float.NaN, waterWaves = float.NaN, waterGlint = float.NaN;
            public string[] trees, rocks, small, onWater;
            public float treeSize = float.NaN, rockSize = float.NaN, smallSize = float.NaN, skyClouds = float.NaN;
            public int treesPer100 = -1, rocksPer100 = -1, smallPer100 = -1, waterPer100 = -1;
            public string cloudTint, treeTint, rockTint, smallTint;
            public string ground, border, borderLow, borderHigh;
            public string[] particles;
            public string ambience;
            public string[] music;
        }
    }
}
