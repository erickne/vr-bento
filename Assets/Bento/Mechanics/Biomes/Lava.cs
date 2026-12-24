using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Poça ou rio de lava que borbulha: encostar manda a criança de volta ao ponto seguro.</summary>
    public sealed class Lava : SurfacePatch
    {
        private const float RespawnCooldown = 1f;    // s sem repetir o respawn
        private const float CrustDrift = 0.25f;      // m/s das placas escuras boiando
        private const float BloopSeconds = 1.4f;     // s entre dois "blup" quando a criança está perto
        private const float HearMeters = 9f;         // m até onde se ouve o borbulhar
        private const float GlowMetersPerCell = 2.5f; // m de luz por metro de lado (no escuro)

        private const int MaxBubbles = 8;            // bolhas que incham e estouram
        private const float BubbleSeconds = 1.6f;    // s de uma bolha, do nascer ao estouro
        private const int VeinCount = 5;             // veios claros que correm devagar
        private const int VeinSegments = 6;          // pedaços retos de cada veio
        private const float VeinFlow = 0.12f;        // m/s que os veios andam
        private const float RimWidth = 0.08f;         // m da borda quente onde a lava encosta no chão
        private const float HeatWidth = 0.9f;        // m do brilho quente no chão em volta
        private const int SmokeMax = 10;             // fumaça (pouca: iPad)

        private static readonly Color Hot = new Color(0.98f, 0.3f, 0.04f);     // corpo da lava
        private static readonly Color Deep = new Color(0.42f, 0.04f, 0.01f);  // vales escuros
        private static readonly Color Rim = new Color(1f, 0.78f, 0.25f);      // borda e veios, amarelo quente
        private static readonly Color Crust = new Color(0.16f, 0.07f, 0.06f); // placa esfriada
        private static readonly Color CrustEdge = new Color(1f, 0.55f, 0.12f);
        private static readonly Color BubbleColor = new Color(1f, 0.5f, 0.1f);
        private static readonly Color Ember = new Color(1f, 0.7f, 0.25f, 0.9f);
        private static readonly Color HeatColor = new Color(1f, 0.4f, 0.08f, 0.16f);
        private static readonly Color Smoke = new Color(0.3f, 0.27f, 0.27f, 0.35f);

        private float _cooldown;
        private float _bloop;
        private Transform[] _rafts;
        private Vector2[] _raftHome;
        private Transform[] _veins;
        private Vector2[] _veinHome;
        private Transform[] _bubbles;
        private Vector2[] _bubbleAt;
        private float[] _bubbleLast;
        private ParticleSystem _pops;

        protected override Color SlabColor => new Color(0.3f, 0.06f, 0.03f);
        protected override Material LiquidMaterial
        {
            get
            {
                var m = BiomeArt.Liquid("lava", Hot, Deep, Rim, 1f, 0.25f, 0f, 0.03f);
                m.SetFloat("_FoamWidth", 0.36f); // borda quente larga junto do chão
                m.SetFloat("_Foam", 1f);
                return m;
            }
        }

        protected override void Decorate(Params args)
        {
            var area = Extent.x * Extent.y;
            Game.Audio.Loop("lavapool", transform, 0.8f);
            HotEdges();
            Veins();
            Rafts(Mathf.Clamp(Mathf.RoundToInt(area / 3f), 2, 10));
            Bubbles(Mathf.Clamp(Mathf.RoundToInt(area / 2f), 3, MaxBubbles));
            // Brasas que sobem e somem, e um fio de fumaça.
            var embers = BiomeArt.Particles(transform, new Vector3(0f, SlabTop + 0.05f, 0f), Ember, 0.1f, 1.6f, Mathf.Clamp(area * 1.2f, 3f, 14f),
                new Vector3(0.2f, 1.3f, 0.2f), Mathf.Min(Extent.x, Extent.y) * 0.45f);
            Boxed(embers);
            var smoke = BiomeArt.Particles(transform, new Vector3(0f, SlabTop + 0.2f, 0f), Smoke, 0.35f, 3.5f, Mathf.Clamp(area * 0.3f, 1f, 3f),
                new Vector3(0.15f, 0.5f, 0.15f), Mathf.Min(Extent.x, Extent.y) * 0.4f, 0f, SmokeMax);
            Boxed(smoke);
            _pops = BiomeArt.Particles(transform, Vector3.zero, Rim, 0.08f, 0.6f, 0f, new Vector3(1.2f, 2.2f, 1.2f), 0.05f, 9f, 30);
            // Luz quente no escuro (só faz diferença nos níveis de noite e caverna).
            var glow = new GameObject("Glow").AddComponent<GlowSource>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            glow.As(GlowSource.LavaTint, 0.35f);
            glow.Radius = Mathf.Clamp(Mathf.Max(Extent.x, Extent.y) * GlowMetersPerCell * 0.5f, 3f, 9f);
        }

        private void Boxed(ParticleSystem ps)
        {
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(Extent.x * 0.9f, 0.01f, Extent.y * 0.9f);
        }

        // Borda amarela onde a lava encosta no chão e, por fora, o chão avermelhado pelo calor.
        private void HotEdges()
        {
            float hx = Extent.x * 0.5f, hz = Extent.y * 0.5f;
            void Strip(Vector3 at, Vector3 size, Color color, bool mist)
            {
                var go = BiomeArt.NoShadow(Art.Part(PrimitiveType.Cube, transform, at, size, color));
                if (mist) go.GetComponent<Renderer>().sharedMaterial = BiomeArt.Mist(color);
                else BiomeArt.Glowing(go);
            }
            var y = SlabTop * 0.5f;
            Strip(new Vector3(0f, y, hz), new Vector3(Extent.x + RimWidth * 2f, SlabTop + 0.02f, RimWidth), Rim, false);
            Strip(new Vector3(0f, y, -hz), new Vector3(Extent.x + RimWidth * 2f, SlabTop + 0.02f, RimWidth), Rim, false);
            Strip(new Vector3(hx, y, 0f), new Vector3(RimWidth, SlabTop + 0.02f, Extent.y), Rim, false);
            Strip(new Vector3(-hx, y, 0f), new Vector3(RimWidth, SlabTop + 0.02f, Extent.y), Rim, false);
            // Duas faixas sobrepostas: mais forte junto da borda, sumindo para fora.
            foreach (var w in new[] { HeatWidth * 0.45f, HeatWidth })
            {
                Strip(new Vector3(0f, 0.01f, hz + w * 0.5f), new Vector3(Extent.x + w * 2f, 0.01f, w), HeatColor, true);
                Strip(new Vector3(0f, 0.01f, -hz - w * 0.5f), new Vector3(Extent.x + w * 2f, 0.01f, w), HeatColor, true);
                Strip(new Vector3(hx + w * 0.5f, 0.01f, 0f), new Vector3(w, 0.01f, Extent.y), HeatColor, true);
                Strip(new Vector3(-hx - w * 0.5f, 0.01f, 0f), new Vector3(w, 0.01f, Extent.y), HeatColor, true);
            }
        }

        // Veios claros em zigue-zague, que correm devagar pela lava (a lava anda).
        private void Veins()
        {
            _veins = new Transform[VeinCount];
            _veinHome = new Vector2[VeinCount];
            for (var i = 0; i < VeinCount; i++)
            {
                var vein = new GameObject("Vein").transform;
                vein.SetParent(transform, false);
                var len = Mathf.Min(Extent.y * 0.5f, 1.6f);
                var seg = len / VeinSegments;
                var p = Vector3.zero;
                for (var k = 0; k < VeinSegments; k++)
                {
                    var angle = Mathf.Sin(i * 2.1f + k * 1.7f) * 40f;
                    var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    var piece = BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, vein, p + dir * seg * 0.5f, new Vector3(0.06f + 0.03f * Mathf.Repeat(k * 0.37f, 1f), 0.012f, seg * 1.1f), Rim));
                    piece.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                    p += dir * seg;
                }
                _veinHome[i] = new Vector2((Mathf.Repeat(0.15f + i * 0.618f, 1f) - 0.5f) * Extent.x * 0.75f, Mathf.Repeat(i * 0.37f, 1f));
                _veins[i] = vein;
            }
        }

        // Placas de crosta escura com a borda acesa: boiam devagar e mostram que é líquido.
        private void Rafts(int count)
        {
            _rafts = new Transform[count];
            _raftHome = new Vector2[count];
            for (var i = 0; i < count; i++)
            {
                var u = Mathf.Repeat(0.71f + i * 0.618f, 1f) - 0.5f;
                var v = Mathf.Repeat(0.23f + i * 0.382f, 1f) - 0.5f;
                _raftHome[i] = new Vector2(u * Extent.x * 0.7f, v * Extent.y * 0.7f);
                var size = 0.4f + 0.3f * Mathf.Repeat(i * 0.47f, 1f);
                var raft = new GameObject("Crust").transform;
                raft.SetParent(transform, false);
                // Placa torta: três lascas escuras sobre um halo aceso um pouco maior.
                for (var k = 0; k < 3; k++)
                {
                    var off = new Vector3((k - 1) * size * 0.35f, 0f, Mathf.Sin(i + k * 2.3f) * size * 0.18f);
                    var s = size * (0.9f - 0.15f * k);
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Sphere, raft, off + new Vector3(0f, -0.01f, 0f), new Vector3(s * 1.18f, 0.02f, s * 0.95f), CrustEdge));
                    Art.Part(PrimitiveType.Sphere, raft, off + new Vector3(0f, 0.008f, 0f), new Vector3(s, 0.035f, s * 0.78f), Crust);
                }
                var crack = BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, raft, new Vector3(0f, 0.032f, 0f), new Vector3(size * 0.9f, 0.006f, 0.035f), CrustEdge));
                crack.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
                raft.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                _rafts[i] = raft;
            }
        }

        // Bolhas que incham devagar e estouram soltando faíscas.
        private void Bubbles(int count)
        {
            _bubbles = new Transform[count];
            _bubbleAt = new Vector2[count];
            _bubbleLast = new float[count];
            for (var i = 0; i < count; i++)
            {
                var u = Mathf.Repeat(0.37f + i * 0.618f, 1f) - 0.5f;
                var v = Mathf.Repeat(0.11f + i * 0.382f, 1f) - 0.5f;
                _bubbleAt[i] = new Vector2(u * (Extent.x - 0.5f), v * (Extent.y - 0.5f));
                _bubbles[i] = BiomeArt.Glowing(Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.01f, BubbleColor)).transform;
                _bubbleLast[i] = 0f;
            }
        }

        private void AnimateLava()
        {
            var t = Time.time;
            for (var i = 0; i < _veins.Length; i++)
            {
                var f = Mathf.Repeat(_veinHome[i].y + t * VeinFlow / Mathf.Max(1f, Extent.y), 1f);
                var len = Mathf.Min(Extent.y * 0.5f, 1.6f);
                var z = -Extent.y * 0.5f + f * Mathf.Max(0.01f, Extent.y - len);
                _veins[i].localPosition = new Vector3(_veinHome[i].x + Mathf.Sin(t * 0.3f + i) * 0.1f, SlabTop + 0.045f, z);
            }
            for (var i = 0; i < _bubbles.Length; i++)
            {
                var period = BubbleSeconds * (0.8f + 0.5f * Mathf.Repeat(i * 0.31f, 1f));
                var f = Mathf.Repeat(t / period + i * 0.173f, 1f);
                var s = 0.45f * BiomeArt.Smooth(f / 0.9f) * (f < 0.9f ? 1f : 0f);
                _bubbles[i].localScale = new Vector3(s, s * 0.7f, s);
                _bubbles[i].localPosition = new Vector3(_bubbleAt[i].x, SlabTop + s * 0.15f, _bubbleAt[i].y);
                // Estourou: faíscas no lugar da bolha.
                if (_bubbleLast[i] < 0.9f && f >= 0.9f)
                    _pops.Emit(new ParticleSystem.EmitParams { position = transform.TransformPoint(_bubbles[i].localPosition), applyShapeToPosition = false }, 5);
                _bubbleLast[i] = f;
            }
        }

        protected override void Tick(bool on)
        {
            DriftRafts();
            AnimateLava();
            _bloop -= Time.deltaTime;
            if (_bloop <= 0f && PlayerWithin(HearMeters))
            {
                _bloop = BloopSeconds * (0.7f + 0.6f * Mathf.Repeat(Time.time * 0.37f, 1f));
                Game.Audio.Play(Cue.Bloop, transform.position, 0.35f);
            }
            _cooldown -= Time.deltaTime;
            if (!on || _cooldown > 0f) return;
            _cooldown = RespawnCooldown;
            Game.Audio.Play(Cue.Whoosh, Player.Body.position, 0.6f);
            Burst.Play(transform, Player.Body.position, Ember, 12, 3f, 0.6f, 0.14f, -2f);
            Player.Respawn();
        }

        // Cada placa dá voltinhas lentas em torno do seu lugar, sem sair da poça.
        private void DriftRafts()
        {
            if (_rafts == null) return;
            for (var i = 0; i < _rafts.Length; i++)
            {
                var t = Time.time * CrustDrift + i * 1.3f;
                var r = 0.25f + 0.1f * i % 0.3f;
                var at = _raftHome[i] + new Vector2(Mathf.Cos(t), Mathf.Sin(t * 0.8f)) * r;
                _rafts[i].localPosition = new Vector3(at.x, SlabTop + 0.035f + Mathf.Sin(Time.time * 1.7f + i) * 0.01f, at.y);
                _rafts[i].localRotation = Quaternion.Euler(0f, i * 47f + Time.time * 8f, 0f);
            }
        }
    }
}
