using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

namespace Bento.Core
{
    /// <summary>Ajudantes comuns às telas de menu (título e área dos pais).</summary>
    public static class MenuKit
    {
        // ===== Identidade das telas fora do jogo: cores, medidas e peças, num lugar só =====
        // (o cartão 109 cria Estilo.cs; quando existir, é só apontar estas constantes para lá.)

        /// <summary>Altura da tela de referência (px). A largura vem do aparelho: 1440 no iPad 4:3 até 2340 no 21:9.</summary>
        public const float ReferenceHeightPx = 1080f;
        /// <summary>Folga entre a borda da tela (área segura) e os botões de canto.</summary>
        public const float MarginPx = 56f;
        /// <summary>Espaço comum entre botões e quadrinhos.</summary>
        public const float GapPx = 28f;
        /// <summary>Botão redondo comum (toque mínimo é 88 px).</summary>
        public const float OrbPx = 120f;
        /// <summary>Botão redondo importante.</summary>
        public const float OrbBigPx = 150f;
        /// <summary>Quanto do botão o desenho de dentro ocupa.</summary>
        public const float IconFill = 0.6f;
        /// <summary>Menor lado de qualquer coisa tocável.</summary>
        public const float TouchMinPx = 88f;
        /// <summary>Quanto da altura do botão a sombra de baixo mostra.</summary>
        public const float DepthPx = 9f;

        public static readonly Color Ink = new Color(0.16f, 0.1f, 0.3f);
        public static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Green = new Color(0.3f, 0.8f, 0.4f);
        public static readonly Color Blue = new Color(0.3f, 0.55f, 0.95f);
        public static readonly Color Purple = new Color(0.55f, 0.4f, 0.85f);
        public static readonly Color Red = new Color(0.95f, 0.42f, 0.35f);
        public static readonly Color Orange = new Color(1f, 0.6f, 0.2f);
        public static readonly Color Cream = new Color(1f, 0.96f, 0.84f);
        public static readonly Color Slate = new Color(0.36f, 0.4f, 0.55f);
        public static readonly Color White = new Color(1f, 1f, 1f, 0.92f);
        /// <summary>Fundo das telas: degradê da noite de cima (escuro) para a de baixo (violeta).</summary>
        public static readonly Color NightTop = new Color(0.04f, 0.06f, 0.2f);
        public static readonly Color NightBottom = new Color(0.17f, 0.13f, 0.42f);
        /// <summary>Painel escuro (área dos pais, quadros).</summary>
        public static readonly Color PanelDark = new Color(0.14f, 0.12f, 0.26f, 0.98f);

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Dictionary<(Color, Color), Texture2D> Gradients = new Dictionary<(Color, Color), Texture2D>();

        /// <summary>Tamanho do canvas em px de referência (altura 1080; a largura segue o aparelho).</summary>
        public static Vector2 CanvasSize()
        {
            var aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            return new Vector2(ReferenceHeightPx * Mathf.Max(1f, aspect), ReferenceHeightPx);
        }

        /// <summary>Retângulo da área segura (sem entalhe nem barra de baixo) dentro do pai, que ocupa a tela toda.</summary>
        public static RectTransform SafeArea(string name, Transform parent)
        {
            var rt = Stretch(name, parent);
            var safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return rt;
            rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            return rt;
        }

        /// <summary>Botão redondo de brinquedo: cara colorida, sombra de baixo, brilho e amassadinho ao apertar. Devolve a cara (ponha o Button nela).</summary>
        public static Image Orb(string name, Transform parent, Vector2 anchor, Vector2 position, float size, Color face, string icon = null,
            float turn = 0f, Color? iconColor = null)
        {
            var image = UiKit.Picture(name, parent, Icons.Get("circle"), anchor, Center, position, new Vector2(size, size));
            image.color = face;
            image.raycastTarget = true;
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.55f);
            shadow.effectDistance = new Vector2(0f, -DepthPx);
            var shine = UiKit.Picture("Shine", image.transform, Icons.Get("circle"), Center, Center, new Vector2(-size * 0.17f, size * 0.2f),
                new Vector2(size * 0.42f, size * 0.26f));
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            shine.color = new Color(1f, 1f, 1f, 0.38f);
            if (!string.IsNullOrEmpty(icon))
            {
                var picture = UiKit.Picture("Icon", image.transform, Icons.Get(icon), Center, Center, Vector2.zero,
                    new Vector2(size * IconFill, size * IconFill));
                picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
                if (iconColor.HasValue) picture.color = iconColor.Value;
            }
            image.gameObject.AddComponent<MenuPress>();
            return image;
        }

        /// <summary>Orb com o Button já ligado nele.</summary>
        public static Button OrbButton(string name, Transform parent, Vector2 anchor, Vector2 position, float size, Color face, string icon,
            float turn = 0f, Color? iconColor = null)
        {
            var image = Orb(name, parent, anchor, position, size, face, icon, turn, iconColor);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>Botão de voltar da casa: bolinha clara com a setinha para a esquerda, no canto de cima à esquerda da área segura.</summary>
        public static Button BackButton(string name, Transform safe) =>
            OrbButton(name, safe, new Vector2(0f, 1f), new Vector2(MarginPx + OrbPx * 0.5f, -MarginPx - OrbPx * 0.5f), OrbPx, White, "play", 180f, Ink);

        /// <summary>Quadro de brinquedo: carta arredondada com borda clara, sombra e um brilho no alto (cor dada).</summary>
        public static Image Toy(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool gloss = true)
        {
            var card = UiKit.Card(name, parent, color, anchor, pivot, position, size);
            if (!gloss) return card;
            var shine = UiKit.Panel("Gloss", card.transform, new Color(1f, 1f, 1f, 0.2f), Center, Center, Vector2.zero, Vector2.zero);
            shine.rectTransform.anchorMin = new Vector2(0.1f, 0.56f);
            shine.rectTransform.anchorMax = new Vector2(0.9f, 0.9f);
            shine.rectTransform.offsetMin = Vector2.zero;
            shine.rectTransform.offsetMax = Vector2.zero;
            return card;
        }

        /// <summary>Retângulo arredondado liso (sem borda nem brilho), para fundos de painel.</summary>
        public static Image Plate(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size) =>
            UiKit.Panel(name, parent, color, anchor, pivot, position, size);

        /// <summary>Quadro de brinquedo apertável (botão): faz Toy, liga o Button e o amassadinho.</summary>
        public static Button ToyButton(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Toy(name, parent, color, anchor, pivot, position, size);
            image.raycastTarget = true;
            image.gameObject.AddComponent<MenuPress>();
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>Faz o objeto chegar quicando toda vez que liga (delay em segundos).</summary>
        public static MenuPop Pop(GameObject go, float delay = 0f)
        {
            var pop = go.GetComponent<MenuPop>() ?? go.AddComponent<MenuPop>();
            pop.Delay = delay;
            return pop;
        }

        /// <summary>Imagem de degradê vertical (cima, baixo) que ocupa o pai todo.</summary>
        public static RawImage Sky(string name, Transform parent, Color top, Color bottom)
        {
            if (!Gradients.TryGetValue((top, bottom), out var texture) || texture == null)
            {
                const int rows = 64;
                texture = new Texture2D(1, rows, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "MenuSky", hideFlags = HideFlags.DontUnloadUnusedAsset };
                for (var y = 0; y < rows; y++) texture.SetPixel(0, y, Color.Lerp(bottom, top, y / (rows - 1f)));
                texture.Apply(false, false);
                Gradients[(top, bottom)] = texture;
            }
            var raw = Stretch(name, parent).gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = true;   // toque no fundo não passa para o que está atrás
            return raw;
        }

        /// <summary>Céu de noite: degradê, estrelas e nebulosas suaves. Devolve o pai das estrelas para quem quiser pôr planetas por cima.</summary>
        public static RectTransform NightSky(Transform parent, int seed, int stars = 60) => NightSky(parent, seed, stars, out _);

        /// <summary>Igual ao outro, devolvendo também a imagem do céu (quem quiser pôr um toque nela).</summary>
        public static RectTransform NightSky(Transform parent, int seed, int stars, out RawImage sky)
        {
            sky = Sky("Night", parent, NightTop, NightBottom);
            var holder = Stretch("Stars", parent);
            var rng = new System.Random(seed);
            for (var i = 0; i < 3; i++)
            {
                var size = 700f + (float)rng.NextDouble() * 500f;
                var cloud = UiKit.Picture("Nebula" + i, holder, Icons.Get("circle"), new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()),
                    Center, Vector2.zero, new Vector2(size, size * 0.7f));
                cloud.color = Color.Lerp(Purple, Blue, (float)rng.NextDouble()) * new Color(1f, 1f, 1f, 0.09f);
            }
            for (var i = 0; i < stars; i++)
            {
                var size = 4f + (float)rng.NextDouble() * 9f;
                var dot = UiKit.Picture("Star" + i, holder, Icons.Get("circle"), new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()),
                    Center, Vector2.zero, new Vector2(size, size));
                dot.color = new Color(1f, 1f, 1f, 0.35f + (float)rng.NextDouble() * 0.65f);
            }
            return holder;
        }

        /// <summary>
        /// Dá ao círculo ball cara de planeta: sombra de um lado e brilho do outro, recortados pela bola. As peças seguem o
        /// tamanho da bola (âncoras em fração), então serve para quem muda de tamanho a cada quadro.
        /// </summary>
        public static void PlanetLook(Image ball)
        {
            ball.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var shade = FractionPicture("Shade", ball.transform, new Vector2(0.28f, -0.2f), new Vector2(1.3f, 1.2f));
            shade.color = new Color(Ink.r, Ink.g, Ink.b, 0.38f);
            var spot = FractionPicture("Spot", ball.transform, new Vector2(0.18f, 0.55f), new Vector2(0.48f, 0.8f));
            spot.color = new Color(1f, 1f, 1f, 0.3f);
        }

        private static Image FractionPicture(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var image = UiKit.Picture(name, parent, Icons.Get("circle"), Center, Center, Vector2.zero, Vector2.zero);
            image.rectTransform.anchorMin = min;
            image.rectTransform.anchorMax = max;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            return image;
        }

        /// <summary>Planeta de desenho: bola com sombra de um lado, brilho do outro e (se ring) um anel inclinado. Cor e posição dadas.</summary>
        public static RectTransform Planet(string name, Transform parent, Vector2 anchor, float size, Color color, bool ring, Color? ringColor = null)
        {
            var root = UiKit.Anchored(name, parent, anchor, Center, Vector2.zero, new Vector2(size, size));
            var ball = UiKit.Picture("Ball", root, Icons.Get("circle"), Center, Center, Vector2.zero, new Vector2(size, size));
            ball.color = color;
            ball.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var shade = UiKit.Picture("Shade", ball.transform, Icons.Get("circle"), Center, Center, new Vector2(size * 0.3f, -size * 0.3f), new Vector2(size * 1.1f, size * 1.1f));
            shade.color = new Color(Ink.r, Ink.g, Ink.b, 0.38f);
            var spot = UiKit.Picture("Spot", ball.transform, Icons.Get("circle"), Center, Center, new Vector2(-size * 0.2f, size * 0.22f), new Vector2(size * 0.3f, size * 0.22f));
            spot.color = new Color(1f, 1f, 1f, 0.3f);
            if (ring)
            {
                var band = UiKit.Picture("Ring", root, Icons.Get("ring"), Center, Center, Vector2.zero, new Vector2(size * 1.9f, size * 0.62f));
                band.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                band.color = ringColor ?? Color.Lerp(color, Color.white, 0.5f);
            }
            return root;
        }

        /// <summary>Cria um EventSystem como filho de parent, se a cena ainda não tem um. Devolve o criado ou null.</summary>
        public static GameObject EnsureEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return null;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Retângulo que ocupa a tela toda dentro do pai.</summary>
        public static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Curva de "chegar quicando": passa um pouco de 1 e volta (t de 0 a 1).</summary>
        public static float BackOut(float t)
        {
            t = Mathf.Clamp01(t);
            const float overshoot = 2.2f;
            var u = t - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        /// <summary>Converte um ponto de viewport (0 a 1) para posição ancorada no centro do retângulo dado.</summary>
        public static Vector2 ViewportToLocal(RectTransform area, Vector2 viewport)
        {
            var r = area.rect;
            return new Vector2((viewport.x - 0.5f) * r.width, (viewport.y - 0.5f) * r.height);
        }
    }
}
