using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Pequenos ajudantes de visual e de argumentos usados pelas peças dos biomas.</summary>
    internal static class BiomeArt
    {
        /// <summary>Tamanho de uma célula do mapa, em metros (os argumentos "size=LxC" vêm em células).</summary>
        public const float CellMeters = 2f;

        /// <summary>Lê "size=LxC" (largura x comprimento, em células) e devolve metros. Valor ruim vira o padrão.</summary>
        public static Vector2 Size(Params args, Vector2 cells)
        {
            var text = args.GetString("size", "");
            var parts = text.ToLowerInvariant().Split('x');
            if (parts.Length == 2
                && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w)
                && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var l)
                && w > 0f && l > 0f)
                cells = new Vector2(w, l);
            return cells * CellMeters;
        }

        /// <summary>Lê uma lista de números separados por vírgula ("6,0,2"); o que faltar ou for ruim fica 0.</summary>
        public static float[] List(string text, int count)
        {
            var result = new float[count];
            var parts = (text ?? "").Split(',');
            for (var i = 0; i < count && i < parts.Length; i++)
                float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result[i]);
            return result;
        }

        /// <summary>Pinta todas as partes visuais de um objeto com a mesma cor.</summary>
        public static void Tint(GameObject root, Color color)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = Art.Paint(color);
        }

        /// <summary>Uma esfera "nuvem" branca para os visuais fofos.</summary>
        public static GameObject Puff(Transform parent, Vector3 at, float size, Color color) =>
            Art.Part(PrimitiveType.Sphere, parent, at, new Vector3(size, size * 0.75f, size), color);
    }
}
