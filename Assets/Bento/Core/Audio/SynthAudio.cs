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

        /// <summary>Volume geral dos efeitos (0 a 1).</summary>
        public float SfxVolume { get; set; } = 1f;
        /// <summary>Volume da música (0 a 1).</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set { _musicVolume = value; if (_music != null) _music.volume = value; }
        }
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
            _music.volume = _musicVolume;
            _music.Play();
        }

        private void Update()
        {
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
            _music.volume = _musicVolume;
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
