using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Manivela: segurando usar perto, a roda gira e as luzinhas acendem uma a uma; cheia, publica o sinal
    /// (uma ponte ou plataforma com o mesmo signal= sobe). Soltando antes, volta devagar.
    /// </summary>
    public sealed class Crank : UseObject
    {
        private const int Lights = 5;                // luzinhas de progresso
        private const float DrainPerSecond = 0.25f;  // quanto o progresso volta por segundo, solto
        private const float TurnDegPerS = 300f;      // giro da roda segurando
        private const float ClickEvery = 0.2f;       // fração entre dois cliques de som

        private Transform _wheel;
        private GameObject[] _on;
        private float _seconds = 2f;
        private float _lastClick;

        /// <summary>Quanto já girou, de 0 a 1.</summary>
        public float Progress { get; private set; }
        /// <summary>Verdadeiro depois de completa.</summary>
        public bool Done { get; private set; }

        protected override bool CanUse => !Done;
        protected override float HintHeight => 2.2f;

        protected override void Build(Params args)
        {
            _seconds = Mathf.Max(0.5f, args.GetFloat("seconds", 2f));
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.35f, 1.2f, 0.35f), ElementArt.WoodDark);
            _wheel = new GameObject("Wheel").transform;
            _wheel.SetParent(transform, false);
            _wheel.localPosition = new Vector3(0f, 1.15f, 0.25f);
            var rim = Art.Part(PrimitiveType.Cylinder, _wheel, Vector3.zero, new Vector3(1f, 0.06f, 1f), ElementArt.Wood);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
            {
                var spoke = Art.Part(PrimitiveType.Cube, _wheel, Vector3.forward * 0.04f, new Vector3(0.95f, 0.08f, 0.05f), ElementArt.WoodDark);
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            }
            Art.Part(PrimitiveType.Cylinder, _wheel, new Vector3(0.4f, 0f, 0.15f), new Vector3(0.1f, 0.15f, 0.1f), ElementArt.Stop).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Luzinhas num arco em cima: apagadas cinza, acesas amarelas.
            _on = new GameObject[Lights];
            for (var i = 0; i < Lights; i++)
            {
                var a = Mathf.Lerp(-60f, 60f, i / (float)(Lights - 1)) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.75f, 1.15f + Mathf.Cos(a) * 0.75f, 0.05f);
                Art.Part(PrimitiveType.Sphere, transform, at, Vector3.one * 0.16f, ElementArt.StoneDark);
                _on[i] = BiomeArt.Glowing(Art.Part(PrimitiveType.Sphere, transform, at, Vector3.one * 0.19f, ElementArt.Hint));
                _on[i].SetActive(false);
            }
        }

        protected override void OnUse() { }

        protected override void Update()
        {
            base.Update();
            if (Done) return;
            if (Holding)
            {
                Progress = Mathf.Min(1f, Progress + Time.deltaTime / _seconds);
                _wheel.localRotation = Quaternion.Euler(0f, 0f, -Time.time * TurnDegPerS);
                if (Progress - _lastClick >= ClickEvery) { _lastClick = Progress; Game.Audio.Play(Cue.Clank, transform.position, 0.35f); }
            }
            else
            {
                Progress = Mathf.Max(0f, Progress - DrainPerSecond * Time.deltaTime);
                _lastClick = Mathf.Min(_lastClick, Progress);
            }
            for (var i = 0; i < Lights; i++) _on[i].SetActive(Progress >= (i + 1f) / Lights - 0.001f);
            if (Progress < 1f) return;
            Done = true;
            Game.Audio.Play(Cue.MissionStep, transform.position);
            ElementArt.Signal(Game, SignalName);
        }
    }
}
