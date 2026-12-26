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
            var model = Art.Model(name, transform, Vector3.down * 0.03f, args.GetFloat("size", 3f), 0f, tint,
                ScenerySolid.Off && args.GetBool("solid", false));
            HasModel = model != null;
            if (HasModel && solid) ScenerySolid.Model(name, model);
            if (HasModel) Life(name, model);
        }

        private const float PalmSwayM = 0.16f;     // m que o alto da palmeira vai com o vento
        private const float TreeSwayM = 0.08f;
        private const float ShroomBreath = 0.03f;  // fração que o cogumelo incha e desincha

        // Vida (cartão 98): só desenho, pela marca na malha; o colisor do tronco não mexe.
        private static void Life(string name, GameObject model)
        {
            var kind = name.Contains("palm") || name.StartsWith("tree_") ? Vida.Kind.Sway : name.Contains("mushroom") ? Vida.Kind.Breathe : Vida.Kind.None;
            if (kind == Vida.Kind.None || !Vida.On) return;
            var amount = kind == Vida.Kind.Breathe ? ShroomBreath : name.Contains("palm") ? PalmSwayM : TreeSwayM;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                Vida.Mark(filter.gameObject, kind, amount, kind == Vida.Kind.Breathe ? 0.6f : 1f);
        }
    }
}
