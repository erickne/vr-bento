using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Poça de lama ou espinheiro de mentira: ao encostar, a criança volta ao ponto seguro, sem dano.</summary>
    public sealed class Hazard : MechanicBehaviour
    {
        private Vector3 _center;
        private Vector3 _size;
        private bool _inside;

        protected override void OnInit(Params args)
        {
            _size = new Vector3(args.GetFloat("w", 2f), args.GetFloat("h", 1f), args.GetFloat("d", 2f));
            _center = new Vector3(0f, _size.y * 0.5f, 0f);
            Art.Part(PrimitiveType.Cube, transform, _center, _size, args.GetColor("color", new Color(0.5f, 0.2f, 0.6f)));
        }

        private void Update()
        {
            var now = PlayerInsideBox(_center, _size);
            if (now && !_inside) Player.Respawn();
            _inside = now;
        }
    }
}
