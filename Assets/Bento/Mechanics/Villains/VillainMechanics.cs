using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os vilões do pega-pega: "chaser", "patrol" e "thief".</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class VillainMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta chaser, patrol e thief ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("chaser", c => MechanicBehaviour.Create<Villain>(c, "Villain"));
            registry.Register("patrol", c => MechanicBehaviour.Create<Villain>(c, "Villain"));
            registry.Register("thief", c => MechanicBehaviour.Create<Thief>(c, "Thief"));
        }
    }
}
