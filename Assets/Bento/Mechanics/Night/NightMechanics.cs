using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças da fase da Noite na Floresta.</summary>
    public static class NightMechanics
    {
        /// <summary>Acrescenta campfire, hider, hooded e saucer.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("campfire", c => MechanicBehaviour.Create<Campfire>(c, "Campfire"));
            registry.Register("hider", c => MechanicBehaviour.Create<Hider>(c, "Hider"));
            registry.Register("hooded", c => MechanicBehaviour.Create<Hooded>(c, "Hooded"));
            registry.Register("saucer", c => MechanicBehaviour.Create<Saucer>(c, "Saucer"));
        }
    }
}
