using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os corações de uma fase. Um golpe de bicho (<see cref="Hurt"/>) tira um, empurra a criança e a protege por 2 s sem tirá-la do
    /// lugar; cair na água, no buraco ou na lava (PlayerRespawned) também tira um. Pegar um coração devolve um.
    /// Sem corações a criança volta ao último ponto seguro com tudo cheio (OutOfLives): ninguém morre. Todas as dificuldades têm corações.
    /// </summary>
    public sealed class Lives : IDisposable
    {
        /// <summary>Segundos depois de perder um coração em que a criança não perde outro.</summary>
        public const float GraceSeconds = 2f;
        /// <summary>Empurrão para trás depois de um golpe, em m/s (um passo pequeno).</summary>
        public const float KnockbackMps = 4.5f;
        /// <summary>Hop do empurrão, em m/s.</summary>
        public const float KnockbackUpMps = 3.2f;
        /// <summary>Nome do coletável que devolve um coração.</summary>
        public const string HeartKind = "heart";

        private readonly GameContext _game;
        private readonly Func<float> _clock;
        private readonly IDisposable _respawnSub, _collectedSub;
        private float _graceUntil = float.NegativeInfinity;
        private bool _outFired;

        /// <summary>Cria os corações da partida e já avisa o HUD (LivesChanged). O relógio entra por parâmetro para os testes.</summary>
        public Lives(GameContext game, DifficultyLevel level, Func<float> clock = null)
        {
            _game = game;
            _clock = clock ?? (() => Time.time);
            Level = level;
            Max = Difficulty.Hearts(level);
            Left = Max;
            _respawnSub = game.Events.Subscribe<PlayerRespawned>(_ => OnRespawn());
            _collectedSub = game.Events.Subscribe<Collected>(OnCollected);
            Announce();
        }

        /// <summary>A dificuldade desta partida.</summary>
        public DifficultyLevel Level { get; }
        /// <summary>Corações cheios agora.</summary>
        public int Left { get; private set; }
        /// <summary>Corações da fase; 0 quando são infinitos.</summary>
        public int Max { get; }
        /// <summary>Verdadeiro quando não há corações (Max 0); nenhuma dificuldade é assim hoje.</summary>
        public bool Infinite => Max == 0;
        /// <summary>Verdadeiro depois de OutOfLives, até o Reset.</summary>
        public bool Empty => !Infinite && Left == 0;
        /// <summary>Um golpe agora valeria (há coração, não está protegida, nem numa cena)? Quem gasta algo ao acertar (bolha-escudo) olha antes.</summary>
        public bool CanBeHurt => !Infinite && Left > 0 && !Protected && !_game.Pause.Active && !(_game.Player != null && _game.Player.Frozen);
        /// <summary>Verdadeiro nos 2 s de proteção depois de perder um coração.</summary>
        public bool Protected => _clock() < _graceUntil;

        /// <summary>Enche tudo de novo (ao recomeçar a fase) e avisa o HUD.</summary>
        public void Reset()
        {
            Left = Max;
            _outFired = false;
            _graceUntil = float.NegativeInfinity;
            Announce();
        }

        /// <summary>Publica o estado atual; serve para um HUD que nasceu depois de Lives.</summary>
        public void Announce() => _game.Events.Publish(new LivesChanged { Left = Left, Max = Max });

        /// <summary>Solta as inscrições.</summary>
        public void Dispose()
        {
            _respawnSub.Dispose();
            _collectedSub.Dispose();
        }

        /// <summary>
        /// Um bicho ou tiro acertou a criança, vindo de from: tira um coração, empurra para longe de from e protege por 2 s.
        /// Falso (e nada muda) se ela já estava protegida, parada numa cena ou sem corações.
        /// </summary>
        public bool Hurt(string by, Vector3 from)
        {
            var player = _game.Player;
            if (!CanBeHurt) return false;
            var at = player != null ? player.Body.position : from;
            _game.Events.Publish(new PlayerCaught { By = by, Position = at });
            Lose(by, at);
            if (Left > 0) Knock(player, from);
            return true;
        }

        private void Knock(IPlayer player, Vector3 from)
        {
            if (player == null) return;
            var away = player.Body.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -player.Body.forward;
            away.y = 0f;
            player.Launch(away.normalized * KnockbackMps + Vector3.up * KnockbackUpMps);
        }

        private void OnRespawn()
        {
            // Durante uma cena de história ninguém perde coração.
            if (Infinite || Left == 0 || Protected || _game.Pause.Active) return;
            Lose("respawn", _game.Player != null ? _game.Player.Body.position : Vector3.zero);
        }

        // Tira um coração, abre os 2 s de proteção (o boneco pisca se sobrou algum) e avisa se acabaram.
        private void Lose(string by, Vector3 at)
        {
            Left--;
            _graceUntil = _clock() + GraceSeconds;
            Announce();
            if (Left > 0) _game.Events.Publish(new PlayerHurt { By = by, Position = at, Seconds = GraceSeconds });
            if (Left == 0 && !_outFired)
            {
                _outFired = true;
                _game.Events.Publish(new OutOfLives { Max = Max });
            }
        }

        private void OnCollected(Collected e)
        {
            // Com zero a fase já vai recomeçar: o coração que chegar tarde não ressuscita ninguém.
            if (e.Kind != HeartKind || Infinite || Left == 0 || Left >= Max) return;
            Left = Mathf.Min(Max, Left + Mathf.Max(1, e.Amount));
            Announce();
        }
    }
}
