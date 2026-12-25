using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Os tesouros da nave: o coletável de sempre (kind = nome da peça, meta "collect:crystal" etc.)
    /// com o desenho de cada mundo: cristal da Lua, pedra de fogo e doce.
    /// </summary>
    internal static class SpaceTreasure
    {
        public const string Crystal = "crystal";
        public const string Firestone = "firestone";
        public const string Candy = "candy";

        internal static readonly Color Ice = new Color(0.45f, 0.9f, 1f);
        internal static readonly Color IceLight = new Color(0.8f, 0.97f, 1f);
        internal static readonly Color Fire = new Color(1f, 0.35f, 0.1f);
        internal static readonly Color FireCore = new Color(1f, 0.85f, 0.25f);
        internal static readonly Color Pink = new Color(1f, 0.35f, 0.65f);
        internal static readonly Color Cream = new Color(1f, 0.95f, 0.8f);

        /// <summary>Cria o coletável e troca a bola padrão pelo desenho do tesouro.</summary>
        public static GameObject Spawn(SpawnContext c, string kind)
        {
            var inner = new SpawnContext
            {
                Game = c.Game, Parent = c.Parent, Position = c.Position, Yaw = c.Yaw,
                Args = new Params($"kind={kind};amount={Mathf.Max(1, c.Args.GetInt("amount", 1))};radius=0.9"),
            };
            var go = MechanicBehaviour.Create<Collectible>(inner, char.ToUpperInvariant(kind[0]) + kind.Substring(1));
            // Com as formas macias o próprio coletável já montou o tesouro (uma malha só, que gira no shader).
            if (Vida.On) return go;
            var visual = go.transform.GetChild(0);
            for (var i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            switch (kind)
            {
                case Crystal:
                    // Dois cones de base comum: um losango alto.
                    Art.Cone(visual, Vector3.zero, new Vector3(0.38f, 0.42f, 0.38f), Ice);
                    Art.Cone(visual, Vector3.zero, new Vector3(0.38f, 0.28f, 0.38f), IceLight).transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                    break;
                case Firestone:
                    Art.Part(PrimitiveType.Sphere, visual, Vector3.zero, new Vector3(0.42f, 0.34f, 0.4f), Fire);
                    Art.Part(PrimitiveType.Sphere, visual, new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.24f, 0.44f), FireCore);
                    Art.Cone(visual, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.3f, 0.2f), FireCore);
                    break;
                default:
                    // Bala embrulhada: bola rosa e duas pontas de papel creme.
                    Art.Part(PrimitiveType.Sphere, visual, Vector3.zero, Vector3.one * 0.34f, Pink);
                    Art.Cone(visual, new Vector3(0.36f, 0f, 0f), new Vector3(0.22f, 0.2f, 0.22f), Cream).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Art.Cone(visual, new Vector3(-0.36f, 0f, 0f), new Vector3(0.22f, 0.2f, 0.22f), Cream).transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    break;
            }
            return go;
        }
    }
}
