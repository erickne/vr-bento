using UnityEngine;

namespace Bento.Core
{
    /// <summary>Se a criança cair muito abaixo do nível, volta ao último ponto seguro.</summary>
    public sealed class FallGuard : MonoBehaviour
    {
        /// <summary>Distância (m) abaixo do menor chão em que a queda conta como perdida.</summary>
        private const float DropMargin = 8f;

        private GameContext _game;
        private float _limitY;

        /// <summary>floorY é a menor altura de chão do nível, em metros.</summary>
        public void Init(GameContext game, float floorY)
        {
            _game = game;
            _limitY = floorY - DropMargin;
        }

        private void Update()
        {
            var player = _game?.Player;
            if (player == null || player.Body == null || _game.Pause.Active) return;
            if (player.Body.position.y < _limitY) player.Respawn();
        }
    }
}
