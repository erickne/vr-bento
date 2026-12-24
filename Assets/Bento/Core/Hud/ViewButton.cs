using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Botão de vista, sem texto: mostra um olho (primeira pessoa) ou o robô de costas (terceira pessoa).
    /// O desenho é a vista escolhida agora; quem cria decide o que um toque faz.
    /// </summary>
    public sealed class ViewButton
    {
        private static readonly Color Back = new Color(0.2f, 0.58f, 0.62f);
        private const float IconOfHeight = 0.8f;

        private Image _icon;

        /// <summary>O botão (para ligar o toque e para testes).</summary>
        public Button Button { get; private set; }
        /// <summary>O retângulo do botão, para mudar de lugar.</summary>
        public RectTransform Rect { get; private set; }
        /// <summary>A vista que o desenho mostra agora.</summary>
        public ViewMode Shown { get; private set; }

        /// <summary>Cria a carta com o ícone como filha de parent.</summary>
        public static ViewButton Create(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var c = new Vector2(0.5f, 0.5f);
            var back = UiKit.Card(name, parent, Back, anchor, c, position, size);
            back.raycastTarget = true;
            var side = Mathf.Min(size.x, size.y) * IconOfHeight;
            var view = new ViewButton { Rect = back.rectTransform };
            view._icon = UiKit.Picture("Icon", back.transform, Icons.Get("robot-back"), c, c, Vector2.zero, new Vector2(side, side));
            view.Button = back.gameObject.AddComponent<Button>();
            view.Button.targetGraphic = back;
            view.Show(ViewMode.Screen);
            return view;
        }

        /// <summary>Troca o desenho: o óculos conta como primeira pessoa.</summary>
        public void Show(ViewMode mode)
        {
            Shown = mode;
            _icon.sprite = Icons.Get(mode == ViewMode.Screen ? "robot-back" : "eye");
        }

        /// <summary>O nome do ícone mostrado (para testes).</summary>
        public string IconName => _icon.sprite == Icons.Get("eye") ? "eye" : "robot-back";
    }
}
