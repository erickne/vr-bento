using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O jeito único de um vilão, tiro ou perigo de bicho machucar a criança (cartão 119): tira um coração, empurra um pouco,
    /// o boneco pisca e fica protegido uns 2 s. Só quando os corações acabam ela volta ao último ponto seguro (o app cuida).
    /// Água, buraco, lava e esmagamento continuam chamando Player.Respawn() direto: esses ficam instantâneos.
    /// </summary>
    public static class Damage
    {
        /// <summary>Um golpe valeria agora? Falso protegida, numa cena ou sem corações. Sem Lives (testes) só a pausa de cena a livra.</summary>
        public static bool CanHit(GameContext game)
        {
            var player = game?.Player;
            if (player == null || player.Frozen) return false;
            return game.Lives == null || game.Lives.CanBeHurt;
        }

        /// <summary>
        /// A criança levou um golpe vindo de from (posição de quem bateu). Verdadeiro se o golpe valeu; falso se ela estava protegida,
        /// parada numa cena ou sem corações. Sem Lives (testes sem App) cai no comportamento antigo: volta ao ponto seguro.
        /// </summary>
        public static bool Hit(GameContext game, string by, Vector3 from)
        {
            var player = game?.Player;
            if (player == null) return false;
            if (game.Lives != null) return game.Lives.Hurt(by, from);
            game.Events.Publish(new PlayerCaught { By = by, Position = player.Body.position });
            player.Respawn();
            return true;
        }
    }
}
