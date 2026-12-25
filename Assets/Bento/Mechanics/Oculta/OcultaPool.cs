using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "opool": piscina rasa de azulejo (w e d em metros): chão claro com rejunte, borda baixa para subir, água de um
    /// palmo que não machuca nem molha, uma ilha no meio e uma boia que balança. Só lugar para brincar.
    /// </summary>
    public sealed class OcultaPool : MechanicBehaviour
    {
        private const float RimWideM = 0.7f, RimHighM = 0.3f;
        private const float TileLiftM = 0.03f;        // m acima do carpete (não briga com o chão)
        private const float WaterHighM = 0.14f;
        private const float GroutEveryM = 2f;
        private const float IsleM = 2.4f, IsleHighM = 0.3f;
        private const float FloatRingM = 0.55f, FloatTubeM = 0.16f;
        private static readonly Color Grout = new Color(0.70f, 0.80f, 0.84f);

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            var w = Mathf.Max(6f, args.GetFloat("w", 16f));
            var d = Mathf.Max(6f, args.GetFloat("d", 10f));
            var art = new GameObject("Art").transform;
            art.SetParent(transform, false);

            OcultaKit.Box(art, new Vector3(0f, TileLiftM * 0.5f, 0f), new Vector3(w + 2f, TileLiftM, d + 2f), OcultaKit.Tile, false, false, 0.01f);
            for (var x = -w * 0.5f; x <= w * 0.5f + 0.01f; x += GroutEveryM)
                OcultaKit.Box(art, new Vector3(x, TileLiftM + 0.005f, 0f), new Vector3(0.06f, 0.012f, d + 2f), Grout, false, false, 0.004f);
            for (var z = -d * 0.5f; z <= d * 0.5f + 0.01f; z += GroutEveryM)
                OcultaKit.Box(art, new Vector3(0f, TileLiftM + 0.005f, z), new Vector3(w + 2f, 0.012f, 0.06f), Grout, false, false, 0.004f);

            // Borda: quatro muretas baixas (um pulinho passa por cima).
            Rim(art, new Vector3(0f, 0f, d * 0.5f), new Vector3(w + RimWideM, RimHighM, RimWideM));
            Rim(art, new Vector3(0f, 0f, -d * 0.5f), new Vector3(w + RimWideM, RimHighM, RimWideM));
            Rim(art, new Vector3(w * 0.5f, 0f, 0f), new Vector3(RimWideM, RimHighM, d - RimWideM));
            Rim(art, new Vector3(-w * 0.5f, 0f, 0f), new Vector3(RimWideM, RimHighM, d - RimWideM));

            var water = OcultaKit.Box(transform, new Vector3(0f, WaterHighM * 0.5f + TileLiftM, 0f), new Vector3(w - RimWideM, WaterHighM, d - RimWideM), OcultaKit.Water, false, false, 0.01f);
            water.name = "Water";
            water.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(OcultaKit.Water, ToyLook.Finish.Glossy, ToyLook.Kind.Plastic, false);

            var isle = OcultaKit.Box(art, new Vector3(0f, IsleHighM * 0.5f, 0f), new Vector3(IsleM, IsleHighM, IsleM), OcultaKit.Tile, true, false, 0.1f);
            isle.name = "Isle";

            // Escadinha de piscina num canto e a boia.
            foreach (var side in new[] { -0.3f, 0.3f })
            {
                var rail = Vida.On
                    ? Art.Soft(RoundMesh.Capsule(0.05f, 1.1f), art, new Vector3(w * 0.5f - 0.2f, 0f, d * 0.25f + side), OcultaKit.Metal)
                    : Art.Part(PrimitiveType.Cylinder, art, new Vector3(w * 0.5f - 0.2f, 0.55f, d * 0.25f + side), new Vector3(0.1f, 0.55f, 0.1f), OcultaKit.Metal);
                rail.GetComponent<MeshRenderer>().sharedMaterial = OcultaKit.Mat(OcultaKit.Metal);
            }
            Art.Merge(art);

            var ring = Vida.On
                ? Art.Soft(RoundMesh.Torus(FloatRingM, FloatTubeM), transform, new Vector3(-w * 0.25f, WaterHighM + TileLiftM + FloatTubeM * 0.6f, d * 0.2f), OcultaKit.Red)
                : Art.Part(PrimitiveType.Sphere, transform, new Vector3(-w * 0.25f, WaterHighM + TileLiftM + FloatTubeM, d * 0.2f), new Vector3(FloatRingM * 2f, FloatTubeM * 2f, FloatRingM * 2f), OcultaKit.Red);
            ring.name = "Float";
            ring.GetComponent<MeshRenderer>().sharedMaterial = OcultaKit.Mat(OcultaKit.Red);
            Vida.Mark(ring, Vida.Kind.SpinBob, 0.04f, 0.15f);
        }

        private static void Rim(Transform art, Vector3 at, Vector3 size) =>
            OcultaKit.Box(art, new Vector3(at.x, size.y * 0.5f, at.z), size, OcultaKit.Tile, true, false, 0.1f);
    }
}
