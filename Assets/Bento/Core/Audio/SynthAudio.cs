using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Toca os sons gerados por código: 8 vozes de efeito (as mais fracas ou mais longe cedem a vez), a música,
    /// o fundo em camadas de cada lugar e as fontes de lugar (fogueira, lava). O lugar muda o jeito dos efeitos
    /// (eco na caverna, mais grave no escuro, mais alegre no claro).
    /// </summary>
    public sealed class SynthAudio : MonoBehaviour, IAudio
    {
        private const int SfxSources = 8;              // vozes de efeito ao mesmo tempo (o resto espera ou cai)
        private const float PitchJitter = 0.03f;        // ±3% de afinação em todo som
        private const float RepeatPitchJitter = 0.07f;  // ±7% nos repetidos (passo, moeda, pulo)
        private const float RepeatVolumeJitter = 0.12f; // ±12% de volume nos repetidos
        private const float MinDistance = 2f;           // metros: até aqui, volume cheio
        private const float MaxDistance = 30f;          // metros: daqui em diante, silêncio
        /// <summary>Mais longe que isto do ouvido, o som nem toca (vilão longe não se ouve).</summary>
        public const float MaxHearM = 28f;
        private const float RepeatGapSeconds = 0.035f;  // o mesmo som duas vezes mais perto que isto: toca uma só
        private const float DarkPitch = 0.97f;          // caverna, noite, vulcão, pântano: mais grave
        private const float BrightPitch = 1.02f;        // floresta, lago, nuvens, doce: mais alegre
        private const float HardLandMps = 10f;          // queda mais rápida que isto: baque forte
        /// <summary>A música fica nesta fração do controle dos pais (cartão 85: ~metade da altura percebida, −9 dB).</summary>
        public const float MusicMix = 0.35f;

        private const float AmbienceFadeSeconds = 1.5f; // troca de camada de fundo
        private const float DuckedLevel = 0.35f;        // fração do volume quando o Bipe fala
        private const float DuckDownSeconds = 0.25f;    // tempo para abaixar
        private const float DuckUpSeconds = 0.6f;       // tempo para voltar
        private const float HeightWindM = 12f;          // subir isto acima do ponto mais baixo: vento no máximo
        private const float HeightWindGain = 0.6f;      // quanto o vento cresce lá em cima
        private const int LoopSources = 3;              // fontes de lugar tocando ao mesmo tempo
        private const int SameLoopMax = 2;              // do mesmo laço (24 tochas = 24 fogueiras): só as 2 mais perto soam
        /// <summary>Corte (Hz) do passa-alta da música: a gravada tem tom contínuo de 50 a 85 Hz que o alto-falante do tablet devolve como "brrr".</summary>
        public const float MusicHighPassHz = 180f;
        private const float LoopHearM = 14f;            // fonte de lugar mais longe que isto não toca
        private const float LoopRefreshSeconds = 0.25f; // quanto em quanto tempo escolhe as fontes mais perto
        private const float BossStingCooldownS = 5f;
        // Mistura (cartão 103).
        private const int CrowdFreeVoices = 3;          // até aqui, cada som no volume pedido
        private const float CrowdDuckPerVoice = 0.12f;  // cada voz a mais abaixa o som novo (8 vozes: ~62%)
        private const float NarrationSfxLevel = 0.75f;  // efeitos do mundo enquanto alguém narra
        /// <summary>Troca de faixa: uma some enquanto a outra entra, neste tempo (s).</summary>
        public const float MusicCrossSeconds = 2f;
        /// <summary>Faltando isto (s) para a faixa gravada acabar, a próxima já entra: nada de emenda seca.</summary>
        public const float MusicTailSeconds = 2.5f;
        private const float MusicShortSeconds = 8f;     // faixa mais curta que isto repete em laço simples

        private GameContext _game;
        private AudioSource[] _sfx;
        private float[] _sfxPriority;
        private float[] _sfxStarted;
        private AudioSource _music;                    // a faixa que está entrando (ou tocando sozinha)
        private AudioSource _musicOld;                 // a faixa que está saindo
        private float _cross = 1f;                     // 0 = só a antiga, 1 = só a nova
        private AudioClip _battle;                     // música de luta por cima da do nível (null: não há)
        private AudioClip _resumeClip;                 // o que tocava antes da luta
        private float _resumeAt;                       // e em que segundo
        private int _livesLeft = -1;
        private readonly Dictionary<string, float> _cueAt = new Dictionary<string, float>();
        private float _musicVolume = 0.35f;
        private AudioClip[] _playlist = System.Array.Empty<AudioClip>();
        private int _track;
        private GameObject _ambRoot;
        private bool _duck;
        private float _duckHold = 1f, _duckUntil;
        private string _lastCue;
        private float _lastCueAt = -1f;
        private Vector3 _lastCueWhere;
        private int _lastVariant;
        private float _fallSpeed, _fallAt = -10f;
        private float _bossStingAt = -10f;
        private float _lowestY = float.MaxValue;
        private readonly Dictionary<int, SurfaceSense.Kind> _surfaces = new Dictionary<int, SurfaceSense.Kind>();
        private readonly Dictionary<string, float> _recharge = new Dictionary<string, float>();
        private readonly List<System.IDisposable> _subs = new List<System.IDisposable>();

        // Camadas de fundo: listas paralelas (sem alocar por quadro).
        private readonly List<string> _layerName = new List<string>();
        private readonly List<AudioSource> _layerSrc = new List<AudioSource>();
        private readonly List<float> _layerVol = new List<float>();
        private readonly List<float> _layerTarget = new List<float>();
        // Fontes de lugar registradas e as poucas que tocam.
        private readonly List<Transform> _loopAt = new List<Transform>();
        private readonly List<string> _loopName = new List<string>();
        private readonly List<float> _loopGain = new List<float>();
        private AudioSource[] _loopSrc;
        private int[] _loopOwner;
        private float _loopRefresh;

        /// <summary>Volume geral dos efeitos (0 a 1).</summary>
        public float SfxVolume { get; set; } = 1f;
        /// <summary>Volume da música (0 a 1), como no controle dos pais. O que toca de fato é isto vezes MusicMix.</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set { _musicVolume = value; ApplyMusic(); }
        }
        /// <summary>Fração da música do nível (0 a 1). Uma zona com música própria abaixa esta enquanto a dela sobe.</summary>
        public float MusicFade
        {
            get => _musicFade;
            set { _musicFade = Mathf.Clamp01(value); ApplyMusic(); }
        }
        private float _musicFade = 1f;
        /// <summary>Volume real da fonte da música agora (para testes e para quem toca música própria).</summary>
        public float MusicLevel => _musicVolume * MusicMix * DuckLevel * _musicFade;
        /// <summary>Quanto da troca de faixa já passou: 0 começou agora, 1 só a faixa nova toca.</summary>
        public float MusicCross => _cross;
        /// <summary>Verdadeiro enquanto a música de luta está por cima da do nível.</summary>
        public bool BattleMusic => _battle != null;
        /// <summary>Volume do ambiente (0 a 1), multiplicado por SfxVolume.</summary>
        public float AmbienceVolume { get; set; } = 0.5f;
        /// <summary>O som de fundo que está tocando (null se nenhum).</summary>
        public string CurrentAmbience { get; private set; }
        /// <summary>Verdadeiro enquanto o Bipe fala: música e ambiente descem a 35%.</summary>
        public bool Duck { get => _duck; set => _duck = value; }
        /// <summary>Quanto a música e o ambiente estão abaixados agora: 1 normal, 0,35 abaixado.</summary>
        public float DuckLevel { get; private set; } = 1f;
        /// <summary>Quantos sons já foram pedidos (para testes).</summary>
        public int PlayedCount { get; private set; }
        /// <summary>Quantos pedidos não tocaram (longe demais, repetidos ou mais fracos que todos os que tocam).</summary>
        public int DroppedCount { get; private set; }
        /// <summary>O último nome pedido (para testes).</summary>
        public string LastCue { get; private set; }
        /// <summary>O som que de fato tocou por último (o passo vira step_grass, a queda vira land_hard...).</summary>
        public string LastResolved { get; private set; }
        /// <summary>Quantas fontes de efeito existem (para testes).</summary>
        public int SfxSourceCount => _sfx == null ? 0 : _sfx.Length;
        /// <summary>Quantas vozes de efeito estão tocando agora.</summary>
        public int PlayingCount { get { int c = 0; if (_sfx != null) foreach (var s in _sfx) if (s.isPlaying) c++; return c; } }
        /// <summary>Quantas fontes de lugar estão registradas.</summary>
        public int LoopCount => _loopAt.Count;

        /// <summary>Cria o som da partida e o registra em game.Audio.</summary>
        public static SynthAudio Create(GameContext game, Transform parent)
        {
            var go = new GameObject("SynthAudio");
            if (parent != null) go.transform.SetParent(parent, false);
            var audio = go.AddComponent<SynthAudio>();
            audio._game = game;
            audio.Build();
            audio.Listen();
            game.Audio = audio;
            return audio;
        }

        private void Build()
        {
            _sfx = new AudioSource[SfxSources];
            _sfxPriority = new float[SfxSources];
            _sfxStarted = new float[SfxSources];
            for (int i = 0; i < SfxSources; i++)
            {
                var child = new GameObject("Sfx" + i);
                child.transform.SetParent(transform, false);
                _sfx[i] = NewSource(child);
            }
            var m = new GameObject("Music");
            m.transform.SetParent(transform, false);
            _music = NewSource(m);
            _music.loop = true;
            MusicFilter(_music);
            // Raiz própria, fora dos filhos: o teste antigo conta as fontes sob SynthAudio (máx. 9).
            _ambRoot = new GameObject("SynthAudioAmbience");
            // Segunda fonte de música: a que sai enquanto a nova entra.
            var m2 = new GameObject("MusicCross");
            m2.transform.SetParent(_ambRoot.transform, false);
            _musicOld = NewSource(m2);
            MusicFilter(_musicOld);
            ApplyMusic();
            _loopSrc = new AudioSource[LoopSources];
            _loopOwner = new int[LoopSources];
            for (int i = 0; i < LoopSources; i++)
            {
                var go = new GameObject("Loop" + i);
                go.transform.SetParent(_ambRoot.transform, false);
                var s = NewSource(go);
                s.loop = true;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = LoopHearM;
                _loopSrc[i] = s;
                _loopOwner[i] = -1;
            }
        }

        private void Listen()
        {
            if (_game?.Events == null) return;
            var e = _game.Events;
            _subs.Add(e.Subscribe<PlayerLanded>(l => { _fallSpeed = l.FallSpeed; _fallAt = Time.time; }));
            _subs.Add(e.Subscribe<PlayerCaught>(c => Play(Cue.Hurt, c.Position)));
            _subs.Add(e.Subscribe<CreatureEscaped>(c => { if (c.Creature != null) Play(Cue.CreatureEscape, c.Creature.transform.position, 0.8f); }));
            _subs.Add(e.Subscribe<VillainWarned>(OnVillainWarned));
            _subs.Add(e.Subscribe<ToolRecharge>(OnRecharge));
            _subs.Add(e.Subscribe<LivesChanged>(OnLives));
            _subs.Add(e.Subscribe<OutOfLives>(_ => Play(Cue.OutOfHearts, null, 0.8f)));
        }

        // Perdeu um coração: duas notas descendo, baixinho. O último coração tem o som próprio (OutOfHearts).
        private void OnLives(LivesChanged l)
        {
            if (_livesLeft >= 0 && l.Left < _livesLeft && l.Left > 0) Play(Cue.HeartLost, null, 0.7f);
            _livesLeft = l.Left;
        }

        // Chefão vai atacar: acorde dramático e a música abaixa um pouco (com pausa entre um e outro).
        private void OnVillainWarned(VillainWarned w)
        {
            if (w.Look != "boss" || Time.time - _bossStingAt < BossStingCooldownS) return;
            _bossStingAt = Time.time;
            Play(Cue.BossSting, w.Position);
        }

        // A arma acabou de recarregar: um bloop subindo (o jetpack é combustível, não recarga).
        private void OnRecharge(ToolRecharge r)
        {
            if (string.IsNullOrEmpty(r.Tool) || r.Tool == "jetpack") return;
            _recharge.TryGetValue(r.Tool, out var before);
            _recharge[r.Tool] = r.Left;
            if (before > 0.02f && r.Left <= 0.001f) Play(Cue.BubbleReady, null, 0.7f);
        }

        // Passa-alta do Unity na fonte da música (as faixas gravadas não mudam; o corte vale para toda música).
        private static void MusicFilter(AudioSource src)
        {
            // Um filtro só por fonte (o Unity não aceita dois): 12 dB por oitava tira o tom de 84 Hz da faixa do título.
            var hp = src.gameObject.AddComponent<AudioHighPassFilter>();
            hp.cutoffFrequency = MusicHighPassHz;
            hp.highpassResonanceQ = 1f;
        }

        private static AudioSource NewSource(GameObject go)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        // ---------- Efeitos ----------

        /// <summary>Toca um som; com posição ele sai daquele ponto do mundo.</summary>
        public void Play(string cue, Vector3? at = null, float volume = 1f)
        {
            // Abrir e fechar tela não faz som (pedido do dono): os sons de troca de tela ficam mudos aqui, num lugar só.
            if (cue == Cue.UiOpen || cue == Cue.UiClose || cue == Cue.TransitionOpen || cue == Cue.TransitionClose) return;
            PlayedCount++;
            LastCue = cue;
            if (DebugCapture.On) DebugCapture.Raw("sons.txt", DebugCapture.Stamp + " " + cue + " v=" + volume.ToString("0.00") + "\n");
            if (_sfx == null) return;
            var resolved = Resolve(cue, at);
            float dist = 0f;
            if (at.HasValue && TryListener(out var ear))
            {
                dist = Vector3.Distance(ear, at.Value);
                if (dist > MaxHearM) { DroppedCount++; return; }
            }
            // O mesmo som no mesmo lugar duas vezes no mesmo instante: um só (não vira metralhadora).
            float now = Time.unscaledTime;
            if (resolved == _lastCue && now - _lastCueAt < RepeatGapSeconds && (!at.HasValue || (at.Value - _lastCueWhere).sqrMagnitude < 1f))
            { DroppedCount++; return; }

            // Som que insiste (estalo, bolha, rangido): pausa mínima entre um e outro, venha de onde vier.
            float gap = MinGap(resolved);
            if (gap > 0f && _cueAt.TryGetValue(resolved, out var last) && now - last < gap) { DroppedCount++; return; }

            float att = at.HasValue ? 1f - Mathf.Clamp01((dist - MinDistance) / (MaxDistance - MinDistance)) : 1f;
            float priority = Mathf.Clamp01(volume) * att * Weight(resolved);
            int slot = PickSource(priority);
            if (slot < 0) { DroppedCount++; return; }
            _lastCue = resolved; _lastCueAt = now; _lastCueWhere = at ?? Vector3.zero;
            if (gap > 0f) _cueAt[resolved] = now;
            LastResolved = resolved;
            float mix = MixGain(resolved, slot);

            bool repeated = IsRepeated(resolved);
            int count = CueLibrary.VariantCount(resolved);
            int variant = count > 1 ? Random.Range(0, count) : 0;
            if (count > 1 && variant == _lastVariant) variant = (variant + 1) % count; // nunca a mesma versão em seguida
            _lastVariant = variant;
            bool echo = Ambience.Echoes(CurrentAmbience) && at.HasValue && !IsInterface(resolved);

            var src = _sfx[slot];
            src.Stop();
            src.clip = CueLibrary.Get(resolved, variant, echo);
            float vj = repeated ? Random.Range(-RepeatVolumeJitter, RepeatVolumeJitter) : 0f;
            src.volume = Mathf.Clamp01(volume * (1f + vj) * SfxVolume * mix);
            LastGain = mix;
            float jitter = repeated ? RepeatPitchJitter : PitchJitter;
            src.pitch = MoodPitch(resolved) * (1f + Random.Range(-jitter, jitter));
            if (at.HasValue)
            {
                src.transform.position = at.Value;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = MinDistance;
                src.maxDistance = MaxDistance;
            }
            else src.spatialBlend = 0f;
            src.Play();
            LastClip = src.clip;
            _sfxPriority[slot] = priority;
            _sfxStarted[slot] = now;
            AutoDuck(resolved);
        }

        /// <summary>O áudio do último Play, ou null se ele foi descartado (a boca de quem resmunga acompanha).</summary>
        public AudioClip LastClip { get; private set; }

        /// <summary>Quanto a mistura abaixou o último som que tocou (1 = nada).</summary>
        public float LastGain { get; private set; } = 1f;

        // Muita coisa tocando junta soma e estoura: o som novo entra mais baixo quanto mais vozes já tocam.
        // Com alguém narrando, os efeitos do mundo cedem um pouco. Os sons importantes passam inteiros.
        private float MixGain(string cue, int slot)
        {
            float trim = Trim(cue);
            if (Weight(cue) >= 3f) return trim;
            int others = 0;
            for (int i = 0; i < _sfx.Length; i++) if (i != slot && _sfx[i].isPlaying) others++;
            float g = trim / (1f + CrowdDuckPerVoice * Mathf.Max(0, others - CrowdFreeVoices + 1));
            if (_duck && !IsInterface(cue)) g *= NarrationSfxLevel;
            return g;
        }

        /// <summary>
        /// Corte dos sons mais fortes ou mais estridentes da biblioteca (medidos: pico 0,9 ou média acima de 0,27, ou muito
        /// agudo), para nada assustar uma criança pequena. 1 = sem corte.
        /// </summary>
        public static float Trim(string cue)
        {
            switch (cue)
            {
                case Cue.ConfettiPop: return 0.7f;
                case Cue.Boom: return 0.75f;
                case Cue.Slam: case Cue.LandHard: case Cue.VillainLand: case Cue.Hammer: case Cue.Zap: return 0.8f;
                case Cue.BossSting: case Cue.PaintSplat: case Cue.Crack: case Cue.Sizzle: case Cue.Hiss: return 0.85f;
            }
            return 1f;
        }

        /// <summary>Pausa mínima (s) entre dois toques do mesmo som; 0 = sem pausa.</summary>
        public static float MinGap(string cue)
        {
            switch (cue)
            {
                case Cue.Crackle: case Cue.Tweet: case Cue.Creak: case Cue.Gong: return 0.3f;
                case Cue.Rumble: case Cue.Conveyor: return 0.4f;
                case Cue.Bloop: case Cue.Hiss: case Cue.Boom: case Cue.Sizzle: return 0.15f;
                case Cue.Splash: case Cue.Clank: case Cue.Whoosh: case Cue.Crack: return 0.1f;
            }
            if (cue.StartsWith("creature_") && cue != Cue.CreatureEscape) return 0.25f;
            if (cue.StartsWith("voice_")) return 0.1f;
            return 0f;
        }

        /// <summary>Abaixa a música e o fundo até "level" (0 a 1) por "seconds" e depois volta sozinho.</summary>
        public void DuckFor(float level, float seconds)
        {
            float until = Time.unscaledTime + Mathf.Max(0f, seconds);
            if (Time.unscaledTime >= _duckUntil) _duckHold = 1f;
            _duckHold = Mathf.Min(_duckHold, Mathf.Clamp01(level));
            _duckUntil = Mathf.Max(_duckUntil, until);
        }

        // Os sons importantes abaixam a música um pouquinho, para a criança ouvir bem.
        private void AutoDuck(string cue)
        {
            switch (cue)
            {
                case Cue.MissionDone: DuckFor(0.45f, 1.3f); break;
                case Cue.LevelDone: DuckFor(0.4f, 2.3f); break;
                case Cue.SecretFound: DuckFor(0.55f, 1f); break;
                case Cue.BossSting: DuckFor(0.5f, 1.3f); break;
                case Cue.MissionStep: DuckFor(0.7f, 0.5f); break;
                case Cue.OutOfHearts: DuckFor(0.5f, 1.2f); break;
                case Cue.ArenaStart: DuckFor(0.6f, 0.9f); break;
            }
        }

        // Passo vira o passo do chão; queda alta vira baque forte.
        private string Resolve(string cue, Vector3? at)
        {
            if (cue == Cue.Step) return CueLibrary.StepFor(SurfaceAt(at));
            if (cue == Cue.Land && Time.time - _fallAt < 0.1f && _fallSpeed > HardLandMps) return Cue.LandHard;
            return cue;
        }

        /// <summary>O chão debaixo de um ponto (cor da peça; o terreno é o chão do lugar).</summary>
        public Surface SurfaceAt(Vector3? at)
        {
            var place = SurfaceSense.ForPlace(CurrentAmbience);
            if (!at.HasValue) return place;
            return SurfaceSense.Probe(at.Value, place, _surfaces).Kind.Surface;
        }

        private bool TryListener(out Vector3 ear)
        {
            var cam = _game?.Camera?.Camera;
            if (cam != null) { ear = cam.transform.position; return true; }
            var body = _game?.Player?.Body;
            if (body != null) { ear = body.position; return true; }
            ear = default;
            return false;
        }

        // Livre primeiro; senão o mais fraco agora (prioridade caindo com o tempo tocado). Mais fraco que todos: não toca.
        private int PickSource(float priority)
        {
            int weakest = -1;
            float weakestScore = float.MaxValue;
            float now = Time.unscaledTime;
            for (int i = 0; i < _sfx.Length; i++)
            {
                if (!_sfx[i].isPlaying) return i;
                float score = _sfxPriority[i] / (1f + 2f * (now - _sfxStarted[i]));
                if (score < weakestScore) { weakestScore = score; weakest = i; }
            }
            return priority >= weakestScore ? weakest : -1;
        }

        // Quanto o som importa para a criança (missão e captura não podem sumir debaixo de passo).
        private static float Weight(string cue)
        {
            switch (cue)
            {
                case Cue.MissionDone: case Cue.LevelDone: case Cue.MissionStep: case Cue.SecretFound: case Cue.BossSting:
                case Cue.VillainCaptured: case Cue.Hurt: case Cue.Respawn: case Cue.Checkpoint: case Cue.OutOfHearts: case Cue.ArenaStart: return 3f;
                case Cue.Collect: case Cue.CollectBig: case Cue.BubbleCatch: case Cue.Deliver: case Cue.PowerUp: case Cue.UiTap: return 2f;
            }
            if (cue.StartsWith("step_") || cue == Cue.Climb) return 0.5f;
            return 1f;
        }

        private static bool IsRepeated(string cue) =>
            cue.StartsWith("step_") || cue == Cue.Collect || cue == Cue.Jump || cue == Cue.Land || cue == Cue.Climb
            || cue == Cue.BubblePop || cue == Cue.BubbleShot || cue == Cue.Splash || cue == Cue.Bloop || cue == Cue.Crackle;

        private static bool IsInterface(string cue) =>
            cue.StartsWith("ui_") || cue.StartsWith("scene_") || cue == Cue.MissionStep || cue == Cue.MissionDone || cue == Cue.LevelDone
            || cue == Cue.ItemSwitch || cue == Cue.HeartLost || cue == Cue.OutOfHearts;

        private float MoodPitch(string cue)
        {
            if (IsInterface(cue)) return 1f;
            if (Ambience.Dark(CurrentAmbience)) return DarkPitch;
            if (Ambience.Bright(CurrentAmbience)) return BrightPitch;
            return 1f;
        }

        // ---------- Música ----------

        // As duas fontes dividem o volume da música: potência igual, para a soma não afundar no meio da troca.
        private void ApplyMusic()
        {
            if (_music == null) return;
            float level = MusicLevel;
            _music.volume = level * Mathf.Sin(_cross * Mathf.PI * 0.5f);
            if (_musicOld != null) _musicOld.volume = level * Mathf.Cos(_cross * Mathf.PI * 0.5f);
        }

        /// <summary>Toca as músicas uma depois da outra, em rodízio, começando por uma sorteada.</summary>
        public void PlayPlaylist(AudioClip[] clips) => PlayPlaylist(clips, -1);

        /// <summary>Toca as músicas em rodízio começando pela de índice "first" (negativo: sorteia).</summary>
        public void PlayPlaylist(AudioClip[] clips, int first)
        {
            _playlist = clips ?? System.Array.Empty<AudioClip>();
            _battle = null;
            if (_playlist.Length == 0 || _music == null) return;
            _track = first >= 0 ? first % _playlist.Length : Random.Range(0, _playlist.Length);
            StartTrack();
        }

        /// <summary>A música que está tocando agora (null se nenhuma).</summary>
        public AudioClip CurrentMusic => _music != null ? _music.clip : null;

        /// <summary>Passa para a próxima música do rodízio.</summary>
        public void NextTrack()
        {
            if (_playlist.Length == 0) return;
            _track = (_track + 1) % _playlist.Length;
            StartTrack();
        }

        private void StartTrack() => SwitchTo(_playlist[_track], _playlist.Length == 1, 0f);

        // Entra com a faixa nova enquanto a que tocava sai (sem nada tocando, entra direto).
        // alone: é a única da lista e vai repetir. Faixa gerada por código emenda sozinha (laço simples); a gravada
        // repete cruzando o fim com o começo (ver Update).
        private void SwitchTo(AudioClip clip, bool alone, float atSeconds)
        {
            if (_music.isPlaying && _music.clip != null && _musicOld != null)
            {
                _musicOld.Stop();
                var t = _musicOld; _musicOld = _music; _music = t;
                _cross = 0f;
            }
            else
            {
                if (_musicOld != null) _musicOld.Stop();
                _cross = 1f;
            }
            _music.clip = clip;
            _music.loop = alone && (Music.IsGenerated(clip) || clip.length < MusicShortSeconds);
            ApplyMusic();
            _music.Play();
            if (atSeconds > 0f && atSeconds < clip.length - MusicTailSeconds) _music.time = atSeconds;
        }

        /// <summary>Toca a música em loop.</summary>
        public void PlayMusic(AudioClip clip)
        {
            if (_music == null || clip == null) return;
            _playlist = new[] { clip };
            _battle = null;
            _track = 0;
            StartTrack();
        }

        /// <summary>Para a música.</summary>
        public void StopMusic()
        {
            _playlist = System.Array.Empty<AudioClip>();
            _battle = null;
            if (_music != null) _music.Stop();
            if (_musicOld != null) _musicOld.Stop();
            _cross = 1f;
        }

        /// <summary>
        /// Música de luta (arena do chefão) por cima da do nível: entra cruzando; com null, a do nível volta de onde parou.
        /// </summary>
        public void SetBattleMusic(AudioClip clip)
        {
            if (_music == null || clip == _battle) return;
            if (clip != null)
            {
                if (_battle == null) { _resumeClip = _music.isPlaying ? _music.clip : null; _resumeAt = _music.isPlaying ? _music.time : 0f; }
                _battle = clip;
                SwitchTo(clip, true, 0f);
                return;
            }
            _battle = null;
            if (_playlist.Length > 0) SwitchTo(_playlist[_track], _playlist.Length == 1, _resumeAt);
            else if (_resumeClip != null) SwitchTo(_resumeClip, true, _resumeAt);
            else { _music.Stop(); _musicOld.Stop(); _cross = 1f; }
        }

        private void UpdateMusic()
        {
            if (_music == null) return;
            if (_cross < 1f)
            {
                _cross = Mathf.MoveTowards(_cross, 1f, Time.unscaledDeltaTime / MusicCrossSeconds);
                if (_cross >= 1f && _musicOld != null) _musicOld.Stop();
                ApplyMusic();
            }
            // Com o app em segundo plano o som pausa sozinho; só troca quando a faixa acabou (ou vai acabar) de verdade.
            if (!Application.isFocused || _music.clip == null || _music.loop) return;
            bool ending = _music.isPlaying && _music.clip.length >= MusicShortSeconds && _music.time >= _music.clip.length - MusicTailSeconds;
            if (_music.isPlaying && !ending) return;
            if (_battle != null) SwitchTo(_battle, true, 0f);
            else if (_playlist.Length > 0) NextTrack();
        }

        // ---------- Fundo ----------

        /// <summary>Troca o som de fundo: as camadas do lugar novo sobem enquanto as do velho descem; null ou vazio silencia.</summary>
        public void SetAmbience(string theme)
        {
            if (_ambRoot == null) return;
            string wanted = string.IsNullOrEmpty(theme) ? null : Ambience.Normalize(theme);
            if (wanted == CurrentAmbience) return;
            CurrentAmbience = wanted;
            _lowestY = float.MaxValue;
            for (int i = 0; i < _layerTarget.Count; i++) _layerTarget[i] = 0f;
            if (wanted == null) return;
            foreach (var layer in Ambience.LayersOf(wanted))
            {
                int i = LayerIndex(layer.Name);
                _layerTarget[i] = layer.Gain;
                if (!_layerSrc[i].isPlaying)
                {
                    _layerSrc[i].volume = 0f;
                    _layerSrc[i].Play();
                    // começa num ponto sorteado: duas camadas nunca andam juntas
                    _layerSrc[i].timeSamples = Random.Range(0, Mathf.Max(1, _layerSrc[i].clip.samples - 1));
                }
            }
        }

        /// <summary>Volume atual da camada (0 a 1, antes do volume geral); 0 se não existe.</summary>
        public float LayerLevel(string layer)
        {
            int i = _layerName.IndexOf(layer);
            return i < 0 ? 0f : _layerVol[i];
        }

        /// <summary>Volume que a camada está buscando agora.</summary>
        public float LayerTarget(string layer)
        {
            int i = _layerName.IndexOf(layer);
            return i < 0 ? 0f : _layerTarget[i];
        }

        /// <summary>Quantas camadas estão soando agora.</summary>
        public int AudibleLayers { get { int c = 0; foreach (var v in _layerVol) if (v > 0.001f) c++; return c; } }

        private int LayerIndex(string name)
        {
            int i = _layerName.IndexOf(name);
            if (i >= 0) return i;
            var go = new GameObject("Ambience_" + name);
            go.transform.SetParent(_ambRoot.transform, false);
            var src = NewSource(go);
            src.loop = true;
            src.volume = 0f;
            src.clip = Ambience.LayerClip(name);
            _layerName.Add(name); _layerSrc.Add(src); _layerVol.Add(0f); _layerTarget.Add(0f);
            return _layerName.Count - 1;
        }

        /// <summary>Uma fonte de lugar que toca enquanto "at" existir (fogueira, tocha, lava, cachoeira). Só as mais perto soam.</summary>
        public void AddLoop(string layer, Transform at, float gain = 1f)
        {
            if (at == null || string.IsNullOrEmpty(layer)) return;
            _loopAt.Add(at); _loopName.Add(layer); _loopGain.Add(Mathf.Clamp01(gain));
        }

        private void UpdateDuck()
        {
            float target = _duck ? DuckedLevel : 1f;
            if (Time.unscaledTime < _duckUntil) target = Mathf.Min(target, _duckHold);
            float rate = (1f - DuckedLevel) / (target < DuckLevel ? DuckDownSeconds : DuckUpSeconds);
            DuckLevel = Mathf.MoveTowards(DuckLevel, target, rate * Time.unscaledDeltaTime);
            ApplyMusic();
        }

        private void UpdateAmbience()
        {
            float level = AmbienceVolume * SfxVolume * DuckLevel;
            float step = Time.unscaledDeltaTime / AmbienceFadeSeconds;
            float wind = HeightWind();
            for (int i = 0; i < _layerSrc.Count; i++)
            {
                float target = _layerTarget[i];
                if (target > 0f && (_layerName[i] == "wind" || _layerName[i] == "gust")) target = Mathf.Clamp01(target + wind);
                _layerVol[i] = Mathf.MoveTowards(_layerVol[i], target, step);
                _layerSrc[i].volume = Mathf.Clamp01(_layerVol[i] * level);
                if (_layerTarget[i] <= 0f && _layerVol[i] <= 0f && _layerSrc[i].isPlaying) _layerSrc[i].Stop();
            }
        }

        // Lá no alto venta mais: mede a altura da criança acima do ponto mais baixo em que ela já pisou neste lugar.
        private float HeightWind()
        {
            var body = _game?.Player?.Body;
            if (body == null || !Ambience.Outdoor(CurrentAmbience)) return 0f;
            float y = body.position.y;
            if (y < _lowestY) _lowestY = y;
            return HeightWindGain * Mathf.Clamp01((y - _lowestY) / HeightWindM);
        }

        private void UpdateLoops()
        {
            // as fontes que sumiram (fase descarregada) saem da lista
            for (int i = _loopAt.Count - 1; i >= 0; i--)
                if (_loopAt[i] == null) { _loopAt.RemoveAt(i); _loopName.RemoveAt(i); _loopGain.RemoveAt(i); ForgetOwner(i); }
            _loopRefresh -= Time.unscaledDeltaTime;
            if (_loopRefresh > 0f) { FollowLoops(); return; }
            _loopRefresh = LoopRefreshSeconds;
            bool hasEar = TryListener(out var ear);
            for (int s = 0; s < _loopSrc.Length; s++)
            {
                // a fonte mais perto que ainda não tem quem toque
                int best = -1; float bestD = LoopHearM * LoopHearM;
                for (int i = 0; i < _loopAt.Count && hasEar; i++)
                {
                    if (Owned(i, s) || SameLoopPlaying(_loopName[i], s)) continue;
                    float d = (_loopAt[i].position - ear).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = i; }
                }
                // a fonte atual continua se ainda está perto
                int cur = _loopOwner[s];
                if (cur >= 0 && cur < _loopAt.Count && hasEar && (_loopAt[cur].position - ear).sqrMagnitude < LoopHearM * LoopHearM) continue;
                _loopOwner[s] = best;
                var src = _loopSrc[s];
                if (best < 0) { if (src.isPlaying) src.Stop(); continue; }
                src.clip = Ambience.LayerClip(_loopName[best]);
                src.timeSamples = Random.Range(0, Mathf.Max(1, src.clip.samples - 1));
                src.Play();
            }
            FollowLoops();
        }

        // Quantas outras fontes já tocam um laço com esse nome (24 tochas juntas somavam num chiado só).
        private bool SameLoopPlaying(string name, int except)
        {
            int c = 0;
            for (int s = 0; s < _loopOwner.Length; s++)
            {
                int o = _loopOwner[s];
                if (s != except && o >= 0 && o < _loopName.Count && _loopName[o] == name) c++;
            }
            return c >= SameLoopMax;
        }

        private bool Owned(int loop, int except)
        {
            for (int s = 0; s < _loopOwner.Length; s++) if (s != except && _loopOwner[s] == loop) return true;
            return false;
        }

        private void ForgetOwner(int removed)
        {
            for (int s = 0; s < _loopOwner.Length; s++)
            {
                if (_loopOwner[s] == removed) { _loopOwner[s] = -1; if (_loopSrc[s].isPlaying) _loopSrc[s].Stop(); }
                else if (_loopOwner[s] > removed) _loopOwner[s]--;
            }
        }

        private void FollowLoops()
        {
            float level = AmbienceVolume * SfxVolume * DuckLevel * 2f; // a fonte de lugar é mais presente que o fundo
            for (int s = 0; s < _loopSrc.Length; s++)
            {
                int o = _loopOwner[s];
                if (o < 0 || o >= _loopAt.Count) continue;
                _loopSrc[s].transform.position = _loopAt[o].position;
                _loopSrc[s].volume = Mathf.Clamp01(_loopGain[o] * level);
            }
        }

        private void OnDestroy()
        {
            foreach (var s in _subs) s.Dispose();
            _subs.Clear();
            if (_ambRoot != null) Destroy(_ambRoot);
        }

        private void Update()
        {
            UpdateDuck();
            UpdateAmbience();
            UpdateLoops();
            UpdateMusic();
        }
    }
}
