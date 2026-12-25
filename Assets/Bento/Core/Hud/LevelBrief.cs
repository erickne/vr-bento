using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Tudo o que a pausa mostra sobre a fase de agora: tarefas, achados, segredos, itens, corações, tempo e o mapa.
    /// Lê o nível montado (<see cref="LevelInstance"/>), as missões e os eventos; não guarda nada no save.
    /// </summary>
    public sealed class LevelBrief : IDisposable
    {
        /// <summary>Uma tarefa da lista: ícone, quanto já foi feito (0 a 1) e se é a de agora.</summary>
        public struct Task { public string Icon; public float Fraction; public bool Done; public bool Current; public int Count; public int Have; }
        /// <summary>Um segredo da fase (item de guarda-roupa escondido): achado ou ainda não.</summary>
        public struct Secret { public string Id; public bool Found; }
        /// <summary>Um item de uso: aceso se a criança tem, trancado se não.</summary>
        public struct ItemSlot { public string Item; public string Icon; public bool Owned; }

        private readonly GameContext _game;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly MissionRunner _runner;
        private float _seconds;
        private int _nuts, _gears, _creatures;

        /// <summary>Identificador da fase.</summary>
        public string LevelId { get; }
        /// <summary>Tema (bioma) da fase: "forest", "cave"...</summary>
        public string Theme { get; }
        /// <summary>Número da fase dentro do mundo (o final do id, "floresta-3" vira 3); 0 sem número.</summary>
        public int Number { get; }
        /// <summary>O nível montado (o mapa lê a grade e as peças daqui).</summary>
        public LevelInstance Level { get; }
        /// <summary>A dificuldade da partida.</summary>
        public DifficultyLevel Difficulty { get; }
        /// <summary>As tarefas, na ordem.</summary>
        public List<Task> Tasks { get; } = new List<Task>();
        /// <summary>Porcas achadas e quantas a fase tem.</summary>
        public int NutsFound => _nuts;
        /// <summary>Total de porcas postas na fase (nunca menor que as achadas: caixas também soltam porcas).</summary>
        public int NutsTotal { get; private set; }
        /// <summary>Engrenagens achadas.</summary>
        public int GearsFound => _gears;
        /// <summary>Total de engrenagens da fase.</summary>
        public int GearsTotal { get; private set; }
        /// <summary>Bichinhos capturados (entregues) nesta visita.</summary>
        public int CreaturesFound => _creatures;
        /// <summary>Total de bichinhos da fase.</summary>
        public int CreaturesTotal { get; private set; }
        /// <summary>Os segredos desta fase.</summary>
        public List<Secret> Secrets { get; } = new List<Secret>();
        /// <summary>A bolha e os itens que a fase deixa usar.</summary>
        public List<ItemSlot> Items { get; } = new List<ItemSlot>();
        /// <summary>Corações cheios agora (0 se são infinitos).</summary>
        public int HeartsLeft { get; private set; }
        /// <summary>Corações da fase (0 no fácil: não se perde nada).</summary>
        public int HeartsMax { get; private set; }
        /// <summary>Tempo jogado nesta fase, em segundos (a pausa não conta).</summary>
        public float Seconds => _seconds;
        /// <summary>Onde estão as bandeiras de volta, em metros.</summary>
        public List<Vector3> Checkpoints { get; } = new List<Vector3>();
        /// <summary>Onde estão os alvos das tarefas (zonas e currais), em metros.</summary>
        public List<Vector3> Targets { get; } = new List<Vector3>();

        /// <summary>Cria o resumo da fase e já escuta o que muda. Chame antes de iniciar as missões.</summary>
        public LevelBrief(GameContext game, LevelInstance level, MissionRunner runner, DifficultyLevel difficulty)
        {
            _game = game;
            Level = level;
            _runner = runner;
            Difficulty = difficulty;
            var def = level.Def;
            LevelId = def.id;
            Theme = def.theme;
            Number = ParseNumber(def.id);

            for (var i = 0; i < level.SpawnedTypes.Count; i++)
            {
                var type = level.SpawnedTypes[i];
                var at = i < level.Spawned.Count && level.Spawned[i] != null ? level.Spawned[i].transform.position : Vector3.zero;
                switch (type)
                {
                    case "nut": NutsTotal++; break;
                    case "gear": GearsTotal++; break;
                    case "creature": CreaturesTotal++; break;
                    case "checkpoint": Checkpoints.Add(at); break;
                    case "zone": case "pen": Targets.Add(at); break;
                    case "secret":
                        var id = new Params(i < level.SpawnedArgs.Count ? level.SpawnedArgs[i] : "").GetString("id", "");
                        if (id != "") Secrets.Add(new Secret { Id = id });
                        break;
                }
            }
            BuildItems(def);
            BuildTasks(def);

            _subs.Add(game.Events.Subscribe<Collected>(e =>
            {
                if (e.Kind == "nut") _nuts += e.Amount;
                else if (e.Kind == "gear") _gears += e.Amount;
            }));
            _subs.Add(game.Events.Subscribe<CreatureDelivered>(_ => _creatures++));
            _subs.Add(game.Events.Subscribe<LivesChanged>(e => SetHearts(e.Left, e.Max)));
            _subs.Add(game.Events.Subscribe<BeltChanged>(_ => RefreshItems()));
            _subs.Add(game.Events.Subscribe<ItemGranted>(_ => RefreshItems()));
            Refresh();
        }

        /// <summary>Guarda os corações de agora (quem cria a partida diz o valor inicial, que o evento já passou).</summary>
        public void SetHearts(int left, int max) { HeartsLeft = left; HeartsMax = max; }

        /// <summary>Conta o tempo da fase (chame com o delta do quadro enquanto a pausa está fechada).</summary>
        public void Tick(float dt) => _seconds += dt;

        /// <summary>Atualiza o que depende do jogo agora (tarefas, segredos, itens). Barato; a pausa chama ao abrir e a cada quadro.</summary>
        public void Refresh()
        {
            if (NutsTotal < _nuts) NutsTotal = _nuts;
            if (GearsTotal < _gears) GearsTotal = _gears;
            if (CreaturesTotal < _creatures) CreaturesTotal = _creatures;
            var def = Level.Def;
            for (var i = 0; i < Tasks.Count; i++)
            {
                var task = Tasks[i];
                var mission = def.missions[i];
                var current = _runner != null && !_runner.Finished && i == _runner.MissionIndex;
                var done = _runner != null && (_runner.Finished || i < _runner.MissionIndex);
                var steps = Mathf.Max(1, mission.steps.Length);
                var fraction = done ? 1f : 0f;
                var have = 0; var count = 0;
                if (current)
                {
                    var step = Mathf.Clamp(_runner.CurrentStep, 0, steps - 1);
                    count = mission.steps.Length > 0 ? Mathf.Max(1, mission.steps[step].count) : 1;
                    have = Mathf.Clamp(_runner.Done, 0, count);
                    fraction = (step + (float)have / count) / steps;
                }
                else if (mission.steps.Length > 0) count = Mathf.Max(1, mission.steps[0].count);
                task.Fraction = fraction; task.Done = done; task.Current = current; task.Count = count; task.Have = done ? count : have;
                Tasks[i] = task;
            }
            for (var i = 0; i < Secrets.Count; i++)
            {
                var secret = Secrets[i];
                secret.Found = _game.Inventory.Get(Wardrobe.SkinKey(secret.Id)) > 0;
                Secrets[i] = secret;
            }
        }

        /// <summary>Solta as inscrições.</summary>
        public void Dispose()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        private void BuildTasks(LevelDef def)
        {
            foreach (var mission in def.missions)
                Tasks.Add(new Task { Icon = mission.steps.Length > 0 ? mission.steps[0].icon : "star" });
        }

        private void BuildItems(LevelDef def)
        {
            Items.Clear();
            Items.Add(new ItemSlot { Item = ItemBelt.Bubbler, Icon = "bubble", Owned = true });
            foreach (var item in def.items ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(item) && !string.Equals(item, ItemBelt.Bubbler, StringComparison.OrdinalIgnoreCase))
                    Items.Add(new ItemSlot { Item = item, Icon = _game.Items.IconOf(item), Owned = _game.Items.Owns(item) });
        }

        private void RefreshItems()
        {
            for (var i = 0; i < Items.Count; i++)
            {
                var slot = Items[i];
                slot.Icon = _game.Items.IconOf(slot.Item);
                slot.Owned = _game.Items.Owns(slot.Item);
                Items[i] = slot;
            }
        }

        /// <summary>O número depois do último "-" no id ("floresta-3" dá 3); 0 se não há.</summary>
        public static int ParseNumber(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            var dash = id.LastIndexOf('-');
            return dash >= 0 && int.TryParse(id.Substring(dash + 1), out var n) ? n : 0;
        }

        /// <summary>Converte um ponto do mundo (m) em fração do mapa: x da esquerda para a direita, y de baixo para cima, 0 a 1.</summary>
        public Vector2 ToMap(Vector3 world)
        {
            var def = Level.Def;
            var columns = Mathf.Max(1, def.Columns); var rows = Mathf.Max(1, def.Rows);
            var cell = Mathf.Max(0.01f, def.cell);
            var col = world.x / cell + (columns - 1) * 0.5f + 0.5f;
            var row = (rows - 1) * 0.5f - world.z / cell + 0.5f;
            return new Vector2(Mathf.Clamp01(col / columns), Mathf.Clamp01(1f - row / rows));
        }
    }
}
