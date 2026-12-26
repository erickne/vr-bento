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
        private const float PerchReachM = 2.5f;      // m até onde o baú procura piso firme

        private void Start()
        {
            Physics.SyncTransforms();
            var at = transform.position;
            if (PathClearance.Settle(transform, PathClearance.BoxesOf(transform), transform.rotation, ref at, SettleUpM, SettleSideM))
            {
                transform.position = at;
                Physics.SyncTransforms();
            }
            Perch();
        }

        // Cartão 114: baú nunca fica no ar nem pendurado na beira: sem piso firme embaixo dos quatro cantos e do meio, vai
        // para o ponto mais perto (até 2,5 m, na mesma altura) que tenha.
        private void Perch()
        {
            var from = transform.position;
            if (Supported(from, out var y0)) { Drop(y0); return; }
            for (var r = 0.25f; r <= PerchReachM; r += 0.25f)
                for (var k = 0; k < 16; k++)
                {
                    var a = k * Mathf.PI * 0.125f;
                    var p = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!Supported(p, out var y)) continue;
                    transform.position = new Vector3(p.x, y, p.z);
                    Physics.SyncTransforms();
                    return;
                }
        }

        // Já tem piso embaixo, só um pouco mais baixo (até 0,4 m): desce até ele.
        private void Drop(float y)
        {
            if (Mathf.Abs(transform.position.y - y) < 0.01f) return;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            Physics.SyncTransforms();
        }

        // Piso firme (normal para cima, entre 0,4 m abaixo e 0,1 m acima do pé) embaixo do meio e dos quatro cantos; y = piso do meio.
        private bool Supported(Vector3 p, out float y)
        {
            y = p.y;
            var first = true;
            foreach (var o in new[] { Vector3.zero, new Vector3(0.4f, 0f, 0.4f), new Vector3(-0.4f, 0f, 0.4f), new Vector3(0.4f, 0f, -0.4f), new Vector3(-0.4f, 0f, -0.4f) })
            {
                var ok = false;
                foreach (var h in Physics.RaycastAll(p + o + Vector3.up * 0.3f, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(transform) && !(h.collider is CharacterController) && h.normal.y > 0.5f && h.point.y > p.y - 0.4f && h.point.y < p.y + 0.1f)
                    {
                        ok = true;
                        if (first) y = h.point.y;
                        break;
                    }
                if (!ok) return false;
                first = false;
            }
            return true;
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
