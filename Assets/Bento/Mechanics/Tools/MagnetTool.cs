using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Ímã: puxa as coisas de pegar lá de longe por uns segundos e arranca a peça roubada do ladrão.</summary>
    public sealed class MagnetTool : ToyTool
    {
        public const string Name = "magnet";
        public const float PullMultiplier = 7f;       // raio do ímã das moedas vezes isto (1,5 m vira ~10 m)
        public const float PullS = 3f;
        private const float GrabRangeM = 10f;
        private const float GrabConeDeg = 35f;
        private static readonly Color FieldColor = new Color(0.95f, 0.3f, 0.35f);
        private readonly List<Component> _buffer = new List<Component>();

        public override string Item => Name;
        protected override string Icon => "magnet";
        protected override float CooldownS => 2.5f;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            player.Abilities.AddBuff(Stat.Magnet, PullMultiplier, PullS);
            Game.Events.Publish(new BuffStarted { Stat = Stat.Magnet, Multiplier = PullMultiplier, Seconds = PullS });
            Game.Audio.Play(Cue.MagnetPull, player.Center);
            Ring.Play(Game.LevelRoot, player.Center, FieldColor, 4f, 0.5f);
            // Alvo à frente: o da mira, ou o mais perto dentro do cone.
            if (target == null)
            {
                var best = GrabRangeM * GrabRangeM;
                foreach (var t in ToyTargets.All(Game, _buffer))
                {
                    var to = ToyTargets.CenterOf(t) - player.Center;
                    if (to.sqrMagnitude > best || Vector3.Angle(direction, to) > GrabConeDeg) continue;
                    best = to.sqrMagnitude;
                    target = t;
                }
            }
            if (target != null && (ToyTargets.CenterOf(target) - player.Center).magnitude <= GrabRangeM)
                ToyTargets.Apply(Game, target, Name, player.Center, player.Center - ToyTargets.CenterOf(target));
        }
    }
}
