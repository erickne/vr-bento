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

        private static readonly Color Bright = new Color(1f, 0.66f, 0.16f);
        private static readonly Color Deep = new Color(0.82f, 0.17f, 0.04f);
        private static readonly Color Crust = new Color(0.32f, 0.14f, 0.11f);
        private static readonly Color CrustDark = new Color(0.2f, 0.09f, 0.08f);
        private static readonly Color Ember = new Color(1f, 0.7f, 0.25f, 0.9f);

        private float _cooldown;
        private float _bloop;
        private Transform[] _rafts;
        private Vector2[] _raftHome;

        protected override Color SlabColor => new Color(0.42f, 0.14f, 0.08f);
        protected override Material LiquidMaterial => BiomeArt.Liquid("lava", Bright, Deep, CrustDark, 1f, 0.35f, 0.15f, 0.03f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(4, Mathf.RoundToInt(Extent.x * Extent.y / 1.5f)), 0.5f, new Color(1f, 0.55f, 0.12f), 1.3f);
            // Placas de crosta escura que boiam devagar: mostram que é líquido, e não chão laranja.
            var count = Mathf.Clamp(Mathf.RoundToInt(Extent.x * Extent.y / 3f), 2, 10);
            _rafts = new Transform[count];
            _raftHome = new Vector2[count];
            for (var i = 0; i < count; i++)
            {
                var u = Mathf.Repeat(0.71f + i * 0.618f, 1f) - 0.5f;
                var v = Mathf.Repeat(0.23f + i * 0.382f, 1f) - 0.5f;
                _raftHome[i] = new Vector2(u * Extent.x * 0.7f, v * Extent.y * 0.7f);
                var size = 0.35f + 0.25f * Mathf.Repeat(i * 0.47f, 1f);
                var raft = new GameObject("Crust").transform;
                raft.SetParent(transform, false);
                Art.Part(PrimitiveType.Sphere, raft, Vector3.zero, new Vector3(size * 1.4f, 0.08f, size), i % 2 == 0 ? Crust : CrustDark);
                Art.Part(PrimitiveType.Sphere, raft, new Vector3(size * 0.3f, 0.02f, size * 0.2f), new Vector3(size * 0.6f, 0.07f, size * 0.5f), CrustDark);
                raft.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                _rafts[i] = raft;
            }
            // Brasas que sobem e somem: lêem como "quente" de longe e de perto.
            var area = Extent.x * Extent.y;
            var embers = BiomeArt.Particles(transform, new Vector3(0f, SlabTop + 0.05f, 0f), Ember, 0.1f, 1.6f, Mathf.Clamp(area * 1.2f, 3f, 14f),
                new Vector3(0.2f, 1.3f, 0.2f), Mathf.Min(Extent.x, Extent.y) * 0.45f);
            var shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(Extent.x * 0.9f, 0.01f, Extent.y * 0.9f);
            // Luz quente no escuro (só faz diferença nos níveis de noite e caverna).
            var glow = new GameObject("Glow").AddComponent<GlowSource>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            glow.Radius = Mathf.Clamp(Mathf.Max(Extent.x, Extent.y) * GlowMetersPerCell * 0.5f, 3f, 9f);
        }

        protected override void Tick(bool on)
        {
            DriftRafts();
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
                _rafts[i].localPosition = new Vector3(at.x, SlabTop + 0.03f + Mathf.Sin(Time.time * 1.7f + i) * 0.015f, at.y);
                _rafts[i].localRotation = Quaternion.Euler(0f, i * 47f + Time.time * 8f, 0f);
            }
        }
    }
}
