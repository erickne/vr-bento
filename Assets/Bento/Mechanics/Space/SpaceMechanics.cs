using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças da Viagem ao espaço (gravidade baixa, jato, chão que gruda e que quica, tesouros).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class SpaceMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta lowgravity, jetpack, fuelpad, sticky, bouncy, crystal, firestone e candy.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("lowgravity", c => MechanicBehaviour.Create<LowGravity>(c, "LowGravity"));
            registry.Register("jetpack", c => MechanicBehaviour.Create<Jetpack>(c, "Jetpack"));
            registry.Register("fuelpad", c => MechanicBehaviour.Create<FuelPad>(c, "FuelPad"));
            registry.Register("sticky", c => MechanicBehaviour.Create<Sticky>(c, "Sticky"));
            registry.Register("bouncy", c => MechanicBehaviour.Create<Bouncy>(c, "Bouncy"));
            registry.Register(SpaceTreasure.Crystal, c => SpaceTreasure.Spawn(c, SpaceTreasure.Crystal));
            registry.Register(SpaceTreasure.Firestone, c => SpaceTreasure.Spawn(c, SpaceTreasure.Firestone));
            registry.Register(SpaceTreasure.Candy, c => SpaceTreasure.Spawn(c, SpaceTreasure.Candy));
        }
    }
}
