using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Atalhos para quem troca de tela sem conhecer o ScreenTransition (e para a tela de teste, que não tem um).</summary>
    public static class TransitionExtensions
    {
        /// <summary>
        /// Troca de tela com animação. Sem dono das trocas (ou desligado) o trabalho roda na hora. Devolve falso, sem fazer
        /// nada, se já há uma troca andando: toque durante a troca é jogado fora.
        /// </summary>
        public static bool Transit(this GameContext game, TransitionKind kind, Action onCovered,
            Vector2? focus = null, Func<Vector2> focusAfter = null, Action onDone = null, Func<bool> ready = null)
        {
            var t = game?.Transition;
            if (t == null) { onCovered?.Invoke(); onDone?.Invoke(); return true; }
            return t.Run(kind, onCovered, onDone, focus, focusAfter, ready);
        }

        /// <summary>Como Transit, mas para trocas que o jogo faz sozinho: se há outra andando, ela acaba na hora e esta começa.</summary>
        public static void TransitForce(this GameContext game, TransitionKind kind, Action onCovered,
            Vector2? focus = null, Func<Vector2> focusAfter = null, Action onDone = null, Func<bool> ready = null)
        {
            var t = game?.Transition;
            if (t != null && t.Running) t.Settle();
            game.Transit(kind, onCovered, focus, focusAfter, onDone, ready);
        }
    }

    /// <summary>Onde na tela (0..1) está o que a criança olha, para o círculo fechar nele.</summary>
    public static class TransitionFocus
    {
        private const float Edge = 0.04f;   // o centro nunca encosta na borda

        /// <summary>O meio da tela.</summary>
        public static Vector2 Center => new Vector2(0.5f, 0.5f);

        /// <summary>A criança na tela da câmera do jogo; no meio da tela se não dá para ver (primeira pessoa, sem câmera).</summary>
        public static Vector2 OfPlayer(GameContext game)
        {
            var camera = game?.Camera?.Camera;
            var player = game?.Player;
            if (camera == null || player == null || player.Body == null) return Center;
            var v = camera.WorldToViewportPoint(player.Center);
            return v.z > 0f ? Clamp(new Vector2(v.x, v.y)) : Center;
        }

        /// <summary>Um botão de um canvas de tela (a bolinha de uma fase no mapa).</summary>
        public static Vector2 OfRect(RectTransform rect)
        {
            if (rect == null || Screen.width <= 0 || Screen.height <= 0) return Center;
            var p = (Vector2)rect.position;   // canvas de tela por cima: a posição do mundo é em pixels da tela
            return Clamp(new Vector2(p.x / Screen.width, p.y / Screen.height));
        }

        /// <summary>Um ponto em 0..1, dentro das bordas.</summary>
        public static Vector2 Clamp(Vector2 v) => new Vector2(Mathf.Clamp(v.x, Edge, 1f - Edge), Mathf.Clamp(v.y, Edge, 1f - Edge));
    }
}
