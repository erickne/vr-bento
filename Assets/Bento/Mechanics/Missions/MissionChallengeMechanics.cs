using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os desafios de missão do cartão 123: "race", "escape", "chase" e "defend".</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class MissionChallengeMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta os quatro desafios ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register(ChallengeKinds.Race, c => MechanicBehaviour.Create<RingRace>(c, "RingRace"));
            registry.Register(ChallengeKinds.Escape, c => MechanicBehaviour.Create<BoulderEscape>(c, "BoulderEscape"));
            registry.Register(ChallengeKinds.Chase, c => MechanicBehaviour.Create<ThiefChase>(c, "ThiefChase"));
            registry.Register(ChallengeKinds.Defend, c => MechanicBehaviour.Create<CampDefense>(c, "CampDefense"));
        }
    }
}
