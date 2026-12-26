using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bondinho ("cablecar"): uma cabine aberta presa a um cabo vai da estação de partida (z=0) até a de chegada
    /// (dz metros à frente e dy acima), em seconds segundos, espera wait e volta. Paredes baixas nos lados, entrada
    /// pela frente e por trás. Embaixo pode ser abismo: a cabine não deixa cair enquanto se está nela.
    /// </summary>
    public sealed class CableCar : Challenge
    {
        private const float CabinWidth = 2f;          // m
        private const float CabinDepth = 2.2f;        // m
        private const float WallHeight = 0.7f;        // m
        private const float HangMeters = 2.6f;        // m do cabo até o chão da cabine
        private const float StationSize = 2.4f;       // m

        private static readonly Color Cabin = new Color(0.95f, 0.4f, 0.35f);
        private static readonly Color Roof = new Color(1f, 0.85f, 0.4f);

        private float _dz = 14f, _dy = 3f, _seconds = 6f, _wait = 3f, _clock;
        private Pad _floor;
        private Transform _cabin;
        private bool _wasMoving;

        /// <summary>Quanto do caminho a cabine andou (0 partida, 1 chegada).</summary>
        public float Progress { get; private set; }

        protected override void Build(Params args)
        {
            _dz = Mathf.Clamp(args.GetFloat("dz", 14f), 5f, 40f);
            _dy = Mathf.Clamp(args.GetFloat("dy", 3f), -10f, 10f);
            _seconds = Mathf.Clamp(args.GetFloat("seconds", 6f), 2f, 20f);
            _wait = Mathf.Max(2f, args.GetFloat("wait", 3f));
            _clock = args.GetFloat("offset", 0f);
            var a = Start; var b = End;
            // Estações: plataformas de pedra com telhadinho; a cabine encosta na beira delas.
            for (var e = 0; e < 2; e++)
            {
                var at = (e == 0 ? a : b) + new Vector3(0f, 0f, e == 0 ? -(CabinDepth + StationSize) * 0.5f : (CabinDepth + StationSize) * 0.5f);
                AddPad(transform, at, new Vector3(StationSize + 0.6f, 1f, StationSize), false, "Station" + e);   // o piso já sobe 3 cm sozinho
                Art.Part(PrimitiveType.Cube, transform, at + Vector3.down * 0.47f, new Vector3(StationSize + 0.6f, 1f, StationSize), ChallengeArt.Stone);
                for (var s = -1; s <= 1; s += 2)
                    Art.Part(PrimitiveType.Cube, transform, at + new Vector3(s * (StationSize * 0.5f + 0.1f), HangMeters * 0.5f + 0.4f, 0f), new Vector3(0.25f, HangMeters + 0.8f, 0.25f), ChallengeArt.WoodDark);
                Art.Part(PrimitiveType.Cube, transform, at + Vector3.up * (HangMeters + 0.9f), new Vector3(StationSize + 1f, 0.2f, StationSize + 0.4f), Roof);
            }
            ChallengeArt.Line(transform, a + Vector3.up * HangMeters, b + Vector3.up * HangMeters, 0.06f, ChallengeArt.Iron);
            _cabin = new GameObject("Cabin").transform;
            _cabin.SetParent(transform, false);
            _floor = AddPad(_cabin, Vector3.zero, new Vector3(CabinWidth, 0.25f, CabinDepth), true, "Floor");
            Art.Part(PrimitiveType.Cube, _floor.T, new Vector3(0f, -0.125f, 0f), new Vector3(CabinWidth, 0.25f, CabinDepth), Cabin);
            for (var s = -1; s <= 1; s += 2)
            {
                var wall = AddPad(_cabin, new Vector3(s * CabinWidth * 0.5f, WallHeight, 0f), new Vector3(0.12f, WallHeight, CabinDepth), true, "Wall");
                Art.Part(PrimitiveType.Cube, wall.T, new Vector3(0f, -WallHeight * 0.5f, 0f), new Vector3(0.12f, WallHeight, CabinDepth), Cabin);
                Art.Part(PrimitiveType.Cylinder, _cabin, new Vector3(s * CabinWidth * 0.4f, HangMeters * 0.5f + 0.3f, 0f), new Vector3(0.08f, HangMeters * 0.5f - 0.3f, 0.08f), ChallengeArt.Iron);
            }
            Art.Part(PrimitiveType.Cube, _cabin, new Vector3(0f, HangMeters - 0.1f, 0f), new Vector3(CabinWidth + 0.2f, 0.15f, CabinDepth * 0.6f), Roof);
            if (Vida.On) PecaMesh.BallPart(_cabin, new Vector3(0f, HangMeters, 0f), Vector3.one * 0.4f, ChallengeArt.Iron);
            else Art.Part(PrimitiveType.Sphere, _cabin, new Vector3(0f, HangMeters, 0f), Vector3.one * 0.4f, ChallengeArt.Iron);
            Shadow(_cabin, 1.1f);
            Pose(0f);
        }

        private Vector3 Start => Vector3.zero;
        private Vector3 End => new Vector3(0f, _dy, _dz);

        protected override void Tick(float dt)
        {
            _clock += dt;
            var cycle = 2f * (_wait + _seconds);
            var t = Mathf.Repeat(_clock, cycle);
            float p;
            if (t < _wait) p = 0f;
            else if (t < _wait + _seconds) p = BiomeArt.Smooth((t - _wait) / _seconds);
            else if (t < 2f * _wait + _seconds) p = 1f;
            else p = 1f - BiomeArt.Smooth((t - 2f * _wait - _seconds) / _seconds);
            var moving = p > 0.001f && p < 0.999f;
            if (moving && !_wasMoving) Sound(Cue.Gong, _cabin.position, 0.4f);
            if (!moving && _wasMoving) Sound(Cue.Clank, _cabin.position, 0.4f);
            _wasMoving = moving;
            Pose(p);
        }

        private void Pose(float p)
        {
            Progress = p;
            var pos = Vector3.Lerp(Start, End, p);
            // Balança de leve no meio do caminho, como bondinho de verdade.
            var sway = Mathf.Sin(p * Mathf.PI) * Mathf.Sin(_clock * 2.2f) * 3f;
            _cabin.localPosition = pos;
            _cabin.localRotation = Quaternion.Euler(sway, 0f, 0f);
        }
    }
}
