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

        private float _radius;
        private CreatureIndex _index;
        private Transform _body;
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
            Art.Part(PrimitiveType.Sphere, _body, Vector3.zero, new Vector3(DiscDiameterM, 0.45f, DiscDiameterM), new Color(0.8f, 0.82f, 0.86f));
            Art.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 0.2f, 0f), new Vector3(1.4f, 0.9f, 1.4f), new Color(0.4f, 0.7f, 1f, 0.5f));
            for (var i = 0; i < LightCount; i++)
            {
                var a = i * Mathf.PI * 2f / LightCount;
                _lights[i] = Art.Part(PrimitiveType.Sphere, _body, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (DiscDiameterM * 0.42f) + Vector3.up * 0.05f,
                    Vector3.one * 0.18f, _lightColors[i]).transform;
            }
            var top = _body.gameObject.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, 0.225f - TopThickM * 0.5f, 0f);
            top.size = new Vector3(TopSideM, TopThickM, TopSideM);
            _body.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            // Cone de luz: ponta no disco, base larga no chão.
            Art.Cone(transform, new Vector3(0f, 0.03f, 0f), new Vector3(_radius * 1.6f, HoverM - 0.2f, _radius * 1.6f), new Color(0.6f, 1f, 0.7f, 0.25f));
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
