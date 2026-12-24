using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças simples de plataforma no catálogo de mecânicas.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class BasicMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta collectible, nut, gear, spring, checkpoint, zone, hazard, block, prop, platform, plate e bridge.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("collectible", c => MechanicBehaviour.Create<Collectible>(c, "Collectible"));
            registry.Register("nut", c => MechanicBehaviour.Create<Nut>(c, "Nut"));
            registry.Register("gear", c => MechanicBehaviour.Create<Gear>(c, "Gear"));
            registry.Register("heart", c => MechanicBehaviour.Create<Heart>(c, "Heart"));
            registry.Register("spring", c => MechanicBehaviour.Create<Spring>(c, "Spring"));
            registry.Register("checkpoint", c => MechanicBehaviour.Create<Checkpoint>(c, "Checkpoint"));
            registry.Register("zone", c => MechanicBehaviour.Create<Zone>(c, "Zone"));
            registry.Register("hazard", c => MechanicBehaviour.Create<Hazard>(c, "Hazard"));
            registry.Register("block", c => MechanicBehaviour.Create<Block>(c, "Block"));
            registry.Register("platform", c => MechanicBehaviour.Create<MovingPlatform>(c, "MovingPlatform"));
            registry.Register("plate", c => MechanicBehaviour.Create<PressurePlate>(c, "PressurePlate"));
            registry.Register("bridge", c => MechanicBehaviour.Create<Bridge>(c, "Bridge"));
            registry.Register("rocket", c => MechanicBehaviour.Create<Rocket>(c, "Rocket"));
            registry.Register("prop", c =>
            {
                var go = MechanicBehaviour.Create<Prop>(c, "Prop");
                if (go.GetComponent<Prop>().HasModel) return go;
                Object.Destroy(go); // modelo inexistente: não cria nada
                return null;
            });
        }
    }
}
