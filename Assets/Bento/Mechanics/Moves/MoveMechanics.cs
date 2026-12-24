using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças que pedem os movimentos do botão de ação (barrigada, arrancada).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class MoveMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta crate, cracked e heavy.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("crate", c => MechanicBehaviour.Create<Crate>(c, "Crate"));
            registry.Register("cracked", c => MechanicBehaviour.Create<CrackedFloor>(c, "CrackedFloor"));
            registry.Register("heavy", c => MechanicBehaviour.Create<HeavyButton>(c, "HeavyButton"));
        }
    }
}
