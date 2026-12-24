using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "medic": robô médico de cruz verde. Não pega ninguém: corre até o vilão machucado mais perto e devolve uma
    /// bolinha de vida dele (som de sininho e brilho verde). Foge da criança. Vence: pegá-lo primeiro — bolha ou pisão.
    /// </summary>
    public sealed class Medic : Baddie
    {
        public const float LookM = 14f;
        public const float HealM = 1.4f;
        public const float HealEveryS = 2.5f;
        public const float FleeM = 3.5f;
        public const float ScanS = 0.5f;

        private Baddie _target;
        private float _heal, _scan;
        private GameObject _glow;

        public int Healed { get; private set; }
        public Baddie Target => _target;

        protected override string Type => "medic";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultSpeedMps => 3f;

        protected override void Setup(Params args)
        {
            _glow = Art.Part(PrimitiveType.Sphere, Visual, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.35f, new Color(0.3f, 1f, 0.45f));
            _glow.SetActive(false);
        }

        protected override void Think(float dt)
        {
            _heal -= dt;
            if ((_scan -= dt) <= 0f) { _scan = ScanS; _target = FindHurt(); }
            if (_glow.activeSelf && _heal < HealEveryS - 0.5f) _glow.SetActive(false);
            if (PlayerDistance < FleeM && !Fair.InSafeZone(Player.Body.position)) { Walk(-ToPlayer, Speed * 1.2f, dt); return; }
            if (_target == null) { GoHome(dt); return; }
            var to = MoveMath.Planar(_target.transform.position - transform.position);
            if (to.magnitude > HealM) { Walk(to, Speed, dt); return; }
            Face(to, dt);
            if (_heal > 0f || !_target.Heal()) return;
            _heal = HealEveryS;
            Healed++;
            _glow.SetActive(true);
            Game.Audio.Play(Cue.HealChime, _target.transform.position);
        }

        private Baddie FindHurt()
        {
            Baddie best = null;
            var bestD = LookM;
            if (Game.LevelRoot == null) return null;
            foreach (var b in Game.LevelRoot.GetComponentsInChildren<Baddie>())
            {
                if (b == this || b is Medic || b.State == BaddieState.Captured || b.HitsLeft >= b.HitsMax) continue;
                var d = Vector3.Distance(b.transform.position, transform.position);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }
    }
}
