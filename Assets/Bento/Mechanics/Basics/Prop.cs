using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Enfeite do cenário feito com um modelo do Kenney.</summary>
    public sealed class Prop : MechanicBehaviour
    {
        /// <summary>Falso quando o modelo pedido não existe; a fábrica então descarta o objeto.</summary>
        public bool HasModel { get; private set; }

        protected override void OnInit(Params args)
        {
            Color? tint = args.Has("tint") ? args.GetColor("tint", Color.white) : (Color?)null;
            var name = args.GetString("model", "tree_oak");
            // Cartão 83: enfeite que parece sólido é sólido (colisor pelo desenho); solid=false deixa de atravessar.
            var solid = args.GetBool("solid", true);
            var model = Art.Model(name, transform, Vector3.zero, args.GetFloat("size", 3f), 0f, tint,
                ScenerySolid.Off && args.GetBool("solid", false));
            HasModel = model != null;
            if (HasModel && solid) ScenerySolid.Model(name, model);
        }
    }
}
