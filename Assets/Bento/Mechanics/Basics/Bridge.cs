using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Ponte que aparece, tábua por tábua, quando recebe o sinal.</summary>
    public sealed class Bridge : MechanicBehaviour
    {
        private const float PlankStep = 0.5f;        // m entre o começo de uma tábua e da seguinte
        private const float PlankGap = 0.04f;        // m de vão entre tábuas
        private const float PlankThickness = 0.15f;  // m
        private const float DeckThickness = 0.3f;    // m, espessura do colisor
        private const float BuildSeconds = 0.8f;     // s para aparecerem todas

        private GameObject[] _planks;
        private BoxCollider _collider;
        private System.IDisposable _sub;
        private float _buildClock = -1f;             // < 0: ainda não começou

        /// <summary>Verdadeiro depois do sinal: a ponte já pode ser pisada.</summary>
        public bool Open { get; private set; }

        protected override void OnInit(Params args)
        {
            var signal = args.GetString("signal", "");
            var length = Mathf.Max(PlankStep, args.GetFloat("length", 4f));
            var width = args.GetFloat("width", 2f);
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);

            var count = Mathf.CeilToInt(length / PlankStep);
            var plankLength = length / count;
            _planks = new GameObject[count];
            var brown = new Color(0.55f, 0.35f, 0.18f);
            for (var i = 0; i < count; i++)
            {
                var z = plankLength * (i + 0.5f);
                var plank = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, -PlankThickness * 0.5f, z),
                    new Vector3(width, PlankThickness, Mathf.Max(0.05f, plankLength - PlankGap)), brown);
                plank.SetActive(false);
                _planks[i] = plank;
            }

            // Topo do colisor em y = 0 da peça.
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.center = new Vector3(0f, -DeckThickness * 0.5f, length * 0.5f);
            _collider.size = new Vector3(width, DeckThickness, length);
            _collider.enabled = false;

            _sub = Game.Events.Subscribe<Signal>(e =>
            {
                if (Open || !string.Equals(e.Name, signal, System.StringComparison.OrdinalIgnoreCase)) return;
                Open = true;
                _buildClock = 0f;
                _collider.enabled = true;
                Game.Audio.Play(Cue.PowerUp, transform.position);
            });
        }

        private void Update()
        {
            if (_buildClock < 0f) return;
            _buildClock += Time.deltaTime;
            var shown = Mathf.Min(_planks.Length, Mathf.CeilToInt(_buildClock / BuildSeconds * _planks.Length));
            for (var i = 0; i < shown; i++) if (!_planks[i].activeSelf) _planks[i].SetActive(true);
            if (shown >= _planks.Length) _buildClock = -1f; // terminou: nada mais a fazer
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
