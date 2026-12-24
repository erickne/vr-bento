using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "spider": aranha no fio, pendurada do teto. Com a criança perto, desce no fio até a altura da cabeça e cospe teia
    /// (a teia deixa lento, não manda de volta); depois de três teias sobe para descansar. Vence: bolha, ou pisão quando
    /// está embaixo.
    /// </summary>
    public sealed class CaveSpider : Flyer
    {
        public const float NoCeilingM = 4.5f;
        public const float MaxCeilingM = 10f;
        public const float LowHangM = 1.2f;
        public const float DropMps = 3f;
        public const float TriggerM = 6f;
        public const int WebsBeforeRest = 3;
        public const float RestS = 3f;

        private Vector3 _roost;
        private Transform _thread;
        private int _webs;
        private float _rest;

        public bool Down => Altitude < LowHangM + 0.3f;
        public bool Resting => _rest > 0f;

        protected override string Type => "spider";
        protected override float DefaultScale => 1.2f;
        protected override float FlyHeightM => NoCeilingM;

        protected override void Begin(Params args)
        {
            var from = Home + Vector3.up * 1.5f;
            _roost = Physics.Raycast(from, Vector3.up, out var hit, MaxCeilingM, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point - Vector3.up * 0.2f
                : Home + Vector3.up * NoCeilingM;
            transform.position = _roost;
            _thread = Art.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(0.03f, 0.5f, 0.03f), new Color(0.92f, 0.92f, 0.95f)).transform;
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, "web", true, 2.2f);
            kit.ShotRange = 9f;
            kit.Muzzle = () => transform.position + Vector3.up * (HeightM * 0.5f);
            kit.Fired = () => { if (++_webs >= WebsBeforeRest) { _rest = RestS * Pace.Rest; _webs = 0; Moves.Cancel(); } };
        }

        protected override void Think(float dt)
        {
            var near = PlayerDistance < TriggerM && !Fair.InSafeZone(Player.Body.position);
            if (_rest > 0f) _rest -= dt;
            var goal = near && !Resting ? Above(transform.position, LowHangM) : _roost;
            goal.x = _roost.x; goal.z = _roost.z;
            FlyTo(goal, DropMps, dt);
            if (near) Face(ToPlayer, dt);
            Moves.Tick(dt, near && Down && !Resting);
            var len = Mathf.Max(0.05f, _roost.y - transform.position.y);
            _thread.localPosition = Vector3.up * (len * 0.5f + HeightM * 0.6f);
            _thread.localScale = new Vector3(0.03f, len * 0.5f, 0.03f);
            if (Down && Touching()) Catch();
        }
    }
}
