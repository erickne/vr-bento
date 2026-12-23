using UnityEngine;

namespace Bento.Core
{
    /// <summary>Matemática pura do direcional flutuante (separada para ser testada sem tela).</summary>
    public static class TouchStickMath
    {
        /// <summary>Do centro (start) até o dedo (current): zero no centro, tamanho 1 a radiusPixels, nunca mais que 1.</summary>
        public static Vector2 Move(Vector2 start, Vector2 current, float radiusPixels)
        {
            if (radiusPixels <= 0f) return Vector2.zero;
            return Vector2.ClampMagnitude((current - start) / radiusPixels, 1f);
        }
    }
}
