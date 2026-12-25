using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Medidas, cores, sinais e a caixa macia das salas amarelas (fase escondida, cartão 104).</summary>
    public static class OcultaKit
    {
        /// <summary>Lado de uma célula, em metros.</summary>
        public const float CellM = 2f;
        /// <summary>Do chão ao teto, em metros (a câmera de trás cabe embaixo).</summary>
        public const float CeilingM = 4f;
        /// <summary>Raio da quina das paredes e móveis, em metros.</summary>
        public const float BevelM = 0.12f;
        /// <summary>Sinal que a passagem escondida publica quando a criança atravessa a parede.</summary>
        public const string EnterSignal = "oculta-entrar";
        /// <summary>Sinal que a porta de saída publica.</summary>
        public const string ExitSignal = "oculta-sair";

        public static readonly Color Wall = new Color(0.92f, 0.86f, 0.58f);
        public static readonly Color Skirting = new Color(0.66f, 0.57f, 0.36f);
        public static readonly Color Ceiling = new Color(0.90f, 0.88f, 0.78f);
        public static readonly Color PanelOn = new Color(1f, 0.97f, 0.80f);
        public static readonly Color PanelOff = new Color(0.50f, 0.49f, 0.44f);
        public static readonly Color Frame = new Color(0.62f, 0.60f, 0.54f);
        public static readonly Color Wood = new Color(0.62f, 0.44f, 0.26f);
        public static readonly Color WoodDark = new Color(0.45f, 0.31f, 0.18f);
        public static readonly Color Metal = new Color(0.66f, 0.68f, 0.72f);
        public static readonly Color Dark = new Color(0.20f, 0.21f, 0.25f);
        public static readonly Color Green = new Color(0.25f, 0.85f, 0.45f);
        public static readonly Color Red = new Color(0.90f, 0.25f, 0.22f);
        public static readonly Color Tile = new Color(0.92f, 0.95f, 0.96f);
        public static readonly Color Water = new Color(0.40f, 0.80f, 0.92f);
        /// <summary>Luz dos painéis do teto: branco quente, fraca (são muitas e somam).</summary>
        public static readonly Color LightTint = new Color(0.62f, 0.59f, 0.48f);
        /// <summary>Luz fria da lâmpada que zumbe em cima da passagem escondida.</summary>
        public static readonly Color ColdTint = new Color(0.80f, 0.92f, 1.05f);

        /// <summary>Material liso da cor (sem contorno); glow = aceso por conta própria.</summary>
        public static Material Mat(Color color, bool glow = false) =>
            ToyLook.Paint(color, glow ? ToyLook.Finish.Emissive : ToyLook.Finish.Matte, ToyLook.Kind.Plastic, false);

        /// <summary>
        /// Caixa de quinas macias (ou cubo, com a vida desligada) centrada em center, em metros. solid põe colisor.
        /// </summary>
        public static GameObject Box(Transform parent, Vector3 center, Vector3 size, Color color, bool solid, bool glow = false, float bevel = BevelM)
        {
            GameObject go;
            if (Vida.On)
            {
                var least = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                go = Art.Soft(RoundMesh.SoftBox(size, Mathf.Min(bevel, least * 0.45f)), parent, center, color);
            }
            else go = Art.Part(PrimitiveType.Cube, parent, center, size, color);
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color, glow);
            if (solid) go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>Gira a peça pelo argumento yaw (graus), somado ao giro que ela já tem.</summary>
        public static void Turn(Transform piece, Params args)
        {
            var yaw = args.GetFloat("yaw", 0f);
            if (yaw != 0f) piece.rotation = Quaternion.Euler(0f, piece.eulerAngles.y + yaw, 0f);
        }
    }
}
