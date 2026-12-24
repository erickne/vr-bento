using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Alavanca: perto, apertar usar puxa a alavanca (vermelho vira verde) e publica o sinal (signal=).</summary>
    public sealed class Lever : UseObject
    {
        private const float PullSeconds = 0.35f;     // s da alavanca descendo
        private const float UpDeg = -40f;            // ângulo antes de puxar
        private const float DownDeg = 40f;           // ângulo depois

        private Transform _arm;
        private GameObject _red, _green;
        private float _pull = -1f;

        /// <summary>Verdadeiro depois de puxada.</summary>
        public bool Pulled { get; private set; }

        protected override bool CanUse => !Pulled;
        protected override float HintHeight => 2.1f;

        protected override void Build(Params args)
        {
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.6f), ElementArt.StoneDark);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.6f, 0.06f, 0.3f), ElementArt.Iron);
            _arm = new GameObject("Arm").transform;
            _arm.SetParent(transform, false);
            _arm.localPosition = new Vector3(0f, 0.55f, 0f);
            _arm.localRotation = Quaternion.Euler(UpDeg, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, _arm, new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 0.5f, 0.1f), ElementArt.Wood);
            _red = Art.Part(PrimitiveType.Sphere, _arm, new Vector3(0f, 1.02f, 0f), Vector3.one * 0.3f, ElementArt.Stop);
            _green = Art.Part(PrimitiveType.Sphere, _arm, new Vector3(0f, 1.02f, 0f), Vector3.one * 0.3f, ElementArt.Go);
            _green.SetActive(false);
        }

        protected override void OnUse()
        {
            Pulled = true;
            _pull = 0f;
            _red.SetActive(false);
            _green.SetActive(true);
            Game.Audio.Play(Cue.Clank, transform.position);
            ElementArt.Signal(Game, SignalName);
        }

        protected override void Update()
        {
            base.Update();
            if (_pull < 0f) return;
            _pull += Time.deltaTime / PullSeconds;
            _arm.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(UpDeg, DownDeg, BiomeArt.Overshoot(_pull)), 0f, 0f);
            if (_pull >= 1f) _pull = -1f;
        }
    }
}
