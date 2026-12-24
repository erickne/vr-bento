using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "balloonist": balão vilão de cara brava que flutua devagar atrás da criança e solta pedras (o alvo aparece no
    /// chão). Cada bolha murcha o balão e ele desce um pouco; baixinho, o pisão também vale. Vence: desviar dos alvos e
    /// estourar com bolhas.
    /// </summary>
    public sealed class Balloonist : Flyer
    {
        public const float TopM = 4.5f;
        public const float LowestM = 0.6f;
        public const float DriftMps = 1.2f;
        public const float DropEveryS = 3f;

        private Transform _balloon;

        public float BalloonSize => _balloon != null ? _balloon.localScale.x : 0f;

        protected override string Type => "balloonist";
        protected override float DefaultScale => 1.2f;
        protected override float DefaultSpeedMps => DriftMps;
        protected override float DefaultSightM => 13f;
        protected override float FlyHeightM => TopM;
        public override Vector3 BubbleCenter => transform.position + Vector3.up * (HeightM * 0.68f);

        protected override void Begin(Params args)
        {
            _balloon = Body.Get("Balloon");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, args.GetString("shoot", "rock"), false, DropEveryS);
            kit.ShotRange = 12f;
            kit.Muzzle = () => transform.position + Vector3.up * 0.2f;
        }

        // A altura cai com a vida: um balão murcho voa baixo.
        private float Height => Mathf.Lerp(LowestM, TopM, HitsMax > 1 ? (HitsLeft - 1f) / (HitsMax - 1f) : 1f);

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            var target = engaged ? Player.Body.position - ToPlayer * 2f : Home;
            var bob = Mathf.Sin(Time.time * 1.3f) * 0.2f;
            FlyTo(Above(Vector3.MoveTowards(transform.position, target, Speed * dt * 3f), Height + bob), Speed, dt);
            if (engaged) Face(ToPlayer, dt, 2f);
            Pose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f) * 4f);
            if (Low && Touching()) Catch();
        }

        protected override void Hurt()
        {
            if (_balloon != null) _balloon.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, (float)HitsLeft / HitsMax);
            Game.Audio.Play(Cue.Hiss, transform.position);
        }
    }
}
