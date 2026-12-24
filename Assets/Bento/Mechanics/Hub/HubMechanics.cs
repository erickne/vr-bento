using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças da nave como base: santuário dos bichos salvos ("sanctuary") e espelho do guarda-roupa ("mirror").</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class HubMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        public static void Register(MechanicRegistry registry)
        {
            registry.Register("sanctuary", c => MechanicBehaviour.Create<Sanctuary>(c, "Sanctuary"));
            registry.Register("mirror", c => MechanicBehaviour.Create<Mirror>(c, "Mirror"));
        }
    }
}
