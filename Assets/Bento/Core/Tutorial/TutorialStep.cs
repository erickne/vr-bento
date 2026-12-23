namespace Bento.Core
{
    /// <summary>Os passos do tutorial, na ordem em que a criança os faz.</summary>
    public enum TutorialStep { Walk = 0, Jump = 1, Look = 2, Action = 3, Bubble = 4 }

    /// <summary>Dados fixos de cada passo (ícone do modo sem toque).</summary>
    internal static class TutorialStepInfo
    {
        /// <summary>Quantos passos existem.</summary>
        public const int Count = 5;

        /// <summary>Ícone mostrado no centro inferior quando não há toque na tela.</summary>
        public static string Icon(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Walk: return "paw";
                case TutorialStep.Jump: return "jump";
                case TutorialStep.Look: return "flag";
                case TutorialStep.Action: return "speed";
                default: return "bubble";
            }
        }
    }
}
