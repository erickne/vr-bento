using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Canhão de tinta: bola lenta em arco. Vilão pintado fica sem ver e anda perdido; o chão fica manchado um tempo.</summary>
    public sealed class PaintTool : ToyTool
    {
        public const string Name = "paint";

        public override string Item => Name;
        protected override string Icon => "paint";
        protected override float CooldownS => 1.2f;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            Game.Audio.Play(Cue.PaintShot, origin);
            PaintBall.Launch(Game, origin, direction, target);
        }
    }
}
