using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os corações de uma fase. Cair, tocar num perigo ou ser pega (PlayerRespawned) tira um; pegar um coração devolve um.
    /// Sem corações a fase recomeça (OutOfLives): ninguém morre. No Easy os corações são infinitos e nada é contado.
    /// </summary>
    public sealed class Lives : IDisposable
    {
        /// <summary>Segundos depois de perder um coração em que a criança não perde outro.</summary>
        public const float GraceSeconds = 2f;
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
        /// <summary>Verdadeiro quando não se perde coração (Easy).</summary>
        public bool Infinite => Max == 0;
        /// <summary>Verdadeiro depois de OutOfLives, até o Reset.</summary>
        public bool Empty => !Infinite && Left == 0;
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

        private void OnRespawn()
        {
            // Durante uma cena de história ninguém perde coração.
            if (Infinite || Left == 0 || Protected || _game.Pause.Active) return;
            Left--;
            _graceUntil = _clock() + GraceSeconds;
            Announce();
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
