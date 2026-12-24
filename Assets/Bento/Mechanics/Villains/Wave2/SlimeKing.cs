using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_slime": rei geleca. Vai aos pulinhos atrás da criança e dá super saltos; tonto depois de cair (a janela).
    /// A cada fase cresce: na 2 fica bem maior (o tranco do pouso alcança mais longe), na 3 fica enorme e cospe gosma.
    /// </summary>
    public sealed class SlimeKing : Boss
    {
        public const float StartScale = 1.4f;
        public const float Phase2Scale = 2.1f;
        public const float Phase3Scale = 2.8f;

        protected override string Look => "slime";
        protected override Color Tint => new Color(0.45f, 0.9f, 0.4f);
        protected override string Voice => "slimeking";
        protected override float DefaultScale => StartScale;

        protected override void Configure(MoveKit kit, Params args)
        {
            kit.Hop ??= new HopMove(Pace);
            kit.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) Grow(Phase2Scale);
            if (phase == 3) { Grow(Phase3Scale); Moves.Shoot ??= new ShootMove(Pace, "goo", false, 2.5f, ShotWeakS); }
            if (phase > 1) Game.Audio.Play(Cue.Bloop, transform.position);
        }

        protected override void Think(float dt)
        {
            base.Think(dt);
            if (!Moves.Busy) Pose.localScale = new Vector3(1f + Mathf.Sin(Time.time * 4f) * 0.05f, 1f - Mathf.Sin(Time.time * 4f) * 0.05f, 1f);
        }
    }
}
