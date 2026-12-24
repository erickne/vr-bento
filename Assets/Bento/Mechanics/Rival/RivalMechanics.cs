using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra o rival de corrida: "racer".</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class RivalMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta racer ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("racer", c => MechanicBehaviour.Create<Racer>(c, "Racer"));
        }
    }
}
