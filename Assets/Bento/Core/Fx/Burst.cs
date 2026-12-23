using UnityEngine;

namespace Bento.Core
{
    /// <summary>Explosão de pecinhas sem ParticleSystem: saem do centro, caem, encolhem e somem.</summary>
    public sealed class Burst : MonoBehaviour
    {
        /// <summary>Teto de peças por explosão, para não pesar no celular.</summary>
        public const int MaxPieces = 24;

        private Transform[] _pieces;
        private Vector3[] _velocities;
        private float _size;
        private float _gravity;
        private float _seconds;
        private float _age;
        private bool _flat;

        /// <summary>Peças ainda visíveis.</summary>
        public int Alive { get; private set; }
        /// <summary>Verdadeiro quando a animação acabou (o objeto some no fim do quadro).</summary>
        public bool Finished { get; private set; }
        /// <summary>Velocidade inicial da primeira peça; existe para os testes compararem direções.</summary>
        public Vector3 FirstVelocity { get; private set; }

        /// <summary>Cria a explosão em position (mundo). flat espalha só no plano horizontal (poeira).</summary>
        public static Burst Play(Transform parent, Vector3 position, Color color, int count, float speed, float seconds,
            float size = 0.12f, float gravity = 9f, bool flat = false)
        {
            count = Mathf.Clamp(count, 1, MaxPieces);
            var go = new GameObject("Burst");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var burst = go.AddComponent<Burst>();
            burst.Setup(color, count, speed, Mathf.Max(0.05f, seconds), size, gravity, flat);
            return burst;
        }

        private void Setup(Color color, int count, float speed, float seconds, float size, float gravity, bool flat)
        {
            _size = size;
            _gravity = gravity;
            _seconds = seconds;
            _flat = flat;
            _pieces = new Transform[count];
            _velocities = new Vector3[count];
            // Seed da posição: a mesma explosão no mesmo lugar sai igual, o que deixa o teste estável.
            var p = transform.position;
            var random = new System.Random(Mathf.RoundToInt(p.x * 100f) * 73856093 ^ Mathf.RoundToInt(p.y * 100f) * 19349663 ^ Mathf.RoundToInt(p.z * 100f) * 83492791);
            for (var i = 0; i < count; i++)
            {
                var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                var spread = 0.4f + (float)random.NextDouble() * 0.6f;
                var up = flat ? 0f : 0.5f + (float)random.NextDouble() * 0.8f;
                _velocities[i] = new Vector3(Mathf.Cos(angle) * spread, up, Mathf.Sin(angle) * spread) * speed;
                _pieces[i] = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * size, color).transform;
            }
            FirstVelocity = _velocities[0];
            Alive = count;
        }

        private void Update()
        {
            if (Finished) return;
            _age += Time.deltaTime;
            if (_age >= _seconds) { Finish(); return; }
            var scale = _size * (1f - _age / _seconds);
            for (var i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].localPosition += _velocities[i] * Time.deltaTime;
                // Poeira rasteira não cai: ficaria debaixo do chão.
                if (!_flat) _velocities[i].y -= _gravity * Time.deltaTime;
                _pieces[i].localScale = Vector3.one * scale;
            }
        }

        private void Finish()
        {
            Finished = true;
            Alive = 0;
            Destroy(gameObject);
        }
    }
}
