using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Oficina do Bipe: troca porcas por uma habilidade permanente.</summary>
    public sealed class Workshop : MechanicBehaviour
    {
        private const float InteractRadiusM = 2.5f;
        private const float GearSpinDegPerSec = 90f;
        private const float PriceVisibleM = 12f;

        private Transform _gear;
        private string _ability;
        private int _cost;
        private string _currency;
        private bool _done;
        private bool _warned;
        private int _shownMissing = -1;
        private TextMesh _price;
        private GameObject _priceIcon;

        /// <summary>Verdadeiro depois que a troca foi feita.</summary>
        public bool Done => _done;

        /// <summary>A criança está no raio e ainda não tem a habilidade desta oficina.</summary>
        public bool PlayerNear => Player != null && !Player.Abilities.Has(_ability) && PlayerWithin(InteractRadiusM);

        protected override void OnInit(Params args)
        {
            _ability = args.GetString("ability", Ability.Glide);
            _cost = args.GetInt("cost", 10);
            _currency = args.GetString("currency", "nut");

            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.8f), new Color(0.4f, 0.5f, 0.7f));
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.8f, 0.1f, 0.9f), new Color(0.75f, 0.75f, 0.8f));
            // Símbolo da habilidade: uma seta verde para cima, igual ao ícone da tarefa.
            // (Já foi uma engrenagem, mas parecia uma peça de pegar.)
            _gear = new GameObject("Sign").transform;
            _gear.SetParent(transform, false);
            _gear.localPosition = new Vector3(0f, 1.55f, 0f);
            var green = new Color(0.25f, 0.8f, 0.35f);
            Art.Cone(_gear, new Vector3(0f, 0.22f, 0f), new Vector3(0.7f, 0.45f, 0.25f), green);
            Art.Part(PrimitiveType.Cube, _gear, new Vector3(0f, -0.2f, 0f), new Vector3(0.26f, 0.45f, 0.16f), green);

            var body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.5f, 0f);
            body.size = new Vector3(1.8f, 1f, 0.9f);

            // Preço: uma porca e quantas faltam, por cima da engrenagem.
            _priceIcon = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(-0.45f, 2.25f, 0f), new Vector3(0.42f, 0.07f, 0.42f), new Color(1f, 0.8f, 0.15f));
            _priceIcon.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var label = new GameObject("Price");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0.25f, 2.25f, 0f);
            _price = label.AddComponent<TextMesh>();
            _price.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = _price.font.material;
            _price.fontSize = 64;
            _price.characterSize = 0.09f;
            _price.fontStyle = FontStyle.Bold;
            _price.anchor = TextAnchor.MiddleCenter;
            _price.color = Color.white;
        }

        public override bool Answers(string goal) => Wanted(goal) && Game.Inventory.Get(_currency) >= _cost;

        public override string NeedsFirst(string goal) =>
            Wanted(goal) && Game.Inventory.Get(_currency) < _cost ? "collect:" + _currency : null;

        private bool Wanted(string goal) =>
            !_done && Player != null && !Player.Abilities.Has(_ability) && GoalKey.Matches(goal, "ability:" + _ability);

        private void Update()
        {
            if (_done) return;
            _gear.Rotate(0f, GearSpinDegPerSec * Time.deltaTime, 0f, Space.Self);
            // De longe o preço some: o texto aparece através das paredes e só confunde.
            var missing = PlayerWithin(PriceVisibleM) ? Mathf.Max(0, _cost - Game.Inventory.Get(_currency)) : 0;
            if (missing != _shownMissing)
            {
                _shownMissing = missing;
                _price.text = missing > 0 ? missing.ToString() : "";
                _priceIcon.SetActive(missing > 0);
            }

            // Chegou perto, trocou: criança de 6 anos não precisa achar um botão para isso.
            if (!PlayerNear) { _warned = false; return; }
            if (Game.Inventory.Spend(_currency, _cost))
            {
                _done = true;
                Player.Abilities.Grant(_ability);
                Game.Audio.Play(Cue.PowerUp, transform.position);
                Game.Events.Publish(new Signal { Name = "workshop_done" });
                _gear.gameObject.SetActive(false);   // já entregou: some o símbolo
            }
            else if (!_warned)
            {
                _warned = true;
                Game.Audio.Play(Cue.UiTap, transform.position);
                Game.Events.Publish(new Signal { Name = "workshop_need" });
            }
        }
    }
}
