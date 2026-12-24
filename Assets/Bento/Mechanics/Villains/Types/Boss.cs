using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss": chefão de bioma (theme=forest, cave, lake, mountain, desert, volcano, ice, swamp, clouds). Grande e com
    /// muita vida. Alterna os ataques em ordem; depois de cada um fica tonto ou cansado (estrelas, suor, se abaixa):
    /// só nessa janela o pisão e a bolha contam. Fora dela, a criança quica e a bolha estoura. A cada terço da vida
    /// perdida muda de fase (ruge e ganha ataque novo). Os chefões com nome (boss_frog...) herdam daqui.
    /// </summary>
    public class Boss : Baddie
    {
        public const float ShotWeakS = 2f;        // cansado depois do tiro
        public const float HurtStunS = 1.5f;
        public const float BlockFlashS = 0.25f;
        public const float WeakSlump = 0.6f;      // na janela, se abaixa: a cabeça fica ao alcance do pisão
        public const float KeepNearM = 3f;

        private float _flash;
        private Transform _fistL, _fistR;

        /// <summary>Fase atual (1, 2 ou 3): muda conforme a vida cai.</summary>
        public int Phase { get; private set; } = 1;
        /// <summary>Quantas fases este chefão tem.</summary>
        public virtual int Phases => 3;
        /// <summary>Verdadeiro na janela em que o golpe conta.</summary>
        public virtual bool Weak => Moves != null && Moves.Weak;

        protected override string Type => "boss";
        protected override float DefaultSpeedMps => 1.8f;
        protected override float DefaultSightM => 16f;
        protected override BaddieSize Size => BaddieSize.Boss;
        protected override float Width => 1.7f;
        protected override bool StompWorks => Weak;
        protected override bool BubbleWorks => Weak;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre
        protected override float StompTopM => Weak ? HeightM * WeakSlump : HeightM;
        // Armas: só na janela, no máximo uma por janela; a tabela usa o visual (o chefe de lava é "magma").
        protected override bool BossRules => true;
        protected override bool BossWindow => Weak;
        public override string ToyKind => Look;
        /// <summary>Tipo de visual (boss usa o próprio; os com nome usam o do bicho, maior e de coroa).</summary>
        protected virtual string Look => "boss";
        /// <summary>Cor padrão do visual.</summary>
        protected virtual Color Tint => new Color(0.3f, 0.65f, 0.25f);

        protected sealed override BaddieLook BuildLook(Params args, Color? color)
        {
            if (Look == "boss")
                return BaddieLook.Build(Model, "boss", color ?? BaddieLook.ThemeColor(args.GetString("theme", "forest")));
            var look = BaddieLook.Build(Model, Look, color ?? Tint);
            BaddieLook.BuildCrown(Model, look.HeightM + 0.02f, 0.55f);
            return look;
        }

        protected sealed override void Setup(Params args)
        {
            _fistL = Body.Get("FistL");
            _fistR = Body.Get("FistR");
            var kit = EnsureKit();
            kit.Ordered = true;
            kit.Muzzle = () => transform.position + Vector3.up * (HeightM * 0.8f);
            Configure(kit, args);
            OnPhase(1);
        }

        /// <summary>Liga os ataques da fase 1. Padrão: super salto, corrida e tiro do bioma.</summary>
        protected virtual void Configure(MoveKit kit, Params args)
        {
            kit.SuperJump ??= new SuperJumpMove(Pace);
            kit.Sprint ??= new SprintMove(Pace);
            kit.Shoot ??= new ShootMove(Pace, args.GetString("shoot", ShotFor(args.GetString("theme", "forest"))), false, 2.5f, ShotWeakS);
        }

        /// <summary>Entrou na fase phase (1 no começo): cada chefão acrescenta ataques aqui.</summary>
        protected virtual void OnPhase(int phase) { }

        private static string ShotFor(string theme)
        {
            switch (theme)
            {
                case "cave": case "swamp": case "lake": return "goo";
                case "ice": case "mountain": return "snow";
                case "desert": case "volcano": return "mud";
                default: return "nut";
            }
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            Animate(dt);
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            if (PlayerDistance > KeepNearM) Walk(ToPlayer, Speed, dt);
        }

        /// <summary>Pisca no golpe que não conta, se abaixa na janela e mexe os punhos no aviso.</summary>
        protected void Animate(float dt)
        {
            _flash -= dt;
            var k = Scale * (_flash > 0f ? 1.06f : 1f);
            Model.localScale = new Vector3(k, k * (Weak ? WeakSlump + 0.2f : 1f), k);
            if (_fistL == null) return;
            var punch = Moves.Warning ? Mathf.Sin(Time.time * 16f) * 25f : 0f;
            _fistL.localRotation = Quaternion.Euler(punch, 0f, 0f);
            _fistR.localRotation = Quaternion.Euler(-punch, 0f, 0f);
        }

        protected override void Blocked() => _flash = BlockFlashS;

        // Levou um golpe: atordoa um pouco; se a vida passou de um terço, muda de fase e ruge.
        protected override void Hurt()
        {
            Stun(HurtStunS, false);
            var phase = Mathf.Clamp(1 + (HitsMax - HitsLeft) * Phases / HitsMax, 1, Phases);
            if (phase == Phase) return;
            Phase = phase;
            Sounds.Warn();
            OnPhase(phase);
        }
    }
}
