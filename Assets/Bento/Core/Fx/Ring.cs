using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Anel que se abre do centro e some: desde o cartão 97 é um anel macio deitado no chão com estrelinhas na
    /// borda, soltos no pool do FxField (sem 12 esferas por anel).
    /// </summary>
    public sealed class Ring : MonoBehaviour
    {
        private const int Beads = 12;          // estrelinhas na borda
        private const float BeadSize = 0.22f;  // m de cada estrelinha

        private float _seconds;
        private float _age;

        /// <summary>Verdadeiro quando a animação acabou.</summary>
        public bool Finished { get; private set; }

        /// <summary>Cria o anel em position (mundo); radius é o raio final em metros.</summary>
        public static Ring Play(Transform parent, Vector3 position, Color color, float radius, float seconds)
        {
            var go = new GameObject("Ring");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ring = go.AddComponent<Ring>();
            ring._seconds = Mathf.Max(0.05f, seconds);
            var field = FxField.For(go.transform);
            var c = color; c.a = Mathf.Max(0.6f, c.a);
            field.Emit(FxField.Shot.Ring, position + Vector3.up * 0.05f, Vector3.zero, radius * 2.2f, ring._seconds, c);
            // As estrelinhas saem do raio pequeno para o grande no mesmo tempo do anel.
            var beads = Mathf.Max(4, Mathf.RoundToInt(Beads * Mathf.Lerp(0.5f, 1f, Fx.RateScale)));
            var speed = radius * 0.8f / ring._seconds;
            for (var i = 0; i < beads; i++)
            {
                var a = i * Mathf.PI * 2f / beads;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                field.Emit(FxField.Shot.Bits, position + dir * radius * 0.2f + Vector3.up * 0.12f, dir * speed, BeadSize, ring._seconds, Color.Lerp(color, Color.white, 0.3f));
            }
            return ring;
        }

        private void Update()
        {
            if (Finished || Fx.Paused) return;
            _age += Time.deltaTime;
            if (_age >= _seconds) { Finished = true; Destroy(gameObject); }
        }
    }
}
