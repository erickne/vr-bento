using UnityEngine;

namespace Bento.Core
{
    /// <summary>Desenhos do cartão 112 (barra de ferramentas): controle com o botão aceso, dedo, interruptor, gaveta e proibido.</summary>
    public static partial class Estilo
    {
        private static readonly Color PadBody = new Color(0.62f, 0.66f, 0.95f);
        private static readonly Color PadDim = new Color(0.78f, 0.8f, 0.92f);
        private static readonly Color Lit = new Color(1f, 0.82f, 0.2f);

        // O controle visto de frente. lit: 0 ombro esquerdo, 1 ombro direito, 2 gatilho direito, 3 botão de cima (os outros ficam apagados).
        private static void Controller(Raster r, int lit)
        {
            // Gatilhos atrás, ombros na frente, corpo no meio: o que está aceso é o que a criança aperta.
            r.Box(24, 104, 14, 12, 8, 0, lit == 2 ? PadDim : PadDim);
            r.Box(104, 104, 14, 12, 8, 0, lit == 2 ? Lit : PadDim);
            r.Box(26, 88, 24, 9, 8, 0, lit == 0 ? Lit : PadDim);
            r.Box(102, 88, 24, 9, 8, 0, lit == 1 ? Lit : PadDim);
            r.Box(64, 52, 56, 30, 22, 0, PadBody);
            r.Box(36, 50, 5, 14, 2, 0, Color.white);
            r.Box(36, 50, 14, 5, 2, 0, Color.white);
            r.Circle(92, 40, 7, new Color(1f, 0.5f, 0.5f));
            r.Circle(78, 52, 7, new Color(0.5f, 0.8f, 1f));
            r.Circle(106, 52, 7, new Color(0.6f, 0.9f, 0.6f));
            r.Circle(92, 64, 7, lit == 3 ? Lit : new Color(0.95f, 0.85f, 0.4f));
            if (lit == 3) r.Ring(92, 64, 12, 3, Color.white);
        }

        // Mãozinha de toque (desenhada em 256): o indicador aponta para cima e para a esquerda, os outros dedos ficam dobrados.
        // A ponta do dedo fica em (70, 188) para quem posiciona o desenho; o brilho do toque é do cartão, atrás do ícone.
        private static void Finger(Raster r)
        {
            var skin = new Color(1f, 0.95f, 0.9f);
            var tip = new Vector2(70f, 188f);
            // Palma, polegar e dedos dobrados.
            r.Box(150f, 80f, 56f, 48f, 26f, 0f, skin);
            r.Capsule(new Vector2(108f, 96f), new Vector2(86f, 76f), 17f, skin);
            r.Circle(122f, 138f, 22f, skin);
            r.Circle(152f, 142f, 22f, skin);
            r.Circle(182f, 134f, 20f, skin);
            // Indicador esticado.
            r.Capsule(new Vector2(112f, 118f), new Vector2(tip.x + 4f, tip.y - 6f), 19f, skin);
            // Lado da sombra e punho.
            r.Box(176f, 52f, 34f, 24f, 14f, 0f, new Color(0.9f, 0.8f, 0.78f));
        }

        // Interruptor de brinquedo: verde com a bolinha à direita, ou cinza com a bolinha à esquerda.
        private static void Switch(Raster r, bool on)
        {
            r.Box(64, 64, 52, 28, 28, 0, on ? new Color(0.3f, 0.82f, 0.45f) : new Color(0.62f, 0.6f, 0.7f));
            r.Circle(on ? 90 : 38, 64, 22, Color.white);
        }

        // Gaveta aberta: a ferramenta guardada.
        private static void Drawer(Raster r)
        {
            r.Box(64, 60, 52, 34, 10, 0, new Color(0.75f, 0.58f, 0.4f));
            r.Box(64, 74, 42, 14, 6, 0, new Color(0.55f, 0.4f, 0.28f));
            r.Box(64, 46, 16, 6, 4, 0, new Color(1f, 0.85f, 0.45f));
        }

        // Interrogação grande: "me explica".
        private static void Question(Raster r)
        {
            var c = Color.white;
            r.Ring(64, 80, 24, 12, c);
            r.Box(64, 56, 14, 14, 4, 0, new Color(0, 0, 0, 0), true);
            r.Capsule(new Vector2(78, 70), new Vector2(64, 50), 8, c);
            r.Capsule(new Vector2(64, 50), new Vector2(64, 38), 8, c);
            r.Circle(64, 16, 9, c);
        }

        // Oito deitado: "sem fim" (vidas à vontade no fácil).
        private static void Infinity(Raster r)
        {
            var c = new Color(0.3f, 0.85f, 0.45f);
            r.Ring(38, 64, 26, 12, c);
            r.Ring(90, 64, 26, 12, c);
        }

        // Risco vermelho em círculo: "não".
        private static void NoMark(Raster r)
        {
            var red = new Color(1f, 0.35f, 0.4f);
            r.Ring(64, 64, 46, 10, red);
            r.Capsule(new Vector2(32, 32), new Vector2(96, 96), 8, red);
        }

        // Sinal de menos vermelho: o quanto falta.
        private static void Minus(Raster r) => r.Capsule(new Vector2(22, 64), new Vector2(106, 64), 14, new Color(1f, 0.35f, 0.4f));

        // Brilhinho de quatro pontas: "novo".
        private static void Sparkle(Raster r)
        {
            var c = new Color(1f, 0.92f, 0.35f);
            r.Capsule(new Vector2(64, 10), new Vector2(64, 118), 9, c);
            r.Capsule(new Vector2(10, 64), new Vector2(118, 64), 9, c);
            r.Capsule(new Vector2(36, 36), new Vector2(92, 92), 5, c);
            r.Capsule(new Vector2(36, 92), new Vector2(92, 36), 5, c);
            r.Circle(64, 64, 22, c);
        }
    }
}
