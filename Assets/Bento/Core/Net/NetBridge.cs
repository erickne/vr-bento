using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Ponte entre a partida e a sessão de rede. Escuta os eventos locais que mudam o jogo e manda para o amigo;
    /// o que chega do amigo é aplicado aqui, uma vez só (pela chave), sem mandar de volta (eco).
    /// Só existe com sessão aberta: jogando sozinho não há ponte, nem socket, nem nada por quadro.
    /// </summary>
    public sealed class NetBridge : MonoBehaviour
    {
        /// <summary>Poses por segundo enviadas ao amigo.</summary>
        public const float PoseHz = 15f;
        /// <summary>Acontecimentos guardados enquanto a conexão volta (os mais velhos saem primeiro).</summary>
        private const int MaxPending = 256;
        /// <summary>Distância máxima, em m, entre o evento e a peça para dizer que foi ela.</summary>
        private const float SamePlaceM = 0.05f;
        /// <summary>Até onde, em m, um bicho na bolha pode estar do ponto de entrega para ser ele.</summary>
        private const float DeliverReachM = 8f;
        /// <summary>Grade, em m, usada no id das peças: posição de nascimento arredondada.</summary>
        private const float IdGridM = 0.5f;

        private GameContext _game;
        private NetSession _session;
        private FriendBadge _badge;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly Dictionary<string, GameObject> _pieces = new Dictionary<string, GameObject>();
        private readonly HashSet<string> _applied = new HashSet<string>();
        private readonly HashSet<string> _signals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameObject> _bubbled = new List<GameObject>();
        private readonly Queue<NetMessage> _pending = new Queue<NetMessage>();
        private MissionRunner _missions;
        private string _level = "";
        private bool _applying;
        private int _seq;
        private float _poseClock;
        private bool _following;

        /// <summary>A sessão (anfitrião ou convidado).</summary>
        public NetSession Session => _session;
        /// <summary>O robô da outra criança.</summary>
        public RemotePlayer Friend { get; private set; }
        /// <summary>Fase em que o amigo está ("" = no mapa).</summary>
        public string FriendLevel { get; private set; } = "";
        /// <summary>Fase local ligada à ponte ("" = no mapa).</summary>
        public string Level => _level;
        /// <summary>O ícone do amigo no alto da tela.</summary>
        public FriendBadge Badge => _badge;
        /// <summary>Quantos acontecimentos do amigo já foram aplicados aqui.</summary>
        public int AppliedCount { get; private set; }

        /// <summary>O convidado deve ir para esta fase (a do anfitrião).</summary>
        public event Action<string> FollowRequested;

        /// <summary>Cria a ponte para uma sessão já aberta.</summary>
        public static NetBridge Create(GameContext game, NetSession session, Transform parent)
        {
            var go = new GameObject("NetBridge");
            go.transform.SetParent(parent, false);
            var bridge = go.AddComponent<NetBridge>();
            bridge.Init(game, session, parent);
            return bridge;
        }

        private void Init(GameContext game, NetSession session, Transform parent)
        {
            _game = game;
            _session = session;
            Friend = RemotePlayer.Create(parent);
            _badge = FriendBadge.Create(transform);
            session.Received += OnReceived;
            session.Connected += OnConnected;
            session.Disconnected += OnDisconnected;

            var e = game.Events;
            _subs.Add(e.Subscribe<Collected>(c => Report("collect", PieceAt(c.Position), c.Kind, c.Amount, c.Position)));
            _subs.Add(e.Subscribe<CreatureBubbled>(c =>
            {
                // Também os que seguem o robô do amigo: se ele passar no cercadinho daqui, a entrega acha o bicho.
                if (c.Creature != null && !_bubbled.Contains(c.Creature)) _bubbled.Add(c.Creature);
                Report("bubble", IdOf(c.Creature), c.Species, 1, Vector3.zero);
            }));
            _subs.Add(e.Subscribe<CreatureEscaped>(c =>
            {
                _bubbled.Remove(c.Creature);
                Report("escape", IdOf(c.Creature), c.Species, 1, Vector3.zero);
            }));
            _subs.Add(e.Subscribe<CreatureDelivered>(c => Report("deliver", TakeDelivered(c.Position), c.Species, 1, c.Position)));
            _subs.Add(e.Subscribe<Signal>(s =>
            {
                // Só sinais do nível (botões, pontes, missões): "wardrobe" e afins são de cada criança.
                if (_signals.Contains(s.Name ?? "")) Report("signal", PieceOwning("signal", s.Name), s.Name, 1, Vector3.zero);
            }));
            _subs.Add(e.Subscribe<CheckpointReached>(c => Report("checkpoint", PieceAt(c.Position), c.Id, 1, c.Position)));
            _subs.Add(e.Subscribe<VillainCaptured>(v => Report("villain", PieceAt(v.Position), v.Look, 1, v.Position)));
            _subs.Add(e.Subscribe<MissionStepStarted>(m =>
            {
                if (_missions != null) Report("step", "", m.Mission, _missions.MissionIndex * 1000 + m.Step, Vector3.zero);
            }));
            _subs.Add(e.Subscribe<LevelCompleted>(l => Report("done", "", l.Level, 1, Vector3.zero)));
        }

        /// <summary>
        /// Liga a ponte à fase recém-montada. spawned = as peças na ordem em que nasceram (igual nos dois aparelhos).
        /// Chame logo depois de montar o nível, antes do primeiro quadro, para as posições serem as de nascimento.
        /// </summary>
        public void BindLevel(string levelId, IReadOnlyList<GameObject> spawned, LevelDef def, MissionRunner missions)
        {
            ClearLevel();
            _level = levelId ?? "";
            _missions = missions;
            var counts = new Dictionary<string, int>();
            if (spawned != null)
                foreach (var go in spawned)
                {
                    if (go == null) continue;
                    var p = go.transform.position;
                    var basis = go.name + "@" + Mathf.RoundToInt(p.x / IdGridM) + "," + Mathf.RoundToInt(p.z / IdGridM);
                    counts.TryGetValue(basis, out var n);
                    counts[basis] = n + 1;
                    _pieces[basis + "#" + n] = go;
                }
            CollectSignals(def);
            _session.SetLevel(_level);
            Send(NetMessage.LevelChanged(_level));
            RefreshFriend();
        }

        /// <summary>A criança saiu da fase (mapa, título).</summary>
        public void UnbindLevel()
        {
            if (_level.Length == 0 && _pieces.Count == 0) return;
            ClearLevel();
            _level = "";
            _session.SetLevel("");
            Send(NetMessage.LevelChanged(""));
            RefreshFriend();
        }

        /// <summary>O convidado apertou jogar: daqui em diante segue o anfitrião de fase em fase.</summary>
        public void Follow()
        {
            _following = true;
            AskToFollow();
        }

        private void AskToFollow()
        {
            if (!_following || _session.Role != NetRole.Guest || FriendLevel.Length == 0 || FriendLevel == _level) return;
            FollowRequested?.Invoke(FriendLevel);
        }

        private void ClearLevel()
        {
            _pieces.Clear();
            _applied.Clear();
            _signals.Clear();
            _bubbled.Clear();
            _missions = null;
        }

        // Sinais que pertencem à fase: os das missões ("signal:x") e os das peças ("signal=x").
        private void CollectSignals(LevelDef def)
        {
            if (def == null) return;
            foreach (var mission in def.missions ?? Array.Empty<MissionDef>())
                foreach (var step in mission.steps ?? Array.Empty<StepDef>())
                    if (step.goal != null && step.goal.StartsWith("signal:", StringComparison.OrdinalIgnoreCase))
                        _signals.Add(step.goal.Substring("signal:".Length));
            foreach (var legend in def.legend ?? Array.Empty<LegendDef>()) AddSignalArg(legend.args);
            foreach (var entity in def.entities ?? Array.Empty<EntityDef>()) AddSignalArg(entity.args);
        }

        private void AddSignalArg(string args)
        {
            var name = new Params(args).GetString("signal", "");
            if (name.Length > 0) _signals.Add(name);
        }

        // ---------- Mandar ----------

        private void Report(string action, string piece, string arg, int amount, Vector3 at)
        {
            if (_applying || _level.Length == 0) return;
            // A chave é a mesma nos dois aparelhos quando há peça: os dois pegando a mesma porca contam uma vez.
            var key = piece.Length > 0 ? action + ":" + piece : (_session.Role == NetRole.Host ? "h" : "g") + (++_seq);
            Send(NetMessage.World(_level, key, action, piece, arg, amount, at));
            // Também não aplica de volta o que o amigo mandar com a mesma chave.
            if (piece.Length > 0) _applied.Add(key);
        }

        private void Send(NetMessage message)
        {
            if (_session.Send(message)) return;
            if (message.Kind != NetKind.WorldEvent) return;
            // Caiu: guarda para mandar quando voltar.
            _pending.Enqueue(message);
            while (_pending.Count > MaxPending) _pending.Dequeue();
        }

        private string PieceAt(Vector3 position)
        {
            foreach (var pair in _pieces)
                if (pair.Value != null && (pair.Value.transform.position - position).sqrMagnitude <= SamePlaceM * SamePlaceM)
                    return pair.Key;
            return "";
        }

        private string IdOf(GameObject go)
        {
            if (go == null) return "";
            foreach (var pair in _pieces) if (pair.Value == go) return pair.Key;
            return "";
        }

        private string PieceOwning(string action, string arg)
        {
            foreach (var pair in _pieces)
            {
                if (pair.Value == null) continue;
                var piece = pair.Value.GetComponent<INetPiece>();
                if (piece != null && piece.Owns(action, arg)) return pair.Key;
            }
            return "";
        }

        // O evento de entrega não diz qual bicho: é o da bolha mais perto do ponto de entrega.
        private string TakeDelivered(Vector3 spot)
        {
            GameObject best = null;
            var bestDistance = DeliverReachM * DeliverReachM;
            foreach (var go in _bubbled)
            {
                if (go == null) continue;
                var d = (go.transform.position - spot).sqrMagnitude;
                if (d < bestDistance) { best = go; bestDistance = d; }
            }
            if (best == null) return "";
            _bubbled.Remove(best);
            return IdOf(best);
        }

        // ---------- Receber ----------

        private void OnConnected()
        {
            var hello = _session.FriendHello;
            if (hello != null)
            {
                Friend.Dress(hello.Story, hello.Slot);
                FriendLevel = hello.Level ?? "";
            }
            // Conta a fase de novo (o Hello pode ter saído antes) e despeja o que ficou guardado.
            _session.Send(NetMessage.LevelChanged(_level));
            while (_pending.Count > 0 && _session.Send(_pending.Peek())) _pending.Dequeue();
            RefreshFriend();
            AskToFollow();
        }

        private void OnDisconnected() => RefreshFriend();

        private void OnReceived(NetMessage message)
        {
            switch (message.Kind)
            {
                case NetKind.Pose:
                    if (FriendHere) { Friend.Show(true); Friend.SetPose(message.Position, message.Yaw, message.Grounded); }
                    break;
                case NetKind.LevelChange:
                    if (FriendLevel == message.Level) break;
                    FriendLevel = message.Level ?? "";
                    RefreshFriend();
                    AskToFollow();
                    break;
                case NetKind.WorldEvent:
                    if (_level.Length == 0 || message.Level != _level) break;
                    if (!_applied.Add(message.Key)) break;
                    _applying = true;
                    try { Apply(message); }
                    catch (Exception ex) { Debug.LogWarning("Bento: evento do amigo não aplicado: " + ex.Message); }
                    finally { _applying = false; }
                    AppliedCount++;
                    break;
            }
        }

        private bool FriendHere => _session.IsConnected && _level.Length > 0 && FriendLevel == _level;

        private void Apply(NetMessage m)
        {
            switch (m.Action)
            {
                case "step":
                    if (_missions == null || _missions.Finished) return;
                    var local = _missions.MissionIndex * 1000 + _missions.CurrentStep;
                    // O amigo passou de um passo que aqui não anda sozinho (estar num lugar): acompanha.
                    if (m.Amount > local) _missions.Restore(m.Arg, m.Amount % 1000);
                    return;
                case "done":
                    if (_missions != null && !_missions.Finished) _game.Events.Publish(new LevelCompleted { Level = _level });
                    return;
            }

            if (m.Piece.Length > 0)
            {
                // Peça que já não existe aqui: a criança daqui já fez a mesma coisa. Nada a fazer.
                if (!_pieces.TryGetValue(m.Piece, out var go) || go == null) return;
                var piece = go.GetComponent<INetPiece>();
                if (piece != null)
                {
                    piece.ApplyRemote(new NetAction
                    {
                        Action = m.Action, Arg = m.Arg, Amount = m.Amount, At = m.Position, Friend = Friend.transform,
                    });
                    if (m.Action == "collect" || m.Action == "villain") _pieces.Remove(m.Piece);
                    return;
                }
            }
            PublishPlain(m);
        }

        // Acontecimento sem peça que saiba se repetir: só o evento, para missões, inventário e álbum contarem.
        private void PublishPlain(NetMessage m)
        {
            var e = _game.Events;
            switch (m.Action)
            {
                case "collect": e.Publish(new Collected { Kind = m.Arg, Amount = m.Amount, Position = m.Position }); break;
                case "deliver": e.Publish(new CreatureDelivered { Species = m.Arg, Position = m.Position }); break;
                case "signal": e.Publish(new Signal { Name = m.Arg }); break;
                case "checkpoint": e.Publish(new CheckpointReached { Id = m.Arg, Position = m.Position }); break;
                case "villain": e.Publish(new VillainCaptured { Look = m.Arg, Position = m.Position }); break;
            }
        }

        private void RefreshFriend()
        {
            if (!FriendHere) Friend.Show(false);
            _badge.SetOnline(_session.IsConnected);
        }

        private void Update()
        {
            _session.Poll(Time.realtimeSinceStartup);
            if (!FriendHere && Friend.Shown) Friend.Show(false);
            _badge.SetOnline(_session.IsConnected);
            if (!_session.IsConnected || _level.Length == 0 || _game.Player == null) return;
            _poseClock -= Time.unscaledDeltaTime;
            if (_poseClock > 0f) return;
            _poseClock = 1f / PoseHz;
            var body = _game.Player.Body;
            _session.Send(NetMessage.PoseOf(body.position, body.eulerAngles.y, _game.Player.Grounded));
        }

        /// <summary>Fecha a sessão (com despedida) e some com a ponte, o robô e o ícone. O jogo segue sozinho.</summary>
        public void Close()
        {
            if (this == null) return;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            foreach (var s in _subs) s.Dispose();
            _subs.Clear();
            if (_session != null)
            {
                _session.Received -= OnReceived;
                _session.Connected -= OnConnected;
                _session.Disconnected -= OnDisconnected;
                _session.Dispose();
            }
            if (Friend != null) Destroy(Friend.gameObject);
        }
    }
}
