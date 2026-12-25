using UnityEngine;

namespace Bento.Core
{
    // Desenhos dos itens de uso do cartão 105: bota de mola, guarda-chuva, lanterna, bolha-escudo e skate.
    public static partial class Icons
    {
        // Bota vermelha em cima de uma mola amarela em zigue-zague.
        private static void SpringBootsIcon(Raster r)
        {
            var red = new Color(0.92f, 0.28f, 0.28f);
            var gold = new Color(1f, 0.82f, 0.2f);
            var steel = new Color(0.82f, 0.85f, 0.94f);
            r.Box(64, 14, 34, 6, 4, 0, steel);
            for (var i = 0; i < 4; i++)
            {
                var y = 22f + i * 11f;
                var left = i % 2 == 0;
                r.Capsule(new Vector2(left ? 38 : 90, y), new Vector2(left ? 90 : 38, y + 11f), 5f, gold);
            }
            r.Box(58, 96, 16, 24, 8, 0, red);
            r.Box(72, 80, 30, 13, 10, 0, red);
            r.Box(58, 114, 18, 5, 3, 0, Color.white);
        }

        // Guarda-chuva aberto: cúpula vermelha de gomos, cabo e gancho.
        private static void UmbrellaIcon(Raster r)
        {
            var red = new Color(0.95f, 0.3f, 0.3f);
            var cream = new Color(1f, 0.95f, 0.8f);
            var wood = new Color(0.6f, 0.4f, 0.2f);
            r.Circle(64, 62, 48, red);
            r.Box(64, 31, 62, 31, 0, 0, default, true);   // fica só a metade de cima
            foreach (var x in new[] { 32f, 64f, 96f })
                r.Circle(x, 62, 16f, default, true);      // os gomos da barra
            r.Ring(53, 22, 11, 8, wood);
            r.Box(53, 35, 22, 13, 0, 0, default, true);   // do aro fica só o gancho de baixo
            r.Capsule(new Vector2(64, 72), new Vector2(64, 22), 4f, wood);
            r.Capsule(new Vector2(47, 78), new Vector2(54, 100), 4f, cream);
            r.Capsule(new Vector2(81, 78), new Vector2(74, 100), 4f, cream);
            r.Circle(64, 112, 4f, cream);
        }

        // Lampião aceso: vidro amarelo com chama, tampa, base e alça, e raios em volta.
        private static void LanternIcon(Raster r)
        {
            var brass = new Color(0.95f, 0.68f, 0.18f);
            var glass = new Color(1f, 0.96f, 0.6f);
            var flame = new Color(1f, 0.55f, 0.12f);
            r.Ring(64, 100, 17, 6, brass);
            r.Box(64, 58, 27, 30, 12, 0, glass);
            r.SmoothPoly(new[] { new Vector2(52, 44), new Vector2(76, 44), new Vector2(64, 76) }, 3, flame);
            r.Box(64, 88, 30, 7, 4, 0, brass);
            r.Box(64, 26, 32, 8, 4, 0, brass);
            foreach (var s in new[] { -1f, 1f })
            {
                r.Capsule(new Vector2(64 + s * 40, 58), new Vector2(64 + s * 50, 58), 4f, glass);
                r.Capsule(new Vector2(64 + s * 38, 82), new Vector2(64 + s * 46, 90), 4f, glass);
                r.Capsule(new Vector2(64 + s * 38, 34), new Vector2(64 + s * 46, 26), 4f, glass);
            }
        }

        // Bolha azul com um escudo com estrela dentro.
        private static void ShieldIcon(Raster r)
        {
            var bubble = new Color(0.55f, 0.85f, 1f);
            var blue = new Color(0.25f, 0.5f, 0.95f);
            r.Ring(64, 64, 48, 8, bubble);
            r.Poly(new[]
            {
                new Vector2(40, 88), new Vector2(88, 88), new Vector2(88, 62), new Vector2(78, 42),
                new Vector2(64, 32), new Vector2(50, 42), new Vector2(40, 62),
            }, blue);
            r.Circle(64, 64, 11, Color.white);
            r.Circle(86, 96, 5, Color.white);
        }

        // Skate de lado: prancha vermelha de pontas viradas, duas rodas amarelas e riscos de vento.
        private static void SkateIcon(Raster r)
        {
            var deck = new Color(0.95f, 0.35f, 0.3f);
            var wheel = new Color(1f, 0.85f, 0.25f);
            var air = new Color(0.85f, 0.95f, 1f);
            r.Capsule(new Vector2(32, 60), new Vector2(96, 60), 8f, deck);
            r.Capsule(new Vector2(96, 60), new Vector2(108, 70), 8f, deck);
            r.Capsule(new Vector2(32, 60), new Vector2(20, 70), 8f, deck);
            r.Circle(40, 38, 13, wheel);
            r.Circle(88, 38, 13, wheel);
            r.Circle(40, 38, 4, Color.white);
            r.Circle(88, 38, 4, Color.white);
            r.Capsule(new Vector2(18, 100), new Vector2(54, 100), 4f, air);
            r.Capsule(new Vector2(30, 86), new Vector2(76, 86), 4f, air);
        }
    }
}
