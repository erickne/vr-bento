using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Folha de vitória-régia: afunda devagar com a criança em cima e sobe de volta. Serve de ponte.</summary>
    public sealed class LilyPad : MechanicBehaviour
    {
        private const float Depth = 0.5f;            // m que afunda por inteiro
        private const float RiseSeconds = 2.5f;      // s para subir de volta
        private const float PadThickness = 0.15f;    // m, espessura da folha
        private const float OnTopAbove = 0.8f;       // m acima do topo (folha já afundada) em que os pés ainda contam
        private const float OnTopBelow = 0.2f;       // m abaixo do topo em que ainda contam
        private const float SolidAgain = 0.7f;       // fração de afundamento abaixo da qual a folha volta a ser chão

        private float _radius = 1.2f;
        private float _sink = 3f;                    // s até afundar com a criança em cima
        private float _sunk;                         // 0 em cima, 1 no fundo
        private float _baseY;
        private BoxCollider _box;
        private Transform _flower;
        private ParticleSystem _ripples;
        private bool _wasOn;
        private const int Veins = 8;                 // nervuras desenhadas na folha
        private const int Petals = 8;                // pétalas da flor

        /// <summary>Quanto já afundou: 0 em cima, 1 no fundo.</summary>
        public float Sunk => _sunk;
        /// <summary>Verdadeiro enquanto está no fundo, sem chão.</summary>
        public bool Submerged { get; private set; }

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.6f, args.GetFloat("r", 1.2f));
            _sink = Mathf.Max(0.3f, args.GetFloat("sink", 3f));
            _baseY = transform.position.y;
            var green = new Color(0.25f, 0.65f, 0.3f);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, -PadThickness * 0.5f, 0f), new Vector3(_radius * 2f, PadThickness * 0.5f, _radius * 2f), green);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.01f, 0f), new Vector3(_radius * 1.6f, 0.01f, _radius * 1.6f), new Color(0.45f, 0.82f, 0.4f));
            // Borda levantada (vitória-régia de verdade), nervuras e uma flor grande: lê de longe como "pise aqui".
            BiomeArt.Lathe("LilyRim", BiomeArt.RimProfile, transform, new Vector3(0f, -0.02f, 0f), new Vector3(_radius * 2f, 0.6f, _radius * 2f), new Color(0.2f, 0.52f, 0.26f));
            for (var i = 0; i < Veins; i++)
            {
                var vein = Art.Part(PrimitiveType.Cube, transform, Quaternion.Euler(0f, i * 360f / Veins, 0f) * new Vector3(0f, 0.065f, _radius * 0.3f),
                    new Vector3(0.05f, 0.01f, _radius * 0.55f), new Color(0.32f, 0.66f, 0.32f));
                vein.transform.localRotation = Quaternion.Euler(0f, i * 360f / Veins, 0f);
            }
            _flower = new GameObject("Flower").transform;
            _flower.SetParent(transform, false);
            _flower.localPosition = new Vector3(_radius * 0.15f, 0.06f, _radius * 0.1f);
            for (var i = 0; i < Petals; i++)
            {
                var petal = Art.Part(PrimitiveType.Sphere, _flower, Quaternion.Euler(0f, i * 360f / Petals, 0f) * new Vector3(0f, 0.12f, 0.15f),
                    new Vector3(0.16f, 0.1f, 0.32f), i % 2 == 0 ? new Color(1f, 0.62f, 0.8f) : new Color(1f, 0.8f, 0.9f));
                petal.transform.localRotation = Quaternion.Euler(-30f, i * 360f / Petals, 0f);
            }
            Art.Part(PrimitiveType.Sphere, _flower, new Vector3(0f, 0.16f, 0f), Vector3.one * 0.14f, new Color(1f, 0.88f, 0.35f));
            _ripples = BiomeArt.Particles(transform, new Vector3(0f, 0.02f, 0f), new Color(0.85f, 0.95f, 1f, 0.7f), 0.18f, 0.9f, 0f, new Vector3(0.6f, 0.05f, 0.6f), _radius, 0f, 20);
            var side = _radius * 1.5f;
            _box = gameObject.AddComponent<BoxCollider>();
            _box.center = new Vector3(0f, -PadThickness * 0.5f, 0f);
            _box.size = new Vector3(side, PadThickness, side);
            gameObject.AddComponent<Rigidbody>().isKinematic = true; // collider que se mexe
        }

        private void Update()
        {
            var on = PlayerOnTop();
            var dt = Time.deltaTime;
            // Pisou: espirra água e borbulha enquanto afunda; a flor balança devagar sempre.
            if (on && !_wasOn) { Game.Audio.Play(Cue.Splash, transform.position, 0.35f); BiomeArt.Puff(_ripples, 8); }
            BiomeArt.Rate(_ripples, on ? 6f : 0f);
            _wasOn = on;
            _flower.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 5f, Time.time * 8f, Mathf.Cos(Time.time * 1.1f) * 5f);
            _sunk = Mathf.Clamp01(_sunk + (on ? dt / _sink : -dt / RiseSeconds));
            Submerged = _sunk >= 1f || (Submerged && _sunk > SolidAgain);
            _box.enabled = !Submerged;
            transform.position = new Vector3(transform.position.x, _baseY - Depth * _sunk, transform.position.z);
        }

        private bool PlayerOnTop()
        {
            if (Player == null || !Player.Grounded || Submerged) return false;
            var local = transform.InverseTransformPoint(Player.Body.position);
            return new Vector2(local.x, local.z).magnitude <= _radius && local.y <= OnTopAbove && local.y >= -OnTopBelow;
        }
    }
}
