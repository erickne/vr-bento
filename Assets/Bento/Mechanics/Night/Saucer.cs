using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Disco voador que recebe os alienzinhos perdidos que estão na bolha (igual ao cercadinho).</summary>
    public sealed class Saucer : MechanicBehaviour
    {
        private const string Species = "alien";
        private const float DefaultRadiusM = 3f;
        private const float DeliverMarginM = 1f;
        private const float HoverM = 2.2f;
        private const float BobM = 0.15f;
        private const float BobHz = 0.4f;
        private const float DiscDiameterM = 3f;
        private const int LightCount = 6;
        private const float LightStepS = 0.2f;
        // Dá para subir no disco: colisor quadrado dentro do prato redondo, e ele leva a criança no sobe e desce.
        private const float TopSideM = 2.1f;          // lado do quadrado de pisar (cabe no prato de 3 m)
        private const float TopThickM = 0.3f;
        private const float CarryAboveM = 0.35f;      // pés até esta altura acima do topo contam como "em cima"
        // Vida (cartão 101): prato torneado que gira devagar e bamboleia, piloto na cúpula, facho que pulsa.
        private const float SpinDps = 24f;            // giro do prato e das luzes (graus/s); o colisor não gira
        private const float WobbleDeg = 2.2f;         // bamboleio do disco inteiro
        private const float WobbleHz = 0.31f;
        private const float BeamPulse = 0.04f;        // o facho abre e fecha esta fração
        private const float BeamHz = 0.8f;
        private const float PilotBobM = 0.03f;        // o piloto sobe e desce na cúpula
        private const float PilotHz = 0.9f;
        private const int DiscSides = 24;
        private const float GlassAlpha = 0.5f;        // quanto a cúpula tapa o piloto (0 = invisível)
        private static Material _glass;

        private float _radius;
        private CreatureIndex _index;
        private Transform _body;
        private Transform _tilt, _spin, _beam, _pilot;
        private Vector3 _beamRest;
        private readonly Transform[] _lights = new Transform[LightCount];
        private readonly Color[] _lightColors =
        {
            new Color(1f, 0.3f, 0.3f), new Color(1f, 0.8f, 0.2f), new Color(0.3f, 1f, 0.4f),
            new Color(0.3f, 0.8f, 1f), new Color(0.6f, 0.4f, 1f), new Color(1f, 0.4f, 0.8f),
        };

        /// <summary>A criança está em pé no disco neste quadro.</summary>
        public bool Carrying { get; private set; }
        /// <summary>Altura do topo do disco agora (mundo).</summary>
        public float TopY => _body.position.y + 0.225f;

        /// <summary>Quantos alienzinhos já foram entregues aqui.</summary>
        public int Received { get; private set; }

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", DefaultRadiusM));
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _body.localPosition = new Vector3(0f, HoverM, 0f);
            if (Vida.On) BuildSoft();
            else
            {
                Art.Part(PrimitiveType.Sphere, _body, Vector3.zero, new Vector3(DiscDiameterM, 0.45f, DiscDiameterM), new Color(0.8f, 0.82f, 0.86f));
                Art.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 0.2f, 0f), new Vector3(1.4f, 0.9f, 1.4f), new Color(0.4f, 0.7f, 1f, 0.5f));
                for (var i = 0; i < LightCount; i++)
                {
                    var a = i * Mathf.PI * 2f / LightCount;
                    _lights[i] = Art.Part(PrimitiveType.Sphere, _body, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (DiscDiameterM * 0.42f) + Vector3.up * 0.05f,
                        Vector3.one * 0.18f, _lightColors[i]).transform;
                }
            }
            var top = _body.gameObject.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, 0.225f - TopThickM * 0.5f, 0f);
            top.size = new Vector3(TopSideM, TopThickM, TopSideM);
            _body.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            // Cone de luz: ponta no disco, base larga no chão.
            var beam = Art.Cone(transform, new Vector3(0f, 0.03f, 0f), new Vector3(_radius * 1.6f, HoverM - 0.2f, _radius * 1.6f), new Color(0.6f, 1f, 0.7f, 0.25f));
            if (_spin == null) return;
            _beam = beam.transform;
            _beamRest = _beam.localScale;
        }

        // Disco macio, do mesmo tamanho: prato torneado com aro, cúpula de vidro com o piloto dentro, luzes acesas.
        // O colisor de pisar fica no Body e não gira nem bamboleia: só o desenho se mexe.
        private void BuildSoft()
        {
            var r = DiscDiameterM * 0.5f;
            _tilt = new GameObject("Tilt").transform;
            _tilt.SetParent(_body, false);
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(_tilt, false);
            var hull = new GameObject("Hull").transform;   // casco parado dentro do giro: vira uma malha por cor
            hull.SetParent(_spin, false);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, -0.17f), new Vector2(r * 0.35f, -0.16f), new Vector2(r * 0.75f, -0.09f), new Vector2(r * 0.97f, -0.02f),
                new Vector2(r, 0.02f), new Vector2(r * 0.94f, 0.07f), new Vector2(r * 0.66f, 0.16f), new Vector2(r * 0.4f, 0.21f), new Vector2(0f, 0.225f),
            }, DiscSides), hull, Vector3.zero, new Color(0.8f, 0.82f, 0.86f));
            Art.Soft(RoundMesh.Torus(r * 0.97f, 0.05f, DiscSides, 6), hull, new Vector3(0f, 0.02f, 0f), new Color(0.5f, 0.54f, 0.62f));
            // Bocal do facho, embaixo, aceso na cor da luz.
            var lit = new Color(0.6f, 1f, 0.7f);
            SoftBits.Ball(hull, new Vector3(0f, -0.16f, 0f), new Vector3(0.8f, 0.14f, 0.8f), lit)
                .GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(lit, ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            Art.Merge(hull, "saucer-hull");
            for (var i = 0; i < LightCount; i++)
            {
                var a = i * Mathf.PI * 2f / LightCount;
                var bulb = SoftBits.Ball(_spin, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (DiscDiameterM * 0.42f) + Vector3.up * 0.07f, Vector3.one * 0.18f, _lightColors[i]);
                bulb.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(_lightColors[i], ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
                _lights[i] = bulb.transform;
            }
            // Piloto: um alienzinho de olhos grandes espiando pela cúpula (é para ele que os perdidos voltam).
            _pilot = new GameObject("Pilot").transform;
            _pilot.SetParent(_tilt, false);
            _pilot.localPosition = new Vector3(0f, 0.4f, 0f);
            SoftBits.Ball(_pilot, Vector3.zero, new Vector3(0.46f, 0.4f, 0.42f), new Color(0.55f, 0.9f, 0.5f));
            foreach (var side in new[] { -1f, 1f })
                foreach (var z in new[] { -1f, 1f })   // olhos dos dois lados: dá para ver de frente e de trás
                    SoftBits.Ball(_pilot, new Vector3(side * 0.1f, 0.03f, z * 0.17f), new Vector3(0.12f, 0.15f, 0.08f), new Color(0.08f, 0.1f, 0.15f));
            Art.Merge(_pilot, "saucer-pilot");
            // Cúpula de vidro de verdade (dá para ver o piloto): um material só, compartilhado por todos os discos.
            var dome = Art.Soft(RoundMesh.Dome(0.7f, 0.62f), _tilt, new Vector3(0f, 0.18f, 0f), new Color(0.4f, 0.7f, 1f)).GetComponent<MeshRenderer>();
            dome.sharedMaterial = Glass();
            dome.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material Glass()
        {
            if (_glass != null) return _glass;
            _glass = new Material(Ambient.ParticleMaterial()) { name = "SaucerGlass", color = new Color(0.55f, 0.82f, 1f, GlassAlpha) };
            return _glass;
        }

        // Só contas e transforms guardados: nada é criado por quadro.
        private void Life()
        {
            var t = Time.time;
            _spin.localRotation = Quaternion.Euler(0f, t * SpinDps, 0f);
            _tilt.localRotation = Quaternion.Euler(Mathf.Sin(t * WobbleHz * Mathf.PI * 2f) * WobbleDeg, 0f, Mathf.Cos(t * WobbleHz * 1.3f * Mathf.PI * 2f) * WobbleDeg);
            _pilot.localPosition = new Vector3(0f, 0.4f + Mathf.Sin(t * PilotHz * Mathf.PI * 2f) * PilotBobM, 0f);
            _pilot.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * PilotHz * 0.37f * Mathf.PI * 2f) * 35f, 0f);
            var k = 1f + Mathf.Sin(t * BeamHz * Mathf.PI * 2f) * BeamPulse;
            _beam.localScale = new Vector3(_beamRest.x * k, _beamRest.y, _beamRest.z * k);
        }

        public override bool Answers(string goal)
        {
            if (!GoalKey.Matches(goal, "deliver:" + Species)) return false;
            // O guia pode perguntar antes do primeiro Update.
            if (_index == null) _index = CreatureIndex.For(Game);
            if (_index == null) return false;
            foreach (var creature in _index.All)
                if (creature != null && creature.State == CreatureState.Bubbled && creature.Species == Species) return true;
            return false;
        }

        public override int GoalPriority => 1;

        private bool PlayerOnTop()
        {
            if (Player == null || !Player.Grounded) return false;
            var feet = Player.Body.position;
            var local = feet - _body.position;
            var top = 0.225f;
            return Mathf.Abs(local.x) <= TopSideM * 0.5f && Mathf.Abs(local.z) <= TopSideM * 0.5f
                && local.y >= top - 0.1f && local.y <= top + CarryAboveM;
        }

        private void Update()
        {
            var before = _body.position;
            Carrying = PlayerOnTop();
            _body.localPosition = new Vector3(0f, HoverM + Mathf.Sin(Time.time * BobHz * Mathf.PI * 2f) * BobM, 0f);
            if (Carrying)
            {
                Player.Body.position += _body.position - before;
                Physics.SyncTransforms(); // o CharacterController lê a posição do transform
            }
            if (_spin != null) Life();
            var lit = Mathf.FloorToInt(Time.time / LightStepS) % LightCount;
            for (var i = 0; i < LightCount; i++) _lights[i].localScale = Vector3.one * (i == lit ? 0.3f : 0.15f);

            if (_index == null) _index = CreatureIndex.For(Game);
            if (_index == null) return;
            var center = transform.position;
            var limit = _radius + DeliverMarginM;
            var all = _index.All;
            for (var i = all.Count - 1; i >= 0; i--)
            {
                var creature = all[i];
                if (creature == null || creature.State != CreatureState.Bubbled || creature.Species != Species) continue;
                var offset = creature.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > limit * limit) continue;
                creature.Deliver(center, _radius);
                Received++;
                Game.Audio.Play(Cue.Deliver, center);
            }
        }
    }
}
