using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O estilo único da interface (HUD, pausa, controles de toque): paleta, raios, traços, espaços, tamanhos de toque,
    /// números e tempos de animação. Tudo é código; os desenhos (painel, pílula, botão, barra, anel) saem de
    /// <c>Estilo.Sprite*</c> e <c>Estilo.Panel/Pill/Button/...</c>. Brinquedo de plástico: cantos bem redondos, contorno
    /// escuro, brilho no alto e sombra embaixo. Os números estão em pixels da tela de referência 1920x1080.
    /// </summary>
    public static partial class Estilo
    {
        // ---- paleta ----
        /// <summary>Contorno e texto escuro (o mesmo roxo dos ícones).</summary>
        public static readonly Color Ink = new Color32(42, 23, 69, 255);
        /// <summary>Fundo dos painéis: ameixa escura, boa sobre fundo claro ou escuro.</summary>
        public static readonly Color Surface = new Color32(62, 40, 112, 255);
        /// <summary>Fundo mais fundo, para trilhos de barra e buracos.</summary>
        public static readonly Color WellColor = new Color32(30, 18, 56, 255);
        /// <summary>Papel creme: fichas acesas e cartões de destaque.</summary>
        public static readonly Color Cream = new Color32(255, 246, 224, 255);
        /// <summary>Azul-céu: ação principal e vista.</summary>
        public static readonly Color Primary = new Color32(61, 165, 255, 255);
        /// <summary>Amarelo-sol: o que está ativo, a tarefa atual, o anel de recarga.</summary>
        public static readonly Color Accent = new Color32(255, 210, 63, 255);
        /// <summary>Verde: feito, certo, continuar.</summary>
        public static readonly Color Good = new Color32(67, 209, 106, 255);
        /// <summary>Laranja: atenção, recomeçar.</summary>
        public static readonly Color Warn = new Color32(255, 159, 46, 255);
        /// <summary>Vermelho-rosa: perdido, cansado, sair.</summary>
        public static readonly Color Bad = new Color32(255, 77, 106, 255);
        /// <summary>Lilás apagado: o que ainda não se tem (silhueta, trancado).</summary>
        public static readonly Color Locked = new Color32(104, 90, 146, 255);
        /// <summary>Véu escuro atrás da pausa.</summary>
        public static readonly Color Scrim = new Color(0.07f, 0.04f, 0.15f, 0.92f);

        // ---- cantos e traços (px de referência) ----
        /// <summary>Raio dos painéis grandes.</summary>
        public const float RadiusPanel = 28f;
        /// <summary>Raio das fichas e cartões pequenos.</summary>
        public const float RadiusChip = 18f;
        /// <summary>Espessura do contorno escuro dos painéis.</summary>
        public const float StrokePanel = 3.5f;
        /// <summary>Espessura do anel de recarga e de tanque.</summary>
        public const float StrokeRing = 11f;

        // ---- espaços (escala de 4 a 48) ----
        /// <summary>Menor vão.</summary>
        public const float Space1 = 4f;
        /// <summary>Vão entre ícone e barra.</summary>
        public const float Space2 = 8f;
        /// <summary>Vão entre fichas.</summary>
        public const float Space3 = 14f;
        /// <summary>Respiro dentro de um painel.</summary>
        public const float Space4 = 20f;
        /// <summary>Vão entre grupos.</summary>
        public const float Space5 = 32f;
        /// <summary>Margem da borda da tela (dentro da área segura).</summary>
        public const float Margin = 36f;

        // ---- toque (pixels de referência 1920x1080: 88 px dão ~1,5 cm num iPad) ----
        /// <summary>Menor alvo de toque.</summary>
        public const float TouchMin = 88f;
        /// <summary>Botão grande da pausa.</summary>
        public const float TouchBig = 150f;

        // ---- números e tamanhos ----
        /// <summary>Corpo do número grande (contadores).</summary>
        public const int NumberBig = 64;
        /// <summary>Corpo do número médio (progresso).</summary>
        public const int NumberMid = 46;
        /// <summary>Corpo do número pequeno (selos).</summary>
        public const int NumberSmall = 34;
        /// <summary>Altura das pílulas do HUD.</summary>
        public const float PillHeight = 84f;
        /// <summary>Altura das barras de progresso.</summary>
        public const float BarHeight = 18f;
        /// <summary>Alturas das barras de progresso (as únicas três): pequena (tarefa), média (cartões) e grande (chefão).</summary>
        public const float BarSmall = 18f, BarMedium = 24f, BarLarge = 30f;
        /// <summary>Folga entre o trilho e o enchimento (px de referência).</summary>
        public const float BarInset = 3f;

        // ---- animação (segundos) ----
        /// <summary>Tempo do salto de um número que mudou.</summary>
        public const float PopSeconds = 0.22f;
        /// <summary>Escala máxima do salto.</summary>
        public const float PopScale = 1.28f;
        /// <summary>Tempo do aperto de um botão.</summary>
        public const float PressSeconds = 0.08f;
        /// <summary>Escala de um botão apertado.</summary>
        public const float PressScale = 0.92f;
        /// <summary>Tempo de uma barra que anda até o valor novo.</summary>
        public const float BarSeconds = 0.25f;
        /// <summary>Batidas por segundo do respiro de um botão em foco.</summary>
        public const float FocusHz = 1.6f;

        /// <summary>Cor mais clara que c (mistura com branco).</summary>
        public static Color Lighter(Color c, float k) => Color.Lerp(c, Color.white, k);

        /// <summary>Cor mais escura que c (mistura com o contorno).</summary>
        public static Color Darker(Color c, float k) => Color.Lerp(c, Ink, k);

        /// <summary>Mesma cor com outra transparência.</summary>
        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
