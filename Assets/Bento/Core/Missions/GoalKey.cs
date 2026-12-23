using System;

namespace Bento.Core
{
    /// <summary>Compara o objetivo escrito no nível com o que aconteceu no jogo.</summary>
    public static class GoalKey
    {
        /// <summary>"collect:nut" casa com "collect:nut"; "deliver:*" casa com qualquer "deliver:x".</summary>
        public static bool Matches(string goal, string key)
        {
            if (string.IsNullOrEmpty(goal) || string.IsNullOrEmpty(key)) return false;
            if (string.Equals(goal, key, StringComparison.OrdinalIgnoreCase)) return true;

            var goalColon = goal.IndexOf(':');
            var keyColon = key.IndexOf(':');
            if (goalColon < 0 || keyColon < 0) return false;
            // Só o curinga puro "*" depois dos dois-pontos vale como qualquer um.
            if (goal.Substring(goalColon + 1) != "*") return false;
            return string.Equals(goal.Substring(0, goalColon), key.Substring(0, keyColon),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
