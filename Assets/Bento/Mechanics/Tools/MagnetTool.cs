using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ímã: puxa as coisas de pegar lá de longe por uns segundos e arranca o casco/escudo de quem tem (cartão 111).
    /// Mira larga (60 graus) e prefere o bicho de casco mais perto; um raio vermelho e azul mostra o alvo; sem nada
    /// por perto o ímã "chia" (zumbido e fumacinha). Ensina sem texto: ímã, casco voando, bota pisando.
    /// </summary>
    public sealed class MagnetTool : ToyTool
    {
        public const string Name = "magnet";
        public const float PullMultiplier = 7f;       // raio do ímã das moedas vezes isto (1,5 m vira ~10 m)
        public const float PullS = 3f;
        /// <summary>Lição de pegar o ímã (o Bipe mostra a sequência) e lição de quando aparece um bicho de casco. Valem uma vez (save).</summary>
        public const string TipPickup = "tip:magnet";
        /// <summary>Marca no save: a criança já arrancou um casco, a lição não volta.</summary>
        public const string TipUsed = "tip:magnetuse";
        /// <summary>Sinal da lição para o Bipe.</summary>
        public const string LessonSignal = "lesson:magnet";
        /// <summary>Ícones da lição, em ordem: ímã, casco saindo, bota pisando.</summary>
        public static readonly string[] LessonIcons = { "magnet", "shield", "springboots" };
        /// <summary>Sinais que pulsam o botão de usar.</summary>
        public const string PulseOn = "usepulse:1", PulseOff = "usepulse:0";

        private const float GrabRangeM = 10f;
        private const float GrabConeDeg = 60f;
        private const float AlwaysGrabM = 2.5f;           // bem perto vale de qualquer lado
        private const float FizzleRechargeS = 0.6f;       // "nada aqui": tenta de novo logo
        private const float ScanEveryS = 0.25f;
        private const float LessonRangeM = 12f;
        private static readonly Color FieldColor = new Color(0.95f, 0.3f, 0.35f);
        private static readonly Color Puff = new Color(0.6f, 0.6f, 0.66f);
        private readonly List<Component> _buffer = new List<Component>();
        private readonly List<Collectible> _pieces = new List<Collectible>();
        private readonly List<Component> _scan = new List<Component>();
        private IDisposable _grantSub;
        private float _scanT;
        private bool _pulsing, _nearLessonShown;

        public override string Item => Name;
        protected override string Icon => "magnet";
        protected override float CooldownS => 2.5f;
        /// <summary>O botão de usar está pulsando (tem bicho de casco ao alcance).</summary>
        public bool Pulsing => _pulsing;

        protected override void Update()
        {
            base.Update();
            if (Game == null || Game.Player == null) return;
            if (_grantSub == null) _grantSub = Game.Events.Subscribe<ItemGranted>(e => { if (e.Item == Name) Lesson(TipPickup); });
            _scanT -= Time.deltaTime;
            if (_scanT > 0f) return;
            _scanT = ScanEveryS;
            var inHand = Game.Items.IsActive(Name);
            var guarded = FindGuarded(inHand ? GrabRangeM : LessonRangeM);
            var pulse = inHand && guarded != null && RechargeLeft <= 0f;
            if (pulse != _pulsing)
            {
                _pulsing = pulse;
                Game.Events.Publish(new Signal { Name = pulse ? PulseOn : PulseOff });
            }
            // Primeira vez que um bicho de casco aparece com o ímã no cinto: o Bipe mostra de novo a lição.
            if (guarded != null && !_nearLessonShown && Game.Inventory.Get(TipUsed) == 0 && Game.Items.Owns(Name))
            {
                _nearLessonShown = true;
                Lesson(null);
            }
        }

        private void Lesson(string tip)
        {
            if (tip != null)
            {
                if (Game.Inventory.Get(tip) != 0) return;
                Game.Inventory.Add(tip, 1);
            }
            Game.Events.Publish(new Signal { Name = LessonSignal });
        }

        private Baddie FindGuarded(float range)
        {
            Baddie best = null;
            var bestSqr = range * range;
            foreach (var t in ToyTargets.All(Game, _scan))
            {
                if (!(t is Baddie b) || !b.MagnetCanStrip) continue;
                var sqr = (b.ToyCenter - Game.Player.Center).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = b; }
            }
            return best;
        }

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            target = Pick(direction, target);
            var pieces = CountPullable();
            if (target == null && pieces == 0)
            {
                // Nada ao alcance: chiado e fumacinha, para o toque nunca parecer sem resposta.
                Game.Audio.Play(Cue.VillainBuzz, player.Center, 0.6f);
                Burst.Play(Game.LevelRoot, player.Center + Vector3.up * 0.2f + Flat(direction) * 0.8f, Puff, 8, 1.5f, 0.5f, 0.18f, 3f);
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

        private void OnDestroy() => _grantSub?.Dispose();
    }
}
