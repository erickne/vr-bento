using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Sacada presa numa parede: piso em balanço com mãos-francesas, corrimão nos três lados e moldura de porta.
    /// A parede fica em z=0 local e a sacada vai para +z. Args: h (altura do piso, m), w, d (m), look.
    /// </summary>
    public sealed class Balcony : CastlePiece
    {
        protected override void Make(Params args)
        {
            var h = Mathf.Max(1f, args.GetFloat("h", CastleKit.StoreyM));
            var w = Mathf.Max(1.6f, args.GetFloat("w", 3.2f));
            var d = Mathf.Max(1.2f, args.GetFloat("d", 2f));
            var g = Site.Group("Balcony", Vector3.zero);
            CastleParts.Floor(Site, new Vector3(0f, h, d * 0.5f), w, d, Style.Floor, g, "balcony");
            Site.Block(new Vector3(0f, h - 0.25f, d * 0.5f), new Vector3(w + 0.2f, 0.2f, d + 0.1f), Style.Trim, 0f, g);
            foreach (var x in new[] { -w * 0.35f, w * 0.35f })
            {
                var brace = Site.Cube(new Vector3(x, h - 0.8f, 0.45f), new Vector3(0.3f, 1.1f, 0.9f), Style.Trim, 0f, g);
                brace.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                Site.Hull(brace);   // mão-francesa firme
            }
            CastleParts.Rail(Site, new Vector3(-w * 0.5f, h, 0.05f), new Vector3(-w * 0.5f, h, d), h, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-w * 0.5f, h, d - 0.07f), new Vector3(w * 0.5f, h, d - 0.07f), h, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(w * 0.5f, h, d), new Vector3(w * 0.5f, h, 0.05f), h, g, Style.Trim);
            // Vaso de flor no canto: enfeite que dá escala.
            Site.Shape(PrimitiveType.Cylinder, new Vector3(w * 0.5f - 0.4f, h + 0.2f, d - 0.4f), new Vector3(0.4f, 0.2f, 0.4f), Style.Roof, 0f, g);
            Site.Hull(Site.Shape(PrimitiveType.Sphere, new Vector3(w * 0.5f - 0.4f, h + 0.55f, d - 0.4f), new Vector3(0.5f, 0.4f, 0.5f), new Color(0.35f, 0.7f, 0.3f), 0f, g));
            Site.Link(new Vector3(0f, h, -0.8f), new Vector3(0f, h, d * 0.5f), true, "balcony");
        }
    }
}
