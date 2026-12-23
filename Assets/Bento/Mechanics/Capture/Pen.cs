using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Cercadinho: recebe os bichos que estão na bolha e os deixa felizes lá dentro.</summary>
    public sealed class Pen : MechanicBehaviour
    {
        private const float DefaultRadiusM = 2.5f;
        private const float DeliverMarginM = 1f;   // a bolha só precisa chegar perto da cerca
        private const int PostCount = 12;
        private const float PostHeightM = 0.5f;

        private float _radius;
        private CreatureIndex _index;

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", DefaultRadiusM));
            var straw = new Color(0.95f, 0.82f, 0.35f);
            var wood = new Color(0.45f, 0.28f, 0.14f);

            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(_radius * 2f, 0.02f, _radius * 2f), straw);
            for (var i = 0; i < PostCount; i++)
            {
                var angle = i * Mathf.PI * 2f / PostCount;
                var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _radius;
                at.y = PostHeightM * 0.5f;
                Art.Part(PrimitiveType.Cylinder, transform, at, new Vector3(0.14f, PostHeightM * 0.5f, 0.14f), wood);
            }
        }

        /// <summary>Com um bicho na bolha, o próximo passo é trazê-lo para cá.</summary>
        public override bool Answers(string goal)
        {
            if (goal == null || !goal.StartsWith("deliver:") || _index == null) return false;
            foreach (var creature in _index.All)
                if (creature != null && creature.State == CreatureState.Bubbled) return true;
            return false;
        }

        public override int GoalPriority => 1;

        private void Update()
        {
            if (_index == null) _index = CreatureIndex.For(Game);
            if (_index == null) return;

            var center = transform.position;
            var limit = _radius + DeliverMarginM;
            var all = _index.All;
            // De trás para frente: Deliver não mexe na lista, mas assim fica seguro se um dia mexer.
            for (var i = all.Count - 1; i >= 0; i--)
            {
                var creature = all[i];
                if (creature == null || creature.State != CreatureState.Bubbled) continue;
                var offset = creature.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > limit * limit) continue;
                creature.Deliver(center, _radius);
                Game.Audio.Play(Cue.Deliver, center);
            }
        }
    }
}
