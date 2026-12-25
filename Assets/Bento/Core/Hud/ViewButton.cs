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
        private Estilo.Btn _btn;

        /// <summary>O botão (para ligar o toque e para testes).</summary>
        public Button Button => _btn.Button;
        /// <summary>O retângulo do botão, para mudar de lugar.</summary>
        public RectTransform Rect => _btn.Root;
        /// <summary>A vista que o desenho mostra agora.</summary>
        public ViewMode Shown { get; private set; }

        /// <summary>Cria o botão redondo como filho de parent; o diâmetro é o menor lado de size.</summary>
        public static ViewButton Create(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var c = new Vector2(0.5f, 0.5f);
            var view = new ViewButton
            {
                _btn = Estilo.Button(parent, name, Estilo.Primary, "robot-back", anchor, c, position, Mathf.Min(size.x, size.y), 0.66f),
            };
            view.Show(ViewMode.Screen);
            return view;
        }

        /// <summary>Troca o desenho: o óculos conta como primeira pessoa.</summary>
        public void Show(ViewMode mode)
        {
            Shown = mode;
            _btn.Icon.sprite = Icons.Get(mode == ViewMode.Screen ? "robot-back" : "eye");
        }

        /// <summary>Liga o aro de foco do joystick.</summary>
        public void SetFocus(bool on) => _btn.SetFocus(on);

        /// <summary>O nome do ícone mostrado (para testes).</summary>
        public string IconName => _btn.Icon.sprite == Icons.Get("eye") ? "eye" : "robot-back";
    }
}
