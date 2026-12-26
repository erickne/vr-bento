using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Peça de achar um item do cinto (mochila a jato ou arma de brinquedo): o ícone do item girando num pedestal.
    /// Pegar põe o item no cinto (fica no save) e já na mão. Quem já tem não vê nada. Args: id (jetpack, icegun,
    /// magnet, boomerang, paint, blower). Meta: "item:&lt;id&gt;".
    /// Cartão 106: o pai não achava a mochila. Agora tem coluna de luz (vista de longe), seta pulando em cima e,
    /// na primeira vez que a criança chega perto, o Bipe mostra o ícone do item no balão (sinal "itemhint:&lt;id&gt;").
    /// </summary>
    public sealed class ItemPickup : MechanicBehaviour
    {
        /// <summary>Começo do nome do sinal publicado quando a criança chega perto pela primeira vez.</summary>
        public const string HintSignalPrefix = "itemhint:";

        private const float IconHeightM = 1.6f;
        private const float IconSizeM = 1.3f;          // maior lado do modelo (era 0,9 m: pequeno demais de longe)
        private const float PickupRadiusM = 1.4f;
        private const float SpinDegPerSec = 70f;
        private const float BobM = 0.15f;
        private const float PulseHz = 1.2f;            // o ícone "respira" para chamar o olho
        private const float PulseAmount = 0.1f;
        private const float BeamHeightM = 12f;         // coluna de luz: aparece por cima de muro e árvore baixa
        private const float BeamRadiusM = 0.75f;
        private const float ArrowAboveIconM = 1.3f;    // seta amarela apontando para baixo, em cima do ícone
        private const float ArrowBobM = 0.3f;
        private const float ArrowBobHz = 1.4f;
        /// <summary>Distância (m) em que o Bipe avisa pela primeira vez.</summary>
        public const float HintRadiusM = 20f;
        private static readonly Color BeamColor = new Color(1f, 0.9f, 0.45f, 0.28f);
        private static readonly Color ArrowColor = new Color(1f, 0.85f, 0.1f);
        private static readonly Color HaloColor = new Color(1f, 0.92f, 0.5f);
        private static Material _beamMaterial;

        private string _item;
        private Transform _visual, _icon, _arrow, _beam;
        private bool _gone;
        private bool _hinted;
        private float _iconScale = 1f;

        /// <summary>O item que esta peça dá.</summary>
        public string Item => _item;
        /// <summary>Já foi pega (ou a criança já tinha).</summary>
        public bool Gone => _gone;
        /// <summary>O Bipe já foi avisado (a criança chegou perto uma vez).</summary>
        public bool Hinted => _hinted;
        /// <summary>A coluna de luz e a seta estão à vista.</summary>
        public bool BeaconShown => !_gone && _beam != null && _beam.gameObject.activeInHierarchy && _arrow.gameObject.activeInHierarchy;
        /// <summary>Tamanho do ícone em metros (para testes de "dá para ver").</summary>
        public float IconSize => IconSizeM;

        public override bool Answers(string goal) => !_gone && GoalKey.Matches(goal, "item:" + _item);

        protected override void OnInit(Params args)
        {
            _item = args.GetString("id", JetpackTool.Name);
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            if (Vida.On) PecaMesh.Pedestal(_visual, 0.45f, 0.43f, new Color(0.55f, 0.55f, 0.62f), new Color(1f, 0.85f, 0.2f));
            else
            {
                Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.2f, 0.8f), new Color(0.55f, 0.55f, 0.62f));
                Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(0f, 0.41f, 0f), new Vector3(0.9f, 0.02f, 0.9f), new Color(1f, 0.85f, 0.2f));
            }
            // Aro dourado no chão em volta do pedestal: "aqui tem coisa".
            Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(0f, 0.03f, 0f), new Vector3(2.2f, 0.02f, 2.2f), HaloColor);
            _beam = Beam(_visual);
            _icon = new GameObject("Icon").transform;
            _icon.SetParent(_visual, false);
            _icon.localPosition = Vector3.up * IconHeightM;
            // O item de verdade, em 3D, girando: o mesmo corpo que ele tem na mão. Só cai no ícone chato se o item não tem modelo.
            if (ItemModels.Build(_item, _icon, IconSizeM) == null)
            {
                var sprite = _icon.gameObject.AddComponent<SpriteRenderer>();
                sprite.sprite = Icons.Get(Game.Items.IconOf(_item));
                var px = sprite.sprite != null ? sprite.sprite.bounds.size.x : 1f;
                _iconScale = IconSizeM / Mathf.Max(0.01f, px);
            }
            _icon.localScale = Vector3.one * _iconScale;
            _arrow = Arrow(_visual);
            if (Game.Items.Owns(_item)) Vanish();
        }

        private void Update()
        {
            if (_gone) return;
            if (Game.Items.Owns(_item)) { Vanish(); return; }
            var t = Time.time;
            _icon.Rotate(0f, SpinDegPerSec * Time.deltaTime, 0f, Space.Self);
            _icon.localPosition = Vector3.up * (IconHeightM + Mathf.Sin(t * 2f) * BobM);
            _icon.localScale = Vector3.one * (_iconScale * (1f + PulseAmount * Mathf.Sin(t * PulseHz * Mathf.PI * 2f)));
            _arrow.localPosition = Vector3.up * (IconHeightM + ArrowAboveIconM + Mathf.Abs(Mathf.Sin(t * ArrowBobHz * Mathf.PI)) * ArrowBobM);
            if (!_hinted && PlayerWithin(_icon.position, HintRadiusM))
            {
                // Uma vez por fase: o Bipe mostra o ícone do item e pia; a seta e a luz já estão lá.
                _hinted = true;
                Game.Events.Publish(new Signal { Name = HintSignalPrefix + _item });
            }
            if (!PlayerWithin(_icon.position, PickupRadiusM)) return;
            Game.Items.Give(_item);
            Game.Items.Select(_item);
            Game.Audio.Play(Cue.PowerUp, transform.position);
            Sparkle.Play(transform.parent, _icon.position, 14);
            Vanish();
        }

        private void Vanish()
        {
            _gone = true;
            _visual.gameObject.SetActive(false);
        }

        // Coluna de luz macia, sem sombra e sem colisor (o mesmo material das partículas, transparente).
        private static Transform Beam(Transform parent)
        {
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.name = "Beam";
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = new Vector3(0f, BeamHeightM * 0.5f, 0f);
            beam.transform.localScale = new Vector3(BeamRadiusM * 2f, BeamHeightM * 0.5f, BeamRadiusM * 2f);
            var renderer = beam.GetComponent<MeshRenderer>();
            if (_beamMaterial == null) _beamMaterial = new Material(Ambient.ParticleMaterial()) { name = "ItemBeam", color = BeamColor };
            renderer.sharedMaterial = _beamMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return beam.transform;
        }

        // Seta grande de ponta para baixo, como a do guia: cone virado e um cabo.
        private static Transform Arrow(Transform parent)
        {
            var arrow = new GameObject("Arrow").transform;
            arrow.SetParent(parent, false);
            var head = Art.Cone(arrow, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.55f, 0.75f), ArrowColor);
            head.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, arrow, new Vector3(0f, 0.85f, 0f), new Vector3(0.3f, 0.3f, 0.3f), ArrowColor);
            return arrow;
        }
    }
}
