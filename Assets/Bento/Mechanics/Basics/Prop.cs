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
            var model = Art.Model(args.GetString("model", "tree_oak"), transform, Vector3.zero,
                args.GetFloat("size", 3f), 0f, tint, args.GetBool("solid", false));
            HasModel = model != null;
        }
    }
}
