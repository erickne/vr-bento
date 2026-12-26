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

        private readonly Dictionary<string, int> _seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _spent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private int _missionIndex;
        private bool _started;
        private bool _disposed;

        public MissionRunner(GameContext game, string levelId, MissionDef[] missions)
        {
            _game = game;
            _levelId = levelId;
            _missions = missions ?? Array.Empty<MissionDef>();
        }

        /// <summary>Posição da missão em andamento na lista do nível.</summary>
        public int MissionIndex => _missionIndex;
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
            Listen<ChallengeWon>(e => Report(e.Kind + ":" + e.Id, 1));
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

        /// <summary>
        /// Recomeça no que o save guardou, passando antes pelo MissionSaveMap: save de missões antigas cai num lugar
        /// que existe (passo além do fim volta ao começo da missão). Missão desconhecida: a fase começa do começo.
        /// </summary>
        public void RestoreSaved(string missionId, int step)
        {
            var (mission, mapped) = MissionSaveMap.Map(_levelId, missionId, step, _missions);
            if (mission != null) Restore(mission, mapped);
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
            if (_disposed || !_started) return;
            var current = !Finished && CurrentMission != null ? _missions[_missionIndex].steps[CurrentStep] : null;
            var matches = current != null && GoalKey.Matches(current.goal, key);
            // O que se junta ou se faz conta mesmo fora de ordem: quem pega as engrenagens antes da hora
            // não pode ficar preso. Já "estar num lugar" (zona, sinal) só vale na hora do passo:
            // passar pela nave no começo não é voltar para ela no fim.
            if (!IsMoment(key) || matches)
            {
                _seen.TryGetValue(key, out var before);
                _seen[key] = before + Math.Max(0, amount);
            }
            if (!matches) return;
            var step = current;
            var count = Math.Max(1, step.count);
            Done = Math.Min(count, Available(step.goal));
            _game.Events.Publish(new MissionProgressed
                { Mission = CurrentMission, Step = CurrentStep, Done = Done, Count = count });
            if (Done >= count) { CloseStep(step); BeginStep(); }
        }

        // Desafio vencido também é "na hora": ganhar a corrida de outra fase não adianta a desta.
        private static bool IsMoment(string key) =>
            key.StartsWith("zone:", StringComparison.OrdinalIgnoreCase) || key.StartsWith("signal:", StringComparison.OrdinalIgnoreCase)
            || ChallengeKinds.Is(key);

        // Quanto já aconteceu para este objetivo e ainda não foi gasto por um passo anterior igual.
        private int Available(string goal)
        {
            var total = 0;
            foreach (var pair in _seen)
                if (GoalKey.Matches(goal, pair.Key)) total += pair.Value;
            _spent.TryGetValue(goal ?? "", out var spent);
            if (total - spent <= 0 && OwnsAbility(goal)) return 1;
            return Math.Max(0, total - spent);
        }

        // Habilidade trazida de outro nível já vale: a oficina não vai entregar de novo.
        private bool OwnsAbility(string goal)
        {
            const string prefix = "ability:";
            if (goal == null || !goal.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            return _game.Player != null && _game.Player.Abilities.Has(goal.Substring(prefix.Length));
        }

        private void CloseStep(StepDef step)
        {
            var key = step.goal ?? "";
            _spent.TryGetValue(key, out var spent);
            _spent[key] = spent + Math.Max(1, step.count);
            _game.Audio.Play(Cue.MissionStep);
            CurrentStep++;
            Done = 0;
        }

        // Abre o passo atual; passo já cumprido fecha na hora; missão sem passos restantes passa para a próxima.
        private void BeginStep()
        {
            while (_missionIndex < _missions.Length)
            {
                var mission = _missions[_missionIndex];
                if (CurrentStep < mission.steps.Length)
                {
                    var step = mission.steps[CurrentStep];
                    var count = Math.Max(1, step.count);
                    _game.Events.Publish(new MissionStepStarted
                        { Mission = mission.id, Step = CurrentStep, Icon = step.icon, Count = count, Goal = step.goal });
                    Done = Math.Min(count, Available(step.goal));
                    if (Done > 0)
                        _game.Events.Publish(new MissionProgressed
                            { Mission = mission.id, Step = CurrentStep, Done = Done, Count = count });
                    if (Done < count) return;
                    CloseStep(step);
                    continue;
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
