using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// O desenho das transições na tela: uma tela-por-cima (a mais alta de todas) com véu, furo redondo, cortina e clarão.
    /// Só desenha; quem manda no tempo é o ScreenTransition. Coordenadas em px de referência (altura 1080).
    /// </summary>
    public sealed class TransitionView
    {
        /// <summary>Acima de tudo: pausa (200), cartões (300) e calibragem do joystick (290).</summary>
        public const int SortingOrder = 1000;

        private const float SoftEdgePx = 260f;      // largura da borda macia da cortina dos menus
        private const float JagEdgePx = 150f;       // fundo dos dentes do chefão
        private const float JagLeadPx = 110f;       // a faixa de aviso vai à frente do escuro
        private const float JagTiltDeg = 12f;
        private const float FlashMax = 0.9f;
        private const float FlashFrom = 0.8f;       // a partir daqui da cobertura o clarão começa a subir
        private const float SolidAt = 0.995f;       // depois disso é véu inteiro (o furo é menor que um ponto)

        private readonly Canvas _canvas;
        private readonly RectTransform _root, _sweep;
        private readonly Image _solid, _hole, _flash;
        private readonly Image[] _fill = new Image[4];
        private readonly Layer _back, _front;

        private sealed class Layer
        {
            public Image Slab, Edge;
        }

        /// <summary>Cria a tela-por-cima (apagada) debaixo de parent.</summary>
        public TransitionView(Transform parent)
        {
            _canvas = UiKit.OverlayCanvas("ScreenTransition", parent, SortingOrder, true);
            _root = (RectTransform)_canvas.transform;
            _solid = Block("Solid", _root, null);
            _hole = Block("Hole", _root, TransitionSprites.Hole);
            for (var i = 0; i < _fill.Length; i++) _fill[i] = Block("Fill" + i, _root, null);
            _sweep = new GameObject("Sweep", typeof(RectTransform)).GetComponent<RectTransform>();
            _sweep.SetParent(_root, false);
            _sweep.anchorMin = _sweep.anchorMax = _sweep.pivot = new Vector2(0.5f, 0.5f);
            _front = MakeLayer("Front");   // a faixa de aviso do chefão, atrás do escuro
            _back = MakeLayer("Back");
            _flash = Block("Flash", _root, null);
            Hide();
        }

        /// <summary>A tela-por-cima aparece (e passa a segurar o toque).</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;

        /// <summary>Mostra tudo apagado.</summary>
        public void Begin()
        {
            _canvas.gameObject.SetActive(true);
            Clear();
        }

        /// <summary>Some com a tela-por-cima (o toque volta aos menus).</summary>
        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        /// <summary>Destrói a tela-por-cima.</summary>
        public void Destroy()
        {
            if (_canvas != null) Object.Destroy(_canvas.gameObject);
        }

        /// <summary>
        /// Desenha um quadro. cover: 0 = tela limpa, 1 = tela coberta. opening: a tela nova está aparecendo (a cortina segue
        /// no mesmo sentido em vez de voltar). focus: o centro do círculo, em 0..1 da tela.
        /// </summary>
        public void Draw(TransitionKind kind, float cover, bool opening, Vector2 focus)
        {
            cover = Mathf.Clamp01(cover);
            var plan = TransitionPlan.For(kind);
            var size = Size();
            Clear();
            switch (kind)
            {
                case TransitionKind.Iris:
                case TransitionKind.Respawn:
                    DrawIris(plan.Color, cover, size, new Vector2(focus.x * size.x, focus.y * size.y));
                    break;
                case TransitionKind.Menu:
                case TransitionKind.MenuBack:
                    DrawSweep(plan.Color, Color.clear, TransitionSprites.Soft, SoftEdgePx, 0f, 0f, kind == TransitionKind.MenuBack, cover, opening, size);
                    break;
                case TransitionKind.Boss:
                    DrawSweep(plan.Color, Estilo.Warn, TransitionSprites.Jag, JagEdgePx, JagLeadPx, JagTiltDeg, false, cover, opening, size);
                    DrawFlash(cover, opening);
                    break;
                default:
                    Paint(_solid, plan.Color, cover);
                    break;
            }
        }

        // ---------- cada jeito ----------

        private void DrawIris(Color color, float cover, Vector2 size, Vector2 focus)
        {
            if (cover >= SolidAt) { Paint(_solid, color, 1f); return; }
            if (cover <= 0f) return;
            // Raio onde o furo vale meio; o furo limpo é HoleClear/HoleHalfRadius desse raio e tem de passar do canto mais longe.
            var far = Mathf.Max(Mathf.Max(focus.magnitude, (focus - new Vector2(size.x, 0f)).magnitude),
                Mathf.Max((focus - new Vector2(0f, size.y)).magnitude, (focus - size).magnitude));
            var open = far * TransitionSprites.HoleHalfRadius / TransitionSprites.HoleClear * 1.02f;
            var radius = open * (1f - cover);
            var side = radius / TransitionSprites.HoleHalfRadius;
            var left = focus.x - side * 0.5f;
            var bottom = focus.y - side * 0.5f;
            Place(_hole, left, bottom, side, side);
            _hole.color = color;
            _hole.enabled = true;
            Rect(_fill[0], color, 0f, 0f, left, size.y);                                     // esquerda
            Rect(_fill[1], color, left + side, 0f, size.x - left - side, size.y);            // direita
            Rect(_fill[2], color, left, 0f, side, bottom);                                   // embaixo
            Rect(_fill[3], color, left, bottom + side, side, size.y - bottom - side);        // em cima
        }

        // Cortina: cobre da esquerda para a direita e, aberta, descobre também da esquerda para a direita.
        private void DrawSweep(Color main, Color lead, Sprite edge, float edgePx, float leadPx, float tilt, bool mirror, float cover, bool opening, Vector2 size)
        {
            if (cover <= 0f) return;
            var d = size.magnitude;
            _sweep.gameObject.SetActive(true);
            _sweep.anchoredPosition = Vector2.zero;
            _sweep.sizeDelta = new Vector2(d, d);
            _sweep.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _sweep.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
            float f;
            if (!opening)
            {
                var start = -d * 0.5f - edgePx - leadPx;
                f = Mathf.Lerp(start, d * 0.5f, cover);
            }
            else
            {
                var end = d * 0.5f + edgePx + leadPx;
                f = Mathf.Lerp(-d * 0.5f, end, 1f - cover);
            }
            // Sem faixa à frente (menus): as peças dela ficam apagadas, senão sobra um quadrado branco no meio.
            if (leadPx > 0f) PlaceLayer(_front, lead, edge, edgePx, d, opening ? f - leadPx : f + leadPx, opening);
            else { _front.Slab.enabled = false; _front.Edge.enabled = false; }
            PlaceLayer(_back, main, edge, edgePx, d, f, opening);
        }

        private void DrawFlash(float cover, bool opening)
        {
            // Sobe no fim do fechar e baixa depressa no começo do abrir (o clarão "estoura" no meio da cena).
            var a = opening ? FlashMax * cover * cover : FlashMax * Mathf.Clamp01((cover - FlashFrom) / (1f - FlashFrom));
            Paint(_flash, Estilo.Lighter(Estilo.Accent, 0.65f), a);
        }

        // ---------- peças ----------

        private Layer MakeLayer(string name)
        {
            var layer = new Layer { Slab = Block(name + "Slab", _sweep, null), Edge = Block(name + "Edge", _sweep, null) };
            foreach (var image in new[] { layer.Slab, layer.Edge })
            {
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
            return layer;
        }

        private static void PlaceLayer(Layer layer, Color color, Sprite edge, float edgePx, float d, float f, bool opening)
        {
            if (color.a <= 0f) { layer.Slab.enabled = false; layer.Edge.enabled = false; return; }
            var slab = layer.Slab.rectTransform;
            slab.pivot = new Vector2(opening ? 0f : 1f, 0.5f);
            slab.anchoredPosition = new Vector2(f, 0f);
            slab.sizeDelta = new Vector2(d * 1.5f, d * 1.2f);
            layer.Slab.color = color;
            layer.Slab.enabled = true;
            var rt = layer.Edge.rectTransform;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(f, 0f);
            rt.sizeDelta = new Vector2(edgePx, d * 1.2f);
            rt.localScale = new Vector3(opening ? -1f : 1f, 1f, 1f);
            layer.Edge.sprite = edge;
            layer.Edge.color = color;
            layer.Edge.enabled = true;
        }

        private Vector2 Size()
        {
            var size = _root.rect.size;
            return size.x > 1f && size.y > 1f ? size : MenuKit.CanvasSize();
        }

        // Tudo apagado de novo (cada quadro refaz o que precisa).
        private void Clear()
        {
            _solid.enabled = false;
            _hole.enabled = false;
            _flash.enabled = false;
            foreach (var f in _fill) f.enabled = false;
            _sweep.gameObject.SetActive(false);
        }

        private static void Paint(Image image, Color color, float alpha)
        {
            image.enabled = alpha > 0f;
            image.color = new Color(color.r, color.g, color.b, alpha);
        }

        private static void Rect(Image image, Color color, float x, float y, float w, float h)
        {
            if (w < 0.5f || h < 0.5f) { image.enabled = false; return; }
            Place(image, x, y, w, h);
            image.color = color;
            image.enabled = true;
        }

        // Retângulo ancorado embaixo à esquerda do canvas.
        private static void Place(Image image, float x, float y, float w, float h)
        {
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Image Block(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = true;   // a tela-por-cima engole o toque enquanto aparece
            var rt = image.rectTransform;
            if (sprite == null && !(parent is RectTransform p && p.name == "Sweep"))
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            return image;
        }
    }
}
