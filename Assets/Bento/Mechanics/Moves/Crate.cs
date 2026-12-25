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
        private const float FrameM = 0.12f;          // m de largura das ripas da caixa macia
        private const float PostM = 0.16f;           // m de lado das cantoneiras
        private const float BumpRadiusM = 1.05f;     // m do centro em que a criança esbarra na caixa
        private const float BumpStrength = 0.6f;     // força do tombinho do esbarrão

        private Balanco _wiggle;                     // balanço do desenho (só com a vida ligada)
        private bool _touching;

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
            if (Vida.On)
            {
                // Caixote de feira: miolo claro de quinas redondas, cantoneiras roliças e ripas atravessadas dos lados,
                // dentro do cubo de antes. Tudo num filho só de desenho, que tomba um pouco quando a criança esbarra.
                var visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
                var inner = Size - 0.08f;
                Art.Soft(RoundMesh.SoftBox(Vector3.one * inner, 0.07f), visual, center, wood);
                // Quatro cantoneiras roliças, como as cintas do baú: a caixa fica de quinas redondas.
                var post = RoundMesh.SoftBox(new Vector3(PostM, Size, PostM), PostM * 0.4f);
                for (var k = 0; k < 4; k++)
                    Art.Soft(post, visual, new Vector3((k % 2 == 0 ? -1f : 1f) * (Size - PostM) * 0.5f, Size * 0.5f, (k < 2 ? -1f : 1f) * (Size - PostM) * 0.5f), dark);
                // Uma ripa atravessada em cada uma das quatro faces de lado.
                for (var face = 0; face < 4; face++)
                {
                    var turn = Quaternion.Euler(0f, face * 90f, 0f);
                    var slat = Art.Soft(RoundMesh.SoftBox(new Vector3(Size * 0.95f, FrameM, 0.04f), 0.015f, 1), visual,
                        center + turn * Vector3.forward * (inner * 0.5f + 0.005f), dark);
                    slat.transform.localRotation = turn * Quaternion.Euler(0f, 0f, face % 2 == 0 ? 45f : -45f);
                }
                _wiggle = Balanco.On(visual);
            }
            else
            {
                Art.Part(PrimitiveType.Cube, transform, center, Vector3.one * Size, wood);
                Art.Part(PrimitiveType.Cube, transform, center, new Vector3(BandThickness, 0.14f, BandThickness * 0.98f), dark);
                Art.Part(PrimitiveType.Cube, transform, center, new Vector3(0.14f, BandThickness, BandThickness * 0.98f), dark);
            }
            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.center = center;
            _collider.size = Vector3.one * Size;
            _sub = Game.Events.Subscribe<ActionMove>(OnMove);
        }

        // Esbarrão: só o desenho tomba para longe da criança e volta (a caixa de verdade não sai do lugar).
        private void Update()
        {
            if (_wiggle == null || Broken || Player == null) return;
            var near = PlayerWithin(transform.position + Vector3.up * (Size * 0.5f), BumpRadiusM);
            if (near && !_touching) _wiggle.Bump(Player.Body.position, BumpStrength);
            _touching = near;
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
