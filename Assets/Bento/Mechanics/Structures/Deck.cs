using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Laje parada no ar, para andares por cima de caminhos. O topo fica no y da peça.</summary>
    public sealed class Deck : MechanicBehaviour
    {
        private const float BoardStep = 1f;          // m de cada tábua
        private const float BoardGap = 0.03f;        // m de vão entre tábuas
        private const float RailHeight = 0.5f;       // m do guarda-corpo
        private const float RailThickness = 0.08f;   // m
        private const float PostDepth = 12f;         // m que as estacas descem
        private const float PostWidth = 0.25f;       // m

        protected override void OnInit(Params args)
        {
            var w = Mathf.Max(0.5f, args.GetFloat("w", 4f));
            var d = Mathf.Max(0.5f, args.GetFloat("d", 4f));
            var thick = Mathf.Max(0.05f, args.GetFloat("thick", 0.3f));
            var color = StructureMechanics.LookColor(args.GetString("look", "wood"));
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);

            // Tábuas deitadas ao longo de x, uma a cada metro de profundidade.
            var count = Mathf.CeilToInt(d / BoardStep);
            var boardDepth = d / count;
            for (var i = 0; i < count; i++)
            {
                var z = -d * 0.5f + boardDepth * (i + 0.5f);
                var shade = (i % 2 == 0) ? color : Color.Lerp(color, Color.black, 0.12f);
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, -thick * 0.5f, z),
                    new Vector3(w, thick, Mathf.Max(0.05f, boardDepth - BoardGap)), shade);
            }

            // Topo do colisor em y = 0 da peça.
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -thick * 0.5f, 0f);
            box.size = new Vector3(w, thick, d);

            if (args.GetBool("rail")) BuildRails(w, d, color);
            if (args.GetBool("posts")) BuildPosts(w, d, thick, color);
        }

        /// <summary>Guarda-corpo baixo nas bordas longas, só visual.</summary>
        private void BuildRails(float w, float d, Color color)
        {
            var alongX = w >= d;
            var length = alongX ? w : d;
            var offset = (alongX ? d : w) * 0.5f - RailThickness;
            for (var side = -1; side <= 1; side += 2)
            {
                var center = alongX ? new Vector3(0f, RailHeight, side * offset) : new Vector3(side * offset, RailHeight, 0f);
                var size = alongX ? new Vector3(length, RailThickness, RailThickness) : new Vector3(RailThickness, RailThickness, length);
                Art.Part(PrimitiveType.Cube, transform, center, size, color);
                for (var end = -1; end <= 1; end += 2)
                {
                    var shift = end * (length * 0.5f - RailThickness);
                    var post = alongX ? new Vector3(shift, RailHeight * 0.5f, side * offset) : new Vector3(side * offset, RailHeight * 0.5f, shift);
                    Art.Part(PrimitiveType.Cube, transform, post, new Vector3(RailThickness, RailHeight, RailThickness), color);
                }
            }
        }

        /// <summary>Quatro estacas nos cantos descendo até o chão, só visual.</summary>
        private void BuildPosts(float w, float d, float thick, Color color)
        {
            var dark = Color.Lerp(color, Color.black, 0.3f);
            for (var sx = -1; sx <= 1; sx += 2)
                for (var sz = -1; sz <= 1; sz += 2)
                    Art.Part(PrimitiveType.Cylinder, transform,
                        new Vector3(sx * (w * 0.5f - PostWidth), -thick - PostDepth * 0.5f, sz * (d * 0.5f - PostWidth)),
                        new Vector3(PostWidth, PostDepth * 0.5f, PostWidth), dark); // cilindro tem 2 m de altura
        }
    }
}
