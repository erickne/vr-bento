using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Botão do visual para o pai, sem texto: um brilho de três raios. Cada raio aceso é um nível (três = Completo,
    /// dois = Médio, um = Leve, nenhum = visual antigo). Um toque desce um nível; do antigo volta ao Completo.
    /// Vale na hora e fica guardado no aparelho (Grafico.Choose).
    /// </summary>
    public sealed class VisualButton
    {
        private static readonly Color Back = new Color(0.36f, 0.3f, 0.62f);
        private static readonly Color Lit = new Color(1f, 0.85f, 0.2f);
        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.22f);
        private const int Rays = 3;
        private const float RayLong = 0.36f;           // × lado do botão: comprimento de cada raio
        private const float RayWide = 0.075f;          // × lado do botão: largura de cada raio (fino: brilho, não hélice)
        private const float RayGap = 0.05f;            // × lado do botão: espaço entre o miolo e o raio
        private const float CoreSize = 0.2f;           // × lado do botão: miolo do brilho

        private readonly Image[] _rays = new Image[Rays];
        private Image _core;

        /// <summary>O botão (para testes).</summary>
        public Button Button { get; private set; }
        /// <summary>Quantos raios estão acesos agora (0 a 3).</summary>
        public int RaysLit { get; private set; }

        /// <summary>Cria a carta com o brilho como filha de parent, de lado sidePx, em position (âncora no meio).</summary>
        public static VisualButton Create(Transform parent, Vector2 position, float sidePx)
        {
            var c = new Vector2(0.5f, 0.5f);
            var back = MenuKit.Toy("VisualButton", parent, Back, c, c, position, new Vector2(sidePx, sidePx));
            back.raycastTarget = true;
            var view = new VisualButton();
            // Três raios em volta do miolo, um para cima e dois para baixo (120 graus entre eles).
            for (var i = 0; i < Rays; i++)
            {
                var angle = 90f + i * 120f;
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                var ray = UiKit.Picture("Ray" + i, back.transform, Icons.Get("circle"), c, c, dir * sidePx * (CoreSize * 0.5f + RayGap + RayLong * 0.5f),
                    new Vector2(sidePx * RayWide, sidePx * RayLong));
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
                view._rays[i] = ray;
            }
            view._core = UiKit.Picture("Core", back.transform, Icons.Get("circle"), c, c, Vector2.zero, new Vector2(sidePx * CoreSize, sidePx * CoreSize));
            view.Button = back.gameObject.AddComponent<Button>();
            view.Button.targetGraphic = back;
            view.Button.onClick.AddListener(view.Cycle);
            view.Refresh();
            return view;
        }

        /// <summary>Desce um nível (do visual antigo volta ao Completo) e redesenha.</summary>
        public void Cycle()
        {
            Grafico.Choose(Grafico.Next(Grafico.Chosen));
            Refresh();
        }

        /// <summary>Redesenha pelos raios do nível escolhido.</summary>
        public void Refresh()
        {
            RaysLit = (int)Grafico.Chosen;
            for (var i = 0; i < Rays; i++) _rays[i].color = i < RaysLit ? Lit : Dim;
            _core.color = RaysLit > 0 ? Lit : Dim;
        }
    }
}
