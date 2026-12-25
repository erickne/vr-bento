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

            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.6f), new Color(0.55f, 0.33f, 0.15f));
            // A tampa gira em torno da dobradiça, na borda de trás.
            _lid = new GameObject("Lid").transform;
            _lid.SetParent(transform, false);
            _lid.localPosition = new Vector3(0f, 0.5f, -0.3f);
            Art.Part(PrimitiveType.Cube, _lid, new Vector3(0f, 0.08f, 0.3f), new Vector3(0.95f, 0.16f, 0.65f), new Color(0.7f, 0.45f, 0.2f));
            Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, 0.45f, 0.32f), Vector3.one * 0.12f, new Color(1f, 0.85f, 0.2f));
            var body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.3f, 0f);
            body.size = new Vector3(0.9f, 0.6f, 0.6f);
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
                if (!PlayerNear) return;
                _opened = true;
                Game.Events.Publish(new Collected { Kind = _kind, Amount = _amount, Position = transform.position });
                Game.Audio.Play(Cue.CollectBig, transform.position);
            }

            if (_lidTimeS >= LidOpenSeconds) return;
            _lidTimeS = Mathf.Min(LidOpenSeconds, _lidTimeS + Time.deltaTime);
            _lid.localRotation = Quaternion.Euler(-LidOpenDeg * (_lidTimeS / LidOpenSeconds), 0f, 0f);
        }
    }
}
