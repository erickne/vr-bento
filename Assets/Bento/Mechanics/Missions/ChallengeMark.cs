using System;
using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponto invisível para onde a seta do guia aponta num desafio (a próxima argola, o ladrão, a saída, a fogueira).
    /// O desafio mexe este objeto e diz quando ele vale; o guia acha a peça pelo Answers, como qualquer outra.
    /// </summary>
    public sealed class ChallengeMark : MechanicBehaviour
    {
        private Func<string, bool> _answers;

        /// <summary>Liga o ponto ao desafio dono: answers diz se ele responde ao objetivo agora.</summary>
        public void Bind(Func<string, bool> answers) => _answers = answers;

        protected override void OnInit(Params args) { }

        public override bool Answers(string goal) => _answers != null && _answers(goal);

        // Na frente das bandeiras: durante o desafio a seta é dele.
        public override int GoalPriority => 10;
    }
}
