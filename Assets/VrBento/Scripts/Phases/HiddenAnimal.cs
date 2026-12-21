using UnityEngine;

namespace VrBento
{
    /// <summary>Animal que chama em 3D até a criança chegar perto.</summary>
    public sealed class HiddenAnimal : MonoBehaviour
    {
        private const float FindDistance = 1.8f;

        private Phase _phase;
        private Transform _player;
        private AudioSource _voice;
        private int _id;
        private bool _found;
        private float _groundY;
        private bool _silent;
        private float _echoUntil;

        public bool Found => _found;

        /// <summary>Em mundo mudo, o bicho responde ao sininho por alguns segundos.</summary>
        public void Echo(float seconds) => _echoUntil = Time.time + seconds;

        public void Setup(int id, Phase phase, Transform player, AudioClip call)
        {
            _id = id;
            _player = player;
            _groundY = transform.localPosition.y;

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.clip = call;
            _voice.loop = true;
            _voice.spatialBlend = 1f;
            _voice.rolloffMode = AudioRolloffMode.Linear;
            _voice.minDistance = 1.5f;
            _voice.maxDistance = phase.PlayRadius * 2f;
            _voice.dopplerLevel = 0f;
            _voice.PlayDelayed(id * 0.7f);
            _phase = phase;
            _silent = ((BiomePhase)phase).Biome.Silent;
        }

        private void Update()
        {
            var unlocked = ((BiomePhase)_phase).Unlocked;
            _voice.mute = !unlocked || (_silent && !_found && Time.time > _echoUntil);
            var offset = _player.position - transform.position;
            offset.y = 0f;

            if (!_found && unlocked && offset.magnitude < FindDistance && _phase.Progress != null)
            {
                _found = true;
                _voice.Stop();
                _voice.PlayOneShot(SoundSynth.Found());
                // O bicho entrega a peça: ela aparece entre ele e a criança.
                _phase.Untrack(transform);
                Collectible.Spawn(_id, (BiomePhase)_phase, _player, transform.position + offset.normalized * 0.8f);
                Narrator.Say("achou");
            }

            if (!_found) return;

            // Festeja: pula olhando para a criança.
            var position = transform.localPosition;
            position.y = _groundY + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.3f;
            transform.localPosition = position;
            if (offset.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(offset);
        }
    }
}
