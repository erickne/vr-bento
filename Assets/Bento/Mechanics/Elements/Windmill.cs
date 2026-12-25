using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Moinho ("windmill"): quatro velas de pano girando; das pontas pendem plataformas que levam a criança.</summary>
    public sealed class Windmill : Wheel
    {
        private const float SailFlutterM = 0.05f;    // m que a ponta solta da vela ondula
        private static readonly Color Sail = new Color(0.95f, 0.92f, 0.84f);

        protected override Color PlatformColor => new Color(0.75f, 0.55f, 0.35f);

        protected override void Decorate()
        {
            for (var i = 0; i < 4; i++)
            {
                var arm = new GameObject("Sail").transform;
                arm.SetParent(Spin, false);
                arm.localRotation = Quaternion.Euler(i * 90f, 0f, 0f);
                if (Vida.On)
                {
                    // Braço de torno e vela de pano de verdade: presa no braço, a ponta solta ondula no vento.
                    PecaMesh.Stick(arm, new Vector3(0.3f, 0f, 0f), 0.06f, Radius, ElementArt.WoodDark, 0f, 5);
                    var cloth = Art.Soft(RoundMesh.Cloth(0.95f, Radius * 0.8f, 5, 3), arm, new Vector3(0.32f, Radius * 0.58f, 0.025f), Sail);
                    cloth.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    Vida.Mark(cloth, Vida.Kind.Cloth, SailFlutterM, 1.4f);
                }
                else
                {
                    Art.Part(PrimitiveType.Cube, arm, new Vector3(0.3f, Radius * 0.5f, 0f), new Vector3(0.12f, Radius, 0.12f), ElementArt.WoodDark);
                    Art.Part(PrimitiveType.Cube, arm, new Vector3(0.32f, Radius * 0.58f, 0.5f), new Vector3(0.04f, Radius * 0.8f, 0.95f), Sail);
                }
                // Ripas sobre o pano: dá para ver que é vela de moinho, não tábua.
                for (var k = 1; k < 4; k++) Art.Part(PrimitiveType.Cube, arm, new Vector3(0.35f, Radius * (0.18f + k * 0.2f), 0.5f), new Vector3(0.03f, 0.05f, 0.95f), ElementArt.Wood);
            }
            if (Vida.On) PecaMesh.BallPart(Spin, new Vector3(0.3f, 0f, 0f), Vector3.one * 0.6f, ElementArt.Stop, 12);
            else Art.Part(PrimitiveType.Sphere, Spin, new Vector3(0.3f, 0f, 0f), Vector3.one * 0.6f, ElementArt.Stop);
        }
    }
}
