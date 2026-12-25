using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bandeirinha num mastro que mostra o vento: caída sem vento, esticada e tremulando com vento forte.</summary>
    public sealed class WindFlag : MonoBehaviour
    {
        private const int Segments = 4;              // pedaços do pano (tremula em onda)
        private const float FlapHz = 6f;             // batidas por segundo com vento forte
        private const float Follow = 3f;             // quão rápido segue a força (1/s)

        private Transform[] _cloth;
        private float _shown;

        /// <summary>Força do vento de 0 (parado) a 1 (forte). A bandeira aponta para +z local.</summary>
        public float Strength;

        /// <summary>Cria mastro e bandeira em parent; a bandeira aponta para +z local do parent.</summary>
        public static WindFlag Create(Transform parent, Vector3 at, float pole, Color cloth)
        {
            var root = new GameObject("WindFlag").transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            if (Vida.On)
            {
                // Mastro de torno e bola leve no topo.
                PecaMesh.Stick(root, Vector3.zero, 0.04f, pole, new Color(0.45f, 0.36f, 0.28f));
                PecaMesh.BallPart(root, new Vector3(0f, pole, 0f), Vector3.one * 0.14f, new Color(0.95f, 0.8f, 0.3f), 8, 4);
            }
            else
            {
                Art.Part(PrimitiveType.Cylinder, root, new Vector3(0f, pole * 0.5f, 0f), new Vector3(0.08f, pole * 0.5f, 0.08f), new Color(0.45f, 0.36f, 0.28f));
                Art.Part(PrimitiveType.Sphere, root, new Vector3(0f, pole, 0f), Vector3.one * 0.14f, new Color(0.95f, 0.8f, 0.3f));
            }
            var flag = root.gameObject.AddComponent<WindFlag>();
            flag._cloth = new Transform[Segments];
            Transform hinge = root;
            var y = pole - 0.25f;
            for (var i = 0; i < Segments; i++)
            {
                var pivot = new GameObject("Cloth" + i).transform;
                pivot.SetParent(hinge, false);
                pivot.localPosition = i == 0 ? new Vector3(0f, y, 0f) : new Vector3(0f, 0f, 0.22f);
                Art.Part(PrimitiveType.Cube, pivot, new Vector3(0f, 0f, 0.11f), new Vector3(0.03f, 0.42f - i * 0.05f, 0.22f), i % 2 == 0 ? cloth : Color.Lerp(cloth, Color.white, 0.35f));
                flag._cloth[i] = pivot;
                hinge = pivot;
            }
            return flag;
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, Mathf.Clamp01(Strength), Follow * Time.deltaTime);
            // Sem vento o pano pende para baixo; com vento sobe até a horizontal e ondula.
            var hang = Mathf.Lerp(80f, 4f, _shown);
            for (var i = 0; i < _cloth.Length; i++)
            {
                var wave = Mathf.Sin(Time.time * FlapHz * (0.4f + _shown) - i * 1.1f) * Mathf.Lerp(6f, 22f, _shown);
                var down = i == 0 ? hang : hang * 0.08f;
                _cloth[i].localRotation = Quaternion.Euler(down, wave, 0f);
            }
        }
    }
}
