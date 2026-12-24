using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// O que os testes de conteúdo sabem das historinhas: quais conferir e como a gravidade baixa, o jato
    /// e o chão que gruda mudam o pulo. Números de propósito abaixo do que o motor faz, para sobrar folga.
    /// </summary>
    internal static class ContentStories
    {
        /// <summary>As historinhas cujas fases o teste de alcance anda, uma por uma.</summary>
        public static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        // Gravidade 0,3: o pulo de 2,2 m vira uns 7 m de altura e uns 12 m de distância correndo.
        /// <summary>Degraus que o pulo lunar sobe.</summary>
        public const int LunarClimb = 4;
        /// <summary>Células de buraco que o pulo lunar cruza.</summary>
        public const int LunarGap = 3;
        // Jato de 22 m/s² por 2 s: pulo de uns 4,5 m de altura e mais de 10 m de distância.
        /// <summary>Degraus que o pulo com jato sobe.</summary>
        public const int JetClimb = 3;
        /// <summary>Células de buraco que o pulo com jato cruza.</summary>
        public const int JetGap = 3;
        /// <summary>Altura padrão do quique da gelatina, em metros (Bouncy).</summary>
        public const float BouncyHeight = 4f;

        /// <summary>Células dentro de alguma zona lowgravity (size=LxC em células ou radius em metros).</summary>
        public static HashSet<(int, int)> LowGravityCells(LevelDef def) => CellsOf(def, "lowgravity", "4x4", true);

        /// <summary>Células cobertas por chão que gruda (sticky).</summary>
        public static HashSet<(int, int)> StickyCells(LevelDef def) => CellsOf(def, "sticky", "2x2", false);

        /// <summary>A fase tem uma mochila a jato em algum lugar.</summary>
        public static bool HasJetpack(LevelDef def) => Pieces(def).Any(p => p.type == "jetpack");

        /// <summary>Todas as peças (legenda na grade e entidades) com posição em metros.</summary>
        public static IEnumerable<(string type, Params args, Vector3 at)> Pieces(LevelDef def)
        {
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                {
                    var ch = def.things[r][c];
                    var l = def.legend.FirstOrDefault(x => !string.IsNullOrEmpty(x.key) && x.key[0] == ch);
                    if (l != null) yield return (l.type, new Params(l.args), def.CellCenter(r, c));
                }
            foreach (var e in def.entities) yield return (e.type, new Params(e.args), new Vector3(e.x, e.y, e.z));
        }

        private static HashSet<(int, int)> CellsOf(LevelDef def, string type, string size, bool allowRadius)
        {
            var cells = new HashSet<(int, int)>();
            foreach (var p in Pieces(def).Where(p => p.type == type))
            {
                var radius = allowRadius ? p.args.GetFloat("radius", 0f) : 0f;
                var parts = p.args.GetString("size", size).ToLowerInvariant().Split('x');
                float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var w);
                float.TryParse(parts.Length > 1 ? parts[1] : "0", NumberStyles.Float, CultureInfo.InvariantCulture, out var l);
                if (w <= 0f || l <= 0f) { w = 2f; l = 2f; }
                for (var r = 0; r < def.Rows; r++)
                    for (var c = 0; c < def.Columns; c++)
                    {
                        var at = def.CellCenter(r, c);
                        float dx = at.x - p.at.x, dz = at.z - p.at.z;
                        var inside = radius > 0f
                            ? dx * dx + dz * dz <= radius * radius
                            : Mathf.Abs(dx) <= w * def.cell * 0.5f - 0.01f && Mathf.Abs(dz) <= l * def.cell * 0.5f - 0.01f;
                        if (inside) cells.Add((r, c));
                    }
            }
            return cells;
        }
    }
}
