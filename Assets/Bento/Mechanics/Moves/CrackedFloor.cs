using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Laje rachada: só cede a uma barrigada em cima dela; depois some e deixa passar.</summary>
    public sealed class CrackedFloor : MechanicBehaviour
    {
        private const float Thickness = 0.3f;        // m, o topo da laje fica no y da peça
        private const float EdgeSlack = 0.25f;       // m de folga na borda: o corpo da criança tem largura
        private const float ReachAbove = 1f;         // m acima da laje em que a barrigada ainda conta
        private const float ReachBelow = 0.5f;       // m abaixo do topo

        private Vector2 _half;
        private BoxCollider _collider;
        private System.IDisposable _sub;

        /// <summary>Já quebrou.</summary>
        public bool Broken { get; private set; }

        protected override void OnInit(Params args)
        {
            var size = new Vector3(args.GetFloat("w", 2f), Thickness, args.GetFloat("d", 2f));
            _half = new Vector2(size.x, size.z) * 0.5f;
            var center = new Vector3(0f, -Thickness * 0.5f, 0f);
            Art.Part(PrimitiveType.Cube, transform, center, size, new Color(0.62f, 0.58f, 0.52f));
            // Rachaduras: duas tiras escuras finas no topo.
            var crack = new Color(0.22f, 0.2f, 0.18f);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.005f, 0f), new Vector3(size.x * 0.9f, 0.01f, 0.08f), crack);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.005f, 0f), new Vector3(0.08f, 0.01f, size.z * 0.9f), crack);
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.center = center;
            _collider.size = size;
            _sub = Game.Events.Subscribe<ActionMove>(OnMove);
        }

        private void OnMove(ActionMove move)
        {
            if (Broken || move.Kind != "pound") return;
            var local = transform.InverseTransformPoint(move.Position);
            if (Mathf.Abs(local.x) > _half.x + EdgeSlack || Mathf.Abs(local.z) > _half.y + EdgeSlack) return;
            if (local.y > ReachAbove || local.y < -ReachBelow) return;

            Broken = true;
            _sub?.Dispose();
            _collider.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            Game.Audio.Play(Cue.PowerUp, transform.position);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
