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

        // Dedo apontando para baixo com ondinhas de toque: "toque aqui".
        private static void Finger(Raster r)
        {
            var skin = new Color(0.99f, 0.8f, 0.65f);
            r.Box(64, 38, 28, 24, 12, 0, skin);
            r.Capsule(new Vector2(64, 110), new Vector2(64, 58), 11, skin);
            r.Ring(64, 24, 22, 4, new Color(1f, 1f, 1f, 0.9f));
            r.Ring(64, 24, 34, 3, new Color(1f, 1f, 1f, 0.55f));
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
    }
}
