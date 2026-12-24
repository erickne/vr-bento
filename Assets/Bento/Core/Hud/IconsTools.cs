using UnityEngine;

namespace Bento.Core
{
    // Desenhos dos itens de uso do cinto (armas de brinquedo e disco), no mesmo estilo dos outros ícones.
    public static partial class Icons
    {
        // Pistola de gelo: corpo azul, cano claro e um floco na ponta.
        private static void IceGun(Raster r)
        {
            var body = new Color(0.3f, 0.62f, 0.95f);
            var light = new Color(0.78f, 0.94f, 1f);
            r.Box(52, 64, 30, 14, 6, 0, body);
            r.Box(40, 40, 9, 18, 4, -12, body);
            r.Box(84, 66, 12, 7, 3, 0, light);
            foreach (var a in new[] { 0f, 60f, 120f })
                r.Box(102, 66, 11, 3, 1.5f, a, Color.white);
            r.Circle(102, 66, 4, light);
        }

        // Bumerangue em "V" laranja com faixas.
        private static void Boomerang(Raster r)
        {
            var wood = new Color(0.98f, 0.6f, 0.18f);
            var stripe = new Color(0.95f, 0.3f, 0.3f);
            r.Capsule(new Vector2(28, 92), new Vector2(64, 40), 14, wood);
            r.Capsule(new Vector2(64, 40), new Vector2(102, 92), 14, wood);
            r.Capsule(new Vector2(40, 75), new Vector2(46, 66), 4, stripe);
            r.Capsule(new Vector2(88, 75), new Vector2(82, 66), 4, stripe);
        }

        // Bola de tinta com respingos coloridos.
        private static void PaintBall(Raster r)
        {
            r.Circle(60, 64, 34, new Color(0.85f, 0.3f, 0.85f));
            r.Circle(48, 74, 10, new Color(1f, 0.85f, 0.25f));
            r.Circle(74, 52, 8, new Color(0.3f, 0.85f, 0.45f));
            r.Circle(104, 92, 9, new Color(0.85f, 0.3f, 0.85f));
            r.Circle(106, 40, 7, new Color(1f, 0.85f, 0.25f));
            r.Circle(20, 30, 6, new Color(0.3f, 0.85f, 0.45f));
        }

        // Soprador: ventilador num cabo, com três riscos de vento.
        private static void Blower(Raster r)
        {
            var green = new Color(0.4f, 0.82f, 0.55f);
            var air = new Color(0.85f, 0.95f, 1f);
            r.Box(34, 40, 8, 24, 4, -20, green);
            r.Circle(46, 72, 26, green);
            r.Circle(46, 72, 10, Color.white);
            r.Capsule(new Vector2(82, 92), new Vector2(112, 96), 4, air);
            r.Capsule(new Vector2(84, 72), new Vector2(118, 72), 4, air);
            r.Capsule(new Vector2(82, 52), new Vector2(112, 48), 4, air);
        }

        // Disco voador: cúpula azul em cima de um prato cinza com luzinhas.
        private static void SaucerIcon(Raster r)
        {
            r.Circle(64, 72, 24, new Color(0.45f, 0.75f, 1f));
            r.Box(64, 58, 54, 12, 12, 0, new Color(0.78f, 0.8f, 0.86f));
            r.Circle(30, 58, 5, new Color(1f, 0.35f, 0.35f));
            r.Circle(64, 54, 5, new Color(1f, 0.85f, 0.25f));
            r.Circle(98, 58, 5, new Color(0.35f, 1f, 0.45f));
        }
    }
}
