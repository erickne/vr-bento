using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// A narração do Bipe que liga as fases numa história: fala do começo (intro), do fim (outro) e de cada missão.
    /// Uma fala por vez, em fila com prioridade; fala que falta é silêncio sem espera; fala já ouvida no save não volta.
    /// A criança pula com o pulo; a fala nunca segura a criança mais que o próprio tamanho.
    /// </summary>
    public sealed class NarrationPlayer : MonoBehaviour
    {
        /// <summary>Respiro entre duas falas (s).</summary>
        public const float GapSeconds = 0.3f;
        /// <summary>Depois de uma missão ou fase terminada, o som de vitória toca sozinho por este tempo (s).</summary>
        public const float MissionDoneHoldSeconds = 1.2f;
        /// <summary>O pulo só pula a fala depois disto (s): a criança que já vinha pulando não corta o começo.</summary>
        public const float JumpSkipAfterSeconds = 0.8f;
        /// <summary>
        /// A fala do começo que esperou outra voz mais que isto (s) com a criança já solta toca sem parar a criança:
        /// parar no meio da brincadeira engolia os toques dela (o tiro não saía).
        /// </summary>
        public const float IntroHoldMaxWaitSeconds = 1f;
        /// <summary>Segundos que a fala espera a criança pousar para então segurá-la; depois disso segue sem segurar.</summary>
        public const float HoldWaitSeconds = 3f;
        private const float DefaultVolume = 1f;
        private const int IntroPriority = 1;
        private const int MissionPriority = 1;
        private const int OutroPriority = 2;   // o fim da fase passa na frente do que sobrou dela

        private sealed class Entry
        {
            public string Key, Level, Kind;
            public AudioClip Clip;
            public string[] Icons;
            public int Priority, Order;
            public bool HoldsPlayer;
            public float WaitedFree;   // quanto esperou na fila com a criança solta (s)
        }

        private GameContext _game;
        private AudioSource _source;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<Entry> _queue = new List<Entry>();
        private readonly HashSet<string> _heardHere = new HashSet<string>();
        private NarrationBook _book = new NarrationBook();
        private string _story = "";
        private string _level = "";
        private Entry _current;
        private float _left, _played, _gap, _hold;
        private float _holdWait;   // s que ainda espera a criança pousar para segurá-la nesta fala
        private int _order;
        private bool _froze, _jumpWas, _busyWas;

        /// <summary>Carrega um áudio pelo caminho de Resources (os testes trocam por um gerado no código).</summary>
        public Func<string, AudioClip> ClipLoader { get; set; } = path => Resources.Load<AudioClip>(path);
        /// <summary>Carrega o texto do manifesto pelo caminho de Resources (null se não há).</summary>
        public Func<string, string> TextLoader { get; set; } = path => Resources.Load<TextAsset>(path)?.text;
        /// <summary>A fala (chave de Narration.ClipName) já foi ouvida neste perfil? O App liga ao save.</summary>
        public Func<string, bool> IsHeard { get; set; }
        /// <summary>Guarda no save que a fala foi ouvida (chamado quando ela começa).</summary>
        public Action<string> MarkHeard { get; set; }
        /// <summary>Outra voz falando agora (as falas curtas do Bipe): a narração espera ela acabar.</summary>
        public Func<bool> OtherVoiceBusy { get; set; }
        /// <summary>O pulo pula a fala.</summary>
        public bool SkipWithJump { get; set; } = true;
        /// <summary>Volume da narração (0 a 1).</summary>
        public float Volume { get => _source.volume; set => _source.volume = Mathf.Clamp01(value); }

        /// <summary>Verdadeiro enquanto uma fala toca (música e ambiente abaixam, o Bipe mexe a boca).</summary>
        public bool Busy => _current != null;
        /// <summary>Há fala esperando a vez.</summary>
        public bool HasQueued => _queue.Count > 0;
        /// <summary>Chave da fala que toca agora ("" se nenhuma).</summary>
        public string CurrentLine => _current?.Key ?? "";
        /// <summary>Segundos que faltam da fala atual.</summary>
        public float CurrentLeft => _current != null ? _left : 0f;
        /// <summary>O áudio da fala atual (null se nenhuma) e o segundo em que está.</summary>
        public AudioClip CurrentClip => _current?.Clip;
        public float CurrentTime => _played;
        /// <summary>O ícone do manifesto para este pedaço da fala ("" se nenhum).</summary>
        public string CurrentIcon
        {
            get
            {
                if (_current?.Icons == null || _current.Icons.Length == 0) return "";
                var length = Mathf.Max(0.01f, _current.Clip.length);
                var i = Mathf.Clamp((int)(_played / length * _current.Icons.Length), 0, _current.Icons.Length - 1);
                return _current.Icons[i] ?? "";
            }
        }
        /// <summary>Quantas falas já começaram (para testes).</summary>
        public int StartedCount { get; private set; }
        /// <summary>O manifesto da historinha atual (vazio se não há).</summary>
        public NarrationBook Book => _book;

        /// <summary>Uma fala começou ou acabou: true ao começar (abaixar música), false ao acabar.</summary>
        public event Action<bool> DuckChanged;
        /// <summary>Uma fala começou (chave).</summary>
        public event Action<string> LineStarted;
        /// <summary>Uma fala acabou, natural ou pulada (chave).</summary>
        public event Action<string> LineEnded;

        /// <summary>Cria o narrador sob parent e escuta as missões da partida.</summary>
        public static NarrationPlayer Create(GameContext game, Transform parent)
        {
            var go = new GameObject("Narration");
            if (parent != null) go.transform.SetParent(parent, false);
            var player = go.AddComponent<NarrationPlayer>();
            player._game = game;
            player._source = go.AddComponent<AudioSource>();
            player._source.playOnAwake = false;
            player._source.spatialBlend = 0f;
            player._source.volume = DefaultVolume;
            player.Listen();
            return player;
        }

        private void Listen()
        {
            if (_game?.Events == null) return;
            _subs.Add(_game.Events.Subscribe<MissionStepStarted>(e =>
            {
                if (e.Step == 0) Enqueue(_level, Narration.Mission, e.Mission, MissionPriority, false);
            }));
            _subs.Add(_game.Events.Subscribe<MissionCompleted>(_ => MissionDone()));
            _subs.Add(_game.Events.Subscribe<LevelCompleted>(_ => MissionDone()));
        }

        /// <summary>Troca a historinha: lê o manifesto dela e esquece a fila.</summary>
        public void UseStory(string story)
        {
            StopAll();
            _story = story ?? "";
            _book = NarrationBook.FromJson(TextLoader?.Invoke(Narration.Folder(_story) + Narration.ManifestName));
        }

        /// <summary>A fase começou (já depois da animação de entrada). Verdadeiro se há fala do começo para tocar.</summary>
        public bool LevelStarted(string level)
        {
            StopAll();
            _level = level ?? "";
            return Enqueue(_level, Narration.Intro, null, IntroPriority, true);
        }

        /// <summary>A fase terminou: o que sobrou dela sai da fila e entra a fala do fim. Devolve quanto ela dura (0 sem fala).</summary>
        public float LevelFinished(string level)
        {
            _queue.RemoveAll(e => e.Kind != Narration.Outro);
            return Enqueue(level ?? _level, Narration.Outro, null, OutroPriority, true) ? _queue[_queue.Count - 1].Clip.length : 0f;
        }

        /// <summary>
        /// Esta fala não vai tocar: sai da fila e conta como ouvida (no save também). Uma cena de história que já diz
        /// a mesma coisa (a mão de fumaça é a fala do fim da montanha-5) usa para as duas não falarem juntas.
        /// </summary>
        public void Silence(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            _queue.RemoveAll(e => e.Key == key);
            if (_current != null && _current.Key == key) End();
            if (_heardHere.Add(key)) MarkHeard?.Invoke(key);
        }

        /// <summary>Corta a fala atual (a próxima da fila vem depois do respiro).</summary>
        public void Skip()
        {
            if (_current != null) End();
        }

        /// <summary>Para tudo e esvazia a fila (tela de título, mapa).</summary>
        public void StopAll()
        {
            _queue.Clear();
            _hold = 0f;
            if (_current != null) End();
            _gap = 0f;
        }

        /// <summary>Avança o relógio da narração. O Update usa isto; os testes também.</summary>
        public void Advance(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            var jump = _game?.Input != null && _game.Input.Frame.JumpPressed;
            var jumpNow = jump && !_jumpWas;
            _jumpWas = jump;

            if (_current != null)
            {
                _played += seconds;
                _left -= seconds;
                if (_holdWait > 0f)
                {
                    _holdWait -= seconds;
                    if (TryHold()) _holdWait = 0f;
                }
                if (_left <= 0f || (jumpNow && SkipWithJump && _played >= JumpSkipAfterSeconds)) End();
            }
            else
            {
                if (_gap > 0f) _gap -= seconds;
                if (_hold > 0f) _hold -= seconds;
                var otherBusy = OtherVoiceBusy != null && OtherVoiceBusy();
                if (_queue.Count > 0 && _gap <= 0f && _hold <= 0f && !otherBusy) Begin(TakeNext());
                else if (_queue.Count > 0 && _game?.Player != null && !_game.Player.Frozen)
                    for (var i = 0; i < _queue.Count; i++) _queue[i].WaitedFree += seconds;
            }

            if (Busy != _busyWas)
            {
                _busyWas = Busy;
                DuckChanged?.Invoke(Busy);
            }
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        private void OnDestroy()
        {
            if (_froze && _game?.Player != null) _game.Player.Frozen = false;
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        // Missão ou fase terminada: o som de vitória ganha. A fala da missão (ou do começo) é cortada e a fila espera.
        private void MissionDone()
        {
            if (_current != null && _current.Kind != Narration.Outro) End();
            _hold = MissionDoneHoldSeconds;
        }

        private bool Heard(string key) => _heardHere.Contains(key) || (IsHeard != null && IsHeard(key));

        private bool Enqueue(string level, string kind, string mission, int priority, bool holdsPlayer)
        {
            if (string.IsNullOrEmpty(level) || (kind == Narration.Mission && string.IsNullOrEmpty(mission))) return false;
            var key = Narration.ClipName(level, kind, mission);
            if (Heard(key) || (_current != null && _current.Key == key) || _queue.Exists(e => e.Key == key)) return false;
            var line = _book.Find(level, kind, mission);
            if (!string.IsNullOrEmpty(line?.cutscene)) return false;   // a cena toca esta fala, não a narração
            var clip = ClipLoader?.Invoke(Narration.ClipPath(_story, line != null ? line.Clip : key));
            if (clip == null || clip.length <= 0f) return false;   // sem áudio: silêncio, sem espera
            _queue.Add(new Entry
            {
                Key = key, Level = level, Kind = kind, Clip = clip, Icons = line?.icons,
                Priority = priority, Order = _order++, HoldsPlayer = holdsPlayer,
            });
            return true;
        }

        // A de maior prioridade; empate, a que chegou primeiro.
        private Entry TakeNext()
        {
            var best = _queue[0];
            foreach (var e in _queue)
                if (e.Priority > best.Priority || (e.Priority == best.Priority && e.Order < best.Order)) best = e;
            _queue.Remove(best);
            return best;
        }

        private void Begin(Entry entry)
        {
            _current = entry;
            _left = entry.Clip.length;
            _played = 0f;
            StartedCount++;
            _heardHere.Add(entry.Key);
            MarkHeard?.Invoke(entry.Key);
            _source.clip = entry.Clip;
            _source.Play();
            // Começo e fim da fase: a criança para e escuta (no máximo o tamanho da fala; o pulo solta antes).
            // No ar ou numa peça (mola, pulo, queda, tirolesa): a voz começa na hora, mas a criança só para ao pousar.
            // Fala do começo que chegou atrasada, com a criança já brincando: toca sem segurar.
            var late = entry.Kind == Narration.Intro && entry.WaitedFree > IntroHoldMaxWaitSeconds;
            _holdWait = entry.HoldsPlayer && !late && !TryHold() ? HoldWaitSeconds : 0f;
            LineStarted?.Invoke(entry.Key);
        }

        // Segura a criança se ela está no chão e solta de qualquer peça. Verdadeiro quando não há mais o que esperar.
        private bool TryHold()
        {
            var player = _game?.Player;
            if (player == null || player.Frozen) return true;
            if (!player.Grounded || player.Held) return false;
            player.Frozen = true;
            _froze = true;
            return true;
        }

        private void End()
        {
            var key = _current.Key;
            _current = null;
            _left = 0f;
            _holdWait = 0f;
            _gap = GapSeconds;
            if (_source.isPlaying) _source.Stop();
            if (_froze && _game?.Player != null) _game.Player.Frozen = false;
            _froze = false;
            LineEnded?.Invoke(key);
        }
    }
}
