using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Liga à partida todos os itens do cinto que não são a bolha: mochila a jato e as armas de brinquedo.</summary>
    public static class ToyBelt
    {
        /// <summary>O App chama uma vez, junto da bolha. A ordem aqui é a ordem dos ícones na fileira.</summary>
        public static void Attach(GameContext game, Transform parent)
        {
            JetpackTool.Attach(game, parent);
            ToyTool.Attach<IceRayTool>(game, parent);
            ToyTool.Attach<MagnetTool>(game, parent);
            ToyTool.Attach<BoomerangTool>(game, parent);
            ToyTool.Attach<PaintTool>(game, parent);
            ToyTool.Attach<BlowerTool>(game, parent);
            // Cartão 105: itens de mexer no jeito de andar e de se proteger (depois das armas, para os ícones de antes não mudarem de lugar).
            ToyTool.Attach<SpringBootsTool>(game, parent);
            UmbrellaTool.Attach(game, parent);
            ToyTool.Attach<LanternTool>(game, parent);
            ToyTool.Attach<ShieldTool>(game, parent);
            ToyTool.Attach<SkateTool>(game, parent);
            ItemLessons.Attach(game, parent);
        }
    }
}
