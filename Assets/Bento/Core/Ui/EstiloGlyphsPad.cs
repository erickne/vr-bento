using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O controle visto de frente com as letras dos botões de rosto nas posições da tabela de agora (cartão 118).
    /// Uma peça acesa (A, B, X, Y, L1, R1, LT, RT, MOVE, START) e o resto apagado; sem peça acesa mostra tudo.
    /// As letras e as cores seguem a LETRA (A verde, B vermelho, X azul, Y amarelo), não a posição.
    /// </summary>
    public static partial class Estilo
    {
        private const int PadSize = 256;
        private static readonly Dictionary<string, Sprite> PadCache = new Dictionary<string, Sprite>();
        private static readonly Color PadHot = new Color(1f, 0.82f, 0.2f);
        private static readonly Color PadInk = new Color(0.16f, 0.09f, 0.24f);

        private static Color LabelColor(PadLabel l) =>
            l == PadLabel.A ? new Color(0.3f, 0.82f, 0.45f) : l == PadLabel.B ? new Color(1f, 0.4f, 0.45f)
            : l == PadLabel.X ? new Color(0.4f, 0.65f, 1f) : new Color(1f, 0.85f, 0.25f);

        private static Vector2 FaceAt(FacePos p) =>
            p == FacePos.South ? new Vector2(186f, 80f) : p == FacePos.East ? new Vector2(212f, 106f)
            : p == FacePos.West ? new Vector2(160f, 106f) : new Vector2(186f, 132f);

        /// <summary>O desenho do controle com a tabela dada. lit: "A","B","X","Y","L1","R1","LT","RT","MOVE","START" ou vazio (tudo aceso). letters falso esconde as letras (calibração).</summary>
        public static Sprite PadFace(PadMap map, string lit = "", bool letters = true)
        {
            var key = map.Code + "|" + lit + "|" + (letters ? 1 : 0);
            if (PadCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var r = new Raster(PadSize);
            var any = !string.IsNullOrEmpty(lit);
            // Ombros, gatilhos e analógico só acendem quando são a peça pedida; sem peça pedida ficam neutros.
            Color Part(string name, Color on) => any && lit == name ? on : Color.Lerp(on, new Color(0.8f, 0.82f, 0.92f), any ? 0.7f : 0.55f);
            var body = new Color(0.62f, 0.66f, 0.95f);
            r.Box(56, 186, 24, 10, 8, 0, Part("LT", PadHot));
            r.Box(200, 186, 24, 10, 8, 0, Part("RT", PadHot));
            r.Box(56, 168, 34, 10, 8, 0, Part("L1", PadHot));
            r.Box(200, 168, 34, 10, 8, 0, Part("R1", PadHot));
            r.Box(128, 108, 112, 56, 44, 0, body);
            // A peça acesa ganha um halo amarelo atrás.
            foreach (FacePos p in System.Enum.GetValues(typeof(FacePos)))
                if (any && lit == PadMap.Letter(map.LabelAt(p)).ToString()) r.Circle(FaceAt(p).x, FaceAt(p).y, 27, PadHot);
            r.Circle(78, 120, 22, Part("MOVE", PadHot));
            r.Circle(78, 120, 12, new Color(0.4f, 0.42f, 0.7f));
            var pad = Part("", new Color(0.95f, 0.95f, 1f));
            r.Box(104, 76, 6, 17, 3, 0, pad); r.Box(104, 76, 17, 6, 3, 0, pad);
            r.Circle(128, 112, 6, Part("START", PadHot));
            foreach (FacePos p in System.Enum.GetValues(typeof(FacePos)))
            {
                var at = FaceAt(p);
                var label = map.LabelAt(p);
                var c = letters ? LabelColor(label) : new Color(0.85f, 0.87f, 0.97f);
                r.Circle(at.x, at.y, 16, !any || lit == PadMap.Letter(label).ToString() ? c : Color.Lerp(c, new Color(0.8f, 0.82f, 0.92f), 0.7f));
            }
            r.Stylize(PadInk, 4.5f * PadSize / GlyphSize, 0.4f, 0.2f);
            // Depois do contorno: as letras ficam nítidas e a peça acesa ganha um aro branco.
            foreach (FacePos p in System.Enum.GetValues(typeof(FacePos)))
            {
                var at = FaceAt(p);
                var label = map.LabelAt(p);
                var isLit = any && lit == PadMap.Letter(label).ToString();
                if (isLit) r.Ring(at.x, at.y, 26, 5, Color.white);
                if (letters) PadLetter(r, label, at.x, at.y, isLit || !any ? PadInk : new Color(0.3f, 0.3f, 0.45f));
            }
            if (lit == "MOVE") r.Ring(78, 120, 29, 5, Color.white);
            var tex = r.ToTexture();
            tex.name = "Pad_" + key;
            // Recorta o miolo (o controle é mais largo que alto): use PadSize para a caixa com a proporção certa.
            var sprite = Sprite.Create(tex, new Rect(0, PadCropY, PadSize, PadCropH), new Vector2(0.5f, 0.5f), 100f * PadSize / GlyphSize);
            sprite.name = tex.name;
            PadCache[key] = sprite;
            return sprite;
        }

        private const int PadCropY = 36, PadCropH = 176;

        /// <summary>A caixa (largura, altura) com a proporção do desenho do controle.</summary>
        public static Vector2 PadBox(float width) => new Vector2(width, width * PadCropH / PadSize);

        /// <summary>Uma letra grande A, B, X ou Y, em traços, para os pictogramas (a única "escrita" permitida: uma letra num botão).</summary>
        public static Sprite PadLetterSprite(PadLabel label)
        {
            var key = "letter|" + label;
            if (PadCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var r = new Raster(PadSize);
            PadLetter(r, label, 128f, 128f, Color.white, 80f, 14f);
            var tex = r.ToTexture();
            tex.name = "Letter_" + label;
            var sprite = Sprite.Create(tex, new Rect(0, 0, PadSize, PadSize), new Vector2(0.5f, 0.5f), 100f * PadSize / GlyphSize);
            PadCache[key] = sprite;
            return sprite;
        }

        // Letras de traços retos: legíveis em qualquer tamanho. h é a meia-altura; t, a espessura do traço.
        private static void PadLetter(Raster r, PadLabel l, float cx, float cy, Color c, float h = 8f, float t = 2.4f)
        {
            var w = h * 0.75f;
            void Line(float x0, float y0, float x1, float y1) => r.Capsule(new Vector2(cx + x0, cy + y0), new Vector2(cx + x1, cy + y1), t * 0.5f, c);
            switch (l)
            {
                case PadLabel.A:
                    Line(-w, -h, 0, h); Line(w, -h, 0, h); Line(-w * 0.55f, -h * 0.25f, w * 0.55f, -h * 0.25f); break;
                case PadLabel.B:
                    Line(-w, -h, -w, h); Line(-w, h, w * 0.6f, h); Line(-w, 0, w * 0.6f, 0); Line(-w, -h, w * 0.6f, -h);
                    Line(w * 0.6f, h, w, h * 0.5f); Line(w, h * 0.5f, w * 0.6f, 0); Line(w * 0.6f, 0, w, -h * 0.5f); Line(w, -h * 0.5f, w * 0.6f, -h); break;
                case PadLabel.X:
                    Line(-w, -h, w, h); Line(-w, h, w, -h); break;
                default:
                    Line(-w, h, 0, 0); Line(w, h, 0, 0); Line(0, 0, 0, -h); break;
            }
        }
    }
}
