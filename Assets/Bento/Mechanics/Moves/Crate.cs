using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Caixa de madeira que quebra com barrigada ou arrancada por perto e solta o que guarda.</summary>
    public sealed class Crate : MechanicBehaviour
    {
        private const float Size = 1f;               // m de lado
        private const float BreakRadius = 1.8f;      // m do centro da caixa até onde o movimento foi feito
        private const float BandThickness = 1.04f;   // m, as tiras da caixa saem um pouco da madeira

        private string _drop = "nut";
        private int _amount = 3;
        private BoxCollider _collider;
        private System.IDisposable _sub;

        /// <summary>Já foi quebrada.</summary>
        public bool Broken { get; private set; }

        protected override void OnInit(Params args)
        {
            _drop = args.GetString("drop", "nut");
            _amount = Mathf.Max(1, args.GetInt("amount", 3));
            var wood = new Color(0.72f, 0.5f, 0.25f);
            var dark = new Color(0.45f, 0.29f, 0.13f);
            var center = new Vector3(0f, Size * 0.5f, 0f);
            Art.Part(PrimitiveType.Cube, transform, center, Vector3.one * Size, wood);
            Art.Part(PrimitiveType.Cube, transform, center, new Vector3(BandThickness, 0.14f, BandThickness * 0.98f), dark);
            Art.Part(PrimitiveType.Cube, transform, center, new Vector3(0.14f, BandThickness, BandThickness * 0.98f), dark);
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.center = center;
            _collider.size = Vector3.one * Size;
            _sub = Game.Events.Subscribe<ActionMove>(OnMove);
        }

        private void OnMove(ActionMove move)
        {
            if (Broken || (move.Kind != "pound" && move.Kind != "dash" && move.Kind != "slide")) return;
            var center = transform.position + Vector3.up * (Size * 0.5f);
            if ((move.Position - center).sqrMagnitude > BreakRadius * BreakRadius) return;

            Broken = true;
            _sub?.Dispose();
            _collider.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            Game.Events.Publish(new Collected { Kind = _drop, Amount = _amount, Position = center });
            Game.Audio.Play(Cue.PowerUp, center);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
