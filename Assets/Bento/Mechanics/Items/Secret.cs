using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Baú-presente escondido com um item de personalização: ao encostar, o item vira da criança.</summary>
    public sealed class Secret : MechanicBehaviour
    {
        private const float PickupRadiusM = 1.1f;
        private const float SpinDegPerSec = 40f;
        private const float MiniScale = 0.7f;
        private const float MiniHeightM = 1f;
        private const float BobAmplitudeM = 0.08f;
        private const float BobSpeedHz = 0.5f;
        private static readonly Color Ghost = new Color(0.62f, 0.62f, 0.66f, 0.45f);

        private Transform _visual;
        private Transform _mini;
        private string _id;
        private bool _owned;

        /// <summary>Verdadeiro depois que a criança pegou o item.</summary>
        public bool Found { get; private set; }

        protected override void OnInit(Params args)
        {
            _id = args.GetString("id", "");
            var item = CosmeticCatalog.Find(_id);
            _owned = Game.Inventory.Get(Wardrobe.SkinKey(_id)) > 0;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            var box = _owned ? Ghost : new Color(0.9f, 0.25f, 0.45f);
            var ribbon = _owned ? Ghost : new Color(1f, 0.85f, 0.2f);
            Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.5f), box);
            Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.44f, 0f), new Vector3(0.56f, 0.1f, 0.56f), box);
            Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.52f), ribbon);
            Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.25f, 0f), new Vector3(0.52f, 0.5f, 0.1f), ribbon);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.55f, 0f), new Vector3(0.2f, 0.12f, 0.2f), ribbon);

            if (item?.Build != null)
            {
                _mini = new GameObject("Mini").transform;
                _mini.SetParent(_visual, false);
                _mini.localPosition = Vector3.up * MiniHeightM;
                _mini.localScale = Vector3.one * MiniScale;
                item.Build(_mini);
                // Item já achado: tudo cinza e apagado.
                if (_owned)
                    foreach (var r in _mini.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Art.Paint(Ghost);
            }
            else if (item == null)
            {
                Debug.LogWarning($"Bento: secret com id desconhecido '{_id}'.");
            }
        }

        private void Update()
        {
            if (Found || _owned) { if (!Found) Spin(); return; }
            Spin();
            if (!PlayerWithin(transform.position + Vector3.up * 0.4f, PickupRadiusM)) return;
            Found = true;
            Game.Events.Publish(new SecretFound { Id = _id, Position = transform.position });
            Game.Audio.Play(Cue.SecretFound, transform.position);
            Burst.Play(Game.LevelRoot, transform.position + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.3f), 14, 3f, 0.7f);
            gameObject.SetActive(false);
        }

        private void Spin()
        {
            _visual.Rotate(0f, SpinDegPerSec * Time.deltaTime, 0f, Space.Self);
            if (_mini != null)
                _mini.localPosition = Vector3.up * (MiniHeightM + Mathf.Sin(Time.time * BobSpeedHz * Mathf.PI * 2f) * BobAmplitudeM);
        }
    }
}
