using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra os desafios de missão do cartão 123: "race", "escape", "chase", "defend", "targets" e "rescue".</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class MissionChallengeMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta os seis desafios ao registro.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register(ChallengeKinds.Race, c => MechanicBehaviour.Create<RingRace>(c, "RingRace"));
            registry.Register(ChallengeKinds.Escape, c => MechanicBehaviour.Create<BoulderEscape>(c, "BoulderEscape"));
            registry.Register(ChallengeKinds.Chase, c => MechanicBehaviour.Create<ThiefChase>(c, "ThiefChase"));
            registry.Register(ChallengeKinds.Defend, c => MechanicBehaviour.Create<CampDefense>(c, "CampDefense"));
            registry.Register(ChallengeKinds.Targets, c => MechanicBehaviour.Create<BubbleTargets>(c, "BubbleTargets"));
            registry.Register(ChallengeKinds.Rescue, c => MechanicBehaviour.Create<CageRescue>(c, "CageRescue"));
        }
    }
}
