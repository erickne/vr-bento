using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Ajudantes para montar interface por código (HUD, relógio de pulso e pausa).</summary>
    internal static class UiKit
    {
        private const int RoundSize = 64;
        private const int RoundBorder = 24;

        private static Sprite _round;
        private static Font _font;

        public static Font Font =>
            _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>Retângulo arredondado branco, para usar como Sliced (fundos e barras).</summary>
        public static Sprite Round
        {
            get
            {
                if (_round != null) return _round;
                var r = new Raster(RoundSize);
                r.Box(RoundSize / 2f, RoundSize / 2f, RoundSize / 2f, RoundSize / 2f, 22, 0, Color.white);
                var tex = r.ToTexture();
                tex.name = "UiRound";
                _round = Sprite.Create(tex, new Rect(0, 0, RoundSize, RoundSize), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(RoundBorder, RoundBorder, RoundBorder, RoundBorder));
                return _round;
            }
        }

        /// <summary>Objeto de interface ancorado num ponto (anchorMin = anchorMax).</summary>
        public static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Picture(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Anchored(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Fundo arredondado com a cor dada.</summary>
        public static Image Panel(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Picture(name, parent, Round, anchor, pivot, position, size);
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        /// <summary>Número grande, branco, negrito, com contorno escuro.</summary>
        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            TextAnchor align = TextAnchor.MiddleLeft, int fontSize = 56)
        {
            var text = Anchored(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.05f, 0.12f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        public static Canvas OverlayCanvas(string name, Transform parent, int sortingOrder, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            if (raycast) go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void Kill(GameObject go)
        {
            // Desativa na hora para a contagem e o layout não esperarem o fim do quadro.
            go.SetActive(false);
            Object.Destroy(go);
        }
    }
}
