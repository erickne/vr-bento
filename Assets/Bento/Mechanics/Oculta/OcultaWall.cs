using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "owall": uma célula de parede amarela. As células vizinhas viram uma parede só (OcultaShell), com teto por cima.
    /// pillar=true faz um pilar fino sozinho, que não se junta às paredes.
    /// </summary>
    public sealed class OcultaWall : MechanicBehaviour
    {
        private const float PillarM = 1f;          // m de lado do pilar
        private const float PillarFootM = 1.3f;    // m de lado do pé e do capitel
        private const float PillarFootHighM = 0.3f;

        /// <summary>Verdadeiro se esta célula é um pilar solto.</summary>
        public bool Pillar { get; private set; }

        protected override void OnInit(Params args)
        {
            Pillar = args.GetBool("pillar", false);
            var shell = OcultaShell.For(transform.parent);
            if (!Pillar) { shell.Add(transform.position); return; }
            shell.Cover(transform.position);
            var h = OcultaKit.CeilingM;
            OcultaKit.Box(transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(PillarM, h, PillarM), OcultaKit.Wall, true);
            OcultaKit.Box(transform, new Vector3(0f, PillarFootHighM * 0.5f, 0f), new Vector3(PillarFootM, PillarFootHighM, PillarFootM), OcultaKit.Skirting, false);
            OcultaKit.Box(transform, new Vector3(0f, h - PillarFootHighM * 0.5f, 0f), new Vector3(PillarFootM, PillarFootHighM, PillarFootM), OcultaKit.Skirting, false);
        }
    }
}
