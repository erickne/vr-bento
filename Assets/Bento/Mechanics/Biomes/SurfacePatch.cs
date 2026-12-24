using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Mancha retangular no chão (areia, lama, gelo, lava): base que sabe se a criança está em cima.</summary>
    public abstract class SurfacePatch : MechanicBehaviour
    {
        private const float SlabThickness = 0.1f;    // m, espessura da lâmina colorida sobre o chão
        private const float LiquidLift = 0.035f;     // m do líquido acima da lâmina (a onda não pode afundar nela)
        private const float FeetBelow = 0.4f;        // m abaixo do chão que ainda conta como "em cima"
        private const float FeetAbove = 0.9f;        // m acima do chão que ainda conta (pular por cima livra)

        private struct Bubble { public Transform Part; public Vector2 At; public float Period; public float Offset; public float Size; }
        private readonly List<Bubble> _bubbles = new List<Bubble>();

        /// <summary>Largura (x) e comprimento (z) da mancha, em metros.</summary>
        protected Vector2 Extent { get; private set; }
        /// <summary>Verdadeiro se os pés da criança estão sobre a mancha neste quadro.</summary>
        public bool PlayerOn { get; private set; }

        /// <summary>Cor da lâmina.</summary>
        protected abstract Color SlabColor { get; }
        /// <summary>Tamanho padrão em células quando o nível não diz "size=".</summary>
        protected virtual Vector2 DefaultCells => new Vector2(2f, 2f);
        /// <summary>Chamado todo quadro; on diz se a criança está em cima.</summary>
        protected abstract void Tick(bool on);
        /// <summary>Enfeites extras, depois da lâmina.</summary>
        protected virtual void Decorate(Params args) { }
        /// <summary>Líquido com ondinhas por cima da lâmina (lava, lama, areia). Nulo deixa só a lâmina.</summary>
        protected virtual Material LiquidMaterial => null;
        /// <summary>Altura do topo da lâmina, em metros (onde ficam os enfeites).</summary>
        protected const float SlabTop = SlabThickness + LiquidLift;

        protected override void OnInit(Params args)
        {
            Extent = BiomeArt.Size(args, DefaultCells);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, SlabThickness * 0.5f, 0f),
                new Vector3(Extent.x, SlabThickness, Extent.y), SlabColor);
            var liquid = LiquidMaterial;
            if (liquid != null)
            {
                // Um quadradinho por meio metro: a onda do sombreador precisa de vértices para mexer.
                var cells = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(Extent.x * 2f), 1, 24), Mathf.Clamp(Mathf.RoundToInt(Extent.y * 2f), 1, 24));
                BiomeArt.Sheet("Liquid", cells.x, cells.y, transform, new Vector3(0f, SlabThickness + LiquidLift, 0f), Extent, liquid);
            }
            Decorate(args);
        }

        private void Update()
        {
            PlayerOn = FeetOn();
            Tick(PlayerOn);
            AnimateBubbles();
        }

        private bool FeetOn()
        {
            if (Player == null) return false;
            var local = transform.InverseTransformPoint(Player.Body.position);
            return Mathf.Abs(local.x) <= Extent.x * 0.5f && Mathf.Abs(local.z) <= Extent.y * 0.5f
                && local.y >= -FeetBelow && local.y <= FeetAbove;
        }

        /// <summary>Bolhas que crescem, estouram e recomeçam em pontos fixos da mancha.</summary>
        protected void AddBubbles(int count, float size, Color color, float period)
        {
            for (var i = 0; i < count; i++)
            {
                // Posições espalhadas sem sorteio: o mesmo nível sempre desenha igual.
                var u = Mathf.Repeat(0.37f + i * 0.618f, 1f) - 0.5f;
                var v = Mathf.Repeat(0.11f + i * 0.382f, 1f) - 0.5f;
                var part = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.01f, color).transform;
                _bubbles.Add(new Bubble
                {
                    Part = part, At = new Vector2(u * (Extent.x - size), v * (Extent.y - size)),
                    Period = period * (0.8f + 0.4f * Mathf.Repeat(i * 0.31f, 1f)), Offset = i * 0.173f, Size = size,
                });
            }
        }

        private void AnimateBubbles()
        {
            foreach (var b in _bubbles)
            {
                var f = Mathf.Repeat(Time.time / b.Period + b.Offset, 1f);
                var s = b.Size * Mathf.Sin(f * Mathf.PI);
                b.Part.localScale = new Vector3(s, s * 0.8f, s);
                b.Part.localPosition = new Vector3(b.At.x, SlabThickness + s * 0.25f, b.At.y);
            }
        }
    }
}
