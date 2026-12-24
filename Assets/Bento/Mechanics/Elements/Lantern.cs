using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Lampião: perto, apertar usar acende a chama e revela o caminho escondido: n pedras (+z local, step metros
    /// entre elas, subindo rise) aparecem uma a uma e ficam firmes. Antes só brilham faisquinhas onde elas vão estar.
    /// </summary>
    public sealed class Lantern : UseObject
    {
        private const float StoneW = 1.6f;           // m de lado da pedra
        private const float StoneT = 0.35f;          // m de espessura
        private const float AppearEvery = 0.25f;     // s entre uma pedra e a próxima
        private const float GrowSeconds = 0.35f;     // s de cada pedra crescendo
        private const float GlowM = 6f;              // m de luz acesa

        private static readonly Color Rock = new Color(0.55f, 0.6f, 0.75f);
        private static readonly Color Motes = new Color(0.8f, 0.9f, 1f, 0.8f);

        private Transform[] _stones;
        private BoxCollider[] _boxes;
        private ParticleSystem[] _hints;
        private FlameDance _flame;
        private GlowSource _glow;
        private float _clock = -1f;

        /// <summary>Verdadeiro depois de aceso.</summary>
        public bool Lit { get; private set; }
        /// <summary>Quantas pedras já estão firmes.</summary>
        public int Solid { get; private set; }

        protected override bool CanUse => !Lit;
        protected override float HintHeight => 2.4f;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 1, 12);
            var step = Mathf.Max(1.5f, args.GetFloat("step", 2.5f));
            var rise = args.GetFloat("rise", 0.5f);
            // Poste de ferro com gaiola de vidro (barras) e a chama dentro.
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.12f, 0.8f, 0.12f), ElementArt.Iron);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.5f, 0.06f, 0.5f), ElementArt.Iron);
            for (var i = 0; i < 4; i++)
                Art.Part(PrimitiveType.Cube, transform, new Vector3((i % 2 == 0 ? -1f : 1f) * 0.22f, 1.9f, (i < 2 ? -1f : 1f) * 0.22f), new Vector3(0.05f, 0.55f, 0.05f), ElementArt.Iron);
            Art.Cone(transform, new Vector3(0f, 2.17f, 0f), new Vector3(0.65f, 0.3f, 0.65f), ElementArt.Iron);
            _flame = FlameDance.Create(transform, new Vector3(0f, 1.66f, 0f), 0.4f, 2);
            _flame.Target = 0f;
            _glow = new GameObject("Glow").AddComponent<GlowSource>();
            _glow.transform.SetParent(transform, false);
            _glow.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            _glow.Radius = 0f;
            _glow.As(GlowSource.LampTint, 0.5f);
            _stones = new Transform[n];
            _boxes = new BoxCollider[n];
            _hints = new ParticleSystem[n];
            for (var i = 0; i < n; i++)
            {
                var at = new Vector3(0f, rise * (i + 1), step * (i + 1));
                var s = new GameObject("Stone" + i).transform;
                s.SetParent(transform, false);
                s.localPosition = at;
                Art.Part(PrimitiveType.Cube, s, new Vector3(0f, -StoneT * 0.5f, 0f), new Vector3(StoneW, StoneT, StoneW), Rock);
                Art.Part(PrimitiveType.Cube, s, new Vector3(0f, -0.02f, 0f), new Vector3(StoneW * 0.8f, 0.05f, StoneW * 0.8f), new Color(0.75f, 0.82f, 0.95f));
                s.gameObject.SetActive(false);
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = at + new Vector3(0f, -StoneT * 0.5f, 0f);
                box.size = new Vector3(StoneW, StoneT, StoneW);
                box.enabled = false;
                _stones[i] = s;
                _boxes[i] = box;
                _hints[i] = BiomeArt.Particles(transform, at, Motes, 0.07f, 1.2f, 3f, new Vector3(0.2f, 0.4f, 0.2f), StoneW * 0.4f, 0f, 8);
            }
        }

        protected override void OnUse()
        {
            Lit = true;
            _clock = 0f;
            _flame.Target = 1f;
            _glow.Radius = GlowM;
            Game.Audio.Play(Cue.Whoosh, transform.position, 0.5f);
            ElementArt.Signal(Game, SignalName);
        }

        protected override void Update()
        {
            base.Update();
            if (_clock < 0f) return;
            _clock += Time.deltaTime;
            for (var i = 0; i < _stones.Length; i++)
            {
                var t = (_clock - i * AppearEvery) / GrowSeconds;
                if (t <= 0f) continue;
                if (!_stones[i].gameObject.activeSelf)
                {
                    _stones[i].gameObject.SetActive(true);
                    BiomeArt.Rate(_hints[i], 0f);
                    Game.Audio.Play(Cue.Collect, _stones[i].position, 0.4f);
                }
                _stones[i].localScale = Vector3.one * Mathf.Max(0.01f, BiomeArt.Overshoot(t));
                if (t >= 1f && !_boxes[i].enabled) { _boxes[i].enabled = true; Solid++; }
            }
            if (Solid >= _stones.Length) _clock = -1f;
        }
    }
}
