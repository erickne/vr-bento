using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Estante giratória: passagem secreta disfarçada de estante de livros que gira 90° na dobradiça. Mesmos args de secretdoor.</summary>
    public sealed class Bookcase : SecretDoor
    {
        private static readonly Color[] Books =
        {
            new Color(0.85f, 0.25f, 0.25f), new Color(0.25f, 0.45f, 0.85f), new Color(0.95f, 0.75f, 0.2f),
            new Color(0.3f, 0.7f, 0.35f), new Color(0.6f, 0.35f, 0.75f)
        };

        protected override string DefaultLook => "wood";

        protected override void BuildPanel()
        {
            // A folha gira na beira esquerda: o desenho fica deslocado meia largura para a direita do pivô.
            Panel.localPosition = new Vector3(-W * 0.5f, 0f, 0f);
            var c = new Vector3(W * 0.5f, 0f, 0f);
            Art.Part(PrimitiveType.Cube, Panel, c + new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, ThickM), Style.Wood);
            var shelves = 4;
            for (var i = 0; i < shelves; i++)
            {
                var y = 0.3f + i * (H - 0.4f) / shelves;
                Art.Part(PrimitiveType.Cube, Panel, c + new Vector3(0f, y, -ThickM * 0.5f - 0.05f), new Vector3(W - 0.1f, 0.08f, 0.12f), Style.Trim);
                for (var k = 0; k < 6; k++)
                {
                    var bh = 0.35f + CastleKit.Hash(i, k) * 0.2f;
                    Art.Part(PrimitiveType.Cube, Panel, c + new Vector3(-W * 0.4f + k * W * 0.16f, y + 0.04f + bh * 0.5f, -ThickM * 0.5f - 0.08f),
                        new Vector3(W * 0.12f, bh, 0.16f), Books[(i * 3 + k) % Books.Length]);
                }
            }
            var box = Panel.gameObject.AddComponent<BoxCollider>();
            box.center = c + new Vector3(0f, H * 0.5f, 0f);
            box.size = new Vector3(W, H, ThickM);
        }

        protected override void Pose(float t) => Panel.localRotation = Quaternion.Euler(0f, -90f * Mathf.SmoothStep(0f, 1f, t), 0f);
    }
}
