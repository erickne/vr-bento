using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra o rival de corrida: "racer".</summary>
    public static class RivalMechanics
    {
        /// <summary>Acrescenta racer ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("racer", c => MechanicBehaviour.Create<Racer>(c, "Racer"));
        }
    }
}
