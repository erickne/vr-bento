using UnityEngine;

namespace Bento.Core
{
    /// <summary>A câmera do jogo. Há duas: terceira pessoa (tela) e primeira pessoa (óculos).</summary>
    public interface ICameraRig
    {
        Camera Camera { get; }
        bool FirstPerson { get; }
        /// <summary>Para onde é "frente" ao andar, sem componente vertical e normalizado.</summary>
        Vector3 PlanarForward { get; }
        /// <summary>De onde sai a mira das ferramentas.</summary>
        Vector3 AimOrigin { get; }
        /// <summary>Direção da mira: o olhar no óculos, a frente do personagem na tela.</summary>
        Vector3 AimDirection { get; }
        void Follow(IPlayer player);
        /// <summary>Posiciona a câmera de uma vez, sem suavizar (após teleporte ou respawn).</summary>
        void Snap();
    }
}
