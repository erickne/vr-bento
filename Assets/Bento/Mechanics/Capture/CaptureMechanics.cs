using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as mecânicas de captura: bicho ("creature") e cercadinho ("pen").</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class CaptureMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        public static void Register(MechanicRegistry registry)
        {
            registry.Register("creature", c => MechanicBehaviour.Create<Creature>(c, "Creature"));
            registry.Register("pen", c => MechanicBehaviour.Create<Pen>(c, "Pen"));
        }
    }
}
