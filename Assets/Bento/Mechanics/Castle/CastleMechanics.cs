using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as construções grandes (castelo e peças soltas, outros prédios, cavernas e zonas de clima).</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class CastleMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta todas as peças desta pasta.</summary>
        public static void Register(MechanicRegistry registry)
        {
            // Castelo e peças soltas.
            registry.Register("castle", c => MechanicBehaviour.Create<Castle>(c, "Castle"));
            registry.Register("castletower", c => MechanicBehaviour.Create<CastleTower>(c, "CastleTower"));
            registry.Register("castlewall", c => MechanicBehaviour.Create<CastleWall>(c, "CastleWall"));
            registry.Register("castlegate", c => MechanicBehaviour.Create<CastleGate>(c, "CastleGate"));
            registry.Register("drawbridge", c => MechanicBehaviour.Create<Drawbridge>(c, "Drawbridge"));
            registry.Register("castlelever", c => MechanicBehaviour.Create<CastleLever>(c, "CastleLever"));
            registry.Register("lift", c => MechanicBehaviour.Create<Lift>(c, "Lift"));
            registry.Register("secretdoor", c => MechanicBehaviour.Create<SecretDoor>(c, "SecretDoor"));
            registry.Register("bookcase", c => MechanicBehaviour.Create<Bookcase>(c, "Bookcase"));
            registry.Register("balcony", c => MechanicBehaviour.Create<Balcony>(c, "Balcony"));
            registry.Register("castleroof", c => MechanicBehaviour.Create<CastleRoof>(c, "CastleRoof"));
            registry.Register("courtyard", c => MechanicBehaviour.Create<Courtyard>(c, "Courtyard"));
            registry.Register("hall", c => MechanicBehaviour.Create<Hall>(c, "Hall"));
            registry.Register("dungeon", c => MechanicBehaviour.Create<Dungeon>(c, "Dungeon"));
            // Outros prédios grandes, feitos com as mesmas peças.
            registry.Register("lighthouse", c => MechanicBehaviour.Create<Lighthouse>(c, "Lighthouse"));
            registry.Register("mill", c => MechanicBehaviour.Create<MillTower>(c, "MillTower"));
            registry.Register("pyramid", c => MechanicBehaviour.Create<Pyramid>(c, "Pyramid"));
            registry.Register("ship", c => MechanicBehaviour.Create<Ship>(c, "Ship"));
            registry.Register("treevillage", c => MechanicBehaviour.Create<TreeVillage>(c, "TreeVillage"));
            registry.Register("mine", c => MechanicBehaviour.Create<Mine>(c, "Mine"));
            registry.Register("factory", c => MechanicBehaviour.Create<Factory>(c, "Factory"));
            // Cavernas e zonas de clima.
            registry.Register("cave", c => MechanicBehaviour.Create<Cave>(c, "Cave"));
            registry.Register("cavepart", c => MechanicBehaviour.Create<CavePart>(c, "CavePart"));
            registry.Register("mood", c => MechanicBehaviour.Create<MoodZone>(c, "Mood"));
        }
    }
}
