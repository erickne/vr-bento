using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bloco sólido com a base no chão, para plataformas extras.</summary>
    public sealed class Block : MechanicBehaviour
    {
        protected override void OnInit(Params args)
        {
            var size = new Vector3(args.GetFloat("w", 2f), args.GetFloat("h", 1f), args.GetFloat("d", 2f));
            var center = new Vector3(0f, size.y * 0.5f, 0f);
            Art.Part(PrimitiveType.Cube, transform, center, size, args.GetColor("color", new Color(0.55f, 0.55f, 0.58f)));
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }
    }
}
