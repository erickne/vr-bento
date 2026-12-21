using UnityEngine;

namespace VrBento
{
    /// <summary>Peça da nave: gira no ar até a criança encostar; só então conta no progresso.</summary>
    public sealed class Collectible : MonoBehaviour
    {
        private const float PickDistance = 0.9f;
        private const float Height = 0.8f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.15f);

        private Phase _phase;
        private Transform _player;
        private int _id;

        public static void Spawn(int id, Phase phase, Transform player, Vector3 position)
        {
            var piece = new GameObject("Piece").AddComponent<Collectible>();
            piece.transform.SetParent(phase.transform, false);
            piece.transform.position = new Vector3(position.x, Height, position.z);
            piece._id = id;
            piece._phase = phase;
            piece._player = player;

            // Uma engrenagem: miolo e quatro dentes.
            LowPoly.Part(PrimitiveType.Cylinder, piece.transform, Vector3.zero, new Vector3(0.3f, 0.04f, 0.3f), Gold)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
                LowPoly.Part(PrimitiveType.Cube, piece.transform, Vector3.zero, new Vector3(0.09f, 0.42f, 0.07f), Gold)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 45f * i);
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
            Destroy(gameObject);
        }
    }
}
