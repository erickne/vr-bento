using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças de arvorismo (tirolesa, ponte de cordas, troncos e corda de balanço).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class AdventureMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta zipline, ropebridge, stumps e swing.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("zipline", c => MechanicBehaviour.Create<Zipline>(c, "Zipline"));
            registry.Register("ropebridge", c => MechanicBehaviour.Create<RopeBridge>(c, "RopeBridge"));
            registry.Register("stumps", c => MechanicBehaviour.Create<Stumps>(c, "Stumps"));
            registry.Register("swing", c => MechanicBehaviour.Create<SwingRope>(c, "SwingRope"));
        }
    }
}
