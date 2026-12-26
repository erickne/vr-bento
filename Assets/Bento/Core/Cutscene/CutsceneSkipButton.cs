using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Bento.Core
{
    /// <summary>
    /// Botãozinho de pular a cena (só a setinha, sem texto) no canto de baixo à direita. Pula no instante em que o dedo
    /// encosta: um Submit que outra tela deixou selecionado não conta.
    /// </summary>
    public sealed class CutsceneSkipButton
    {
        private const int SortingOrder = 45;          // acima das faixas da cena (40), abaixo da pausa
        private static readonly Color Face = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color Arrow = new Color(0.16f, 0.09f, 0.24f);

        private readonly Canvas _canvas;
        private readonly GameObject _button;
        private readonly GameObject _eventSystem;

        /// <summary>Cria o botão escondido; onPress roda a cada toque novo nele.</summary>
        public CutsceneSkipButton(Transform parent, Action onPress)
        {
            _canvas = UiKit.OverlayCanvas("CutsceneSkip", parent, SortingOrder, true);
            _eventSystem = MenuKit.EnsureEventSystem(parent);
            var safe = MenuKit.SafeArea("Safe", _canvas.transform);
            var size = MenuKit.OrbPx;
            var orb = MenuKit.Orb("Skip", safe, new Vector2(1f, 0f),
                new Vector2(-MenuKit.MarginPx - size * 0.5f, MenuKit.MarginPx + size * 0.5f), size, Face, "play", 0f, Arrow);
            var trigger = orb.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onPress?.Invoke());
            trigger.triggers.Add(down);
            _button = orb.gameObject;
            _button.SetActive(false);
        }

        /// <summary>O botão está na tela.</summary>
        public bool Shown => _button != null && _button.activeSelf;

        /// <summary>Mostra ou esconde.</summary>
        public void Show(bool on)
        {
            if (_button != null && _button.activeSelf != on) _button.SetActive(on);
        }

        /// <summary>Apaga o botão (e o EventSystem, se foi ele que criou).</summary>
        public void Destroy()
        {
            if (_canvas != null) UnityEngine.Object.Destroy(_canvas.gameObject);
            if (_eventSystem != null) UnityEngine.Object.Destroy(_eventSystem);
        }
    }
}
