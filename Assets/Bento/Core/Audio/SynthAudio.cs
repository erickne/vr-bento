using UnityEngine;

namespace Bento.Core
{
    /// <summary>Toca os sons gerados por código: 8 fontes em rodízio para efeitos e uma para a música.</summary>
    public sealed class SynthAudio : MonoBehaviour, IAudio
    {
        private const int SfxSources = 8;
        private const float PitchJitter = 0.06f;   // ±6% de afinação nos sons repetitivos
        private const float MinDistance = 2f;      // metros
        private const float MaxDistance = 30f;     // metros

        private AudioSource[] _sfx;
        private AudioSource _music;
        private int _next;
        private float _musicVolume = 0.35f;
        private AudioClip[] _playlist = System.Array.Empty<AudioClip>();
        private int _track;

        private const float AmbienceFadeSeconds = 1f;   // troca de ambiente
        private const float DuckedLevel = 0.35f;        // fração do volume quando o Bipe fala
        private const float DuckDownSeconds = 0.25f;    // tempo para abaixar
        private const float DuckUpSeconds = 0.6f;       // tempo para voltar
        private AudioSource[] _amb;                     // duas fontes: uma entra enquanto a outra sai
        private float[] _ambFade;                       // 0 a 1 de cada fonte
        private int _ambActive = -1;                    // índice da fonte do tema atual
        private GameObject _ambRoot;
        private bool _duck;

        /// <summary>Volume geral dos efeitos (0 a 1).</summary>
        public float SfxVolume { get; set; } = 1f;
        /// <summary>Volume da música (0 a 1).</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set { _musicVolume = value; if (_music != null) _music.volume = value * DuckLevel * _musicFade; }
        }
        /// <summary>Fração da música do nível (0 a 1). Uma zona com música própria abaixa esta enquanto a dela sobe.</summary>
        public float MusicFade
        {
            get => _musicFade;
            set { _musicFade = Mathf.Clamp01(value); if (_music != null) _music.volume = _musicVolume * DuckLevel * _musicFade; }
        }
        private float _musicFade = 1f;
        /// <summary>Volume do ambiente (0 a 1), multiplicado por SfxVolume.</summary>
        public float AmbienceVolume { get; set; } = 0.5f;
        /// <summary>O tema do ambiente que está tocando (null se nenhum).</summary>
        public string CurrentAmbience { get; private set; }
        /// <summary>Verdadeiro enquanto o Bipe fala: música e ambiente descem a 35%.</summary>
        public bool Duck { get => _duck; set => _duck = value; }
        /// <summary>Quanto a música e o ambiente estão abaixados agora: 1 normal, 0,35 abaixado.</summary>
        public float DuckLevel { get; private set; } = 1f;
        /// <summary>Quantos sons já foram pedidos (para testes).</summary>
        public int PlayedCount { get; private set; }
        /// <summary>O último nome tocado (para testes).</summary>
        public string LastCue { get; private set; }
        /// <summary>Quantas fontes de efeito existem (para testes).</summary>
        public int SfxSourceCount => _sfx == null ? 0 : _sfx.Length;

        /// <summary>Cria o som da partida e o registra em game.Audio.</summary>
        public static SynthAudio Create(GameContext game, Transform parent)
        {
            var go = new GameObject("SynthAudio");
            if (parent != null) go.transform.SetParent(parent, false);
            var audio = go.AddComponent<SynthAudio>();
            audio.Build();
            game.Audio = audio;
            return audio;
        }

        private void Build()
        {
            _sfx = new AudioSource[SfxSources];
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
            _music.volume = _musicVolume;
            // Raiz própria, fora dos filhos: o teste antigo conta as fontes sob SynthAudio (máx. 9).
            _ambRoot = new GameObject("SynthAudioAmbience");
            _amb = new AudioSource[2];
            _ambFade = new float[2];
            for (int i = 0; i < 2; i++)
            {
                var a = new GameObject("Ambience" + i);
                a.transform.SetParent(_ambRoot.transform, false);
                _amb[i] = NewSource(a);
                _amb[i].loop = true;
                _amb[i].volume = 0f;
            }
        }

        private static AudioSource NewSource(GameObject go)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        /// <summary>Toca um som; com posição ele sai daquele ponto do mundo.</summary>
        public void Play(string cue, Vector3? at = null, float volume = 1f)
        {
            PlayedCount++;
            LastCue = cue;
            if (_sfx == null) return;
            var clip = CueLibrary.Get(cue);
            var src = _sfx[_next];
            _next = (_next + 1) % _sfx.Length;
            src.Stop();
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * SfxVolume);
            src.pitch = (cue == Cue.Step || cue == Cue.Collect || cue == Cue.Jump)
                ? 1f + Random.Range(-PitchJitter, PitchJitter) : 1f;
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
        }

        /// <summary>Toca as músicas uma depois da outra, em rodízio, começando por uma sorteada.</summary>
        public void PlayPlaylist(AudioClip[] clips)
        {
            _playlist = clips ?? System.Array.Empty<AudioClip>();
            if (_playlist.Length == 0 || _music == null) return;
            _track = Random.Range(0, _playlist.Length);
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

        private void StartTrack()
        {
            _music.loop = _playlist.Length == 1;
            _music.clip = _playlist[_track];
            _music.volume = _musicVolume * DuckLevel * _musicFade;
            _music.Play();
        }

        /// <summary>Toca o laço do tema trocando com 1 s de transição; null ou vazio para o ambiente.</summary>
        public void SetAmbience(string theme)
        {
            if (_amb == null) return;
            string wanted = string.IsNullOrEmpty(theme) ? null : Ambience.Normalize(theme);
            if (wanted == CurrentAmbience) return;
            CurrentAmbience = wanted;
            if (wanted == null) { _ambActive = -1; return; } // a fonte atual some sozinha no Update
            int next = _ambActive == 0 ? 1 : 0;
            var src = _amb[next];
            src.clip = Ambience.Clip(wanted);
            src.volume = 0f;
            _ambFade[next] = 0f;
            src.Play();
            _ambActive = next;
        }

        private void OnDestroy()
        {
            if (_ambRoot != null) Destroy(_ambRoot);
        }

        private void UpdateDuck()
        {
            float target = _duck ? DuckedLevel : 1f;
            float rate = (1f - DuckedLevel) / (_duck ? DuckDownSeconds : DuckUpSeconds);
            DuckLevel = Mathf.MoveTowards(DuckLevel, target, rate * Time.unscaledDeltaTime);
            if (_music != null) _music.volume = _musicVolume * DuckLevel * _musicFade;
        }

        private void UpdateAmbience()
        {
            if (_amb == null) return;
            float level = AmbienceVolume * SfxVolume * DuckLevel;
            float step = Time.unscaledDeltaTime / AmbienceFadeSeconds;
            for (int i = 0; i < _amb.Length; i++)
            {
                _ambFade[i] = Mathf.MoveTowards(_ambFade[i], i == _ambActive ? 1f : 0f, step);
                _amb[i].volume = Mathf.Clamp01(_ambFade[i] * level);
                if (i != _ambActive && _ambFade[i] <= 0f && _amb[i].isPlaying) _amb[i].Stop();
            }
        }

        private void Update()
        {
            UpdateDuck();
            UpdateAmbience();
            // Com o app em segundo plano o som pausa sozinho; só troca quando a faixa acabou de verdade.
            if (_playlist.Length < 2 || _music == null || _music.isPlaying || !Application.isFocused) return;
            NextTrack();
        }

        /// <summary>Toca a música em loop.</summary>
        public void PlayMusic(AudioClip clip)
        {
            if (_music == null || clip == null) return;
            _playlist = System.Array.Empty<AudioClip>();
            _music.loop = true;
            _music.clip = clip;
            _music.volume = _musicVolume * DuckLevel * _musicFade;
            _music.Play();
        }

        /// <summary>Para a música.</summary>
        public void StopMusic()
        {
            _playlist = System.Array.Empty<AudioClip>();
            if (_music != null) _music.Stop();
        }
    }
}
