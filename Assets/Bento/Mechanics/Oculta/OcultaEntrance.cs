using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "oentrance": a passagem escondida para as salas amarelas. Parece uma laje de pedra encostada na parede, mas não
    /// segura ninguém: quem anda para dentro dela atravessa (publica o sinal de entrar). A pista é discreta: uma
    /// lâmpada fria zumbindo em cima e a laje que, de vez em quando, pisca amarela por um instante.
    /// A peça olha para +z (yaw vira); nada dela tem colisor, então o caminho de sempre continua igual.
    /// </summary>
    public sealed class OcultaEntrance : MechanicBehaviour
    {
        private const float WideM = 2.2f, HighM = 2.7f, ThickM = 0.16f;
        private const float OffWallM = 0.05f;        // m de folga da parede de trás (não briga com a pedra)
        private const float LampHighM = 3.05f;
        private const float LampGlowM = 4.5f;        // m de alcance da lâmpada
        private const float EnterM = 0.65f;          // m do meio da laje: só encostando nela de propósito
        private const float ArmM = 2.6f;             // m: só volta a valer depois que a criança se afasta isto
        private const float NearM = 6f;              // m: com a criança por perto a laje pisca mais
        private const float FarEveryS = 4.5f, NearEveryS = 1.4f;   // s, em média, entre os piscos
        private const float GlitchS = 0.3f;          // s de um pisco (duas falhas)
        private const float BuzzVolume = 0.14f;
        private const float PaperGlow = 0.72f;       // o amarelo aceso, mais baixo que a cor da parede (lê amarelo, não branco)

        private GameObject _stone, _paper;
        private MeshRenderer _tube;
        private GlowSource _glow;
        private float _next = 1.5f;
        private float _glitch;

        /// <summary>Verdadeiro enquanto a laje mostra o papel de parede amarelo.</summary>
        public bool Glitching => _glitch > 0f;
        /// <summary>Pronta para deixar a criança passar (ela já esteve longe depois de chegar).</summary>
        public bool Armed { get; private set; }
        /// <summary>Quantas vezes a criança atravessou.</summary>
        public int Entered { get; private set; }

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            var stone = args.GetColor("color", new Color(0.40f, 0.41f, 0.47f));
            var at = new Vector3(0f, HighM * 0.5f, OffWallM + ThickM * 0.5f);
            _stone = OcultaKit.Box(transform, at, new Vector3(WideM, HighM, ThickM), stone, false, false, 0.1f);
            _stone.name = "Stone";
            _paper = new GameObject("Paper");
            _paper.transform.SetParent(transform, false);
            OcultaKit.Box(_paper.transform, at, new Vector3(WideM, HighM, ThickM), OcultaKit.Wall * PaperGlow, false, true, 0.1f);
            OcultaKit.Box(_paper.transform, new Vector3(0f, 0.11f, at.z + 0.02f), new Vector3(WideM + 0.04f, 0.22f, ThickM), OcultaKit.Skirting, false, false, 0.03f);
            _paper.SetActive(false);

            OcultaKit.Box(transform, new Vector3(0f, LampHighM + 0.08f, 0.16f), new Vector3(1.5f, 0.1f, 0.3f), OcultaKit.Frame, false, false, 0.04f);
            _tube = OcultaKit.Box(transform, new Vector3(0f, LampHighM, 0.18f), new Vector3(1.3f, 0.1f, 0.14f), OcultaKit.PanelOn, false, true, 0.05f).GetComponent<MeshRenderer>();
            _glow = GlowSource.Add(transform, new Vector3(0f, LampHighM - 0.5f, 0.9f), LampGlowM, OcultaKit.ColdTint, 0.25f);
        }

        private Vector3 Middle => transform.TransformPoint(new Vector3(0f, 0.8f, OffWallM + ThickM));

        private void Update()
        {
            var near = PlayerWithin(Middle, NearM);
            _next -= Time.deltaTime;
            if (_next <= 0f)
            {
                _next = (near ? NearEveryS : FarEveryS) * (0.6f + 0.8f * Random.value);
                _glitch = GlitchS;
                if (near) Game.Audio.Play(Cue.Tick, Middle, BuzzVolume);
            }
            var yellow = false;
            if (_glitch > 0f)
            {
                _glitch -= Time.deltaTime;
                var u = 1f - _glitch / GlitchS;
                yellow = u < 0.3f || (u > 0.5f && u < 0.9f);
            }
            if (_paper.activeSelf != yellow)
            {
                _paper.SetActive(yellow);
                _stone.SetActive(!yellow);
                // A lâmpada falha junto: é o mesmo defeito.
                _tube.sharedMaterial = OcultaKit.Mat(yellow ? OcultaKit.PanelOff : OcultaKit.PanelOn, !yellow);
                _glow.Strength = yellow ? 0.3f : 1f;
            }

            if (Player == null) return;
            if (!Armed) { Armed = !PlayerWithin(Middle, ArmM); return; }
            if (!PlayerWithin(Middle, EnterM)) return;
            Armed = false;
            Entered++;
            Game.Audio.Play(Cue.Chime, Middle);
            Game.Events.Publish(new Signal { Name = OcultaKit.EnterSignal });
        }
    }
}
