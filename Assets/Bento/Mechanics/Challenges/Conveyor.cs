using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Esteira ("conveyor") ao longo de +z: leva quem pisa para a frente a speed m/s (negativo = contra, para
    /// andar "subindo a correnteza"). Setas listradas correm no sentido da esteira; rolos nas pontas giram.
    /// </summary>
    public sealed class Conveyor : Challenge
    {
        private const float ArrowEvery = 1f;          // m entre setas
        private const float RollerRadius = 0.22f;     // m
        private const float HearM = 9f;               // m: perto assim a esteira faz barulho
        private const float RattleEveryS = 0.55f;     // s entre dois "tec-tec" (o som dura 0,45 s)
        private const float RattleVolume = 0.3f;

        private static readonly Color Belt = new Color(0.25f, 0.27f, 0.32f);
        private static readonly Color Frame = new Color(1f, 0.75f, 0.2f);

        private float _length = 8f, _speed = 2f, _scroll, _rattle;
        private Pad _pad;
        private Transform[] _arrows, _rollers;

        /// <summary>Velocidade da esteira (m/s ao longo de +z).</summary>
        public float Speed => _speed;

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 2f, 24f);
            var width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1f, 4f);
            _speed = Mathf.Clamp(args.GetFloat("speed", 2f), -3f, 4f);
            _pad = AddPad(transform, new Vector3(0f, 0.25f, _length * 0.5f), new Vector3(width, 0.5f, _length), false, "Belt");
            _pad.Belt = new Vector3(0f, 0f, _speed);
            Art.Part(PrimitiveType.Cube, _pad.T, new Vector3(0f, -0.25f, 0f), new Vector3(width, 0.5f, _length), Belt);
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, _pad.T, new Vector3(s * (width * 0.5f + 0.06f), -0.2f, 0f), new Vector3(0.14f, 0.5f, _length), Frame)
                    .AddComponent<BoxCollider>();   // a beirada desenhada segura (antes o pé afundava nela e caía)
            var n = Mathf.Max(1, Mathf.FloorToInt(_length / ArrowEvery));
            _arrows = new Transform[n];
            for (var i = 0; i < n; i++)
            {
                var arrow = Art.Cone(_pad.T, Vector3.zero, new Vector3(width * 0.5f, 0.4f, 0.05f), Color.white);
                arrow.transform.localRotation = Quaternion.Euler(90f, _speed >= 0f ? 0f : 180f, 0f);
                BiomeArt.NoShadow(arrow);
                _arrows[i] = arrow.transform;
            }
            _rollers = new Transform[2];
            for (var e = 0; e < 2; e++)
            {
                var roller = Art.Part(PrimitiveType.Cylinder, _pad.T, new Vector3(0f, -RollerRadius + 0.02f, (e - 0.5f) * (_length - RollerRadius * 2f)), new Vector3(RollerRadius * 2f, width * 0.5f + 0.02f, RollerRadius * 2f), ChallengeArt.Iron);
                // Rolo firme: ele sai da ponta da esteira e o pé afundava nele.
                var grip = roller.AddComponent<MeshCollider>();
                grip.sharedMesh = roller.GetComponent<MeshFilter>().sharedMesh;
                grip.convex = true;
                _rollers[e] = roller.transform;
            }
            Place();
        }

        protected override void Tick(float dt)
        {
            _scroll += _speed * dt;
            Place();
            // Esteira andando faz "tec-tec" quando a criança está perto (o som "conveyor" já existia, faltava chamar).
            _rattle -= dt;
            var middle = transform.TransformPoint(new Vector3(0f, 0.3f, _length * 0.5f));
            if (_rattle > 0f || Mathf.Approximately(_speed, 0f) || !PlayerWithin(middle, HearM + _length * 0.5f)) return;
            _rattle = RattleEveryS;
            Game.Audio.Play(Cue.Conveyor, middle, RattleVolume);
        }

        private void Place()
        {
            for (var i = 0; i < _arrows.Length; i++)
            {
                var z = Mathf.Repeat(i * ArrowEvery + _scroll, _arrows.Length * ArrowEvery) - _length * 0.5f + ArrowEvery * 0.5f;
                _arrows[i].localPosition = new Vector3(0f, 0.012f, Mathf.Clamp(z, -_length * 0.5f + 0.2f, _length * 0.5f - 0.2f));
            }
            var spin = _scroll / RollerRadius * Mathf.Rad2Deg;
            foreach (var r in _rollers) r.localRotation = Quaternion.Euler(spin, 0f, 90f);
        }
    }
}
