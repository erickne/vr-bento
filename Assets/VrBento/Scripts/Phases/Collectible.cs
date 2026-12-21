using UnityEngine;

namespace VrBento
{
    /// <summary>Peça da nave: gira no ar até a criança encostar; só então conta no progresso.</summary>
    public sealed class Collectible : MonoBehaviour
    {
        private const float PickDistance = 0.9f;
        private const float Height = 0.8f;

        private Phase _phase;
        private Transform _player;
        private int _id;

        public static void Spawn(int id, BiomePhase phase, Transform player, Vector3 position)
        {
            var piece = new GameObject("Piece").AddComponent<Collectible>();
            piece.transform.SetParent(phase.transform, false);
            piece.transform.position = new Vector3(position.x, Height, position.z);
            piece._id = id;
            piece._phase = phase;
            piece._player = player;

            phase.Biome.Piece(piece.transform);
            phase.Track(piece.transform);
        }

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f);
            var position = transform.position;
            position.y = Height + Mathf.Sin(Time.time * 3f) * 0.08f;
            transform.position = position;

            var offset = _player.position - position;
            offset.y = 0f;
            if (offset.magnitude > PickDistance || !_phase.Progress.MarkFound(_id)) return;

            AudioSource.PlayClipAtPoint(SoundSynth.Found(), _player.position);
            Narrator.Say(_phase.Progress.IsComplete ? "completo" : "peca");
            _phase.Untrack(transform);
            Destroy(gameObject);
        }
    }
}
