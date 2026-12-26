using System;

namespace Bento.Mechanics
{
    /// <summary>
    /// Dica em figuras do Bipe para os desafios (cartão 123): o desafio publica um Signal "dica:race,clock,flag" e o Bipe
    /// mostra os ícones um depois do outro no balão. Sem texto e sem voz nova.
    /// </summary>
    public static class ChallengeHint
    {
        /// <summary>Começo do nome do sinal.</summary>
        public const string SignalPrefix = "dica:";

        /// <summary>Nome do sinal que pede a sequência de ícones.</summary>
        public static string Make(params string[] icons) => SignalPrefix + string.Join(",", icons ?? Array.Empty<string>());

        /// <summary>Os ícones do sinal, ou null se o sinal não é uma dica.</summary>
        public static string[] Parse(string signal)
        {
            if (signal == null || !signal.StartsWith(SignalPrefix, StringComparison.Ordinal)) return null;
            var icons = signal.Substring(SignalPrefix.Length).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            return icons.Length > 0 ? icons : null;
        }
    }
}
