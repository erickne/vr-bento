using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Bento.Core
{
    /// <summary>Ajudantes comuns às telas de menu (título e área dos pais).</summary>
    internal static class MenuKit
    {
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
    }
}
