using System;

namespace Bento.Core
{
    /// <summary>
    /// Leva (missão, passo) de um save antigo para um lugar que existe nas missões de hoje (cartão 123).
    /// Nunca falha: missão que mudou de nome vai para a nova; passo além do fim volta ao começo da mesma missão;
    /// missão desconhecida começa a fase do começo. As fases concluídas ficam no save e não passam por aqui.
    /// </summary>
    public static class MissionSaveMap
    {
        /// <summary>Uma regra escrita à mão: na fase Level, (Mission, Step) do save vira (ToMission, ToStep). Step -1 = qualquer passo.</summary>
        public readonly struct Rule
        {
            public readonly string Level, Mission, ToMission;
            public readonly int Step, ToStep;
            public Rule(string level, string mission, int step, string toMission, int toStep)
            {
                Level = level; Mission = mission; Step = step; ToMission = toMission; ToStep = toStep;
            }
        }

        /// <summary>
        /// As trocas do cartão 123. Os ids das missões e o número de passos ficaram iguais nas fases 1 a 8 (o passo de juntar
        /// virou o desafio no mesmo lugar), então só um save que já estava estranho precisa de regra. O da criança
        /// (floresta-2, andar, passo 3: "andar" tem um passo só) recomeça "andar", que agora é a defesa da fogueira.
        /// </summary>
        public static readonly Rule[] Rules =
        {
            new Rule("floresta-2", "andar", -1, "andar", 0),
        };

        /// <summary>Para onde ir com o que o save guardou. missions são as missões de hoje da fase.</summary>
        public static (string Mission, int Step) Map(string level, string mission, int step, MissionDef[] missions)
        {
            missions ??= Array.Empty<MissionDef>();
            foreach (var rule in Rules)
            {
                if (!Same(rule.Level, level) || !Same(rule.Mission, mission)) continue;
                if (rule.Step >= 0 && rule.Step != step) continue;
                // A regra só vale para passo que não existe mais; passo válido fica onde estava.
                var target = Find(missions, rule.ToMission);
                if (target == null) break;
                var steps = target.steps?.Length ?? 0;
                if (rule.Step < 0 && Same(rule.ToMission, mission) && step >= 0 && step < steps) return (mission, step);
                return (rule.ToMission, Math.Max(0, Math.Min(rule.ToStep, Math.Max(0, steps - 1))));
            }
            var def = Find(missions, mission);
            if (def == null) return (null, 0);
            var count = def.steps?.Length ?? 0;
            if (step < 0 || step >= count) return (mission, 0);
            return (mission, step);
        }

        private static MissionDef Find(MissionDef[] missions, string id)
        {
            foreach (var m in missions) if (m != null && Same(m.id, id)) return m;
            return null;
        }

        private static bool Same(string a, string b) => string.Equals(a ?? "", b ?? "", StringComparison.Ordinal);
    }
}
