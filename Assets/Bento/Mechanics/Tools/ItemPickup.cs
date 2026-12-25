using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Peça de achar um item do cinto (mochila a jato ou arma de brinquedo): o ícone do item girando num pedestal.
    /// Pegar põe o item no cinto (fica no save) e já na mão. Quem já tem não vê nada. Args: id (jetpack, icegun,
    /// magnet, boomerang, paint, blower). Meta: "item:&lt;id&gt;".
    /// </summary>
    public sealed class ItemPickup : MechanicBehaviour
    {
        private const float IconHeightM = 1.2f;
        private const float IconSizeM = 0.9f;
        private const float PickupRadiusM = 1.2f;
        private const float SpinDegPerSec = 70f;
        private const float BobM = 0.12f;

        private string _item;
        private Transform _visual, _icon;
        private bool _gone;

        /// <summary>O item que esta peça dá.</summary>
        public string Item => _item;
        /// <summary>Já foi pega (ou a criança já tinha).</summary>
        public bool Gone => _gone;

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
            _icon = new GameObject("Icon").transform;
            _icon.SetParent(_visual, false);
            _icon.localPosition = Vector3.up * IconHeightM;
            var sprite = _icon.gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Icons.Get(Game.Items.IconOf(_item));
            var px = sprite.sprite != null ? sprite.sprite.bounds.size.x : 1f;
            _icon.localScale = Vector3.one * (IconSizeM / Mathf.Max(0.01f, px));
            if (Game.Items.Owns(_item)) Vanish();
        }

        private void Update()
        {
            if (_gone) return;
            if (Game.Items.Owns(_item)) { Vanish(); return; }
            _icon.Rotate(0f, SpinDegPerSec * Time.deltaTime, 0f, Space.Self);
            _icon.localPosition = Vector3.up * (IconHeightM + Mathf.Sin(Time.time * 2f) * BobM);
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
    }
}
