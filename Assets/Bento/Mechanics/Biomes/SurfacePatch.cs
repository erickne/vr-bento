using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Mancha no chão (areia, lama, gelo, lava, caramelo): base que sabe se a criança está em cima. Com Look, a mancha
    /// tem contorno orgânico (PatchShape), entra na malha única do tipo (PatchField) e age só dentro desse contorno;
    /// sem Look (peças construídas: plataforma de recarga, gelatina) continua a lâmina retangular.
    /// </summary>
    public abstract class SurfacePatch : MechanicBehaviour
    {
        private const float SlabThickness = 0.1f;    // m, espessura da lâmina colorida sobre o chão
        private const float LiquidLift = 0.035f;     // m do líquido acima da lâmina (a onda não pode afundar nela)
        private const float FeetBelow = 0.4f;        // m abaixo do chão que ainda conta como "em cima"
        private const float FeetAbove = 0.9f;        // m acima do chão que ainda conta (pular por cima livra)

        private const float SeedScale = 0.173f;      // semente do ruído da borda a partir do lugar no mundo

        private struct Bubble { public Transform Part; public Vector2 At; public float Period; public float Offset; public float Size; }
        private readonly List<Bubble> _bubbles = new List<Bubble>();

        /// <summary>Largura (x) e comprimento (z) da mancha, em metros.</summary>
        public Vector2 Extent { get; private set; }
        private float _seed;
        private PatchField _field;

        /// <summary>Visual orgânico do tipo (cartão 92); nulo mantém a lâmina retangular.</summary>
        public virtual PatchLook Look => null;
        /// <summary>Verdadeiro se os pés da criança estão sobre a mancha neste quadro.</summary>
        public bool PlayerOn { get; private set; }

        /// <summary>Cor da lâmina.</summary>
        protected abstract Color SlabColor { get; }
        /// <summary>Tamanho padrão em células quando o nível não diz "size=".</summary>
        protected virtual Vector2 DefaultCells => new Vector2(2f, 2f);
        /// <summary>Chamado todo quadro; on diz se a criança está em cima.</summary>
        protected abstract void Tick(bool on);
        /// <summary>Enfeites extras, depois da lâmina.</summary>
        protected virtual void Decorate(Params args) { }
        /// <summary>Líquido com ondinhas por cima da lâmina (lava, lama, areia). Nulo deixa só a lâmina.</summary>
        protected virtual Material LiquidMaterial => null;
        /// <summary>Altura do topo da lâmina, em metros (onde ficam os enfeites).</summary>
        protected const float SlabTop = SlabThickness + LiquidLift;
        /// <summary>Altura da superfície onde os enfeites boiam, em metros (malha orgânica rente, lâmina antiga mais alta).</summary>
        protected float SurfaceY => _field != null ? PatchField.LiftM + 0.01f : SlabTop;

        protected override void OnInit(Params args)
        {
            Extent = BiomeArt.Size(args, DefaultCells);
            var at = transform.position;
            _seed = Mathf.Repeat(at.x * SeedScale + at.z * SeedScale * 1.7f, 97f);
            if (Look != null && Game?.LevelRoot != null)
            {
                _field = PatchField.For(Game.LevelRoot);
                _field.Add(this);
                Decorate(args);
                return;
            }
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, SlabThickness * 0.5f, 0f),
                new Vector3(Extent.x, SlabThickness, Extent.y), SlabColor);
            var liquid = LiquidMaterial;
            if (liquid != null)
            {
                // Um quadradinho por meio metro: a onda do sombreador precisa de vértices para mexer.
                var cells = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(Extent.x * 2f), 1, 24), Mathf.Clamp(Mathf.RoundToInt(Extent.y * 2f), 1, 24));
                BiomeArt.Sheet("Liquid", cells.x, cells.y, transform, new Vector3(0f, SlabThickness + LiquidLift, 0f), Extent, liquid);
            }
            Decorate(args);
        }

        private void Update()
        {
            PlayerOn = FeetOn();
            Tick(PlayerOn);
            AnimateBubbles();
        }

        private bool FeetOn() => Player != null && Covers(Player.Body.position);

        /// <summary>O ponto do mundo (pés) conta como em cima desta mancha? Mesmo contorno que o desenho.</summary>
        public bool Covers(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            if (local.y < -FeetBelow || local.y > FeetAbove) return false;
            if (_field != null) return _field.Covers(this, world);
            return Mathf.Abs(local.x) <= Extent.x * 0.5f && Mathf.Abs(local.z) <= Extent.y * 0.5f;
        }

        /// <summary>Distância com sinal do ponto ao contorno só desta mancha, em metros (negativa dentro).</summary>
        public float OwnDistance(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            if (Look == null)
            {
                var qx = Mathf.Abs(local.x) - Extent.x * 0.5f; var qz = Mathf.Abs(local.z) - Extent.y * 0.5f;
                return Mathf.Max(qx, qz);
            }
            return PatchShape.Distance(new Vector2(local.x, local.z), Extent * 0.5f, _seed);
        }

        /// <summary>Distância local (x, z) ao contorno desta mancha, em metros.</summary>
        protected float LocalDistance(Vector2 local) =>
            Look == null ? Mathf.Max(Mathf.Abs(local.x) - Extent.x * 0.5f, Mathf.Abs(local.y) - Extent.y * 0.5f)
                         : PatchShape.Distance(local, Extent * 0.5f, _seed);

        /// <summary>Puxa um ponto local para o meio até ficar margin metros dentro do contorno (enfeites não saem da mancha).</summary>
        protected Vector2 Inset(Vector2 local, float margin)
        {
            for (var i = 0; i < 40 && LocalDistance(local) > -margin; i++) local *= 0.93f;
            return local;
        }

        /// <summary>Ponto na direção dir (local, x e z) a inside metros para dentro da borda.</summary>
        protected Vector2 OnRim(Vector2 dir, float inside)
        {
            dir = dir.normalized;
            var r = 0f;
            var far = Mathf.Max(Extent.x, Extent.y);
            while (r < far && LocalDistance(dir * (r + 0.05f)) < -inside) r += 0.05f;
            return dir * r;
        }

        private void OnDestroy()
        {
            if (_field != null) _field.Remove(this);
        }

        /// <summary>Bolhas que crescem, estouram e recomeçam em pontos fixos da mancha.</summary>
        protected void AddBubbles(int count, float size, Color color, float period)
        {
            for (var i = 0; i < count; i++)
            {
                // Posições espalhadas sem sorteio: o mesmo nível sempre desenha igual.
                var u = Mathf.Repeat(0.37f + i * 0.618f, 1f) - 0.5f;
                var v = Mathf.Repeat(0.11f + i * 0.382f, 1f) - 0.5f;
                var part = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.01f, color).transform;
                _bubbles.Add(new Bubble
                {
                    Part = part, At = Inset(new Vector2(u * (Extent.x - size), v * (Extent.y - size)), size * 0.6f + 0.25f),
                    Period = period * (0.8f + 0.4f * Mathf.Repeat(i * 0.31f, 1f)), Offset = i * 0.173f, Size = size,
                });
            }
        }

        private void AnimateBubbles()
        {
            foreach (var b in _bubbles)
            {
                var f = Mathf.Repeat(Time.time / b.Period + b.Offset, 1f);
                var s = b.Size * Mathf.Sin(f * Mathf.PI);
                b.Part.localScale = new Vector3(s, s * 0.8f, s);
                b.Part.localPosition = new Vector3(b.At.x, (_field != null ? PatchField.LiftM : SlabThickness) + s * 0.25f, b.At.y);
            }
        }
    }
}
