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
        }
    }
}
