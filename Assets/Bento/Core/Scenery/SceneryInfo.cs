using UnityEngine;

namespace Bento.Core
{
    /// <summary>Quantas coisas o SceneryBuilder espalhou; fica no objeto Scenery (sem estado estático).</summary>
    public sealed class SceneryInfo : MonoBehaviour
    {
        public int Trees;
        public int Rocks;
        public int Small;
        public int Clouds;
        /// <summary>Pedras facetadas na face das paredes de cenário (cartão 69).</summary>
        public int WallRocks;
    }
}
