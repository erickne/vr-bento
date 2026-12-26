using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Teto de caverna sobre um trecho da grade; some enquanto a criança está embaixo.</summary>
    public sealed class Tunnel : MechanicBehaviour
    {
        private const float CeilingThickness = 0.6f; // m de pedra
        private const float WallThickness = 0.5f;    // m das paredes visuais
        private const float Overhang = 0.5f;         // m que o teto passa de cada lado

        private Transform _ceiling;
        private BoxCollider _ceilingCollider;
        private float _amount = 1f;
        private Vector3 _boxCenter;
        private Vector3 _boxSize;

        /// <summary>Verdadeiro enquanto a criança está debaixo do teto.</summary>
        public bool Inside { get; private set; }

        protected override void OnInit(Params args)
        {
            var w = Mathf.Max(1f, args.GetFloat("w", 4f));
            var d = Mathf.Max(1f, args.GetFloat("d", 8f));
            var h = Mathf.Max(1.5f, args.GetFloat("h", 3f));
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            var stone = new Color(0.45f, 0.45f, 0.48f);

            _boxCenter = new Vector3(0f, h * 0.5f, 0f);
            _boxSize = new Vector3(w, h, d);

            // O teto é um grupo na altura h para encolher inteiro ao sumir.
            _ceiling = StructureMechanics.Group(transform, "Ceiling", new Vector3(0f, h, 0f));
            var slab = Art.Part(PrimitiveType.Cube, _ceiling, new Vector3(0f, CeilingThickness * 0.5f, 0f),
                new Vector3(w + 2f * Overhang + 0.04f, CeilingThickness, d + 0.04f), stone);   // cartão 114: 2 cm a mais de cada lado: a ponta do teto caía no plano da face de fora da parede
            _ceilingCollider = slab.AddComponent<BoxCollider>();

            // Paredes laterais firmes: nem toda fase põe parede de grade atrás delas, e parede que se vê tem que segurar.
            for (var side = -1; side <= 1; side += 2)
            {
                // Cartão 114: a parede acaba 3 cm abaixo do topo do teto (que a cobre): o topo dos dois ficava na mesma altura.
                var wallH = h + CeilingThickness - 0.03f;
                Art.Part(PrimitiveType.Cube, transform, new Vector3(side * (w * 0.5f + WallThickness * 0.5f), wallH * 0.5f, 0f),
                    new Vector3(WallThickness + 0.04f, wallH, d + 0.08f), Color.Lerp(stone, Color.black, 0.15f)).AddComponent<BoxCollider>();
            }
        }

        private void Update()
        {
            Inside = PlayerInsideBox(_boxCenter, _boxSize);
            _amount = StructureMechanics.Fade(_ceiling, _amount, !Inside, Time.deltaTime);
            _ceilingCollider.enabled = !Inside;
        }
    }
}
