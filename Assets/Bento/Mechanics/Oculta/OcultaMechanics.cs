using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças das salas amarelas: paredes, luzes de teto, portas, móveis, piscina e as duas passagens.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class OcultaMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        /// <summary>Acrescenta todas as peças desta pasta.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("owall", c => MechanicBehaviour.Create<OcultaWall>(c, "OcultaWall"));
            registry.Register("olight", c => MechanicBehaviour.Create<OcultaLight>(c, "OcultaLight"));
            registry.Register("odoor", c => MechanicBehaviour.Create<OcultaDoor>(c, "OcultaDoor"));
            registry.Register("oswitch", c => MechanicBehaviour.Create<OcultaSwitch>(c, "OcultaSwitch"));
            registry.Register("oprop", c => MechanicBehaviour.Create<OcultaProp>(c, "OcultaProp"));
            registry.Register("opool", c => MechanicBehaviour.Create<OcultaPool>(c, "OcultaPool"));
            registry.Register("oentrance", c => MechanicBehaviour.Create<OcultaEntrance>(c, "OcultaEntrance"));
            registry.Register("oexit", c => MechanicBehaviour.Create<OcultaExit>(c, "OcultaExit"));
        }
    }
}
