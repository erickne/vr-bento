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
        private readonly List<string> _heard = new List<string>();
        private readonly List<string> _seen = new List<string>();
        private bool _bound;
        private bool _applying;
        private string _boundLevel;
        private MissionRunner _boundMissions;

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
                heard = _heard.ToArray(),
                seen = _seen.ToArray(),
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
            _applying = true;   // não grava no meio da leitura: o cinto ainda está se acertando
            foreach (var counter in data.inventory ?? Array.Empty<SaveData.Counter>())
                _game.Inventory.Set(counter.kind, counter.total);
            if (_game.Player != null)
                foreach (var ability in data.abilities ?? Array.Empty<string>())
                    _game.Player.Abilities.Grant(ability);
            // Cinto: save antigo não tem os campos e fica só com a bolha.
            _game.Items.Load(data.items, data.activeItem);
            // Mantém os níveis já concluídos para não perdê-los no próximo save.
            foreach (var level in data.completedLevels ?? Array.Empty<string>()) AddCompleted(level);
            // Narração já ouvida: save antigo não tem o campo e começa sem nada ouvido.
            foreach (var key in data.heard ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(key) && !_heard.Contains(key)) _heard.Add(key);
            // Cenas de história vistas: o mesmo jeito (save antigo não tem o campo).
            foreach (var id in data.seen ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(id) && !_seen.Contains(id)) _seen.Add(id);
            _applying = false;
        }

        /// <summary>A cena de história já foi vista neste perfil e historinha?</summary>
        public bool HasSeen(string id) => !string.IsNullOrEmpty(id) && _seen.Contains(id);

        /// <summary>Marca a cena como vista (quando ela começa); com o save ligado a uma fase, grava na hora.</summary>
        public void MarkSeen(string id)
        {
            if (string.IsNullOrEmpty(id) || _seen.Contains(id)) return;
            _seen.Add(id);
            if (_bound) Write(_boundLevel, _boundMissions);
        }

        /// <summary>Esquece as cenas vistas desta historinha (a jornada recomeçou): elas tocam de novo. Grava se ligado.</summary>
        public void ClearSeen()
        {
            _seen.Clear();
            if (_bound) Write(_boundLevel, _boundMissions);
        }

        /// <summary>A fala da narração já foi ouvida neste perfil e historinha?</summary>
        public bool HasHeard(string key) => !string.IsNullOrEmpty(key) && _heard.Contains(key);

        /// <summary>Marca a fala como ouvida; com o save ligado a uma fase, grava na hora.</summary>
        public void MarkHeard(string key)
        {
            if (string.IsNullOrEmpty(key) || _heard.Contains(key)) return;
            _heard.Add(key);
            if (_bound) Write(_boundLevel, _boundMissions);
        }

        /// <summary>Daqui em diante grava sozinho nos marcos do jogo.</summary>
        public void Bind(string level, MissionRunner missions)
        {
            _bound = true;
            _boundLevel = level;
            _boundMissions = missions;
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
            // Barra de ferramentas (cartão 112): guardar, devolver ou desligar uma ferramenta grava na hora (os contadores bar: e off:).
            _subscriptions.Add(_game.Events.Subscribe<InventoryChanged>(e =>
            {
                if (_applying || e.Kind == null) return;
                if (e.Kind.StartsWith(ItemBelt.BarKey) || e.Kind.StartsWith(ItemBelt.OffKey)) Write(level, missions);
            }));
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
            _bound = false;
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }

        private void Write(string level, MissionRunner missions) => Store(Capture(level, missions));

        // Grava a historinha atual sem perder o progresso das outras do mesmo perfil.
        private void Store(SaveData data)
        {
            var before = StoryProgress.ForStory(_store.Load(_slot), data.story);
            Remember(before, data);
            _store.Save(_slot, StoryProgress.Merge(_store.Load(_slot), data));
        }

        // Cada fase guarda o próprio ponto. E rejogar uma fase já feita não tira o ponto da fase mais avançada
        // (ainda não terminada) do perfil: ela continua sendo a "fase de agora" do mapa.
        private static void Remember(SaveData before, SaveData data)
        {
            var points = new List<LevelPoint>(before?.levelPoints ?? Array.Empty<LevelPoint>());
            if (!string.IsNullOrEmpty(data.level))
            {
                points.RemoveAll(p => p.level == data.level);
                points.Add(new LevelPoint { level = data.level, mission = data.mission, step = data.step, x = data.respawnX, y = data.respawnY, z = data.respawnZ });
            }
            data.levelPoints = points.ToArray();
            var replaying = before != null && !string.IsNullOrEmpty(before.level) && before.level != data.level
                && Array.IndexOf(before.completedLevels ?? Array.Empty<string>(), data.level) >= 0
                && Array.IndexOf(before.completedLevels ?? Array.Empty<string>(), before.level) < 0;
            if (!replaying) return;
            data.level = before.level; data.mission = before.mission; data.step = before.step;
            data.respawnX = before.respawnX; data.respawnY = before.respawnY; data.respawnZ = before.respawnZ;
            data.hasRespawn = before.hasRespawn;
        }

        private void AddCompleted(string level)
        {
            if (!string.IsNullOrEmpty(level) && !_completedLevels.Contains(level)) _completedLevels.Add(level);
        }
    }
}
