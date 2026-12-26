using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ímã: puxa as coisas de pegar lá de longe por uns segundos e arranca o casco/escudo de quem tem (cartão 111).
    /// Mira larga (60 graus) e prefere o bicho de casco mais perto; um raio vermelho e azul mostra o alvo; sem nada
    /// por perto o ímã "chia" (zumbido e fumacinha). A lição sem texto fica no ItemLessons.
    /// </summary>
    public sealed class MagnetTool : ToyTool
    {
        public const string Name = "magnet";
        public const float PullMultiplier = 7f;       // raio do ímã das moedas vezes isto (1,5 m vira ~10 m)
        public const float PullS = 3f;
        private const float GrabRangeM = 10f;
        private const float GrabConeDeg = 60f;
        private const float AlwaysGrabM = 2.5f;           // bem perto vale de qualquer lado
        private const float FizzleRechargeS = 0.6f;       // "nada aqui": tenta de novo logo
        private static readonly Color FieldColor = new Color(0.95f, 0.3f, 0.35f);
        private readonly List<Component> _buffer = new List<Component>();
        private readonly List<Collectible> _pieces = new List<Collectible>();

        public override string Item => Name;
        protected override string Icon => "magnet";
        protected override float CooldownS => 2.5f;
        /// <summary>Desligado na barra (difícil): o puxão que estava agindo acaba.</summary>
        protected override void OnSwitchedOff() => Game.Player?.Abilities.Cancel(Stat.Magnet);

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            target = Pick(direction, target);
            var pieces = CountPullable();
            if (target == null && pieces == 0)
            {
                // Nada ao alcance: chiado e fumacinha, para o toque nunca parecer sem resposta.
                ToyTargets.NothingHere(Game, player.Center + Vector3.up * 0.2f + Flat(direction) * 0.8f);
                CutRecharge(FizzleRechargeS);
                return;
            }
            player.Abilities.AddBuff(Stat.Magnet, PullMultiplier, PullS);
            Game.Events.Publish(new BuffStarted { Stat = Stat.Magnet, Multiplier = PullMultiplier, Seconds = PullS });
            Game.Audio.Play(Cue.MagnetPull, player.Center);
            Ring.Play(Game.LevelRoot, player.Center, FieldColor, 9f, 0.7f);
            if (target == null) return;
            MagnetBeam.Play(Game, target);
            ToyTargets.Apply(Game, target, Name, player.Center, player.Center - ToyTargets.CenterOf(target));
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        // Bicho de casco mais perto à frente primeiro; se não há, o mais perto dos outros. Perto demais vale de qualquer lado.
        private Component Pick(Vector3 direction, Component tapped)
        {
            var player = Game.Player;
            var flatDir = Flat(direction);
            Component bestGuard = null, bestOther = null;
            var guardSqr = GrabRangeM * GrabRangeM;
            var otherSqr = guardSqr;
            foreach (var t in ToyTargets.All(Game, _buffer))
            {
                var to = ToyTargets.CenterOf(t) - player.Center;
                var sqr = to.sqrMagnitude;
                if (sqr > GrabRangeM * GrabRangeM) continue;
                var ahead = sqr <= AlwaysGrabM * AlwaysGrabM || Vector3.Angle(flatDir, Flat(to)) <= GrabConeDeg;
                if (!ahead && t != tapped) continue;
                if (t is Baddie b && b.MagnetCanStrip) { if (sqr < guardSqr) { guardSqr = sqr; bestGuard = t; } }
                else if (sqr < otherSqr) { otherSqr = sqr; bestOther = t; }
            }
            return bestGuard != null ? bestGuard : bestOther;
        }

        private int CountPullable()
        {
            var n = 0;
            var reach = Game.Player.Center;
            Game.LevelRoot.GetComponentsInChildren(_pieces);
            foreach (var c in _pieces) if (c != null && c.PullableBy(reach, PullMultiplier)) n++;
            return n;
        }
    }
}
