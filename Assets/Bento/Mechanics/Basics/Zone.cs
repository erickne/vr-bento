using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Caixa invisível que avisa quando a criança entra (uma vez por entrada).</summary>
    public sealed class Zone : MechanicBehaviour
    {
        private string _id = "";
        private Vector3 _center;
        private Vector3 _size;
        private bool _inside;
        private System.IDisposable _sub;

        public override bool Answers(string goal) => GoalKey.Matches(goal, "zone:" + _id);

        protected override void OnInit(Params args)
        {
            _id = args.GetString("id", "");
            _size = new Vector3(args.GetFloat("w", 4f), args.GetFloat("h", 3f), args.GetFloat("d", 4f));
            _center = new Vector3(0f, _size.y * 0.5f, 0f);
            // Se o passo que pede esta zona começa com a criança já dentro, avisa de novo.
            _sub = Game.Events.Subscribe<MissionStepStarted>(e => { if (Answers(e.Goal)) _inside = false; });
        }

        private void Update()
        {
            var now = PlayerInsideBox(_center, _size);
            if (now && !_inside) Game.Events.Publish(new ZoneEntered { Zone = _id });
            _inside = now;
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
