using UnityEngine;

namespace Bento.Core
{
    /// <summary>O personagem da criança, como as mecânicas o enxergam.</summary>
    public interface IPlayer
    {
        /// <summary>Transform do corpo. A posição é a dos pés.</summary>
        Transform Body { get; }
        /// <summary>Ponto no meio do peito, para mirar, imãs e câmera.</summary>
        Vector3 Center { get; }
        Vector3 Velocity { get; }
        bool Grounded { get; }
        PlayerAbilities Abilities { get; }
        /// <summary>Parado durante cenas e menus.</summary>
        bool Frozen { get; set; }
        /// <summary>Segurado por uma peça (tirolesa, corda, rede): sem gravidade e sem andar; a peça move o Body.</summary>
        bool Held { get; set; }
        /// <summary>Último ponto seguro. Checkpoints escrevem aqui.</summary>
        Vector3 RespawnPoint { get; set; }

        void Teleport(Vector3 position, float yaw);
        /// <summary>Troca a velocidade atual por esta (molas, canhões, vento).</summary>
        void Launch(Vector3 velocity);
        /// <summary>
        /// Chão especial por um passo: multiplicadores da velocidade, do pulo e da aderência (1 = normal).
        /// Quem pede repete a cada quadro enquanto vale; pedidos juntos ficam com o menor de cada.
        /// </summary>
        void RequestTerrain(float speed, float jump, float grip);
        /// <summary>Vento para cima por um passo: velocidade de subida em m/s. Repetir a cada quadro; vale o maior.</summary>
        void RequestRise(float upSpeed);
        /// <summary>Gravidade da zona por um passo: multiplicador da gravidade (0.3 = Lua). Repetir a cada quadro; vale o menor.</summary>
        void RequestGravity(float scale);
        /// <summary>Jato (jetpack) por um passo: aceleração para cima em m/s², só no ar e com o botão de pulo segurado. Vale o maior.</summary>
        void RequestThrust(float upAcceleration);
        /// <summary>Volta ao RespawnPoint e publica PlayerRespawned. Sem punição.</summary>
        void Respawn();
    }
}
