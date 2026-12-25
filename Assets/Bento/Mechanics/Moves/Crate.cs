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
        private const float FrameM = 0.12f;          // m de altura das cintas da moldura da caixa macia
        private const float PostM = 0.17f;           // m de grossura das cantoneiras roliças
        private const float PlankM = 0.88f;          // m de lado do miolo de tábuas
        private const float RailM = 0.94f;           // m de lado das cintas (3 cm para fora das tábuas)
        private const float RailTopM = 0.98f;        // m de altura do topo da cinta de cima
        private const float LidTopM = 0.99f;         // m de altura da tampa (1 cm acima da cinta)
        private const float PlankBottomM = 0.02f;    // m do chão ao pé das tábuas (escondido pela cinta)
        private const float GapM = 0.03f;            // m de largura das frestas entre as tábuas
        private const float GapOutM = 0.01f;         // m que a fresta sai da tábua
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
            var frame = new Color(0.34f, 0.2f, 0.09f);   // moldura da caixa macia: mais escura que as tiras de antes
            var center = new Vector3(0f, Size * 0.5f, 0f);
            if (Vida.On)
            {
                // Caixote de feira, dentro do cubo de antes: tábuas claras com as frestas à mostra, moldura escura em
                // cima e embaixo e quatro cantoneiras roliças. Tudo num filho só de desenho, que tomba um pouco quando
                // a criança esbarra; as peças paradas viram uma malha por cor.
                var visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
                // Miolo de tábuas: passa 1 cm da moldura de cima e vira a tampa clara.
                Art.Soft(RoundMesh.SoftBox(new Vector3(PlankM, LidTopM - PlankBottomM, PlankM), 0.03f, 1), visual,
                    new Vector3(0f, (LidTopM + PlankBottomM) * 0.5f, 0f), wood);
                // Moldura: uma cinta embaixo e outra em cima, mais largas que as tábuas (aparecem nas quatro faces).
                var rail = RoundMesh.SoftBox(new Vector3(RailM, FrameM, RailM), 0.03f, 1);
                Art.Soft(rail, visual, new Vector3(0f, FrameM * 0.5f, 0f), frame);
                Art.Soft(rail, visual, new Vector3(0f, RailTopM - FrameM * 0.5f, 0f), frame);
                // Frestas entre as tábuas: fitas escuras 1 cm para fora, duas em volta dos lados (três tábuas por face).
                var gap = RoundMesh.SoftBox(new Vector3(PlankM + GapOutM * 2f, GapM, PlankM + GapOutM * 2f), 0.01f, 1);
                var open = RailTopM - FrameM * 2f;   // m de tábua à mostra entre as duas cintas
                for (var k = 1; k <= 2; k++) Art.Soft(gap, visual, new Vector3(0f, FrameM + open * k / 3f, 0f), frame);
                // E duas na tampa, no mesmo passo.
                var lidGap = RoundMesh.SoftBox(new Vector3(GapM, 0.02f, PlankM - 0.06f), 0.01f, 1);
                for (var k = -1; k <= 1; k += 2) Art.Soft(lidGap, visual, new Vector3(k * PlankM / 6f, Size - 0.011f, 0f), frame);
                // Cantoneiras roliças de ponta arredondada (torno de 8 lados, sem fundo: ninguém vê o pé).
                var r = PostM * 0.5f;
                var post = RoundMesh.Lathe(new[] { new Vector2(r, 0f), new Vector2(r, Size - 0.04f), new Vector2(r * 0.7f, Size), new Vector2(0f, Size) }, 8);
                for (var k = 0; k < 4; k++)
                    Art.Soft(post, visual, new Vector3((k % 2 == 0 ? -1f : 1f) * (Size * 0.5f - r), 0f, (k < 2 ? -1f : 1f) * (Size * 0.5f - r)), frame);
                Art.Merge(visual, "crate102");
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
