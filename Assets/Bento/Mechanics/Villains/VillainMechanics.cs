using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os vilões: "chaser", "patrol", "thief" e os do cartão 61 (hopper, charger, cannon...).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class VillainMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta todos os vilões ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("chaser", c => MechanicBehaviour.Create<Villain>(c, "Villain"));
            registry.Register("patrol", c => MechanicBehaviour.Create<Villain>(c, "Villain"));
            registry.Register("thief", c => MechanicBehaviour.Create<Thief>(c, "Thief"));
            // Cartão 61: tipos novos, cada um com silhueta, ataque e jeito de vencer próprios.
            registry.Register("hopper", c => MechanicBehaviour.Create<Hopper>(c, "Hopper"));
            registry.Register("charger", c => MechanicBehaviour.Create<Charger>(c, "Charger"));
            registry.Register("spitter", c => MechanicBehaviour.Create<CannonPlant>(c, "CannonPlant"));
            registry.Register("monkey", c => MechanicBehaviour.Create<Monkey>(c, "Monkey"));
            registry.Register("bomber", c => MechanicBehaviour.Create<Bomber>(c, "Bomber"));
            registry.Register("crab", c => MechanicBehaviour.Create<Crab>(c, "Crab"));
            registry.Register("mole", c => MechanicBehaviour.Create<Mole>(c, "Mole"));
            registry.Register("ghost", c => MechanicBehaviour.Create<Ghost>(c, "Ghost"));
            registry.Register("twins", c => MechanicBehaviour.Create<Twins>(c, "Twins"));
            registry.Register("roller", c => MechanicBehaviour.Create<Roller>(c, "Roller"));
            registry.Register("snowman", c => MechanicBehaviour.Create<Snowman>(c, "Snowman"));
            registry.Register("boss", c => MechanicBehaviour.Create<Boss>(c, "Boss"));
            // Grandes (2 a 4 vezes o robô) e os cinco chefões com nome; "arena" é o anel da luta.
            registry.Register("giant", c => MechanicBehaviour.Create<Giant>(c, "Giant"));
            registry.Register("bigroller", c => MechanicBehaviour.Create<BigRoller>(c, "BigRoller"));
            registry.Register("tower", c => MechanicBehaviour.Create<Tower>(c, "Tower"));
            registry.Register("boss_frog", c => MechanicBehaviour.Create<FrogKing>(c, "FrogKing"));
            registry.Register("boss_bull", c => MechanicBehaviour.Create<BullKing>(c, "BullKing"));
            registry.Register("boss_flower", c => MechanicBehaviour.Create<FlowerQueen>(c, "FlowerQueen"));
            registry.Register("boss_armadillo", c => MechanicBehaviour.Create<ArmadilloKing>(c, "ArmadilloKing"));
            registry.Register("boss_bird", c => MechanicBehaviour.Create<BirdQueen>(c, "BirdQueen"));
            registry.Register("arena", c => MechanicBehaviour.Create<Arena>(c, "Arena"));
        }
    }
}
