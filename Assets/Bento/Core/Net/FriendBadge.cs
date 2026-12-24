using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Ícone pequeno no alto da tela durante o jogo a dois: dois robôs verdes com o amigo, cinza piscando quando cai.</summary>
    public sealed class FriendBadge : MonoBehaviour
    {
        private const float SizePx = 110f;
        private const float TopPx = -70f;
        private const float BlinkHz = 1.5f;
        private const int SortingOrder = 150; // acima do mapa (140) e do HUD
        private static readonly Color Online = new Color(0.35f, 0.85f, 0.45f);
        private static readonly Color Offline = new Color(0.55f, 0.57f, 0.65f);

        private Canvas _canvas;
        private Image _back;
        private Image _cross;

        /// <summary>Verdadeiro quando mostra o amigo conectado.</summary>
        public bool IsOnline { get; private set; }
        /// <summary>Verdadeiro com o ícone na tela.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;

        /// <summary>Cria o ícone, visível, como filho de parent.</summary>
        public static FriendBadge Create(Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("FriendBadge", parent, SortingOrder, false);
            var badge = canvas.gameObject.AddComponent<FriendBadge>();
            badge._canvas = canvas;
            var c = new Vector2(0.5f, 0.5f);
            badge._back = UiKit.Picture("Back", canvas.transform, Icons.Get("circle"), new Vector2(0.5f, 1f), c,
                new Vector2(0f, TopPx), new Vector2(SizePx, SizePx));
            UiKit.Picture("Icon", badge._back.transform, Icons.Get("friends"), c, c, Vector2.zero, new Vector2(SizePx * 0.8f, SizePx * 0.8f));
            badge._cross = UiKit.Picture("Cross", badge._back.transform, Icons.Get("cross"), new Vector2(1f, 0f), c,
                new Vector2(-12f, 12f), new Vector2(SizePx * 0.45f, SizePx * 0.45f));
            badge.SetOnline(false);
            return badge;
        }

        /// <summary>Amigo conectado (verde) ou caiu (cinza com um x).</summary>
        public void SetOnline(bool online)
        {
            IsOnline = online;
            _back.color = online ? Online : Offline;
            _cross.gameObject.SetActive(!online);
        }

        public void SetVisible(bool visible)
        {
            if (_canvas.gameObject.activeSelf != visible) _canvas.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (IsOnline) { _back.transform.localScale = Vector3.one; return; }
            var s = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * BlinkHz * Mathf.PI * 2f);
            _back.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
