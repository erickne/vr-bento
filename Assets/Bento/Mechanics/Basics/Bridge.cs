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
        private const float PopStrength = 0.8f;      // força do quique de cada tábua ao aparecer
        private const float StepDip = 1.2f;          // fração da afundadinha de cada tábua ao ser pisada

        private bool _soft;                          // tábuas macias, com quique e afundadinha (vida ligada)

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
            _soft = Vida.On;
            var brown = new Color(0.55f, 0.35f, 0.18f);
            for (var i = 0; i < count; i++)
            {
                var z = plankLength * (i + 0.5f);
                var at = new Vector3(0f, -PlankThickness * 0.5f, z);
                var size = new Vector3(width, PlankThickness, Mathf.Max(0.05f, plankLength - PlankGap));
                GameObject plank;
                if (_soft)
                {
                    plank = PecaMesh.Plank(transform, at, size, i % 2 == 0 ? brown : Color.Lerp(brown, Color.black, 0.1f), i);
                    Pisada.Watch(plank.transform, Game, new Vector3(0f, 0f, z), new Vector2(width * 0.5f, plankLength * 0.5f), StepDip);
                }
                else plank = Art.Part(PrimitiveType.Cube, transform, at, size, brown);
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
            for (var i = 0; i < shown; i++)
            {
                if (_planks[i].activeSelf) continue;
                _planks[i].SetActive(true);
                if (_soft) Balanco.On(_planks[i].transform).Squash(PopStrength);
            }
            if (shown >= _planks.Length) _buildClock = -1f; // terminou: nada mais a fazer
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
