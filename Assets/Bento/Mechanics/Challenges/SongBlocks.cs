using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Blocos da música ("songblocks"): uma caixinha de música toca por play segundos (um sininho por batida) e,
    /// enquanto toca, os blocos-nota existem; quando a música para, eles viram contorno e somem por rest segundos.
    /// Na última batida antes de parar, os blocos piscam. Nunca somem debaixo da criança no meio de uma nota:
    /// o bloco onde ela está espera a música voltar.
    /// </summary>
    public sealed class SongBlocks : Challenge
    {
        private const float BlockSize = 1.5f;         // m de lado
        private const float Beat = 0.5f;              // s entre sininhos
        private const float WarnSeconds = 1f;         // s piscando antes de parar
        private const float BobMeters = 0.06f;        // m que os blocos pulam a cada batida

        private static readonly Color[] Notes =
        {
            new Color(1f, 0.45f, 0.5f), new Color(1f, 0.7f, 0.3f), new Color(1f, 0.92f, 0.35f), new Color(0.5f, 0.88f, 0.5f), new Color(0.45f, 0.7f, 1f), new Color(0.75f, 0.5f, 1f),
        };

        private float _play = 6f, _rest = 2.5f, _clock, _lastBeat = -1f;
        private Pad[] _blocks;
        private Renderer[][] _looks;
        private GameObject[] _outlines;
        private Transform _box;

        /// <summary>A música está tocando (blocos de pé)?</summary>
        public bool Playing { get; private set; }
        /// <summary>O bloco i está lá?</summary>
        public bool Solid(int i) => _blocks[i].Solid;
        /// <summary>Quantos blocos.</summary>
        public int Count => _blocks.Length;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 5), 1, 12);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.3f), 1.7f, 3.2f);
            var rise = Mathf.Clamp(args.GetFloat("rise", 0.4f), 0f, 0.8f);
            _play = Mathf.Max(3f, args.GetFloat("play", 6f));
            _rest = Mathf.Max(1f, args.GetFloat("rest", 2.5f));
            _clock = args.GetFloat("offset", 0f);
            _blocks = new Pad[n]; _looks = new Renderer[n][]; _outlines = new GameObject[n];
            for (var i = 0; i < n; i++)
            {
                var top = new Vector3(0f, 0.3f + rise * i, (i + 0.5f) * gap);
                var pad = AddPad(transform, top, new Vector3(BlockSize, 0.5f, BlockSize), true, "Note" + i);
                var color = Notes[i % Notes.Length];
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, -0.25f, 0f), new Vector3(BlockSize, 0.5f, BlockSize), color);
                // Uma colcheia desenhada no lado: bolinha e haste.
                Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(-0.15f, -0.32f, -BlockSize * 0.5f - 0.01f), new Vector3(0.3f, 0.22f, 0.04f), Color.white);
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(-0.02f, -0.16f, -BlockSize * 0.5f - 0.01f), new Vector3(0.05f, 0.34f, 0.04f), Color.white);
                BiomeArt.Glowing(pad.T.gameObject);
                _looks[i] = pad.T.GetComponentsInChildren<Renderer>();
                // Contorno: quatro arestas finas que ficam quando o bloco some.
                var outline = new GameObject("Outline" + i);
                outline.transform.SetParent(transform, false);
                outline.transform.localPosition = top;
                for (var s = -1; s <= 1; s += 2)
                {
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, outline.transform, new Vector3(s * BlockSize * 0.5f, -0.02f, 0f), new Vector3(0.05f, 0.05f, BlockSize), color));
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, outline.transform, new Vector3(0f, -0.02f, s * BlockSize * 0.5f), new Vector3(BlockSize, 0.05f, 0.05f), color));
                }
                outline.SetActive(false);
                _outlines[i] = outline;
                _blocks[i] = pad;
            }
            // Caixinha de música na entrada, com manivela girando enquanto toca.
            var box = new GameObject("MusicBox").transform;
            box.SetParent(transform, false);
            box.localPosition = new Vector3(-BlockSize * 0.5f - 0.8f, 0f, -0.4f);
            // Caixa firme: desenhada no caminho da entrada, o corpo passava por dentro dela (cartão 76).
            Art.Part(PrimitiveType.Cube, box, new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.7f, 0.5f), ChallengeArt.WoodLight);
            Art.Part(PrimitiveType.Cube, box, new Vector3(0f, 0.72f, 0f), new Vector3(0.76f, 0.06f, 0.56f), ChallengeArt.Danger);
            // Um colisor só, com medidas escritas, do chão até o topo da tampa (a tampa é mais larga e mais alta que a caixa).
            var solid = box.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.375f, 0f);
            solid.size = new Vector3(0.76f, 0.75f, 0.56f);
            _box = new GameObject("Crank").transform;
            _box.SetParent(box, false);
            _box.localPosition = new Vector3(0.38f, 0.4f, 0f);
            Art.Part(PrimitiveType.Cube, _box, new Vector3(0.04f, 0.12f, 0f), new Vector3(0.05f, 0.25f, 0.05f), ChallengeArt.Warn);
            Playing = true;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var t = Mathf.Repeat(_clock, _play + _rest);
            var playing = t < _play;
            if (playing != Playing)
            {
                Playing = playing;
                Sound(playing ? Cue.Chime : Cue.BubblePop, transform.position, 0.5f);
            }
            var beat = Mathf.Floor(t / Beat);
            var newBeat = playing && beat != _lastBeat;
            _lastBeat = beat;
            if (newBeat) Sound(Cue.Chime, transform.position, beat % 4 == 0 ? 0.35f : 0.18f);
            if (playing) _box.localRotation = Quaternion.Euler(_clock * 360f, 0f, 0f);
            var warning = playing && t >= _play - WarnSeconds;
            var bob = playing ? Mathf.Max(0f, 1f - Mathf.Repeat(t, Beat) / (Beat * 0.5f)) * BobMeters : 0f;
            for (var i = 0; i < _blocks.Length; i++)
            {
                var pad = _blocks[i];
                // Quem está em cima segura o bloco até a música voltar.
                var keep = playing || Riding == pad && pad.Solid;
                if (keep != pad.Solid)
                {
                    pad.Solid = keep;
                    pad.T.gameObject.SetActive(keep);
                    _outlines[i].SetActive(!keep);
                }
                if (!keep) continue;
                var look = pad.T.GetChild(0);
                look.localPosition = new Vector3(0f, -0.25f + bob, 0f);
                if (warning && ChallengeArt.Blink((t - _play + WarnSeconds) / WarnSeconds)) ChallengeArt.Tint(_looks[i], Color.white);
                else ChallengeArt.Untint(_looks[i]);
            }
        }
    }
}
