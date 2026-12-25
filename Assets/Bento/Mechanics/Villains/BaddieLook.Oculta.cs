using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Visual do chefão da fase escondida (cartão 104): a sombra tímida crescida.</summary>
    public sealed partial class BaddieLook
    {
        // Gota azul-noite gorducha, de olhos enormes, orelhas redondas, barriga clara e rabo de fumaça. As mãos
        // (pivôs HandL/HandR) sobem para tapar os olhos quando a luz a deixa tonta.
        private void ShadowKing(Transform p, Color c)
        {
            var mist = Light(c, 0.3f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.75f, 0f), new Vector3(1.5f, 1.45f, 1.35f), c);
            // Barriga, orelhas e rabo brilham sozinhos: no escuro ela continua fácil de achar.
            Shine(P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0.32f), new Vector3(0.95f, 0.8f, 0.8f), mist), mist);
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.5f, 1.45f, -0.05f), new Vector3(0.42f, 0.42f, 0.3f), c);
                Shine(P(PrimitiveType.Sphere, p, new Vector3(s * 0.5f, 1.45f, 0.05f), new Vector3(0.22f, 0.22f, 0.16f), mist), mist);
                var hand = Pivot(s < 0 ? "HandL" : "HandR", p, new Vector3(s * 0.72f, 0.7f, 0.35f));
                P(PrimitiveType.Sphere, hand, Vector3.zero, Vector3.one * 0.34f, c);
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.32f, 0.08f, 0.15f), new Vector3(0.4f, 0.18f, 0.5f), Dark(c, 0.8f));
            }
            Eyes(p, 1.02f, 0.52f, 0.27f, 0.36f, c);
            Cheeks(p, 0.8f, 0.6f, 0.5f, 0.2f);
            for (var i = 0; i < 3; i++)
                Shine(P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f + i * 0.2f, -0.7f - i * 0.25f), Vector3.one * (0.5f - i * 0.12f), mist), mist);
            HeightM = 1.6f;
        }

        private const float ShineGlow = 0.7f;   // quanto da cor clara brilha sozinha (1 estoura em branco)

        private static void Shine(Transform part, Color color)
        {
            var r = part.GetComponentInChildren<MeshRenderer>();
            if (r != null && !ToyLook.Off) r.sharedMaterial = ToyLook.Paint(color * ShineGlow, ToyLook.Finish.Emissive);
        }
    }
}
