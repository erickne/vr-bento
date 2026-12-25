using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Como um tipo de chão especial se desenha (cartão 92): cores do miolo, da beirada e da faixa que mistura com o
    /// chão, o relevo da beirada e o que o sombreador anima. Um material por tipo, em cache: uma chamada de desenho
    /// por tipo e por fase.
    /// </summary>
    public sealed class PatchLook
    {
        /// <summary>Largura da beirada (para dentro da borda), em metros.</summary>
        public float LipWidth = 0.35f;
        /// <summary>Altura da beirada acima do miolo, em metros (0 = rente, como o gelo).</summary>
        public float LipHeight = 0.05f;
        /// <summary>Largura da faixa de mistura com o chão (para fora da borda), em metros.</summary>
        public float BandWidth = 0.55f;

        /// <summary>Material deste tipo.</summary>
        public Material Material { get; private set; }

        private static readonly Dictionary<string, PatchLook> Looks = new Dictionary<string, PatchLook>();

        /// <summary>Cores e movimento de um tipo. Pedidos repetidos com a mesma chave devolvem o mesmo objeto.</summary>
        public struct Spec
        {
            public Color Core, Deep, Lip, Band;
            public float Glow, LipGlow, BandGlow, Swirl, Boil, Gloss, Flow, Cracks, Frost, Speed;
            public float LipWidth, LipHeight, BandWidth;
        }

        /// <summary>O visual do tipo key, criado na primeira vez.</summary>
        public static PatchLook For(string key, Spec s)
        {
            if (Looks.TryGetValue(key, out var look) && look.Material != null) return look;
            var m = Art.GroundPatch();
            m.name = "Patch_" + key;
            m.SetColor("_Core", s.Core);
            m.SetColor("_Deep", s.Deep);
            m.SetColor("_Lip", s.Lip);
            m.SetColor("_Band", s.Band);
            m.SetFloat("_Glow", s.Glow);
            m.SetFloat("_LipGlow", s.LipGlow);
            m.SetFloat("_BandGlow", s.BandGlow);
            m.SetFloat("_Swirl", s.Swirl);
            m.SetFloat("_Boil", s.Boil);
            m.SetFloat("_Gloss", s.Gloss);
            m.SetFloat("_Flow", s.Flow);
            m.SetFloat("_Cracks", s.Cracks);
            m.SetFloat("_Frost", s.Frost);
            m.SetFloat("_Speed", s.Speed <= 0f ? 1f : s.Speed);
            m.SetFloat("_LipWidth", s.LipWidth);
            m.SetFloat("_BandWidth", s.BandWidth);
            look = new PatchLook { Material = m, LipWidth = s.LipWidth, LipHeight = s.LipHeight, BandWidth = s.BandWidth };
            Looks[key] = look;
            return look;
        }
    }
}
