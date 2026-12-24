using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bandeira que tremula: faixas em fila que balançam em onda a partir do mastro.</summary>
    public sealed class CastleFlag : MonoBehaviour
    {
        private const int Strips = 5;
        private const float WaveHz = 0.9f;        // ondas por segundo
        private const float WaveDeg = 14f;        // graus de cada faixa no pico

        private readonly Transform[] _strips = new Transform[Strips];

        /// <summary>Monta mastro (pole metros) e pano (w x h) na cor dada. O pano sai para +x.</summary>
        public void Build(float pole, float w, float h, Color color, Color poleColor)
        {
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, pole * 0.5f, 0f), new Vector3(0.1f, pole * 0.5f, 0.1f), poleColor);
            Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, pole + 0.08f, 0f), Vector3.one * 0.2f, new Color(1f, 0.85f, 0.3f));
            var parent = transform;
            var step = w / Strips;
            for (var i = 0; i < Strips; i++)
            {
                var hinge = new GameObject("Strip" + i).transform;
                hinge.SetParent(parent, false);
                hinge.localPosition = i == 0 ? new Vector3(0.05f, pole - h * 0.5f - 0.1f, 0f) : new Vector3(step, 0f, 0f);
                var shade = i % 2 == 0 ? color : Color.Lerp(color, Color.white, 0.25f);
                Art.Part(PrimitiveType.Cube, hinge, new Vector3(step * 0.5f, 0f, 0f), new Vector3(step * 1.02f, h, 0.04f), shade);
                _strips[i] = hinge;
                parent = hinge;
            }
        }

        private void Update()
        {
            var t = Time.time * WaveHz * Mathf.PI * 2f;
            for (var i = 0; i < Strips; i++)
                if (_strips[i] != null) _strips[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t - i * 0.9f) * WaveDeg * (i == 0 ? 0.4f : 1f), 0f);
        }
    }
}
