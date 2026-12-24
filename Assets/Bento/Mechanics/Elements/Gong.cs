using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Gongo: perto, apertar usar faz BONG, o disco balança, uma onda sai pelo chão e o sinal é publicado.</summary>
    public sealed class Gong : UseObject
    {
        private const float CooldownSeconds = 1.5f;  // s até poder tocar de novo
        private const float SwingDeg = 25f;          // balanço máximo
        private const float SwingDamp = 2.2f;        // quão rápido o balanço acaba (1/s)
        private const float WaveSeconds = 0.9f;      // s da onda no chão
        private const float WaveMeters = 7f;         // m de raio da onda no fim

        private static readonly Color Brass = new Color(0.86f, 0.66f, 0.26f);
        private static readonly Color BrassDark = new Color(0.66f, 0.48f, 0.18f);

        private Transform _disc;
        private Transform _wave;
        private float _since = 99f;

        /// <summary>Quantas vezes já tocou.</summary>
        public int Rings { get; private set; }

        protected override bool CanUse => _since >= CooldownSeconds;
        protected override float HintHeight => 3.2f;

        protected override void Build(Params args)
        {
            foreach (var side in new[] { -1f, 1f })
                Art.Part(PrimitiveType.Cube, transform, new Vector3(side * 1f, 1.3f, 0f), new Vector3(0.22f, 2.6f, 0.22f), ElementArt.WoodDark);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 2.6f, 0f), new Vector3(2.5f, 0.24f, 0.3f), ElementArt.Wood);
            _disc = new GameObject("Disc").transform;
            _disc.SetParent(transform, false);
            _disc.localPosition = new Vector3(0f, 2.45f, 0f);
            Art.Part(PrimitiveType.Cylinder, _disc, new Vector3(0f, -0.15f, 0f), new Vector3(0.04f, 0.15f, 0.04f), ElementArt.Iron);
            var plate = Art.Part(PrimitiveType.Cylinder, _disc, new Vector3(0f, -1.05f, 0f), new Vector3(1.5f, 0.06f, 1.5f), Brass);
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Sphere, _disc, new Vector3(0f, -1.05f, -0.05f), new Vector3(0.5f, 0.5f, 0.18f), BrassDark);
            _wave = BiomeArt.Lathe("Ring", BiomeArt.RingProfile, transform, new Vector3(0f, 0.08f, 0f), Vector3.one, new Color(1f, 0.9f, 0.55f)).transform;
            BiomeArt.Glowing(_wave.gameObject);
            _wave.gameObject.SetActive(false);
        }

        protected override void OnUse()
        {
            _since = 0f;
            Rings++;
            Game.Audio.Play(Cue.Gong, transform.position);
            ElementArt.Signal(Game, string.IsNullOrEmpty(SignalName) ? "gong" : SignalName);
        }

        protected override void Update()
        {
            base.Update();
            _since += Time.deltaTime;
            var swing = SwingDeg * Mathf.Exp(-SwingDamp * _since) * Mathf.Sin(_since * 9f);
            _disc.localRotation = Quaternion.Euler(swing, 0f, Mathf.Sin(_since * 23f) * swing * 0.1f);
            var w = _since / WaveSeconds;
            _wave.gameObject.SetActive(w < 1f);
            if (w < 1f)
            {
                var r = WaveMeters * 2f * BiomeArt.EaseOut(w);
                _wave.localScale = new Vector3(r, 1.5f, r);
            }
        }
    }
}
