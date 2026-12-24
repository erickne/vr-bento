using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fogo de enfeite que dança: tocha de parede ("torch") ou braseiro de pé ("brazier"). Acende a luz quente do
    /// escuro. Com signal= começa apagado e acende quando o sinal chega (marca que a criança abriu algo).
    /// </summary>
    public abstract class FirePot : MechanicBehaviour
    {
        private const float TorchGlowM = 4f;         // m de luz da tocha
        private const float BrazierGlowM = 6f;       // m de luz do braseiro
        private const float CrackleEveryS = 1.4f;    // s entre estalos com a criança perto
        private const float HearM = 6f;              // m até onde se ouve

        private FlameDance _flame;
        private GlowSource _glow;
        private ParticleSystem _sparks;
        private System.IDisposable _sub;
        private string _signal;
        private float _glowRadius;
        private float _crackle;

        /// <summary>Verdadeiro para o braseiro de pé; falso para a tocha de parede.</summary>
        protected abstract bool Standing { get; }
        /// <summary>Verdadeiro com o fogo aceso.</summary>
        public bool Lit { get; private set; }

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "");
            float flameAt;
            if (Standing)
            {
                // Pé de três pernas, bacia de ferro com borda e brasas.
                for (var i = 0; i < 3; i++)
                {
                    var leg = Art.Part(PrimitiveType.Cylinder, transform, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.45f, 0.22f), new Vector3(0.08f, 0.48f, 0.08f), ElementArt.Iron);
                    leg.transform.localRotation = Quaternion.Euler(-12f, i * 120f, 0f);
                }
                BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.95f, 1.1f, 0.95f), ElementArt.Iron);
                Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 0.15f, 0.55f), new Color(0.9f, 0.35f, 0.1f));
                flameAt = 0.98f;
                _flame = FlameDance.Create(transform, new Vector3(0f, flameAt, 0f), 1f, 4);
                _glowRadius = BrazierGlowM;
            }
            else
            {
                // Suporte de parede: placa, braço e o cabo de madeira inclinado.
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.6f, -0.05f), new Vector3(0.25f, 0.4f, 0.06f), ElementArt.Iron);
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.6f, 0.12f), new Vector3(0.06f, 0.06f, 0.3f), ElementArt.Iron);
                var stick = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.78f, 0.25f), new Vector3(0.09f, 0.28f, 0.09f), ElementArt.Wood);
                stick.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 2.03f, 0.33f), new Vector3(0.16f, 0.06f, 0.16f), ElementArt.WoodDark);
                flameAt = 2.08f;
                _flame = FlameDance.Create(transform, new Vector3(0f, flameAt, 0.33f), 0.55f, 3);
                _glowRadius = TorchGlowM;
            }
            _sparks = BiomeArt.Particles(_flame.transform, new Vector3(0f, 0.2f, 0f), new Color(1f, 0.7f, 0.25f), 0.05f, 1.1f, 3f, new Vector3(0.15f, 1.3f, 0.15f), 0.1f, 0f, 12);
            _glow = new GameObject("Glow").AddComponent<GlowSource>();
            _glow.transform.SetParent(_flame.transform, false);
            _glow.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            SetLit(string.IsNullOrEmpty(_signal), true);
            if (!string.IsNullOrEmpty(_signal))
                _sub = Game.Events.Subscribe<Signal>(e => { if (!Lit && ElementArt.Is(e, _signal)) SetLit(true, false); });
        }

        private void SetLit(bool lit, bool instant)
        {
            Lit = lit;
            _flame.Target = lit ? 1f : 0f;
            _glow.Radius = lit ? _glowRadius : 0f;
            BiomeArt.Rate(_sparks, lit ? 3f : 0f);
            if (lit && !instant)
            {
                Game.Audio.Play(Cue.Whoosh, _flame.transform.position, 0.5f);
                Burst.Play(transform, _flame.transform.position, new Color(1f, 0.7f, 0.25f), 10, 2f, 0.5f, 0.08f, -1f);
            }
        }

        private void Update()
        {
            if (!Lit) return;
            _crackle -= Time.deltaTime;
            if (_crackle > 0f || !PlayerWithin(HearM)) return;
            _crackle = CrackleEveryS * (0.6f + 0.8f * Mathf.PerlinNoise(Time.time * 0.5f, transform.position.x));
            Game.Audio.Play(Cue.Crackle, _flame.transform.position, 0.25f);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
