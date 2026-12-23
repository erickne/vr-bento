using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Escuta os eventos do jogo e responde com explosões e anéis, no máximo 6 ao mesmo tempo.</summary>
    public sealed class FxDirector : MonoBehaviour
    {
        /// <summary>Teto de efeitos vivos; o que passar disso é ignorado.</summary>
        public const int MaxLive = 6;
        private const float MinLandFallSpeed = 3f; // m/s: abaixo disso o pouso não levanta poeira

        private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        private static readonly Color Sand = new Color(0.9f, 0.82f, 0.65f);
        private static readonly Color Cyan = new Color(0.3f, 0.9f, 1f);
        private static readonly Color LightBlue = new Color(0.6f, 0.85f, 1f);

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Burst> _bursts = new List<Burst>();
        private readonly List<Ring> _rings = new List<Ring>();
        private GameContext _game;
        private Transform _fx;

        /// <summary>Efeitos ainda vivos agora.</summary>
        public int Live { get { Prune(); return _bursts.Count + _rings.Count; } }
        /// <summary>Quantos efeitos já foram disparados (os ignorados por excesso não contam).</summary>
        public int Played { get; private set; }

        /// <summary>Cria o diretor sob parent; os efeitos ficam num objeto Fx à parte, fora do nível.</summary>
        public static FxDirector Create(GameContext game, Transform parent)
        {
            var go = new GameObject("FxDirector");
            if (parent != null) go.transform.SetParent(parent, false);
            var director = go.AddComponent<FxDirector>();
            director._game = game;
            // Raiz da cena: se fosse filho do nível, morreria junto no meio da animação.
            director._fx = new GameObject("Fx").transform;
            director.Listen();
            return director;
        }

        private void Listen()
        {
            var e = _game.Events;
            _subscriptions.Add(e.Subscribe<Collected>(OnCollected));
            _subscriptions.Add(e.Subscribe<PlayerLanded>(OnLanded));
            _subscriptions.Add(e.Subscribe<PlayerJumped>(v => Ring_(v.Position, Color.white, 0.6f, 0.4f)));
            _subscriptions.Add(e.Subscribe<PlayerLaunched>(v =>
            {
                Burst_(v.Position, Cyan, 12, 4f, 0.8f);
                Ring_(v.Position, Cyan, 1.2f, 0.6f);
            }));
            _subscriptions.Add(e.Subscribe<CreatureBubbled>(v => Burst_(CreaturePoint(v.Creature), LightBlue, 10, 3f, 0.7f)));
            _subscriptions.Add(e.Subscribe<CreatureDelivered>(v =>
            {
                Burst_(v.Position, new Color(1f, 0.6f, 0.8f), 14, 4f, 0.9f);
                Burst_(v.Position, Color.yellow, 14, 3f, 0.9f);
            }));
            _subscriptions.Add(e.Subscribe<CreatureEscaped>(v => Ring_(CreaturePoint(v.Creature), LightBlue, 1f, 0.6f)));
            _subscriptions.Add(e.Subscribe<AbilityGranted>(v => Celebrate()));
            _subscriptions.Add(e.Subscribe<MissionCompleted>(v => Celebrate()));
            _subscriptions.Add(e.Subscribe<CheckpointReached>(v => Ring_(v.Position, Color.green, 1.5f, 0.8f)));
            _subscriptions.Add(e.Subscribe<PlayerRespawned>(v => Ring_(v.Position, Color.white, 1.2f, 0.6f)));
            _subscriptions.Add(e.Subscribe<BuffStarted>(OnBuff));
        }

        private void OnCollected(Collected v)
        {
            var color = v.Kind == "nut" ? Color.yellow : v.Kind == "gear" ? new Color(1f, 0.55f, 0.1f) : Color.white;
            Burst_(v.Position, color, 8, 3f, 0.6f);
        }

        private void OnLanded(PlayerLanded v)
        {
            if (Mathf.Abs(v.FallSpeed) < MinLandFallSpeed) return;
            Burst_(v.Position, Sand, 6, 1.5f, 0.5f, flat: true);
        }

        private void OnBuff(BuffStarted v)
        {
            var color = v.Stat == "speed" ? Color.yellow : v.Stat == "jump" ? Color.green : v.Stat == "magnet" ? Color.red : Color.white;
            Burst_(Center(), color, 10, 3f, 0.7f);
        }

        // Habilidade ou missão: clarão dourado em volta da criança.
        private void Celebrate()
        {
            var feet = _game.Player != null ? _game.Player.Body.position : Vector3.zero;
            Ring_(feet, Gold, 2.5f, 1f);
            Burst_(Center(), Gold, 20, 4f, 1f);
        }

        private Vector3 Center() => _game.Player != null ? _game.Player.Center : Vector3.zero;

        private Vector3 CreaturePoint(GameObject creature) => creature != null ? creature.transform.position : Center();

        private void Burst_(Vector3 position, Color color, int count, float speed, float seconds, bool flat = false)
        {
            if (!HasRoom()) return;
            _bursts.Add(Burst.Play(_fx, position, color, count, speed, seconds, flat: flat));
            Played++;
        }

        private void Ring_(Vector3 position, Color color, float radius, float seconds)
        {
            if (!HasRoom()) return;
            _rings.Add(Ring.Play(_fx, position, color, radius, seconds));
            Played++;
        }

        private bool HasRoom() => Live < MaxLive;

        // Tira da lista os efeitos que já acabaram ou foram destruídos.
        private void Prune()
        {
            _bursts.RemoveAll(b => b == null || b.Finished);
            _rings.RemoveAll(r => r == null || r.Finished);
        }

        private void Update() => Prune();

        private void OnDestroy()
        {
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
            if (_fx != null) Destroy(_fx.gameObject);
        }
    }
}
