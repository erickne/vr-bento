using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Muralha: corpo maciço com passarela em cima e ameias dos dois lados (paredes invisíveis seguram a criança).
    /// Corre ao longo de x local; o lado de dentro é +z. Args: length (m), h (m), access=none|stairs|ladder,
    /// gaps (posições x de vãos no parapeito de dentro, para elevador ou escada: "2,-4"), look.
    /// </summary>
    public sealed class CastleWall : CastlePiece
    {
        /// <summary>Espessura da muralha, em metros.</summary>
        public const float ThickM = 3.4f;
        /// <summary>Largura do vão no parapeito de dentro, em metros.</summary>
        public const float GapM = 2.6f;
        private const float SlitEveryM = 4f;   // seteiras na face de fora

        /// <summary>Comprimento, em metros.</summary>
        public float Length { get; private set; }
        /// <summary>Altura da passarela, em metros.</summary>
        public float Height { get; private set; }

        protected override void Make(Params args)
        {
            Length = Mathf.Max(3f, args.GetFloat("length", 12f));
            Height = Mathf.Max(2f, args.GetFloat("h", 2f * CastleKit.StoreyM));
            var access = args.GetString("access", "none").ToLowerInvariant();
            var gaps = new System.Collections.Generic.List<float>();
            foreach (var t in args.GetString("gaps", "").Split(','))
                if (float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)) gaps.Add(x);

            var half = Length * 0.5f;
            var h = Height;
            var g = Site.Group("Body", Vector3.zero);
            Site.See().Add(g, false);
            // Cartão 114: o corpo da parede termina 2 cm abaixo do beiral e o beiral sobe 8 a 26 mm (por parede) sobre o colisor:
            // o topo da parede, o do beiral, o da torre vizinha e o da parede do canto deixam de ficar na mesma altura.
            Site.Solid(new Vector3(0f, h * 0.5f, 0f), new Vector3(Length, h, ThickM));
            Site.Cube(new Vector3(0f, (h - 0.02f) * 0.5f, 0f), new Vector3(Length, h - 0.02f, ThickM), Style.Wall, 0f, g);
            var eaveLift = 0.008f + 0.006f * (Site.WallSeq++ % 4);
            // Rodapé e beiral saem da parede: são firmes (antes o rodapé de 0,7 m era só desenho e a criança entrava nele).
            Site.Block(new Vector3(0f, 0.35f, 0f), new Vector3(Length, 0.7f, ThickM + 0.5f), Style.Trim, 0f, g);
            Site.Solid(new Vector3(0f, h - 0.25f, 0f), new Vector3(Length, 0.5f, ThickM + 0.3f));
            Site.Cube(new Vector3(0f, h - 0.25f + eaveLift, 0f), new Vector3(Length + 0.04f, 0.5f, ThickM + 0.3f), Style.Trim, 0f, g);
            Site.Cube(new Vector3(0f, h + 0.01f, 0f), new Vector3(Length, 0.04f, ThickM - 0.8f), Style.Floor, 0f, g);
            var slits = Mathf.FloorToInt(Length / SlitEveryM);
            for (var i = 0; i < slits; i++)
            {
                var x = (i + 0.5f) * Length / slits - half;
                Site.Cube(new Vector3(x, h * 0.55f, -ThickM * 0.5f), new Vector3(0.45f, 1.1f, 0.1f), Style.Window, 0f, g);
                Site.Cube(new Vector3(x, h * 0.55f, ThickM * 0.5f), new Vector3(0.45f, 1.1f, 0.1f), Style.Window, 0f, g);
            }
            Site.Pad(new Vector3(0f, h, 0f), Length, ThickM - 0.8f, "walkway");
            // Pontas: a passarela continua na peça vizinha (torre, portão, outra muralha).
            Site.Link(new Vector3(-half + 0.6f, h, 0f), new Vector3(-half - 0.6f, h, 0f), true, "wallend");
            Site.Link(new Vector3(half - 0.6f, h, 0f), new Vector3(half + 0.6f, h, 0f), true, "wallend");

            var outerZ = -ThickM * 0.5f + CastleKit.ParapetThickM * 0.5f;
            var innerZ = ThickM * 0.5f - CastleKit.ParapetThickM * 0.5f;
            CastleParts.Parapet(Site, new Vector3(-half, h, outerZ), new Vector3(half, h, outerZ), h, g, true, Style.Wall);

            if (access == "stairs")
            {
                var run = Mathf.RoundToInt(h / CastleKit.StepRiseM) * CastleParts.TreadM;
                var x0 = Mathf.Max(-half + 0.5f, half - 2.5f - run);
                var z = ThickM * 0.5f + 0.8f;
                var top = CastleParts.Stairs(Site, new Vector3(x0, 0f, z), 90f, h, 1.5f, Style.Trim, g);
                var landing = new Vector3(top.x + 1f, h, z);
                CastleParts.Floor(Site, landing, 2f, 1.6f, Style.Floor, g, "landing");
                Site.Block(new Vector3(landing.x, h * 0.5f - 0.15f, z), new Vector3(2f, h - 0.3f, 1.6f), Style.Trim, 0f, g);
                CastleParts.Rail(Site, new Vector3(top.x, h, z + 0.8f), new Vector3(top.x + 2f, h, z + 0.8f), h, g, Style.Wood);
                CastleParts.Rail(Site, new Vector3(top.x + 2f, h, z + 0.8f), new Vector3(top.x + 2f, h, z - 0.8f), h, g, Style.Wood);
                Site.Link(landing, new Vector3(landing.x, h, 0.4f), true, "landing");
                gaps.Add(landing.x);
            }
            else if (access == "ladder")
            {
                CastleParts.Ladder(Site, new Vector3(0f, 0f, ThickM * 0.5f + 0.05f), 180f, h);
                gaps.Add(0f);
            }

            // Parapeito de dentro, com vãos onde chegam escada, escada de mão ou elevador.
            gaps.Sort();
            var from = -half;
            foreach (var x in gaps)
            {
                var a = Mathf.Clamp(x - GapM * 0.5f, -half, half);
                CastleParts.Parapet(Site, new Vector3(from, h, innerZ), new Vector3(a, h, innerZ), h, g, false, Style.Wall);
                from = Mathf.Clamp(x + GapM * 0.5f, -half, half);
            }
            CastleParts.Parapet(Site, new Vector3(from, h, innerZ), new Vector3(half, h, innerZ), h, g, false, Style.Wall);

            Site.Walk(new Vector3(-half + 0.8f, h, 0f));
            Site.Walk(new Vector3(half - 0.8f, h, 0f));
        }
    }
}
