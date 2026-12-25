using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os vilões: "chaser", "patrol", "thief", os do cartão 61 (hopper, charger...) e os da leva 2 (cartão 66).</summary>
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
            // Leva 2 (cartão 66): voadores.
            registry.Register("diver", c => MechanicBehaviour.Create<DiveHawk>(c, "DiveHawk"));
            registry.Register("geese", c => MechanicBehaviour.Create<GooseFlock>(c, "GooseFlock"));
            registry.Register("owl", c => MechanicBehaviour.Create<NightOwl>(c, "NightOwl"));
            registry.Register("bat", c => MechanicBehaviour.Create<CaveBat>(c, "CaveBat"));
            registry.Register("bee", c => MechanicBehaviour.Create<ZigzagBee>(c, "ZigzagBee"));
            registry.Register("dragonfly", c => MechanicBehaviour.Create<Dragonfly>(c, "Dragonfly"));
            registry.Register("gull", c => MechanicBehaviour.Create<ThiefGull>(c, "ThiefGull"));
            registry.Register("vulture", c => MechanicBehaviour.Create<Vulture>(c, "Vulture"));
            registry.Register("balloonist", c => MechanicBehaviour.Create<Balloonist>(c, "Balloonist"));
            registry.Register("flyfish", c => MechanicBehaviour.Create<Flyfish>(c, "Flyfish"));
            // Leva 2: um ou dois por bioma, que usam o terreno.
            registry.Register("magma", c => MechanicBehaviour.Create<MagmaBlob>(c, "MagmaBlob"));
            registry.Register("penguin", c => MechanicBehaviour.Create<Penguin>(c, "Penguin"));
            registry.Register("sandshark", c => MechanicBehaviour.Create<Sandshark>(c, "Sandshark"));
            registry.Register("stormcloud", c => MechanicBehaviour.Create<Stormcloud>(c, "Stormcloud"));
            registry.Register("spider", c => MechanicBehaviour.Create<CaveSpider>(c, "CaveSpider"));
            registry.Register("puffer", c => MechanicBehaviour.Create<Puffer>(c, "Puffer"));
            // Leva 2: jeitos novos de atrapalhar.
            registry.Register("knight", c => MechanicBehaviour.Create<Knight>(c, "Knight"));
            registry.Register("mimic", c => MechanicBehaviour.Create<Mimic>(c, "Mimic"));
            registry.Register("whistler", c => MechanicBehaviour.Create<Whistler>(c, "Whistler"));
            registry.Register("medic", c => MechanicBehaviour.Create<Medic>(c, "Medic"));
            registry.Register("beaver", c => MechanicBehaviour.Create<Beaver>(c, "Beaver"));
            registry.Register("sumo", c => MechanicBehaviour.Create<Sumo>(c, "Sumo"));
            registry.Register("popper", c => MechanicBehaviour.Create<Popper>(c, "Popper"));
            registry.Register("tossers", c => MechanicBehaviour.Create<Tossers>(c, "Tossers"));
            registry.Register("stack", c => MechanicBehaviour.Create<StackTower>(c, "StackTower"));
            registry.Register("blower", c => MechanicBehaviour.Create<Blower>(c, "Blower"));
            // Cartão 71: o que rouba a arma por uns segundos.
            registry.Register("pickpocket", c => MechanicBehaviour.Create<Pickpocket>(c, "Pickpocket"));
            // Leva 2: grandes.
            registry.Register("centipede", c => MechanicBehaviour.Create<Centipede>(c, "Centipede"));
            registry.Register("octopus", c => MechanicBehaviour.Create<Octopus>(c, "Octopus"));
            registry.Register("golem", c => MechanicBehaviour.Create<Golem>(c, "Golem"));
            registry.Register("cloudwhale", c => MechanicBehaviour.Create<Cloudwhale>(c, "Cloudwhale"));
            // Leva 2: chefões novos, cada um de um bioma e de um jeito de lutar.
            registry.Register("boss_eagle", c => MechanicBehaviour.Create<EagleKing>(c, "EagleKing"));
            registry.Register("boss_magma", c => MechanicBehaviour.Create<MagmaKing>(c, "MagmaKing"));
            registry.Register("boss_yeti", c => MechanicBehaviour.Create<YetiKing>(c, "YetiKing"));
            registry.Register("boss_worm", c => MechanicBehaviour.Create<WormQueen>(c, "WormQueen"));
            registry.Register("boss_glow", c => MechanicBehaviour.Create<GlowQueen>(c, "GlowQueen"));
            // Fase escondida (cartão 104): a sombra grande que só fica tonta com as luzes acesas.
            registry.Register("boss_shadow", c => MechanicBehaviour.Create<ShadowKing>(c, "ShadowKing"));
            registry.Register("boss_storm", c => MechanicBehaviour.Create<StormKing>(c, "StormKing"));
            registry.Register("boss_duo", c => MechanicBehaviour.Create<DuoKings>(c, "DuoKings"));
            registry.Register("boss_robot", c => MechanicBehaviour.Create<RobotKing>(c, "RobotKing"));
            registry.Register("boss_slime", c => MechanicBehaviour.Create<SlimeKing>(c, "SlimeKing"));
        }
    }
}
