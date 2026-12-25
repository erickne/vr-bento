using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Estrela num pedestal que dá uma habilidade permanente, uma vez só.</summary>
    public sealed class AbilityPickup : MechanicBehaviour
    {
        private const float StarHeightM = 1.1f;
        private const float PickupRadiusM = 1.2f;
        private const float SpinDegPerSec = 60f;
        private const float BreatheFraction = 0.05f;   // quanto a estrela incha e desincha

        private string _ability;
        private Transform _visual;
        private bool _gone;

        public override bool Answers(string goal) => !_gone && GoalKey.Matches(goal, "ability:" + _ability);

        protected override void OnInit(Params args)
        {
            _ability = args.GetString("id", Ability.DoubleJump);
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            var gold = new Color(1f, 0.85f, 0.2f);
            var stone = new Color(0.6f, 0.6f, 0.65f);
            if (Vida.On) PecaMesh.Pedestal(_visual, 0.35f, 0.5f, stone, gold);   // pedestal de torno (cartão 100)
            else Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.25f, 0.7f), stone);
            var star = new GameObject("Star").transform;
            star.SetParent(_visual, false);
            star.localPosition = Vector3.up * StarHeightM;
            if (Vida.On)
            {
                // Estrela de cinco pontas de verdade, que respira.
                Vida.Mark(Art.Soft(PecaMesh.Star(), star, Vector3.zero, gold), Vida.Kind.Breathe, BreatheFraction);
            }
            else
            {
                Art.Part(PrimitiveType.Sphere, star, Vector3.zero, Vector3.one * 0.5f, gold);
                for (var i = 0; i < 5; i++)
                {
                    var angle = i * 72f * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                    var tip = Art.Cone(star, dir * 0.2f, new Vector3(0.2f, 0.35f, 0.2f), gold);
                    tip.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                }
            }

            // Quem já tem a habilidade não vê nada.
            if (Player != null && Player.Abilities.Has(_ability)) Vanish();
        }

        private void Update()
        {
            if (_gone) return;
            if (Player != null && Player.Abilities.Has(_ability)) { Vanish(); return; }

            _visual.Rotate(0f, SpinDegPerSec * Time.deltaTime, 0f, Space.Self);
            if (!PlayerWithin(transform.position + Vector3.up * StarHeightM, PickupRadiusM)) return;
            Player.Abilities.Grant(_ability);
            Game.Audio.Play(Cue.PowerUp, transform.position);
            Vanish();
        }

        private void Vanish()
        {
            _gone = true;
            _visual.gameObject.SetActive(false);
        }
    }
}
