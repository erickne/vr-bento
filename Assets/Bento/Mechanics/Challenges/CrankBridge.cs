using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte levadiça com manivela ("crankbridge"): o tablado começa em pé, na beira (z=0), e deita sobre o vão (+z).
    /// Segurar usar perto da manivela gira a roda e baixa a ponte aos pouquinhos (a catraca não deixa voltar);
    /// o sinal signal= baixa de uma vez. Correntes vão da ponta do tablado ao alto das torres.
    /// </summary>
    public sealed class CrankBridge : Challenge
    {
        private const float UpAngle = 82f;            // graus do tablado em pé
        private const float CrankReach = 1.8f;        // m da manivela
        private const float TowerHeight = 3.6f;       // m
        private const float ClankEvery = 0.15f;       // fração de descida entre dois estalos da catraca
        private const float SignalSeconds = 1.5f;     // s descendo quando vem o sinal

        private float _length = 8f, _width = 2f, _seconds = 2.5f, _lowered, _lastClank;
        private Pad _deck;
        private Transform _hinge, _wheel, _hint, _chainL, _chainR;
        private Vector3 _crankAt;
        private bool _bySignal;
        private System.IDisposable _sub;

        /// <summary>Quanto baixou (0 em pé, 1 deitada).</summary>
        public float Lowered => _lowered;
        /// <summary>Deitada de vez (dá para passar).</summary>
        public bool Down => _lowered >= 1f;

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 3f, 14f);
            _width = Mathf.Clamp(args.GetFloat("w", 2f), 1.2f, 3f);
            _seconds = Mathf.Clamp(args.GetFloat("seconds", 2.5f), 0.5f, 8f);
            _hinge = new GameObject("Hinge").transform;
            _hinge.SetParent(transform, false);
            _deck = AddPad(_hinge, new Vector3(0f, 0f, _length * 0.5f), new Vector3(_width, 0.25f, _length), true, "Deck");
            var planks = Mathf.Max(3, Mathf.RoundToInt(_length / 0.7f));
            for (var i = 0; i < planks; i++)
                ChallengeArt.Plank(_deck.T, new Vector3(0f, 0f, (i + 0.5f) * _length / planks - _length * 0.5f), new Vector3(_width, 0.24f, _length / planks - 0.05f), i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight);
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, _deck.T, new Vector3(s * _width * 0.5f, 0.05f, 0f), new Vector3(0.12f, 0.12f, _length), ChallengeArt.Iron);
            for (var s = -1; s <= 1; s += 2)
            {
                var foot = new Vector3(s * (_width * 0.5f + 0.4f), 0f, -0.2f);
                Art.Part(PrimitiveType.Cube, transform, foot + Vector3.up * TowerHeight * 0.5f, new Vector3(0.6f, TowerHeight, 0.6f), ChallengeArt.Stone);
                Art.Cone(transform, foot + Vector3.up * TowerHeight, new Vector3(0.9f, 0.8f, 0.9f), ChallengeArt.Danger);
            }
            _chainL = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.06f, ChallengeArt.Iron).transform;
            _chainR = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.06f, ChallengeArt.Iron).transform;
            // Manivela: roda amarela num poste, do lado esquerdo antes da beira.
            _crankAt = new Vector3(-(_width * 0.5f + 1.3f), 0f, -1f);
            Art.Part(PrimitiveType.Cylinder, transform, _crankAt + Vector3.up * 0.5f, new Vector3(0.25f, 0.5f, 0.25f), ChallengeArt.WoodDark);
            _wheel = new GameObject("Wheel").transform;
            _wheel.SetParent(transform, false);
            _wheel.localPosition = _crankAt + new Vector3(0.2f, 1.05f, 0f);
            var rim = Art.Part(PrimitiveType.Cylinder, _wheel, Vector3.zero, new Vector3(0.9f, 0.05f, 0.9f), ChallengeArt.Warn);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (var k = 0; k < 2; k++)
                Art.Part(PrimitiveType.Cube, _wheel, new Vector3(0.06f, 0f, 0f), new Vector3(0.06f, 0.85f, 0.1f), ChallengeArt.Danger).transform.localRotation = Quaternion.Euler(k * 90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, _wheel, new Vector3(0.15f, 0.35f, 0f), new Vector3(0.1f, 0.12f, 0.1f), ChallengeArt.WoodDark).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            _hint = ElementArt.Sparkle(transform, 2f);
            _hint.localPosition = _crankAt + Vector3.up * 2f;

            var signal = args.GetString("signal", "");
            if (signal != "") _sub = Game.Events.Subscribe<Signal>(e => { if (ElementArt.Is(e, signal)) _bySignal = true; });
            Pose();
        }

        protected override void Tick(float dt)
        {
            var crank = transform.TransformPoint(_crankAt);
            var turning = !Down && (UseHeld(crank, CrankReach) || _bySignal);
            if (turning)
            {
                _lowered = Mathf.Min(1f, _lowered + dt / (_bySignal ? SignalSeconds : _seconds));
                _wheel.localRotation = Quaternion.Euler(_lowered * 720f, 0f, 0f);
                if (_lowered - _lastClank >= ClankEvery || Down) { _lastClank = _lowered; Sound(Cue.Clank, crank, Down ? 0.7f : 0.3f); }
                if (Down) Burst.Play(transform, transform.TransformPoint(new Vector3(0f, 0.1f, _length)), ChallengeArt.Stone, 10, 2f, 0.5f, 0.14f, 6f, true);
            }
            var show = !Down && PlayerWithin(crank, CrankReach + 1f);
            if (_hint.gameObject.activeSelf != show) _hint.gameObject.SetActive(show);
            if (show) _hint.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            Pose();
        }

        private void Pose()
        {
            var eased = BiomeArt.Smooth(_lowered);
            _hinge.localRotation = Quaternion.Euler(-UpAngle * (1f - eased), 0f, 0f);
            for (var s = -1; s <= 1; s += 2)
            {
                var tip = transform.InverseTransformPoint(_hinge.TransformPoint(new Vector3(s * _width * 0.5f, 0f, _length)));
                var top = new Vector3(s * (_width * 0.5f + 0.4f), TowerHeight - 0.3f, -0.2f);
                ChallengeArt.Stretch(s < 0 ? _chainL : _chainR, top, tip, 0.06f);
            }
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
