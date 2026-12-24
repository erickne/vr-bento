using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Moinho ("windmill"): quatro velas de pano girando; das pontas pendem plataformas que levam a criança.</summary>
    public sealed class Windmill : Wheel
    {
        private static readonly Color Sail = new Color(0.95f, 0.92f, 0.84f);

        protected override Color PlatformColor => new Color(0.75f, 0.55f, 0.35f);

        protected override void Decorate()
        {
            for (var i = 0; i < 4; i++)
            {
                var arm = new GameObject("Sail").transform;
                arm.SetParent(Spin, false);
                arm.localRotation = Quaternion.Euler(i * 90f, 0f, 0f);
                Art.Part(PrimitiveType.Cube, arm, new Vector3(0.3f, Radius * 0.5f, 0f), new Vector3(0.12f, Radius, 0.12f), ElementArt.WoodDark);
                Art.Part(PrimitiveType.Cube, arm, new Vector3(0.32f, Radius * 0.58f, 0.5f), new Vector3(0.04f, Radius * 0.8f, 0.95f), Sail);
                // Ripas sobre o pano: dá para ver que é vela de moinho, não tábua.
                for (var k = 1; k < 4; k++) Art.Part(PrimitiveType.Cube, arm, new Vector3(0.35f, Radius * (0.18f + k * 0.2f), 0.5f), new Vector3(0.03f, 0.05f, 0.95f), ElementArt.Wood);
            }
            Art.Part(PrimitiveType.Sphere, Spin, new Vector3(0.3f, 0f, 0f), Vector3.one * 0.6f, ElementArt.Stop);
        }
    }
}
