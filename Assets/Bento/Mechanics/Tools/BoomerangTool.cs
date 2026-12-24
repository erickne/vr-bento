using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bumerangue: vai e volta numa curva, acerta vários no caminho e tira 1 vida de cada. Só recarrega quando volta.</summary>
    public sealed class BoomerangTool : ToyTool
    {
        public const string Name = "boomerang";
        private BoomerangProjectile _flying;

        public override string Item => Name;
        protected override string Icon => "boomerang";
        protected override float CooldownS => 0.6f;

        /// <summary>O bumerangue no ar (nulo quando está na mão).</summary>
        public BoomerangProjectile Flying => _flying;

        protected override void Update()
        {
            if (_flying != null) HoldRecharge(CooldownS);
            base.Update();
        }

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            if (_flying != null) return;
            Game.Audio.Play(Cue.BoomerangThrow, origin);
            _flying = BoomerangProjectile.Launch(Game, origin, direction);
        }

        private void OnDestroy()
        {
            if (_flying != null) Destroy(_flying.gameObject);
        }
    }
}
