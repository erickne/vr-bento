using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "bee": abelha pequena que voa baixinho e vem em zigue-zague largo, zumbindo. Vence: desviar para o lado em que
    /// ela não está, pisão (voa na altura do pulo) ou bolha.
    /// </summary>
    public sealed class ZigzagBee : Flyer
    {
        public const float HoverM = 1.1f;
        public const float ZigM = 1.6f;           // largura do zigue-zague
        public const float ZigHz = 0.8f;
        public const float BuzzEveryS = 1.6f;

        private float _buzz, _t;

        /// <summary>De -1 a 1: de que lado do caminho está agora.</summary>
        public float Side { get; private set; }

        protected override string Type => "bee";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.1f;
        protected override float DefaultSpeedMps => 2.6f;
        protected override float FlyHeightM => HoverM;

        protected override void Think(float dt)
        {
            Flap(14f, 30f);
            var engaged = Sees();
            var target = engaged ? Player.Body.position : Home;
            var to = MoveMath.Planar(target - transform.position);
            if (!engaged && to.magnitude < 0.5f) { FlyTo(Above(Home, HoverM + Mathf.Sin(Time.time * 2f) * 0.15f), Speed, dt); return; }
            _t += dt;
            Side = Mathf.Sin(_t * ZigHz * Mathf.PI * 2f);
            var dir = to.normalized;
            var side = Vector3.Cross(Vector3.up, dir) * (Side * ZigM);
            var goal = transform.position + dir * (Speed * dt * 4f) + side * dt * 4f;
            FlyTo(Above(goal, HoverM), Speed * 1.4f, dt);
            Face(dir, dt);
            if (engaged && (_buzz -= dt) <= 0f) { _buzz = BuzzEveryS; Game.Audio.Play(Cue.VillainBuzz, transform.position, 0.6f); }
            if (Touching()) Catch();
        }
    }
}
