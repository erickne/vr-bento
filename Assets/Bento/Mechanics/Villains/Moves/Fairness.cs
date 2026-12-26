using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// As regras de justiça dos vilões novos: perto do ponto de volta (zona segura) ninguém entra nem atira,
    /// e nos segundos depois de um respawn ninguém pega a criança de surpresa.
    /// </summary>
    public sealed class Fairness : IDisposable
    {
        public const float SafeRadiusM = 3f;      // em volta do ponto de volta
        public const float GraceS = 2f;           // depois de voltar ao ponto seguro

        private readonly GameContext _game;
        private readonly IDisposable _sub;
        private float _grace;

        public Fairness(GameContext game)
        {
            _game = game;
            _sub = game?.Events.Subscribe<PlayerRespawned>(_ => _grace = GraceS);
        }

        /// <summary>Segundos de proteção que ainda faltam.</summary>
        public float Grace => _grace;

        /// <summary>Conta o tempo da proteção.</summary>
        public void Tick(float dt) => _grace = Mathf.Max(0f, _grace - dt);

        /// <summary>O ponto está dentro da zona segura?</summary>
        public bool InSafeZone(Vector3 point)
        {
            var player = _game?.Player;
            return player != null && MoveMath.Planar(point - player.RespawnPoint).magnitude <= SafeRadiusM;
        }

        /// <summary>A criança está protegida agora (zona segura ou logo depois do respawn)?</summary>
        public bool PlayerSafe => _grace > 0f || (_game?.Lives != null && _game.Lives.Protected)
                                  || (_game?.Player != null && InSafeZone(_game.Player.Body.position));

        public void Dispose() => _sub?.Dispose();
    }
}
