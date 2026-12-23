using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>Anda pelas missões do nível, um passo por vez, escutando os eventos do jogo.</summary>
    public sealed class MissionRunner : IDisposable
    {
        private readonly GameContext _game;
        private readonly string _levelId;
        private readonly MissionDef[] _missions;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        private int _missionIndex;
        private bool _started;
        private bool _disposed;

        public MissionRunner(GameContext game, string levelId, MissionDef[] missions)
        {
            _game = game;
            _levelId = levelId;
            _missions = missions ?? Array.Empty<MissionDef>();
        }

        /// <summary>Id da missão em andamento (null sem missões ou depois da última).</summary>
        public string CurrentMission =>
            _missionIndex >= 0 && _missionIndex < _missions.Length ? _missions[_missionIndex].id : null;
        /// <summary>Índice do passo em andamento dentro da missão.</summary>
        public int CurrentStep { get; private set; }
        /// <summary>Quanto do passo atual já foi feito.</summary>
        public int Done { get; private set; }
        /// <summary>Verdadeiro depois que a última missão terminou.</summary>
        public bool Finished { get; private set; }

        /// <summary>Começa a escutar e abre o primeiro passo (ou o que Restore marcou).</summary>
        public void Start()
        {
            if (_started || _disposed) return;
            _started = true;
            Listen<Collected>(e => Report("collect:" + e.Kind, e.Amount));
            Listen<CreatureDelivered>(e => Report("deliver:" + e.Species, 1));
            Listen<CreatureBubbled>(e => Report("bubble:" + e.Species, 1));
            Listen<ZoneEntered>(e => Report("zone:" + e.Zone, 1));
            Listen<Signal>(e => Report("signal:" + e.Name, 1));
            Listen<AbilityGranted>(e => Report("ability:" + e.Ability, 1));
            Listen<CheckpointReached>(e => Report("checkpoint:" + e.Id, 1));
            BeginStep();
        }

        /// <summary>Recomeça naquele passo (para retomar do save). Missão desconhecida é ignorada.</summary>
        public void Restore(string missionId, int step)
        {
            var index = Array.FindIndex(_missions, m => m.id == missionId);
            if (index < 0) return;
            _missionIndex = index;
            CurrentStep = Math.Max(0, step);
            Done = 0;
            Finished = false;
            if (_started && !_disposed) BeginStep();
        }

        /// <summary>Solta todas as inscrições.</summary>
        public void Dispose()
        {
            _disposed = true;
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }

        private void Listen<T>(Action<T> handler) => _subscriptions.Add(_game.Events.Subscribe(handler));

        private void Report(string key, int amount)
        {
            if (_disposed || Finished || !_started || CurrentMission == null) return;
            var step = _missions[_missionIndex].steps[CurrentStep];
            if (!GoalKey.Matches(step.goal, key)) return;

            var count = Math.Max(1, step.count);
            Done = Math.Min(count, Done + Math.Max(0, amount));
            _game.Events.Publish(new MissionProgressed
                { Mission = CurrentMission, Step = CurrentStep, Done = Done, Count = count });
            if (Done >= count) CompleteStep();
        }

        private void CompleteStep()
        {
            _game.Audio.Play(Cue.MissionStep);
            CurrentStep++;
            Done = 0;
            BeginStep();
        }

        // Abre o passo atual; se a missão acabou, fecha a missão e passa para a próxima.
        private void BeginStep()
        {
            while (_missionIndex < _missions.Length)
            {
                var mission = _missions[_missionIndex];
                if (CurrentStep < mission.steps.Length)
                {
                    var step = mission.steps[CurrentStep];
                    _game.Events.Publish(new MissionStepStarted
                        { Mission = mission.id, Step = CurrentStep, Icon = step.icon, Count = Math.Max(1, step.count) });
                    return;
                }
                _game.Events.Publish(new MissionCompleted { Mission = mission.id });
                _game.Audio.Play(Cue.MissionDone);
                _missionIndex++;
                CurrentStep = 0;
                Done = 0;
            }

            // Sem missões o nível é livre: não há o que concluir.
            if (_missions.Length == 0 || Finished) return;
            Finished = true;
            _game.Events.Publish(new LevelCompleted { Level = _levelId });
            _game.Audio.Play(Cue.LevelDone);
        }
    }
}
