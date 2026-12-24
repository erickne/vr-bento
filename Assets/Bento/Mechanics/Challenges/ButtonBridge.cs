using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte que só aparece ao pisar no botão ("buttonbridge"). O botão fica 1,2 m antes da ponte (-z). Pisou,
    /// as tábuas brotam uma a uma até o outro lado. Sem ninguém em cima, a ponte dura stay segundos, pisca com
    /// tique-taque e some; nunca some debaixo da criança. Enquanto está apagada, um tracejado mostra onde ela vai.
    /// </summary>
    public sealed class ButtonBridge : Challenge
    {
        private const float SegmentMeters = 1f;       // m de cada tábua
        private const float PopSeconds = 0.12f;       // s entre uma tábua e a próxima
        private const float BlinkSeconds = 2f;        // s piscando antes de sumir
        private const float ButtonRadius = 0.7f;      // m
        private const float ButtonGap = 1.2f;         // m entre o botão e a ponte

        private static readonly Color Magic = new Color(0.55f, 0.75f, 1f);
        private static readonly Color MagicLight = new Color(0.8f, 0.9f, 1f);

        private float _length = 8f, _width = 1.8f, _stay = 10f;
        private Pad[] _planks;
        private Renderer[][] _looks;
        private GameObject _ghost;
        private Transform _button;
        private int _shown;
        private float _pop, _left;
        private bool _wasPressed;

        /// <summary>Quantas tábuas estão de pé.</summary>
        public int Shown => _shown;
        /// <summary>Quantas tábuas a ponte tem.</summary>
        public int Count => _planks.Length;
        /// <summary>Está piscando (vai sumir)?</summary>
        public bool Blinking => _shown == _planks.Length && _left < BlinkSeconds && !PlayerOn;

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 2f, 20f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1f, 3f);
            _stay = Mathf.Max(3f, args.GetFloat("stay", 10f));
            var n = Mathf.Max(2, Mathf.RoundToInt(_length / SegmentMeters));
            var seg = _length / n;
            _planks = new Pad[n];
            _looks = new Renderer[n][];
            _ghost = new GameObject("Ghost");
            _ghost.transform.SetParent(transform, false);
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * seg), new Vector3(_width, 0.16f, seg - 0.04f), false, "Plank" + i);
                var plank = ChallengeArt.Plank(pad.T, Vector3.zero, new Vector3(_width, 0.15f, seg - 0.06f), i % 2 == 0 ? Magic : MagicLight);
                BiomeArt.Glowing(plank);
                _looks[i] = plank.GetComponentsInChildren<Renderer>();
                pad.T.gameObject.SetActive(false);
                _planks[i] = pad;
                // Tracejado: dois risquinhos brilhantes por tábua, nas bordas.
                for (var s = -1; s <= 1; s += 2)
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, _ghost.transform, new Vector3(s * _width * 0.45f, -0.05f, (i + 0.5f) * seg), new Vector3(0.08f, 0.04f, seg * 0.45f), MagicLight));
            }
            // Botão grande e redondo no chão, com seta para a ponte.
            var button = new GameObject("Button").transform;
            button.SetParent(transform, false);
            button.localPosition = new Vector3(0f, 0f, -ButtonGap);
            Art.Part(PrimitiveType.Cylinder, button, new Vector3(0f, 0.05f, 0f), new Vector3(ButtonRadius * 2.4f, 0.05f, ButtonRadius * 2.4f), ChallengeArt.StoneDark);
            _button = Art.Part(PrimitiveType.Cylinder, button, new Vector3(0f, 0.16f, 0f), new Vector3(ButtonRadius * 2f, 0.08f, ButtonRadius * 2f), Magic).transform;
            BiomeArt.Glowing(_button.gameObject);
            var arrow = Art.Cone(button, new Vector3(0f, 0.25f, 0.35f), new Vector3(0.45f, 0.4f, 0.12f), Color.white);
            arrow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        protected override void Tick(float dt)
        {
            var pressed = Player != null && FeetInside(transform, new Vector3(0f, 0.3f, -ButtonGap), new Vector3(ButtonRadius * 2.4f, 1.2f, ButtonRadius * 2.4f));
            _button.localPosition = new Vector3(0f, pressed ? 0.09f : 0.16f, 0f);
            if (pressed && !_wasPressed) Sound(Cue.Clank, _button.position, 0.4f);
            _wasPressed = pressed;
            if (pressed) _left = _stay + BlinkSeconds;

            if (_left > 0f && _shown < _planks.Length)
            {
                _pop -= dt;
                if (_pop <= 0f)
                {
                    _pop = PopSeconds;
                    var pad = _planks[_shown++];
                    pad.T.gameObject.SetActive(true);
                    ChallengeArt.Untint(_looks[_shown - 1]);
                    Burst.Play(transform, pad.T.position, MagicLight, 4, 1.5f, 0.4f, 0.1f, 0f);
                    Sound(Cue.Chime, pad.T.position, 0.25f);
                }
            }
            _ghost.SetActive(_shown == 0);
            if (_shown == 0) return;
            if (!PlayerOn && !pressed) _left -= dt;
            if (Blinking)
            {
                var on = ChallengeArt.Blink(1f - _left / BlinkSeconds);
                for (var i = 0; i < _shown; i++)
                    if (on) ChallengeArt.Tint(_looks[i], Color.white); else ChallengeArt.Untint(_looks[i]);
                if (Mathf.Repeat(_left, 0.5f) < dt) Sound(Cue.Tick, transform.position, 0.4f);
            }
            if (_left <= 0f && !PlayerOn)
            {
                for (var i = 0; i < _shown; i++) { _planks[i].T.gameObject.SetActive(false); ChallengeArt.Untint(_looks[i]); }
                _shown = 0;
                Burst.Play(transform, transform.TransformPoint(new Vector3(0f, 0.2f, _length * 0.5f)), MagicLight, 12, 2f, 0.6f, 0.1f, 0f);
            }
        }
    }
}
