using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Explosão de pedacinhos: saem do centro, caem, encolhem e somem. Desde o cartão 97 os pedacinhos são pontos
    /// macios que brilham no pool do FxField (sem um GameObject por peça); flat = poeira rasteira em nuvens.
    /// </summary>
    public sealed class Burst : MonoBehaviour
    {
        /// <summary>Teto de peças por explosão, para não pesar no celular.</summary>
        public const int MaxPieces = 24;
        private const float DotGrow = 1.7f;   // o ponto macio parece menor que a bola antiga do mesmo tamanho
        private const float PuffGrow = 2.6f;  // a poeira rasteira vira nuvem

        private float _seconds;
        private float _age;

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
            _seconds = seconds;
            // Seed da posição: a mesma explosão no mesmo lugar sai igual, o que deixa o teste estável.
            var p = transform.position;
            var random = new System.Random(Mathf.RoundToInt(p.x * 100f) * 73856093 ^ Mathf.RoundToInt(p.y * 100f) * 19349663 ^ Mathf.RoundToInt(p.z * 100f) * 83492791);
            var field = FxField.For(transform);
            var shot = flat ? FxField.Shot.Dust : FxField.BitsFor(gravity);
            // Qualidade baixa: menos peças (a explosão continua lá, só mais rala).
            var shown = Mathf.Max(3, Mathf.RoundToInt(count * Mathf.Lerp(0.5f, 1f, Fx.RateScale)));
            if (flat) color = Color.Lerp(color, Color.white, 0.15f);
            for (var i = 0; i < count; i++)
            {
                var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                var spread = 0.4f + (float)random.NextDouble() * 0.6f;
                var up = flat ? 0f : 0.5f + (float)random.NextDouble() * 0.8f;
                var v = new Vector3(Mathf.Cos(angle) * spread, up, Mathf.Sin(angle) * spread) * speed;
                if (i == 0) FirstVelocity = v;
                if (i >= shown || field == null) continue;
                var life = seconds * (0.75f + 0.25f * (float)random.NextDouble());
                var s = size * (flat ? PuffGrow : DotGrow) * (0.8f + 0.4f * (float)random.NextDouble());
                // Poeira: rente ao chão, devagar, e só um tico para cima.
                if (flat) field.Emit(shot, p + v.normalized * 0.15f + Vector3.up * s * 0.3f, v * 0.6f + Vector3.up * 0.25f, s, life * 1.4f, color);
                else field.Emit(shot, p, v, s, life, color);
            }
            // Explosão grande e colorida ganha estrelinhas por cima.
            if (!flat && count >= 10 && field != null)
                for (var i = 0; i < count / 5; i++)
                    field.Emit(FxField.Shot.Stars, p + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * speed * 0.5f + Vector3.up * speed * 0.6f,
                        size * 2.4f, seconds * 1.1f, Color.Lerp(color, Color.white, 0.5f));
            Alive = count;
        }

        private void Update()
        {
            if (Finished || Fx.Paused) return;
            _age += Time.deltaTime;
            if (_age >= _seconds) Finish();
        }

        private void Finish()
        {
            Finished = true;
            Alive = 0;
            Destroy(gameObject);
        }
    }
}
