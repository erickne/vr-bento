using UnityEngine;

namespace Bento.Core
{
    // Desenhos dos desafios do cartão 123: corrida de argolas, fuga da pedra, perseguição do ladrão, defesa da fogueira,
    // alvos de bolha e resgate das gaiolas.
    public static partial class Icons
    {
        // Argola amarela brilhante com riscos de velocidade saindo para a esquerda.
        private static void RaceIcon(Raster r)
        {
            var gold = new Color(1f, 0.82f, 0.18f);
            var shine = new Color(1f, 0.97f, 0.7f);
            var blue = new Color(0.35f, 0.7f, 1f);
            r.Capsule(new Vector2(18, 82), new Vector2(38, 82), 5f, blue);
            r.Capsule(new Vector2(22, 62), new Vector2(40, 62), 5f, blue);
            r.Capsule(new Vector2(18, 42), new Vector2(38, 42), 5f, blue);
            r.Ring(78, 62, 32, 12, gold);
            r.Ring(78, 62, 32, 4, shine);
            foreach (var a in new[] { 40f, 160f, 280f })
            {
                var rad = a * Mathf.Deg2Rad;
                r.Circle(78 + Mathf.Cos(rad) * 32, 62 + Mathf.Sin(rad) * 32, 5f, Color.white);
            }
        }

        // Pedra cinza redonda rolando, com riscos atrás e pedrinhas pulando.
        private static void EscapeIcon(Raster r)
        {
            var rock = new Color(0.62f, 0.6f, 0.66f);
            var dark = new Color(0.42f, 0.4f, 0.48f);
            var dust = new Color(0.86f, 0.74f, 0.55f);
            r.Capsule(new Vector2(16, 80), new Vector2(30, 80), 5f, dust);
            r.Capsule(new Vector2(14, 58), new Vector2(26, 58), 5f, dust);
            r.Capsule(new Vector2(16, 36), new Vector2(30, 36), 5f, dust);
            r.Circle(74, 62, 38, rock);
            r.Circle(62, 76, 8, dark);
            r.Circle(90, 70, 6, dark);
            r.Circle(78, 46, 10, dark);
            r.Box(66, 20, 48, 5, 3, 0, new Color(0.55f, 0.4f, 0.25f));
            r.Circle(36, 102, 7, rock);
            r.Circle(22, 110, 5, rock);
        }

        // Mão aberta pegando uma engrenagem que voa.
        private static void ChaseIcon(Raster r)
        {
            var skin = new Color(1f, 0.8f, 0.62f);
            var orange = new Color(1f, 0.55f, 0.1f);
            for (var i = 0; i < 6; i++)
            {
                var rad = i * 60f * Mathf.Deg2Rad;
                r.Box(84 + Mathf.Cos(rad) * 22, 84 + Mathf.Sin(rad) * 22, 6, 7, 3, i * 60f - 90f, orange);
            }
            r.Circle(84, 84, 19, orange);
            r.Circle(84, 84, 7, default, true);
            r.Box(42, 42, 24, 22, 12, 0, skin);
            foreach (var x in new[] { 26f, 38f, 50f, 62f })
                r.Capsule(new Vector2(x, 56), new Vector2(x + 6, 78), 6f, skin);
            r.Capsule(new Vector2(24, 36), new Vector2(17, 54), 6f, skin);
        }

        // Fogueira acesa atrás de um escudo azul.
        private static void DefendIcon(Raster r)
        {
            var wood = new Color(0.6f, 0.38f, 0.2f);
            var flame = new Color(1f, 0.5f, 0.12f);
            var core = new Color(1f, 0.86f, 0.3f);
            var shield = new Color(0.35f, 0.62f, 1f);
            r.Capsule(new Vector2(30, 22), new Vector2(98, 34), 7f, wood);
            r.Capsule(new Vector2(30, 34), new Vector2(98, 22), 7f, wood);
            r.SmoothPoly(new[] { new Vector2(38, 36), new Vector2(90, 36), new Vector2(80, 86), new Vector2(64, 116), new Vector2(48, 86) }, 4, flame);
            r.SmoothPoly(new[] { new Vector2(52, 38), new Vector2(76, 38), new Vector2(64, 82) }, 3, core);
            r.SmoothPoly(new[] { new Vector2(84, 84), new Vector2(112, 84), new Vector2(112, 60), new Vector2(98, 44), new Vector2(84, 60) }, 3, shield);
            r.Capsule(new Vector2(98, 56), new Vector2(98, 76), 3f, Color.white);
        }
    
        // Alvo redondo vermelho e branco com uma bolha azul chegando.
        private static void TargetsIcon(Raster r)
        {
            var red = new Color(0.95f, 0.25f, 0.25f);
            var bubble = new Color(0.55f, 0.85f, 1f);
            r.Circle(74, 70, 38, red);
            r.Circle(74, 70, 28, Color.white);
            r.Circle(74, 70, 18, red);
            r.Circle(74, 70, 8, Color.white);
            r.Circle(30, 34, 16, bubble);
            r.Circle(25, 40, 5, Color.white);
        }

        // Gaiola aberta (grade de pé, porta caída) com um coraçãozinho saindo.
        private static void RescueIcon(Raster r)
        {
            var bars = new Color(0.55f, 0.5f, 0.6f);
            var roof = new Color(0.75f, 0.45f, 0.25f);
            var heart = new Color(1f, 0.35f, 0.5f);
            r.Box(60, 22, 44, 5, 3, 0, roof);
            r.Box(48, 94, 34, 6, 3, 0, roof);
            foreach (var x in new[] { 24f, 40f, 56f })
                r.Capsule(new Vector2(x, 28), new Vector2(x, 88), 3.5f, bars);
            r.Capsule(new Vector2(72, 26), new Vector2(98, 40), 3.5f, bars);
            r.Circle(88, 84, 9, heart);
            r.Circle(102, 84, 9, heart);
            r.SmoothPoly(new[] { new Vector2(80, 80), new Vector2(110, 80), new Vector2(95, 62) }, 3, heart);
        }
    }
}
