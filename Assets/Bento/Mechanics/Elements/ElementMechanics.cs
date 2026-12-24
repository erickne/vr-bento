using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os elementos novos do cartão 60 (desafios, fogo, vento e objetos de mexer). Chamado pelo pacote dos biomas.</summary>
    public static class ElementMechanics
    {
        /// <summary>Todos os nomes registrados aqui.</summary>
        public static readonly string[] Names =
        {
            "boulder", "droptiles", "gapbridge", "flameline", "torch", "brazier", "standtorch", "lamppost", "bonfire", "gust", "sidewind", "whirlwind",
            "headwind", "tailwind", "lever", "gate", "crank", "button", "pushcrate", "gong", "cannon", "waterwheel",
            "windmill", "lantern",
        };

        /// <summary>Acrescenta os elementos novos ao catálogo.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("boulder", c => MechanicBehaviour.Create<Boulder>(c, "Boulder"));
            registry.Register("droptiles", c => MechanicBehaviour.Create<FallingTiles>(c, "FallingTiles"));
            registry.Register("gapbridge", c => MechanicBehaviour.Create<GapBridge>(c, "GapBridge"));
            registry.Register("flameline", c => MechanicBehaviour.Create<FlameJets>(c, "FlameJets"));
            registry.Register("torch", c => MechanicBehaviour.Create<Torch>(c, "Torch"));
            registry.Register("brazier", c => MechanicBehaviour.Create<Brazier>(c, "Brazier"));
            registry.Register("standtorch", c => MechanicBehaviour.Create<StandTorch>(c, "StandTorch"));
            registry.Register("lamppost", c => MechanicBehaviour.Create<LampPost>(c, "LampPost"));
            registry.Register("bonfire", c => MechanicBehaviour.Create<Bonfire>(c, "Bonfire"));
            registry.Register("gust", c => MechanicBehaviour.Create<Gust>(c, "Gust"));
            registry.Register("sidewind", c => MechanicBehaviour.Create<SideWind>(c, "SideWind"));
            registry.Register("whirlwind", c => MechanicBehaviour.Create<Whirlwind>(c, "Whirlwind"));
            registry.Register("headwind", c => MechanicBehaviour.Create<HeadWind>(c, "HeadWind"));
            registry.Register("tailwind", c => MechanicBehaviour.Create<TailWind>(c, "TailWind"));
            registry.Register("lever", c => MechanicBehaviour.Create<Lever>(c, "Lever"));
            registry.Register("gate", c => MechanicBehaviour.Create<Gate>(c, "Gate"));
            registry.Register("crank", c => MechanicBehaviour.Create<Crank>(c, "Crank"));
            registry.Register("button", c => MechanicBehaviour.Create<BigButton>(c, "BigButton"));
            registry.Register("pushcrate", c => MechanicBehaviour.Create<PushCrate>(c, "PushCrate"));
            registry.Register("gong", c => MechanicBehaviour.Create<Gong>(c, "Gong"));
            registry.Register("cannon", c => MechanicBehaviour.Create<Cannon>(c, "Cannon"));
            registry.Register("waterwheel", c => MechanicBehaviour.Create<WaterWheel>(c, "WaterWheel"));
            registry.Register("windmill", c => MechanicBehaviour.Create<Windmill>(c, "Windmill"));
            registry.Register("lantern", c => MechanicBehaviour.Create<Lantern>(c, "Lantern"));
        }
    }
}
