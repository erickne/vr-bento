using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Baú que abre uma vez e solta coletáveis quando a criança aperta interagir.</summary>
    public sealed class Chest : MechanicBehaviour
    {
        private const float InteractRadiusM = 2f;
        private const float LidOpenDeg = 100f;
        private const float LidOpenSeconds = 0.3f;
        private const float SettleUpM = 1.5f;        // m acima em que o baú procura piso, se nasceu dentro de algo
        private const float SettleSideM = 1.5f;      // m para o lado que o baú pode andar até ficar livre
        private const float LidRiseM = 0.16f;        // m que a tampa abaulada sobe no meio (a altura da tampa de antes)
        private const float BandM = 0.1f;            // m de largura das cintas escuras
        private const float RattleRadiusM = 5f;      // m: com a criança mais perto que isto o baú fechado dá pulinhos
        private const float RattleEveryS = 2.2f;     // s entre um pulinho e outro
        private const float RattleStrength = 0.35f;  // força do pulinho
        private const float OpenStrength = 1f;       // força do amassão ao abrir

        private Balanco _wiggle;                     // balanço do desenho (só com a vida ligada)
        private float _rattleS;

        private Transform _lid;
        private string _kind;
        private int _amount;
        private bool _opened;
        private float _lidTimeS;

        /// <summary>A criança está no raio e o baú ainda está fechado.</summary>
        public bool PlayerNear => !_opened && PlayerWithin(InteractRadiusM);

        public override bool Answers(string goal) => !_opened && GoalKey.Matches(goal, "collect:" + _kind);

        protected override void OnInit(Params args)
        {
            _kind = args.GetString("kind", "nut");
            _amount = args.GetInt("amount", 8);

            if (Vida.On) BuildSoft();
            else
            {
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.6f), new Color(0.55f, 0.33f, 0.15f));
                // A tampa gira em torno da dobradiça, na borda de trás.
                _lid = new GameObject("Lid").transform;
                _lid.SetParent(transform, false);
                _lid.localPosition = new Vector3(0f, 0.5f, -0.3f);
                Art.Part(PrimitiveType.Cube, _lid, new Vector3(0f, 0.08f, 0.3f), new Vector3(0.95f, 0.16f, 0.65f), new Color(0.7f, 0.45f, 0.2f));
                Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, 0.45f, 0.32f), Vector3.one * 0.12f, new Color(1f, 0.85f, 0.2f));
            }
            var body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.3f, 0f);
            body.size = new Vector3(0.9f, 0.6f, 0.6f);
        }

        // Baú de pirata: corpo de quinas redondas com duas cintas, tampa abaulada e fecho dourado, dentro das caixas de
        // antes. Tudo num filho só de desenho, que dá pulinhos fechado e amassa ao abrir.
        private void BuildSoft()
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            var wood = new Color(0.55f, 0.33f, 0.15f);
            var dark = new Color(0.32f, 0.2f, 0.1f);
            var lidColor = new Color(0.7f, 0.45f, 0.2f);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.86f, 0.5f, 0.56f), 0.05f), visual, new Vector3(0f, 0.25f, 0f), wood);
            for (var side = -1; side <= 1; side += 2)
                Art.Soft(RoundMesh.SoftBox(new Vector3(BandM, 0.52f, 0.6f), 0.02f, 1), visual, new Vector3(side * (0.45f - BandM * 0.5f - 0.05f), 0.25f, 0f), dark);   // 1 cm acima do corpo: sem faces coladas
            _lid = new GameObject("Lid").transform;
            _lid.SetParent(visual, false);
            _lid.localPosition = new Vector3(0f, 0.5f, -0.3f);
            var band = new Color(dark.r / lidColor.r, dark.g / lidColor.g, dark.b / lidColor.b);
            Art.Soft(PecaMesh.Lid(0.9f, 0.6f, LidRiseM, BandM + 0.05f, band), _lid, Vector3.zero, lidColor);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.14f, 0.16f, 0.06f), 0.025f, 1), visual, new Vector3(0f, 0.44f, 0.3f), new Color(1f, 0.85f, 0.2f));
            _wiggle = Balanco.On(visual);
        }

        // Cartão 91: baú posto no meio de uma torre, farol ou caverna fica em pé no piso livre mais perto.
        private void Start()
        {
            Physics.SyncTransforms();
            var at = transform.position;
            if (!PathClearance.Settle(transform, PathClearance.BoxesOf(transform), transform.rotation, ref at, SettleUpM, SettleSideM)) return;
            transform.position = at;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (!_opened)
            {
                if (!PlayerNear)
                {
                    // Fechado e com a criança por perto: um pulinho de vez em quando, chamando.
                    if (_wiggle == null || !PlayerWithin(RattleRadiusM)) return;
                    _rattleS += Time.deltaTime;
                    if (_rattleS < RattleEveryS) return;
                    _rattleS = 0f;
                    _wiggle.Squash(RattleStrength);
                    return;
                }
                _opened = true;
                if (_wiggle != null) _wiggle.Squash(OpenStrength);
                Game.Events.Publish(new Collected { Kind = _kind, Amount = _amount, Position = transform.position });
                Game.Audio.Play(Cue.CollectBig, transform.position);
            }

            if (_lidTimeS >= LidOpenSeconds) return;
            _lidTimeS = Mathf.Min(LidOpenSeconds, _lidTimeS + Time.deltaTime);
            _lid.localRotation = Quaternion.Euler(-LidOpenDeg * (_lidTimeS / LidOpenSeconds), 0f, 0f);
        }
    }
}
