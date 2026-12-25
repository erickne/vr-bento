using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Baú-presente escondido com um item de personalização: ao encostar, o item vira da criança.
    /// Com signal=nome o presente é prêmio: só aparece (com festa) quando o sinal chega.
    /// </summary>
    public sealed class Secret : MechanicBehaviour
    {
        private const float PickupRadiusM = 1.1f;
        private const float SpinDegPerSec = 40f;
        private const float MiniScale = 0.7f;
        private const float MiniHeightM = 1f;
        private const float BobAmplitudeM = 0.08f;
        private const float BobSpeedHz = 0.5f;
        private static readonly Color Ghost = new Color(0.62f, 0.62f, 0.66f, 0.45f);

        private const float HopRadiusM = 4f;      // m: mais perto que isto o presente dá pulinhos
        private const float HopEveryS = 1.5f;     // s entre um pulinho e outro
        private const float HopStrength = 0.7f;

        private Transform _visual;
        private Transform _mini;
        private Balanco _hop;
        private float _hopIn;
        private string _id;
        private bool _owned;
        private System.IDisposable _sub;

        /// <summary>Falso enquanto o presente espera o sinal dele (signal=nome): não aparece nem pode ser pego.</summary>
        public bool Shown => _visual.gameObject.activeSelf;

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
            if (Vida.On) BuildSoft(box, ribbon);
            else
            {
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.5f), box);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.44f, 0f), new Vector3(0.56f, 0.1f, 0.56f), box);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.52f), ribbon);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, 0.25f, 0f), new Vector3(0.52f, 0.5f, 0.1f), ribbon);
                Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.55f, 0f), new Vector3(0.2f, 0.12f, 0.2f), ribbon);
            }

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

            var signal = args.GetString("signal", "");
            if (signal == "") return;
            _visual.gameObject.SetActive(false);
            _sub = Game.Events.Subscribe<Signal>(e =>
            {
                if (e.Name != signal || Shown) return;
                _visual.gameObject.SetActive(true);
                Game.Audio.Play(Cue.Chime, transform.position);
                Burst.Play(Game.LevelRoot, transform.position + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.3f), 14, 3f, 0.7f);
            });
        }

        private void OnDestroy() => _sub?.Dispose();

        // Presente de quinas macias com laço de duas voltas (cartão 100). A caixa fica num filho para o Balanco
        // amassar sem brigar com o giro do _visual.
        private void BuildSoft(Color box, Color ribbon)
        {
            var body = new GameObject("Box").transform;
            body.SetParent(_visual, false);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.5f, 0.4f, 0.5f), 0.07f), body, new Vector3(0f, 0.2f, 0f), box);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.58f, 0.12f, 0.58f), 0.05f), body, new Vector3(0f, 0.44f, 0f), box);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.12f, 0.5f, 0.6f), 0.03f), body, new Vector3(0f, 0.255f, 0f), ribbon);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.6f, 0.5f, 0.12f), 0.03f), body, new Vector3(0f, 0.255f, 0f), ribbon);
            for (var side = -1; side <= 1; side += 2)
            {
                var loop = Art.Soft(RoundMesh.Torus(0.075f, 0.028f, 10, 6), body, new Vector3(side * 0.085f, 0.57f, 0f), ribbon);
                loop.transform.localRotation = Quaternion.Euler(0f, 0f, side * -55f) * Quaternion.Euler(90f, 0f, 0f);
            }
            Art.Soft(RoundMesh.Dome(0.055f, 0.07f), body, new Vector3(0f, 0.5f, 0f), ribbon);
            if (!_owned) _hop = Balanco.On(body);
        }

        // Presente por pegar dá pulinhos quando a criança está por perto: chama sem precisar de texto.
        private void Hop()
        {
            if (_hop == null || !PlayerWithin(HopRadiusM)) return;
            _hopIn -= Time.deltaTime;
            if (_hopIn > 0f) return;
            _hopIn = HopEveryS;
            _hop.Squash(HopStrength);
        }

        private void Update()
        {
            if (!Shown) return;
            if (Found || _owned) { if (!Found) Spin(); return; }
            Spin();
            Hop();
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
