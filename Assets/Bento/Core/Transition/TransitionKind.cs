using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os jeitos de trocar de tela (cartão 122). Cada tela nova escolhe um; o desenho mora em TransitionView.</summary>
    public enum TransitionKind
    {
        /// <summary>Menus: cortina macia que passa da esquerda para a direita.</summary>
        Menu,
        /// <summary>Menus, na volta: a mesma cortina, da direita para a esquerda.</summary>
        MenuBack,
        /// <summary>Entrar e sair de fase: um círculo fecha na criança e abre na tela nova, na cor do céu.</summary>
        Iris,
        /// <summary>Voltar ao ponto de salvar: o mesmo círculo, mais curto.</summary>
        Respawn,
        /// <summary>Cenas de história: some até a cor escura e volta.</summary>
        Cut,
        /// <summary>Chegada do chefão: recorte torto em diagonal, cor de aviso e clarão.</summary>
        Boss,
        /// <summary>Só um fade simples (é o único que o óculos usa).</summary>
        Fade
    }

    /// <summary>Tempos, cor e regras de cada TransitionKind. Tudo em segundos de tempo real (nunca Time.timeScale).</summary>
    public readonly struct TransitionPlan
    {
        /// <summary>Quanto o último quadro de uma fase pode andar: um quadro travado não pula a transição.</summary>
        public const float MaxStepSeconds = 0.05f;

        /// <summary>Segundos fechando (a tela velha some).</summary>
        public readonly float Out;
        /// <summary>Segundos abrindo (a tela nova aparece).</summary>
        public readonly float In;
        /// <summary>A cor que cobre a tela.</summary>
        public readonly Color Color;
        /// <summary>O mundo da fase fica parado de quando a tela cobre até acabar de abrir (nada ataca atrás do véu).</summary>
        public readonly bool FreezeWorld;

        private TransitionPlan(float outSeconds, float inSeconds, Color color, bool freezeWorld)
        {
            Out = outSeconds; In = inSeconds; Color = color; FreezeWorld = freezeWorld;
        }

        /// <summary>Azul-céu da marca, um pouco mais claro: o céu das fases.</summary>
        public static readonly Color Sky = Estilo.Lighter(Estilo.Primary, 0.12f);

        /// <summary>O plano de cada tipo.</summary>
        public static TransitionPlan For(TransitionKind kind)
        {
            switch (kind)
            {
                case TransitionKind.Menu:
                case TransitionKind.MenuBack: return new TransitionPlan(0.2f, 0.2f, Estilo.Surface, false);
                case TransitionKind.Iris: return new TransitionPlan(0.35f, 0.35f, Sky, true);
                case TransitionKind.Respawn: return new TransitionPlan(0.25f, 0.25f, Sky, true);
                case TransitionKind.Cut: return new TransitionPlan(0.3f, 0.3f, Estilo.WellColor, false);
                case TransitionKind.Boss: return new TransitionPlan(0.4f, 0.4f, Estilo.Ink, false);
                default: return new TransitionPlan(0.2f, 0.2f, Estilo.WellColor, false);
            }
        }

        /// <summary>Suaviza 0..1 (começa e termina devagar).</summary>
        public static float Ease(float p)
        {
            p = Mathf.Clamp01(p);
            return p * p * (3f - 2f * p);
        }
    }
}
