using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Chama desenhada em camadas (vermelho por fora, amarelo por dentro) que dança sozinha. Size 0 apaga.</summary>
    public sealed class FlameDance : MonoBehaviour
    {
        private const float DanceHz = 7f;            // batidas por segundo do tremular
        private const float Sway = 0.12f;            // fração da altura que a ponta balança
        private const float GrowSpeed = 5f;          // quão rápido Size segue Target (1/s)
        private const float MeshShare = 0.8f;        // fração da altura que a chama de malha ocupa
        private const int SoftQuality = 1;           // daqui para cima a camada macia do kit é a chama; a malha vira só o miolo
        private const float SoftMesh = 0.55f;        // × tamanho das línguas de fora e do meio com a camada macia ligada

        private static readonly Color Outer = new Color(0.96f, 0.32f, 0.1f);
        private static readonly Color Middle = new Color(1f, 0.6f, 0.14f);
        private static readonly Color Inner = new Color(1f, 0.9f, 0.45f);

        private Transform[] _tongues;
        private Vector3[] _base;
        private float _seed;
        private GameObject _fire;

        /// <summary>Tamanho que a chama quer ter (0 = apagada, 1 = normal). Size segue suave.</summary>
        public float Target = 1f;
        /// <summary>Tamanho atual (0 a ~1,3).</summary>
        public float Size { get; private set; } = 1f;

        /// <summary>Cria uma chama de altura height metros dentro de parent. tongues = quantas línguas em volta.</summary>
        public static FlameDance Create(Transform parent, Vector3 at, float height, int tongues = 3)
        {
            var go = new GameObject("Flame");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var dance = go.AddComponent<FlameDance>();
            dance.Build(height, Mathf.Clamp(tongues, 1, 6));
            return dance;
        }

        private void Build(float height, int ring)
        {
            _seed = Random.value * 10f;
            var count = ring + 2;
            _tongues = new Transform[count];
            _base = new Vector3[count];
            // Malha um pouco menor que antes: a camada macia do kit (línguas de luz) é que dá o contorno.
            height *= MeshShare;
            var w = height * 0.62f;
            // Língua grande de fora, a do meio, e as menores em volta.
            Add(0, Vector3.zero, new Vector3(w, height, w), Outer);
            Add(1, new Vector3(0f, 0.02f, 0f), new Vector3(w * 0.68f, height * 0.72f, w * 0.68f), Middle);
            for (var i = 0; i < ring; i++)
            {
                var a = i * Mathf.PI * 2f / ring;
                var h = height * (0.42f + 0.12f * (i % 2));
                Add(2 + i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * 0.32f), new Vector3(w * 0.42f, h, w * 0.42f), i % 2 == 0 ? Middle : Outer);
            }
            // Camadas macias do kit por cima das línguas: halo que pisca, línguas de luz, brasas e fumacinha.
            // Antes do miolo: o miolo precisa ser o último filho (Update acha ele assim).
            _fire = Fx.Fire(transform, Vector3.zero, height / MeshShare);
            var core = BiomeArt.Lathe("Flame", BiomeArt.FlameProfile, transform, new Vector3(0f, 0.03f, 0f), new Vector3(w * 0.36f, height * 0.42f, w * 0.36f), Inner);
            BiomeArt.Glowing(core);
        }

        private void Add(int i, Vector3 at, Vector3 scale, Color color)
        {
            var t = BiomeArt.Glowing(BiomeArt.Lathe("Flame", BiomeArt.FlameProfile, transform, at, scale, color)).transform;
            _tongues[i] = t;
            _base[i] = scale;
        }

        private void Update()
        {
            Size = Mathf.MoveTowards(Size, Target, GrowSpeed * Time.deltaTime * Mathf.Max(0.3f, Mathf.Abs(Target - Size)));
            var on = Size > 0.02f;
            // Com a camada macia, as línguas de malha somem (as de volta) ou encolhem (as do meio): o fogo é a luz, não o cone.
            var soft = Fx.Quality >= SoftQuality;
            var meshSize = soft ? SoftMesh : 1f;
            if (_fire != null && _fire.activeSelf != on) _fire.SetActive(on);
            for (var i = 0; i < _tongues.Length; i++)
            {
                var show = on && (!soft || i < 2);
                if (_tongues[i].gameObject.activeSelf != show) _tongues[i].gameObject.SetActive(show);
                if (!show) continue;
                var t = Time.time * DanceHz + _seed + i * 1.9f;
                // Cada língua estica e encolhe fora de ritmo com as outras, e a ponta pende para o lado.
                var stretch = 1f + 0.18f * Mathf.Sin(t) + 0.08f * Mathf.Sin(t * 2.3f);
                var squash = 1f / Mathf.Sqrt(stretch);
                var b = _base[i] * (Size * meshSize);
                _tongues[i].localScale = new Vector3(b.x * squash, b.y * stretch, b.z * squash);
                _tongues[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * Sway * 60f, i * 37f, Mathf.Cos(t * 0.9f) * Sway * 60f);
            }
            var core = transform.GetChild(transform.childCount - 1);
            if (core.gameObject.activeSelf != on) core.gameObject.SetActive(on);
        }
    }
}
