using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Peças das telas de escolha depois do perfil (cartão 127: dificuldade e historinha): véu, palco que cabe na tela,
    /// cartão grande com aro de escolhido e o joystick (esquerda/direita escolhe, A confirma, pausa volta).
    /// </summary>
    public static class ChoiceKit
    {
        /// <summary>Ordem das telas de escolha: acima do título (150) e da área dos pais (160).</summary>
        public const int CanvasOrder = 175;
        /// <summary>Palco das telas de escolha, em px de referência (encolhe para caber, como a pausa).</summary>
        public static readonly Vector2 StagePx = new Vector2(1800f, 980f);
        /// <summary>Folga do aro amarelo em volta do cartão escolhido.</summary>
        public const float RingPx = 22f;
        /// <summary>Os cartões não escolhidos ficam um tico escuros (o escolhido respira, pelo PressFx).</summary>
        public const float DimTint = 0.62f;
        /// <summary>Quanto o eixo precisa passar para trocar de cartão e quanto voltar para rearmar.</summary>
        public const float AxisPush = 0.5f, AxisRelease = 0.3f;

        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        /// <summary>Canvas da tela (fechado), véu e o palco no meio. Devolve o palco; o canvas sai em canvas.</summary>
        public static RectTransform Build(string name, Transform parent, out Canvas canvas, out RectTransform safe)
        {
            canvas = UiKit.OverlayCanvas(name, parent, CanvasOrder, true);
            var scrim = MenuKit.Stretch("Scrim", canvas.transform).gameObject.AddComponent<Image>();
            scrim.color = Estilo.Scrim;
            scrim.raycastTarget = true;   // toque fora dos cartões não passa para o título
            var stage = new GameObject("Stage", typeof(RectTransform), typeof(StageFit));
            stage.transform.SetParent(canvas.transform, false);
            stage.GetComponent<StageFit>().Set(StagePx);
            safe = MenuKit.SafeArea("Safe", canvas.transform);
            canvas.gameObject.SetActive(false);
            return (RectTransform)stage.transform;
        }

        /// <summary>Um cartão de escolha: aro amarelo atrás (desligado) e o cartão apertável da cor dada.</summary>
        public static Button Card(Transform parent, string name, Color color, Vector2 at, Vector2 size, out Image card, out Image ring)
        {
            ring = Estilo.Panel(parent, name + "Ring", Estilo.Accent, Mid, Mid, at, size + Vector2.one * RingPx * 2f);
            ring.raycastTarget = false;
            ring.enabled = false;
            card = Estilo.Panel(parent, name, color, Mid, Mid, at, size);
            card.raycastTarget = true;
            card.gameObject.AddComponent<PressFx>();
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>Mostra qual cartão está escolhido: aro, tamanho e brilho.</summary>
        public static void Mark(Image card, Image ring, bool chosen)
        {
            ring.enabled = chosen;
            var fx = card.GetComponent<PressFx>();
            if (fx != null) fx.Focused = chosen;
            card.color = chosen ? Color.white : new Color(DimTint, DimTint, DimTint, 1f);
        }

        /// <summary>Imagem sem toque (desenho dentro de um cartão).</summary>
        public static Image Art(Transform parent, string name, Sprite sprite, Vector2 at, float size)
        {
            var image = UiKit.Picture(name, parent, sprite, Mid, Mid, at, Vector2.one * size);
            image.raycastTarget = false;
            return image;
        }
    }
}
