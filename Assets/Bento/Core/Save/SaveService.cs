using System;
using System.Collections.Generic;
using System.Linq;

namespace Bento.Core
{
    /// <summary>Liga o jogo ao save: tira a foto do progresso e a devolve ao jogo.</summary>
    public sealed class SaveService : IDisposable
    {
        private readonly GameContext _game;
        private readonly ISaveStore _store;
        private readonly int _slot;
        private readonly string _story;
        private readonly List<string> _completedLevels = new List<string>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public SaveService(GameContext game, ISaveStore store, int slot, string story)
        {
            _game = game;
            _store = store;
            _slot = slot;
            _story = story;
        }

        /// <summary>O último dado capturado ou gravado (null antes do primeiro).</summary>
        public SaveData Current { get; private set; }

        /// <summary>Lê o jogo agora (inventário, habilidades, missão, respawn) sem gravar.</summary>
        public SaveData Capture(string level, MissionRunner missions)
        {
            var data = new SaveData
            {
                story = _story,
                level = level,
                mission = missions?.CurrentMission,
                step = missions?.CurrentStep ?? 0,
                abilities = _game.Player == null
                    ? Array.Empty<string>()
                    : _game.Player.Abilities.Permanent.ToArray(),
                inventory = _game.Inventory.Counts
                    .Select(pair => new SaveData.Counter { kind = pair.Key, total = pair.Value }).ToArray(),
                completedLevels = _completedLevels.ToArray(),
                items = _game.Items.Owned,
                activeItem = _game.Items.Preferred,
            };
            if (_game.Player != null)
            {
                var point = _game.Player.RespawnPoint;
                data.respawnX = point.x; data.respawnY = point.y; data.respawnZ = point.z;
                data.hasRespawn = true;
            }
            Current = data;
            return data;
        }

        /// <summary>Devolve ao jogo inventário e habilidades. Nível e missão são do App.</summary>
        public void Apply(SaveData data)
        {
            if (data == null) return;
            foreach (var counter in data.inventory ?? Array.Empty<SaveData.Counter>())
                _game.Inventory.Set(counter.kind, counter.total);
            if (_game.Player != null)
                foreach (var ability in data.abilities ?? Array.Empty<string>())
                    _game.Player.Abilities.Grant(ability);
            // Cinto: save antigo não tem os campos e fica só com a bolha.
            _game.Items.Load(data.items, data.activeItem);
            // Mantém os níveis já concluídos para não perdê-los no próximo save.
            foreach (var level in data.completedLevels ?? Array.Empty<string>()) AddCompleted(level);
        }

        /// <summary>Daqui em diante grava sozinho nos marcos do jogo.</summary>
        public void Bind(string level, MissionRunner missions)
        {
            _subscriptions.Add(_game.Events.Subscribe<CheckpointReached>(e =>
            {
                var data = Capture(level, missions);
                // O checkpoint pode publicar antes de atualizar o RespawnPoint: vale a posição do evento.
                data.respawnX = e.Position.x; data.respawnY = e.Position.y; data.respawnZ = e.Position.z;
                data.hasRespawn = true;
                Store(data);
            }));
            _subscriptions.Add(_game.Events.Subscribe<AbilityGranted>(_ => Write(level, missions)));
            _subscriptions.Add(_game.Events.Subscribe<ItemGranted>(_ => Write(level, missions)));
            _subscriptions.Add(_game.Events.Subscribe<MissionCompleted>(_ => Write(level, missions)));
            _subscriptions.Add(_game.Events.Subscribe<LevelCompleted>(e =>
            {
                AddCompleted(e.Level);
                Write(level, missions);
            }));
        }

        /// <summary>Solta as inscrições.</summary>
        public void Dispose()
        {
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }

        private void Write(string level, MissionRunner missions) => Store(Capture(level, missions));

        // Grava a historinha atual sem perder o progresso das outras do mesmo perfil.
        private void Store(SaveData data) => _store.Save(_slot, StoryProgress.Merge(_store.Load(_slot), data));

        private void AddCompleted(string level)
        {
            if (!string.IsNullOrEmpty(level) && !_completedLevels.Contains(level)) _completedLevels.Add(level);
        }
    }
}
