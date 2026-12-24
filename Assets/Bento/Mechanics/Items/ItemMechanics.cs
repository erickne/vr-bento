using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as mecânicas de itens e oficina no catálogo.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class ItemMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        public static void Register(MechanicRegistry registry)
        {
            registry.Register("powerup", c => MechanicBehaviour.Create<PowerUp>(c, "PowerUp"));
            registry.Register("ability", c => MechanicBehaviour.Create<AbilityPickup>(c, "AbilityPickup"));
            registry.Register("chest", c => MechanicBehaviour.Create<Chest>(c, "Chest"));
            registry.Register("workshop", c => MechanicBehaviour.Create<Workshop>(c, "Workshop"));
            registry.Register("secret", c => MechanicBehaviour.Create<Secret>(c, "Secret"));
            registry.Register("itempickup", c => MechanicBehaviour.Create<ItemPickup>(c, "ItemPickup")); // cinto de itens (cartão 62)
        }
    }
}
