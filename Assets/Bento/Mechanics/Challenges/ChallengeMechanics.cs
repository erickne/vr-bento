using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os desafios de travessia do cartão 67 (pontes, parkour, lava, abismo, peças voadoras e vento).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class ChallengeMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Todos os nomes registrados aqui, por família.</summary>
        public static readonly string[] Bridges = { "swaybridge", "plankrun", "spinbridge", "buttonbridge", "icebridge", "crankbridge", "rainbow", "logroll" };

        /// <summary>Parkour e pulos.</summary>
        public static readonly string[] Parkour = { "pillars", "blinkpads", "spinpads", "liftpads", "conveyor", "trampolines", "pendulums", "hammers", "sawrun", "songblocks", "autostairs" };

        /// <summary>Lava.</summary>
        public static readonly string[] Lava = { "lavariver", "lavatide", "lavafall", "lavahop", "hotfloor" };

        /// <summary>Abismo.</summary>
        public static readonly string[] Abyss = { "chasm", "narrowpath", "ghostbridge", "chainlift", "cablecar" };

        /// <summary>Peças que voam.</summary>
        public static readonly string[] Flying = { "birdline", "flock", "balloons", "soapbubbles", "leafride", "airship", "floatrocks" };

        /// <summary>Combinados com os ventos do cartão 60.</summary>
        public static readonly string[] Wind = { "voidwind", "gustcorridor", "windferry", "vortexlift" };

        /// <summary>Todos os nomes deste pacote.</summary>
        public static string[] Names => Concat(Bridges, Parkour, Lava, Abyss, Flying, Wind);

        private static string[] Concat(params string[][] lists)
        {
            var all = new System.Collections.Generic.List<string>();
            foreach (var l in lists) all.AddRange(l);
            return all.ToArray();
        }

        /// <summary>Acrescenta os desafios ao catálogo.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("swaybridge", c => MechanicBehaviour.Create<SwayBridge>(c, "SwayBridge"));
            registry.Register("plankrun", c => MechanicBehaviour.Create<PlankRun>(c, "PlankRun"));
            registry.Register("spinbridge", c => MechanicBehaviour.Create<SpinBridge>(c, "SpinBridge"));
            registry.Register("buttonbridge", c => MechanicBehaviour.Create<ButtonBridge>(c, "ButtonBridge"));
            registry.Register("icebridge", c => MechanicBehaviour.Create<IceBridge>(c, "IceBridge"));
            registry.Register("crankbridge", c => MechanicBehaviour.Create<CrankBridge>(c, "CrankBridge"));
            registry.Register("rainbow", c => MechanicBehaviour.Create<RainbowBridge>(c, "RainbowBridge"));
            registry.Register("logroll", c => MechanicBehaviour.Create<LogRoll>(c, "LogRoll"));

            registry.Register("pillars", c => MechanicBehaviour.Create<Pillars>(c, "Pillars"));
            registry.Register("blinkpads", c => MechanicBehaviour.Create<BlinkPads>(c, "BlinkPads"));
            registry.Register("spinpads", c => MechanicBehaviour.Create<SpinPads>(c, "SpinPads"));
            registry.Register("liftpads", c => MechanicBehaviour.Create<LiftPads>(c, "LiftPads"));
            registry.Register("conveyor", c => MechanicBehaviour.Create<Conveyor>(c, "Conveyor"));
            registry.Register("trampolines", c => MechanicBehaviour.Create<Trampolines>(c, "Trampolines"));
            registry.Register("pendulums", c => MechanicBehaviour.Create<Pendulums>(c, "Pendulums"));
            registry.Register("hammers", c => MechanicBehaviour.Create<Hammers>(c, "Hammers"));
            registry.Register("sawrun", c => MechanicBehaviour.Create<SawRun>(c, "SawRun"));
            registry.Register("songblocks", c => MechanicBehaviour.Create<SongBlocks>(c, "SongBlocks"));
            registry.Register("autostairs", c => MechanicBehaviour.Create<AutoStairs>(c, "AutoStairs"));

            registry.Register("lavariver", c => MechanicBehaviour.Create<LavaRiver>(c, "LavaRiver"));
            registry.Register("lavatide", c => MechanicBehaviour.Create<LavaTide>(c, "LavaTide"));
            registry.Register("lavafall", c => MechanicBehaviour.Create<LavaFall>(c, "LavaFall"));
            registry.Register("lavahop", c => MechanicBehaviour.Create<LavaHop>(c, "LavaHop"));
            registry.Register("hotfloor", c => MechanicBehaviour.Create<HotFloor>(c, "HotFloor"));

            registry.Register("chasm", c => MechanicBehaviour.Create<Chasm>(c, "Chasm"));
            registry.Register("narrowpath", c => MechanicBehaviour.Create<NarrowPath>(c, "NarrowPath"));
            registry.Register("ghostbridge", c => MechanicBehaviour.Create<GhostBridge>(c, "GhostBridge"));
            registry.Register("chainlift", c => MechanicBehaviour.Create<ChainLift>(c, "ChainLift"));
            registry.Register("cablecar", c => MechanicBehaviour.Create<CableCar>(c, "CableCar"));

            registry.Register("birdline", c => MechanicBehaviour.Create<BirdLine>(c, "BirdLine"));
            registry.Register("flock", c => MechanicBehaviour.Create<Flock>(c, "Flock"));
            registry.Register("balloons", c => MechanicBehaviour.Create<Balloons>(c, "Balloons"));
            registry.Register("soapbubbles", c => MechanicBehaviour.Create<SoapBubbles>(c, "SoapBubbles"));
            registry.Register("leafride", c => MechanicBehaviour.Create<LeafRide>(c, "LeafRide"));
            registry.Register("airship", c => MechanicBehaviour.Create<Airship>(c, "Airship"));
            registry.Register("floatrocks", c => MechanicBehaviour.Create<FloatRocks>(c, "FloatRocks"));

            registry.Register("voidwind", c => MechanicBehaviour.Create<VoidWind>(c, "VoidWind"));
            registry.Register("gustcorridor", c => MechanicBehaviour.Create<GustCorridor>(c, "GustCorridor"));
            registry.Register("windferry", c => MechanicBehaviour.Create<WindFerry>(c, "WindFerry"));
            registry.Register("vortexlift", c => MechanicBehaviour.Create<VortexLift>(c, "VortexLift"));
        }
    }
}
