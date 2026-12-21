using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Inventário na base do campo de visão: um espaço por peça, que acende ao coletar.
    /// Sem texto, para uma criança que ainda não lê.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        private const float Distance = 1.2f;
        private const float Spacing = 0.09f;
        private static readonly Color Empty = new Color(0.25f, 0.25f, 0.3f);

        private readonly System.Collections.Generic.Dictionary<Color, Material> _materials =
            new System.Collections.Generic.Dictionary<Color, Material>();
        private GameObject[] _slots = new GameObject[0];
        private GameObject _radar, _inventory, _captionBack;
        private TextMesh _caption;
        private GameObject _meterBack, _meterFill;
        private float _captionUntil;
        private bool _visible = true, _radarOn = true, _fit;
        private const int CaptionColumns = 34;
        private const float Probe = 0.01f;
        private const float CaptionBottom = 0.07f;

        private const float RadarRange = 14f;
        private const float RadarRadius = 0.075f;
        private static readonly Vector3 RadarCenter = new Vector3(0.44f, 0.14f, 0f);
        private static readonly Color RadarBack = new Color(0.08f, 0.12f, 0.2f);
        private static readonly Color RadarDot = new Color(1f, 0.9f, 0.2f);
        private const int MaxDots = 8;

        private Phase _phase;
        private Transform _head;
        private readonly GameObject[] _dots = new GameObject[MaxDots];

        public static Hud Create(Transform head)
        {
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.transform.SetParent(head, false);
            hud.transform.localPosition = new Vector3(0f, -0.33f, Distance);
            hud._head = head;
            hud._radar = new GameObject("Radar");
            hud._radar.transform.SetParent(hud.transform, false);
            hud._inventory = new GameObject("Inventory");
            hud._inventory.transform.SetParent(hud.transform, false);
            hud.BuildRadar();
            hud.BuildCaption();
            hud.BuildMeter();
            Narrator.Said += hud.OnSaid;
            return hud;
        }

        private void OnDestroy() => Narrator.Said -= OnSaid;

        /// <summary>Esconde ou mostra o inventário e o radar (as legendas ficam sempre).</summary>
        public void Show(bool visible)
        {
            _visible = visible;
            Apply();
        }

        private const float MeterWidth = 0.3f;

        private void BuildMeter()
        {
            _meterBack = LowPoly.Part(PrimitiveType.Cube, _inventory.transform, new Vector3(0f, -0.065f, 0f), new Vector3(MeterWidth, 0.018f, 0.002f), Empty);
            Paint(_meterBack, Empty, 4001);
            _meterFill = LowPoly.Part(PrimitiveType.Cube, _inventory.transform, Vector3.zero, new Vector3(0.001f, 0.012f, 0.002f), Color.white);
            _meterBack.SetActive(false);
            _meterFill.SetActive(false);
        }

        /// <summary>Medidor de frio ou calor, logo abaixo das peças; some quando está vazio.</summary>
        public void SetMeter(float fraction, Color color)
        {
            var show = fraction > 0.02f;
            _meterBack.SetActive(show);
            _meterFill.SetActive(show);
            if (!show) return;
            var width = MeterWidth * Mathf.Clamp01(fraction);
            _meterFill.transform.localScale = new Vector3(width, 0.012f, 0.002f);
            _meterFill.transform.localPosition = new Vector3(-MeterWidth * 0.5f + width * 0.5f, -0.065f, -0.002f);
            Paint(_meterFill, color, 4002);
        }

        /// <summary>Em nevasca o radar some.</summary>
        public void ShowRadar(bool on)
        {
            _radarOn = on;
            Apply();
        }

        private void Apply()
        {
            _radar.SetActive(_visible && _radarOn);
            _inventory.SetActive(_visible);
        }

        /// <summary>Legenda na parte de baixo da visão, com um fundo escuro para ler sobre qualquer cenário.</summary>
        public void Caption(string text, float seconds)
        {
            _caption.text = text;
            _captionUntil = Time.time + seconds;
            _fit = true;
            // Minúsculo por um quadro, enquanto a malha do texto é gerada para podermos medi-la.
            _caption.transform.localScale = Vector3.one * Probe;
            _caption.gameObject.SetActive(true);
            _captionBack.SetActive(false);
        }

        private void OnSaid(string title, string text, float seconds)
        {
            if (text.Length == 0) return;
            Caption((title.Length > 0 ? title + "\n" : "") + Wrap(text, CaptionColumns), seconds + 2f);
        }

        private static string Wrap(string text, int columns)
        {
            var lines = new System.Text.StringBuilder();
            var width = 0;
            foreach (var word in text.Split(' '))
            {
                if (width > 0 && width + word.Length + 1 > columns) { lines.Append('\n'); width = 0; }
                else if (width > 0) { lines.Append(' '); width++; }
                lines.Append(word);
                width += word.Length;
            }
            return lines.ToString();
        }

        private void BuildCaption()
        {
            _captionBack = LowPoly.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.2f, 0.003f), new Vector3(0.8f, 0.2f, 0.002f), new Color(0.05f, 0.05f, 0.1f));
            Paint(_captionBack, new Color(0.05f, 0.05f, 0.1f), 4000);
            var go = new GameObject("CaptionText");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            _caption = go.AddComponent<TextMesh>();
            _caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _caption.fontSize = 64;
            _caption.characterSize = 1f;
            _caption.anchor = TextAnchor.MiddleCenter;
            _caption.alignment = TextAlignment.Center;
            _caption.color = Color.white;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.material.renderQueue = 4003;
            renderer.material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            go.SetActive(false);
            _captionBack.SetActive(false);
        }

        // O tamanho do texto só é conhecido depois que a malha é gerada, no quadro seguinte.
        private void FitCaption()
        {
            _fit = false;
            var size = _caption.GetComponent<MeshRenderer>().bounds.size;
            var lines = _caption.text.Split('\n').Length;
            var unit = size / Probe; // tamanho do texto com escala 1
            var scale = 0.034f * lines / Mathf.Max(unit.y, 0.001f);
            scale = Mathf.Min(scale, 0.62f / Mathf.Max(unit.x, 0.001f));
            _caption.transform.localScale = Vector3.one * scale;
            var back = _captionBack.transform;
            back.localScale = new Vector3(0.78f, 0.05f * lines + 0.04f, 0.002f);
            back.localPosition = new Vector3(0f, 0.2f, 0.003f);
            _captionBack.SetActive(true);
        }

        /// <summary>Radar: disco com a criança no centro e a frente para cima; pontos mostram o que falta achar.</summary>
        private void BuildRadar()
        {
            var disc = LowPoly.Part(PrimitiveType.Cylinder, _radar.transform, RadarCenter, new Vector3(RadarRadius * 2f, 0.002f, RadarRadius * 2f), RadarBack);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Paint(disc, RadarBack, 4001);
            var me = LowPoly.Part(PrimitiveType.Sphere, _radar.transform, RadarCenter, Vector3.one * 0.014f, Color.white);
            Paint(me, Color.white, 4002);
            for (var i = 0; i < MaxDots; i++)
            {
                _dots[i] = LowPoly.Part(PrimitiveType.Sphere, _radar.transform, RadarCenter, Vector3.one * 0.016f, RadarDot);
                Paint(_dots[i], RadarDot, 4002);
                _dots[i].SetActive(false);
            }
        }

        private void Update()
        {
            if (_fit) FitCaption();
            if (_caption.gameObject.activeSelf && Time.time > _captionUntil)
            {
                _caption.gameObject.SetActive(false);
                _captionBack.SetActive(false);
            }
            if (_phase == null) return;
            var yaw = Quaternion.Euler(0f, -_head.eulerAngles.y, 0f);
            var targets = _phase.Targets;
            for (var i = 0; i < MaxDots; i++)
            {
                _dots[i].SetActive(i < targets.Count);
                if (i >= targets.Count) continue;
                var offset = yaw * (targets[i].position - _head.position);
                var flat = Vector2.ClampMagnitude(new Vector2(offset.x, offset.z) / RadarRange, 1f) * RadarRadius;
                _dots[i].transform.localPosition = RadarCenter + new Vector3(flat.x, flat.y, -0.003f);
            }
        }

        public void Bind(Phase phase, Color piece)
        {
            _phase = phase;
            var progress = phase.Progress;
            foreach (var slot in _slots) Destroy(slot);
            _slots = new GameObject[progress.Total];
            for (var i = 0; i < _slots.Length; i++)
            {
                var x = (i - (_slots.Length - 1) * 0.5f) * Spacing;
                _slots[i] = LowPoly.Part(PrimitiveType.Sphere, _inventory.transform, new Vector3(x, 0f, 0f), Vector3.one * 0.045f, Empty);
                Paint(_slots[i], Empty, 4001);
            }
            var filled = 0;
            progress.TargetFound += _ =>
            {
                var slot = _slots[filled++];
                slot.transform.localScale = Vector3.one * 0.065f;
                Paint(slot, piece, 4001);
            };
        }

        // Cópia do material do cenário, desenhada por cima de tudo (inclusive da vinheta).
        private void Paint(GameObject part, Color color, int queue)
        {
            var key = new Color(color.r, color.g, color.b, queue);
            if (!_materials.TryGetValue(key, out var material))
            {
                material = new Material(LowPoly.Paint(color)) { renderQueue = queue };
                material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _materials[key] = material;
            }
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
