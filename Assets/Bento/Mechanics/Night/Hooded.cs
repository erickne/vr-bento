using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>"Fantasminha" de manto roxo que é só um coelho brincando: o disfarce cai quando a criança chega perto.</summary>
    public sealed class Hooded : MechanicBehaviour
    {
        private const float DefaultRadiusM = 1.8f;
        private const float DefaultRoamM = 3f;
        private const float WalkSpeedMps = 1f;
        private const float SwayDeg = 6f;
        private const float SwayHz = 1.2f;
        private const float CloakFlyS = 0.4f;
        private const float CloakFlyM = 2.5f;
        private const float HopHeightM = 0.3f;
        private const float HopHz = 1.5f;

        private float _radius;
        private float _roam;
        private Vector3 _home;
        private Vector3 _wanderTo;
        private Transform _cloak;
        private Transform _bunny;
        private float _flyClock;

        /// <summary>Verdadeiro depois que o disfarce caiu.</summary>
        public bool Unmasked { get; private set; }

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.3f, args.GetFloat("radius", DefaultRadiusM));
            _roam = Mathf.Max(0f, args.GetFloat("roam", DefaultRoamM));
            _home = transform.position;
            _wanderTo = _home;
            BuildCloak();
            BuildBunny();
        }

        public override bool Answers(string goal) => !Unmasked && GoalKey.Matches(goal, "collect:mask");

        private void BuildCloak()
        {
            _cloak = new GameObject("Cloak").transform;
            _cloak.SetParent(transform, false);
            var purple = new Color(0.25f, 0.14f, 0.4f);
            Art.Cone(_cloak, Vector3.zero, new Vector3(0.9f, 1.1f, 0.9f), purple);
            Art.Cone(_cloak, new Vector3(0f, 0.9f, 0.05f), new Vector3(0.3f, 0.4f, 0.3f), purple);   // capuz pontudo
            var yellow = new Color(1f, 0.9f, 0.2f);
            Art.Part(PrimitiveType.Sphere, _cloak, new Vector3(-0.12f, 0.7f, 0.2f), Vector3.one * 0.12f, yellow);
            Art.Part(PrimitiveType.Sphere, _cloak, new Vector3(0.12f, 0.7f, 0.2f), Vector3.one * 0.12f, yellow);
        }

        private void BuildBunny()
        {
            _bunny = new GameObject("Bunny").transform;
            _bunny.SetParent(transform, false);
            var white = Color.white;
            Art.Part(PrimitiveType.Sphere, _bunny, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.35f, 0.5f), white);
            Art.Part(PrimitiveType.Sphere, _bunny, new Vector3(0f, 0.5f, 0.2f), Vector3.one * 0.27f, white);
            foreach (var side in new[] { -1f, 1f })
                Art.Part(PrimitiveType.Capsule, _bunny, new Vector3(side * 0.07f, 0.8f, 0.18f), new Vector3(0.07f, 0.2f, 0.05f), white);
            _bunny.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!Unmasked)
            {
                if (PlayerWithin(_radius)) Reveal(); else Wander();
                return;
            }
            AnimateReveal();
        }

        private void Wander()
        {
            var delta = _wanderTo - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.2f)
            {
                var offset = Random.insideUnitCircle * _roam;
                _wanderTo = _home + new Vector3(offset.x, 0f, offset.y);
            }
            else transform.position += delta.normalized * (WalkSpeedMps * Time.deltaTime);
            _cloak.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * SwayHz * Mathf.PI * 2f) * SwayDeg);
        }

        private void Reveal()
        {
            Unmasked = true;
            var at = transform.position + Vector3.up * 0.6f;
            _bunny.gameObject.SetActive(true);
            Burst.Play(transform, at, new Color(0.5f, 0.3f, 0.8f), 14, 3f, 0.6f);
            Game.Audio.Play(Cue.Deliver, at);
            Game.Events.Publish(new Collected { Kind = "mask", Amount = 1, Position = at });
        }

        private void AnimateReveal()
        {
            _flyClock += Time.deltaTime;
            if (_cloak != null)
            {
                var t = Mathf.Clamp01(_flyClock / CloakFlyS);
                _cloak.localPosition = Vector3.up * (t * CloakFlyM);
                _cloak.localScale = Vector3.one * (1f - t);
                if (t >= 1f) { Destroy(_cloak.gameObject); _cloak = null; }
            }
            _bunny.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * HopHz * Mathf.PI)) * HopHeightM, 0f);
        }
    }
}
