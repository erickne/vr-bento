using UnityEngine;

namespace Bento.Core
{
    /// <summary>A câmera do jogo: terceira pessoa (tela) ou primeira pessoa (na tela ou no óculos).</summary>
    public interface ICameraRig
    {
        Camera Camera { get; }
        /// <summary>A câmera está nos olhos do robô (o corpo dele some, a mira sai da cabeça).</summary>
        bool FirstPerson { get; }
        /// <summary>
        /// Óculos Cardboard: sem dedos na tela (sem botões, qualquer toque pula), HUD no mundo, vinheta.
        /// Primeira pessoa na tela tem FirstPerson verdadeiro e Goggles falso.
        /// </summary>
        bool Goggles { get; }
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
