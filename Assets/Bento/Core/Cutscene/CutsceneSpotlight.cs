using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Na primeira pessoa (e no óculos) a câmera é a cabeça da criança e não sai dela: a cena mostra o que importa
    /// com uma coluna de luz macia em cima do alvo, e o Bipe voa entre a criança e ele, apontando.
    /// </summary>
    public sealed class CutsceneSpotlight
    {
        private const float BeamRadiusM = 1.1f;
        private const float BeamHeightM = 9f;
        private const float LightRangeM = 7f;
        private const float LightIntensity = 2.2f;
        private const float PulseHz = 0.8f;
        private const float FollowSmoothS = 0.25f;
        private static readonly Color BeamColor = new Color(1f, 0.9f, 0.55f, 0.22f);
        private static readonly Color LightColor = new Color(1f, 0.88f, 0.6f);
        private static Material _beam;

        private readonly GameObject _root;
        private readonly Light _light;
        private Vector3 _velocity;

        /// <summary>Monta a luz (escondida) sob parent.</summary>
        public CutsceneSpotlight(Transform parent)
        {
            _root = new GameObject("CutsceneSpotlight");
            _root.transform.SetParent(parent, false);
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.name = "Beam";
            beam.transform.SetParent(_root.transform, false);
            beam.transform.localPosition = new Vector3(0f, BeamHeightM * 0.5f, 0f);
            beam.transform.localScale = new Vector3(BeamRadiusM * 2f, BeamHeightM * 0.5f, BeamRadiusM * 2f);
            var renderer = beam.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = BeamMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var lamp = new GameObject("Light");
            lamp.transform.SetParent(_root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 2f, 0f);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = LightRangeM;
            _light.color = LightColor;
            _light.shadows = LightShadows.None;
            _root.SetActive(false);
        }

        /// <summary>Onde a luz está agora.</summary>
        public Vector3 Position => _root.transform.position;
        /// <summary>A luz está acesa.</summary>
        public bool Visible => _root.activeSelf;

        /// <summary>Leva a luz para at (pé do alvo); snap = na hora.</summary>
        public void Point(Vector3 at, bool snap)
        {
            if (!_root.activeSelf) { _root.SetActive(true); snap = true; }
            var t = _root.transform;
            t.position = snap ? at : Vector3.SmoothDamp(t.position, at, ref _velocity, FollowSmoothS);
            if (snap) _velocity = Vector3.zero;
        }

        /// <summary>Pulsa a luz devagar (chamar a cada quadro com o relógio da cena).</summary>
        public void Pulse(float time) => _light.intensity = LightIntensity * (0.75f + 0.25f * Mathf.Sin(time * Mathf.PI * 2f * PulseHz));

        /// <summary>Apaga e destrói.</summary>
        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root);
        }

        private static Material BeamMaterial()
        {
            if (_beam != null) return _beam;
            _beam = new Material(Ambient.ParticleMaterial()) { name = "CutsceneBeam", color = BeamColor };
            return _beam;
        }
    }
}
