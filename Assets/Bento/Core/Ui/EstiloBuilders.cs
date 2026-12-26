using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Os blocos de montar do <see cref="Estilo"/>: painel, pílula, botão redondo, barra, anel, selo de número e ícone trancado.</summary>
    public static partial class Estilo
    {
        private static Font _font;

        /// <summary>A fonte da interface (só números, então qualquer uma serve).</summary>
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        /// <summary>Um botão redondo montado: fundo, ícone, o Button e o efeito de aperto.</summary>
        public sealed class Btn
        {
            /// <summary>Retângulo do botão.</summary>
            public RectTransform Root;
            /// <summary>O disco de fundo.</summary>
            public Image Back;
            /// <summary>O desenho em cima.</summary>
            public Image Icon;
            /// <summary>O Button (toque e joystick).</summary>
            public Button Button;
            /// <summary>O aperto e o respiro de foco.</summary>
            public PressFx Fx;
            /// <summary>O aro amarelo de foco do joystick.</summary>
            public Image FocusRing;

            /// <summary>Liga ou desliga o foco do joystick (aro amarelo e respiro).</summary>
            public void SetFocus(bool on)
            {
                Fx.Focused = on;
                FocusRing.gameObject.SetActive(on);
            }
        }

        /// <summary>Uma barra de progresso: trilho fundo e enchimento brilhante que anda até o valor.</summary>
        public sealed class Bar
        {
            /// <summary>Retângulo do trilho.</summary>
            public RectTransform Root;
            /// <summary>O trilho.</summary>
            public Image Track;
            /// <summary>O enchimento (some com valor 0).</summary>
            public Image Fill;
            /// <summary>Valor mostrado agora, 0 a 1 (anda até o alvo).</summary>
            public float Shown;
            /// <summary>Valor pedido, 0 a 1.</summary>
            public float Target;
            private float _width, _height;

            internal void Init(float width, float height) { _width = width; _height = height; }

            /// <summary>Troca a cor do enchimento (o desenho tem a altura exata da barra, então não estica).</summary>
            public void SetColor(Color c) => Fill.sprite = SpriteBarFill(c, _height - BarInset * 2f);

            /// <summary>Pede um valor; <paramref name="instant"/> pula a animação.</summary>
            public void Set(float value, bool instant = false)
            {
                Target = Mathf.Clamp01(value);
                if (instant) { Shown = Target; Apply(); }
            }

            /// <summary>Anda um passo até o alvo (chamado a cada quadro por quem usa a barra).</summary>
            public void Tick(float dt)
            {
                if (Mathf.Approximately(Shown, Target)) return;
                Shown = Mathf.MoveTowards(Shown, Target, dt / BarSeconds);
                Apply();
            }

            private void Apply()
            {
                var show = Shown > 0.001f;
                if (Fill.gameObject.activeSelf != show) Fill.gameObject.SetActive(show);
                if (!show) return;
                // Nunca mais estreito que a altura: a pílula continua redonda.
                var inner = _height - BarInset * 2f;
                Fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(inner, (_width - BarInset * 2f) * Shown), inner);
            }
        }

        /// <summary>Um anel que enche (recarga, tanque, tempo): trilho e enchimento radial.</summary>
        public sealed class Gauge
        {
            /// <summary>Retângulo do anel.</summary>
            public RectTransform Root;
            /// <summary>O trilho escuro.</summary>
            public Image Track;
            /// <summary>O enchimento radial.</summary>
            public Image Fill;

            /// <summary>Quanto está cheio, 0 a 1.</summary>
            public void Set(float value) => Fill.fillAmount = Mathf.Clamp01(value);
            /// <summary>Muda a cor do enchimento.</summary>
            public void SetColor(Color c) => Fill.color = c;
        }

        /// <summary>Selo com um número, redondo, para contar coisas.</summary>
        public sealed class Badge
        {
            /// <summary>O fundo.</summary>
            public Image Back;
            /// <summary>O número.</summary>
            public Text Number;
            /// <summary>Troca o número.</summary>
            public void Set(int value) => Number.text = value.ToString();
        }

        /// <summary>Texto em negrito, branco, com contorno escuro (só para números).</summary>
        public static Text Number(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            int fontSize = NumberMid, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var text = UiKit.Anchored(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = fontSize;
            text.color = color ?? Color.white;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = WithAlpha(Ink, 0.95f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            return text;
        }

        private static Image Sliced(string name, Transform parent, Sprite sprite, Color tint, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = UiKit.Picture(name, parent, sprite, anchor, pivot, position, size);
            image.type = Image.Type.Sliced;
            image.color = tint;
            return image;
        }

        /// <summary>Painel de cantos redondos, contorno escuro e brilho. <paramref name="alpha"/> menor que 1 deixa ver o jogo por trás.</summary>
        public static Image Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float alpha = 1f) =>
            Sliced(name, parent, SpritePanel(color), WithAlpha(Color.white, alpha), anchor, pivot, position, size);

        /// <summary>Pílula (cantos totalmente redondos) com brilho.</summary>
        public static Image Pill(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float alpha = 1f) =>
            Sliced(name, parent, SpritePill(color), WithAlpha(Color.white, alpha), anchor, pivot, position, size);

        /// <summary>Trilho fundo (para barras).</summary>
        public static Image Well(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size) =>
            Sliced(name, parent, SpriteWell(WellColor), Color.white, anchor, pivot, position, size);

        /// <summary>Botão redondo com ícone. <paramref name="icon"/> é um nome de <see cref="Glyph"/>.</summary>
        public static Btn Button(Transform parent, string name, Color color, string icon, Vector2 anchor, Vector2 pivot, Vector2 position, float diameter, float iconScale = 0.6f)
        {
            var back = UiKit.Picture(name, parent, SpriteDisc(color), anchor, pivot, position, new Vector2(diameter, diameter));
            back.raycastTarget = true;
            // O desenho tem sombra embaixo: o ícone sobe um tico para ficar no meio do corpo.
            var iconImage = UiKit.Picture("Icon", back.transform, Glyph(icon), Mid, Mid, new Vector2(0f, diameter * 0.025f), Vector2.one * diameter * iconScale);
            var button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            var fx = back.gameObject.AddComponent<PressFx>();
            var ring = UiKit.Picture("Focus", back.transform, SpriteRing(10f), Mid, Mid, new Vector2(0f, diameter * 0.02f), Vector2.one * diameter * 1.2f);
            ring.color = Accent;
            ring.gameObject.SetActive(false);
            return new Btn { Root = back.rectTransform, Back = back, Icon = iconImage, Button = button, Fx = fx, FocusRing = ring };
        }

        /// <summary>Barra de progresso: trilho fundo e enchimento brilhante da cor dada.</summary>
        public static Bar ProgressBar(Transform parent, string name, Color fill, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            // Só três alturas (pequena, média, grande): a mais perto da pedida. O desenho tem a altura exata, então nada estica.
            var h = Mathf.Abs(size.y - BarSmall) <= Mathf.Abs(size.y - BarMedium) && Mathf.Abs(size.y - BarSmall) <= Mathf.Abs(size.y - BarLarge) ? BarSmall
                : Mathf.Abs(size.y - BarMedium) <= Mathf.Abs(size.y - BarLarge) ? BarMedium : BarLarge;
            size = new Vector2(Mathf.Max(size.x, h * 2f), h);
            var track = UiKit.Picture(name, parent, SpriteBarTrack(h), anchor, pivot, position, size);
            track.type = Image.Type.Sliced;
            track.raycastTarget = false;
            var inner = h - BarInset * 2f;
            var fillImage = UiKit.Picture("Fill", track.transform, SpriteBarFill(fill, inner), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(BarInset, 0f), new Vector2(inner, inner));
            fillImage.type = Image.Type.Sliced;
            fillImage.raycastTarget = false;
            var bar = new Bar { Root = track.rectTransform, Track = track, Fill = fillImage };
            bar.Init(size.x, size.y);
            bar.Set(0f, true);
            return bar;
        }

        /// <summary>Anel que enche: trilho escuro e enchimento radial a partir do alto, sentido horário.</summary>
        public static Gauge RingGauge(Transform parent, string name, Color fill, Vector2 anchor, Vector2 pivot, Vector2 position, float diameter, float thickness = StrokeRing)
        {
            var ring = SpriteRing(thickness);
            var track = UiKit.Picture(name, parent, ring, anchor, pivot, position, new Vector2(diameter, diameter));
            track.color = WithAlpha(WellColor, 0.85f);
            var fillImage = UiKit.Picture("Fill", track.transform, ring, Mid, Mid, Vector2.zero, new Vector2(diameter, diameter));
            fillImage.color = fill;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Radial360;
            fillImage.fillOrigin = (int)Image.Origin360.Top;
            fillImage.fillClockwise = true;
            fillImage.fillAmount = 1f;
            return new Gauge { Root = track.rectTransform, Track = track, Fill = fillImage };
        }

        /// <summary>Selo redondo com número (por exemplo "3" de três chances).</summary>
        public static Badge NumberBadge(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, float diameter, int value)
        {
            var back = UiKit.Picture(name, parent, SpriteDisc(color), anchor, pivot, position, new Vector2(diameter, diameter));
            var text = Number(back.transform, "Number", Mid, Mid, new Vector2(0f, diameter * 0.03f), Vector2.one * diameter, Mathf.RoundToInt(diameter * 0.55f));
            text.text = value.ToString();
            return new Badge { Back = back, Number = text };
        }

        /// <summary>Ícone que ainda não se tem: silhueta lilás com um cadeadinho no canto.</summary>
        public static Image LockedIcon(Transform parent, string name, string icon, Vector2 anchor, Vector2 pivot, Vector2 position, float size)
        {
            var shape = UiKit.Picture(name, parent, Glyph(icon), anchor, pivot, position, Vector2.one * size);
            shape.color = new Color(0.36f, 0.3f, 0.5f, 0.95f);
            UiKit.Picture("Lock", shape.transform, Glyph("lock"), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(size * 0.08f, -size * 0.04f), Vector2.one * size * 0.5f);
            return shape;
        }
    }
}
