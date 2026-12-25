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
        // Vida (cartão 101): capa torneada que respira, capuz que balança atrasado, olhos que piscam; coelho de orelha mole.
        private const float BreatheFraction = 0.04f;     // quanto a capa enche (fração do tamanho)
        private const float BreatheHz = 0.4f;
        private const float HoodLagDeg = 9f;             // o capuz balança ao contrário do corpo
        private const float BlinkEveryS = 3.1f;
        private const float BlinkS = 0.14f;
        private const float EarFlopDeg = 28f;            // orelhas caem para trás no alto do pulo
        private const float HopSquash = 0.14f;           // achata no chão, estica no ar
        private const int ClothSides = 12;

        private float _radius;
        private float _roam;
        private Vector3 _home;
        private Vector3 _wanderTo;
        private Transform _cloak;
        private Transform _bunny;
        private float _flyClock;
        private bool _alive;
        private Transform _robe, _hood;
        private readonly Transform[] _eyes = new Transform[2];
        private readonly Transform[] _bunnyEars = new Transform[2];
        private Vector3 _eyeRest;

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
            if (Vida.On) { SoftCloak(purple); return; }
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
            if (Vida.On) { SoftBunny(white); _bunny.gameObject.SetActive(false); return; }
            Art.Part(PrimitiveType.Sphere, _bunny, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.35f, 0.5f), white);
            Art.Part(PrimitiveType.Sphere, _bunny, new Vector3(0f, 0.5f, 0.2f), Vector3.one * 0.27f, white);
            foreach (var side in new[] { -1f, 1f })
                Art.Part(PrimitiveType.Capsule, _bunny, new Vector3(side * 0.07f, 0.8f, 0.18f), new Vector3(0.07f, 0.2f, 0.05f), white);
            _bunny.gameObject.SetActive(false);
        }

        // Capa: saia que abre na barra, capuz de ponta caída num pivô, rosto escuro e os dois olhos amarelos acesos.
        private void SoftCloak(Color purple)
        {
            _robe = Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.45f, 0f), new Vector2(0.48f, 0.04f), new Vector2(0.4f, 0.2f),
                new Vector2(0.33f, 0.4f), new Vector2(0.29f, 0.56f), new Vector2(0f, 0.6f),
            }, ClothSides), _cloak, Vector3.zero, purple).transform;
            _hood = new GameObject("Hood").transform;
            _hood.SetParent(_cloak, false);
            _hood.localPosition = new Vector3(0f, 0.5f, 0f);
            var cap = Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.34f, 0.1f), new Vector2(0.32f, 0.22f), new Vector2(0.24f, 0.38f),
                new Vector2(0.13f, 0.54f), new Vector2(0.05f, 0.68f), new Vector2(0f, 0.78f),
            }, ClothSides), _hood, Vector3.zero, purple);
            cap.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);   // a ponta cai um pouco para trás
            SoftBits.Ball(_hood, new Vector3(0f, 0.2f, 0.2f), new Vector3(0.4f, 0.3f, 0.26f), new Color(0.07f, 0.04f, 0.12f));
            // Olhos acesos no escuro (material compartilhado), no mesmo lugar dos antigos.
            var lit = ToyLook.Paint(new Color(1f, 0.9f, 0.2f), ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            for (var i = 0; i < 2; i++)
            {
                var eye = SoftBits.Ball(_hood, new Vector3(i == 0 ? -0.1f : 0.1f, 0.2f, 0.31f), new Vector3(0.11f, 0.13f, 0.08f), new Color(1f, 0.9f, 0.2f));
                eye.GetComponent<MeshRenderer>().sharedMaterial = lit;
                _eyes[i] = eye.transform;
            }
            _eyeRest = _eyes[0].localScale;
            _alive = true;
        }

        // Coelho: pera branca, cabeça redonda com olhos e bochecha, orelhas compridas em pivô, rabinho.
        private void SoftBunny(Color white)
        {
            var pink = new Color(0.98f, 0.62f, 0.7f);
            var dark = new Color(0.12f, 0.1f, 0.12f);
            // Tudo menos as orelhas fica num grupo que vira uma malha por cor.
            var still = new GameObject("Still").transform;
            still.SetParent(_bunny, false);
            Shapes.Egg(still, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.37f, 0.5f), 0.2f, white, true);
            Shapes.Ball(still, new Vector3(0f, 0.5f, 0.2f), Vector3.one * 0.29f, white, true);
            SoftBits.Ball(still, new Vector3(0f, 0.28f, -0.25f), Vector3.one * 0.13f, white);
            SoftBits.Ball(still, new Vector3(0f, 0.49f, 0.34f), new Vector3(0.045f, 0.035f, 0.03f), pink, SoftBits.TinySides);
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                SoftBits.Ball(still, new Vector3(side * 0.075f, 0.545f, 0.315f), new Vector3(0.05f, 0.06f, 0.04f), dark);
                SoftBits.Ball(still, new Vector3(side * 0.085f, 0.56f, 0.335f), Vector3.one * 0.018f, white, SoftBits.TinySides);
                SoftBits.Ball(still, new Vector3(side * 0.115f, 0.47f, 0.29f), new Vector3(0.06f, 0.035f, 0.03f), pink, SoftBits.TinySides);
                SoftBits.Ball(still, new Vector3(side * 0.1f, 0.1f, 0.17f), new Vector3(0.12f, 0.1f, 0.16f), white);
                var ear = new GameObject("Ear").transform;
                ear.SetParent(_bunny, false);
                ear.localPosition = new Vector3(side * 0.07f, 0.6f, 0.17f);
                SoftBits.Ball(ear, new Vector3(0f, 0.2f, 0f), new Vector3(0.08f, 0.42f, 0.05f), white);
                SoftBits.Ball(ear, new Vector3(0f, 0.2f, 0.018f), new Vector3(0.04f, 0.3f, 0.03f), pink, SoftBits.TinySides);
                _bunnyEars[i] = ear;
            }
            Art.Merge(still, "hooded-bunny");
        }

        // Só contas e transforms guardados: nada é criado por quadro.
        private void CloakLife()
        {
            var t = Time.time;
            var b = Mathf.Sin(t * BreatheHz * Mathf.PI * 2f) * BreatheFraction;
            _robe.localScale = new Vector3(1f + b, 1f - b * 0.5f, 1f + b);
            _hood.localRotation = Quaternion.Euler(Mathf.Sin(t * BreatheHz * Mathf.PI * 2f) * 3f, 0f,
                -Mathf.Sin(t * SwayHz * Mathf.PI * 2f - 0.6f) * HoodLagDeg);
            var into = Mathf.Repeat(t, BlinkEveryS);
            var open = into < BlinkS ? Mathf.Abs(Mathf.Cos(into / BlinkS * Mathf.PI)) : 1f;
            var eye = new Vector3(_eyeRest.x, _eyeRest.y * Mathf.Max(0.1f, open), _eyeRest.z);
            _eyes[0].localScale = eye;
            _eyes[1].localScale = eye;
        }

        private void Update()
        {
            if (_alive && _cloak != null) CloakLife();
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
            var hop = Mathf.Abs(Mathf.Sin(Time.time * HopHz * Mathf.PI));
            _bunny.localPosition = new Vector3(0f, hop * HopHeightM, 0f);
            if (!_alive) return;
            // Achata ao tocar o chão, estica no ar, e as orelhas ficam para trás no alto.
            var stretch = Mathf.Lerp(-HopSquash, HopSquash * 0.6f, hop);
            _bunny.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f);
            var flop = Quaternion.Euler(-hop * EarFlopDeg, 0f, 0f);
            _bunnyEars[0].localRotation = flop * Quaternion.Euler(0f, 0f, 8f);
            _bunnyEars[1].localRotation = flop * Quaternion.Euler(0f, 0f, -8f);
        }
    }
}
