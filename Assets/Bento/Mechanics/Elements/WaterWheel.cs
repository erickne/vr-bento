using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Roda-d'água ("waterwheel"): aros de madeira, pás e respingo embaixo; leva plataformas de tábua.</summary>
    public sealed class WaterWheel : Wheel
    {
        private const int Paddles = 10;              // pás em volta

        protected override Color PlatformColor => ElementArt.Wood;

        protected override void Decorate()
        {
            foreach (var side in new[] { -0.45f, 0.45f })
            {
                var rim = BiomeArt.Lathe("Ring", BiomeArt.RingProfile, Spin, new Vector3(side, 0f, 0f), new Vector3(Radius * 2f, 2f, Radius * 2f), ElementArt.WoodDark);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            for (var i = 0; i < Paddles; i++)
            {
                var a = i * 360f / Paddles;
                var spoke = new GameObject("Spoke").transform;
                spoke.SetParent(Spin, false);
                spoke.localRotation = Quaternion.Euler(a, 0f, 0f);
                Art.Part(PrimitiveType.Cube, spoke, new Vector3(0f, Radius * 0.5f, 0f), new Vector3(0.12f, Radius, 0.12f), ElementArt.Wood);
                Art.Part(PrimitiveType.Cube, spoke, new Vector3(0f, Radius, 0f), new Vector3(1.1f, 0.12f, 0.7f), ElementArt.Wood);
            }
            Art.Part(PrimitiveType.Cylinder, Spin, Vector3.zero, new Vector3(0.5f, 0.7f, 0.5f), ElementArt.Iron).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Água correndo embaixo, com respingos onde as pás batem.
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.4f, 0.1f, Radius * 1.2f), new Color(0.45f, 0.72f, 0.88f));
            BiomeArt.Particles(transform, new Vector3(0f, 0.2f, Radius * 0.15f), new Color(0.9f, 0.97f, 1f, 0.9f), 0.18f, 0.7f, 10f, new Vector3(0.6f, 2.2f, 0.8f), 0.5f, 9f, 20);
        }
    }
}
