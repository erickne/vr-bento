using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Lanterna: acende um clarão grande em volta da criança por uns segundos (ilumina caverna e noite) e, na hora
    /// em que acende, os vilões que estão por perto levam um susto e recuam.
    /// </summary>
    public sealed class LanternTool : ToyTool
    {
        public const string Name = "lantern";
        public const float LightS = 8f;              // quanto tempo fica acesa
        public const float LightRadiusM = 11f;       // alcance da luz
        public const float ScareRadiusM = 7f;        // quem está mais perto que isto se assusta
        public const float RechargeS = 10f;          // conta desde o toque (2 s apagada)
        private static readonly Vector3 CarryOffset = new Vector3(0.38f, 1.05f, 0.25f);   // ao lado do ombro
        private static readonly Color Brass = new Color(0.95f, 0.7f, 0.2f);
        private static readonly Color Glass = new Color(1f, 0.97f, 0.7f);
        private static readonly Color Flash = new Color(1f, 0.95f, 0.6f);
        private readonly List<Component> _buffer = new List<Component>();

        private Transform _lamp;
        private GlowSource _glow;
        private float _lit;

        public override string Item => Name;
        protected override string Icon => "lantern";
        protected override float CooldownS => RechargeS;

        /// <summary>Segundos de luz que ainda faltam.</summary>
        public float LitLeft => _lit;
        /// <summary>A luz da lanterna (nula antes do primeiro uso).</summary>
        public GlowSource Glow => _glow;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            _lit = LightS;
            Game.Audio.Play(Cue.Chime, player.Center);
            Ring.Play(Game.LevelRoot, player.Center, Flash, ScareRadiusM, 0.5f);
            Sparkle.Play(Game.LevelRoot, player.Center + Vector3.up * 0.5f, 10);
            // O clarão: raios amarelos saindo da criança, para ler como "acendeu" até de dia.
            Burst.Play(Game.LevelRoot, player.Center, Flash, 26, ScareRadiusM * 1.2f, 0.7f, 0.32f, 0f);
            Ring.Play(Game.LevelRoot, player.Center, Flash, LightRadiusM, 0.8f);
            // O susto: quem está perto é empurrado para longe da luz (o mesmo empurrão do soprador, que todo vilão já entende).
            foreach (var t in ToyTargets.All(Game, _buffer))
            {
                var away = ToyTargets.CenterOf(t) - player.Center;
                if (away.magnitude > ScareRadiusM) continue;
                ToyTargets.Apply(Game, t, BlowerTool.Name, player.Center, away);
            }
        }

        /// <summary>Desligada na barra (difícil): a luz apaga na hora.</summary>
        protected override void OnSwitchedOff() => _lit = 0f;

        protected override void Update()
        {
            base.Update();
            var player = Game?.Player;
            if (player == null || player.Body == null) return;
            _lit = Mathf.Max(0f, _lit - Time.deltaTime);
            var on = _lit > 0f;
            if (!on && _lamp == null) return;
            EnsureLamp();
            _lamp.gameObject.SetActive(on);
            if (!on) return;
            // Segue a criança por fora do corpo dela: a luz precisa morar dentro do nível para entrar no campo de luzes.
            var bob = Mathf.Sin(Time.time * 3f) * 0.04f;
            _lamp.position = player.Body.TransformPoint(CarryOffset + Vector3.up * bob);
            _lamp.rotation = player.Body.rotation;
            // Nos últimos instantes a luz encolhe, para a criança ver que vai apagar.
            _glow.Radius = LightRadiusM * Mathf.Clamp01(_lit / 1.5f);
        }

        private void OnDestroy()
        {
            if (_lamp != null) Destroy(_lamp.gameObject);
        }

        /// <summary>O corpo da lanterna (tampa, vidro, base e alça). Também é o modelo da peça achada na fase.</summary>
        internal static void BuildLamp(Transform lamp)
        {
            Art.Soft(RoundMesh.Dome(0.09f, 0.06f), lamp, new Vector3(0f, 0.11f, 0f), Brass);
            Art.Soft(RoundMesh.Capsule(0.075f, 0.2f), lamp, new Vector3(0f, -0.08f, 0f), Glass);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.17f, 0.04f, 0.17f), 0.015f), lamp, new Vector3(0f, -0.09f, 0f), Brass);
            var handle = Art.Soft(RoundMesh.Torus(0.06f, 0.012f, 10, 6), lamp, new Vector3(0f, 0.2f, 0f), Brass);
            handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void EnsureLamp()
        {
            var home = Game.LevelRoot != null ? Game.LevelRoot : transform;
            if (_lamp != null && _lamp.parent == home) return;
            if (_lamp != null) Destroy(_lamp.gameObject);
            _lamp = new GameObject("LanternLight").transform;
            _lamp.SetParent(home, false);
            BuildLamp(_lamp);
            _glow = GlowSource.Add(_lamp, Vector3.zero, LightRadiusM, GlowSource.LampTint, 0.25f);
        }
    }
}
