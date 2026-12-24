using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Registra andares, casas, túneis e escadas no catálogo de mecânicas.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class StructureMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        private const float FadeSeconds = 0.3f;      // s para sumir ou voltar

        /// <summary>Acrescenta deck, house, tunnel e ladder.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("deck", c => MechanicBehaviour.Create<Deck>(c, "Deck"));
            registry.Register("house", c => MechanicBehaviour.Create<House>(c, "House"));
            registry.Register("tunnel", c => MechanicBehaviour.Create<Tunnel>(c, "Tunnel"));
            registry.Register("ladder", c => MechanicBehaviour.Create<Ladder>(c, "Ladder"));
        }

        /// <summary>
        /// Encolhe (ou devolve) um grupo visual em FadeSeconds. Devolve a nova fração (1 = inteiro, 0 = sumiu);
        /// o grupo fica desligado quando some, para não gastar desenho.
        /// </summary>
        internal static float Fade(Transform group, float amount, bool show, float dt)
        {
            if (group == null) return 0f;
            amount = Mathf.MoveTowards(amount, show ? 1f : 0f, dt / FadeSeconds);
            group.localScale = Vector3.one * Mathf.Max(amount, 0.001f);
            group.gameObject.SetActive(amount > 0.001f);
            return amount;
        }

        /// <summary>Cria um filho vazio, para agrupar peças visuais.</summary>
        internal static Transform Group(Transform parent, string name, Vector3 localPosition)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = localPosition;
            return group;
        }

        /// <summary>Cor do material pelo nome do estilo (madeira, pedra ou folhas).</summary>
        internal static Color LookColor(string look)
        {
            switch (look)
            {
                case "stone": return new Color(0.58f, 0.58f, 0.6f);
                case "leaf": return new Color(0.3f, 0.62f, 0.25f);
                default: return new Color(0.6f, 0.4f, 0.2f);
            }
        }
    }
}
