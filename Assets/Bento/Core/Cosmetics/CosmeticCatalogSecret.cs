using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Itens de fase escondida (cartão 104): fora das listas das historinhas, só aparecem no guarda-roupa de quem achou.
    /// </summary>
    public static partial class CosmeticCatalog
    {
        /// <summary>O "mundo" dos itens das salas amarelas (não entra nos contadores do guarda-roupa).</summary>
        public const string SecretWorld = "oculta";
        /// <summary>O chapéu de luminária, presente das salas amarelas.</summary>
        public const string SecretLamp = "oculta_luminaria";

        private static readonly Color LampShade = new Color(0.93f, 0.84f, 0.50f);
        private static readonly Color LampGlow = new Color(1f, 0.97f, 0.80f);

        private static readonly List<Cosmetic> SecretItems = new List<Cosmetic>
        {
            new Cosmetic(SecretLamp, CosmeticSlot.Head, SecretWorld, CeilingLampHat),
        };

        /// <summary>Os itens escondidos, de qualquer historinha, em ordem fixa.</summary>
        public static IReadOnlyList<Cosmetic> Secret => SecretItems;

        // Luminária de teto virada chapéu: cúpula amarela, aba e uma lâmpada acesa em cima.
        private static void CeilingLampHat(Transform b)
        {
            P(b, PrimitiveType.Cylinder, 0, 0.2f, 0, 0.6f, 0.012f, 0.6f, Metal);
            P(b, PrimitiveType.Cylinder, 0, 0.28f, 0, 0.44f, 0.07f, 0.44f, LampShade);
            P(b, PrimitiveType.Cylinder, 0, 0.37f, 0, 0.3f, 0.03f, 0.3f, LampShade);
            var bulb = Art.Part(PrimitiveType.Sphere, b, new Vector3(0f, 0.45f, 0f), new Vector3(0.2f, 0.2f, 0.2f), LampGlow);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(LampGlow, ToyLook.Finish.Emissive);
        }
    }
}
