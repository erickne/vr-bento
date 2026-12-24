using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças da fase da Noite na Floresta.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class NightMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta campfire, hider, hooded, saucer e ridesaucer.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("campfire", c => MechanicBehaviour.Create<Campfire>(c, "Campfire"));
            registry.Register("hider", c => MechanicBehaviour.Create<Hider>(c, "Hider"));
            registry.Register("hooded", c => MechanicBehaviour.Create<Hooded>(c, "Hooded"));
            registry.Register("saucer", c => MechanicBehaviour.Create<Saucer>(c, "Saucer"));
            registry.Register("ridesaucer", c => MechanicBehaviour.Create<RideSaucer>(c, "RideSaucer")); // disco de pilotar (cartão 62)
        }
    }
}
