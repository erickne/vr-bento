using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "olight": painel de luz no teto, com um zumbido de lâmpada fria. flicker=true pisca de vez em quando;
    /// off=true é um painel queimado; signal=nome nasce apagado e acende quando o sinal chega.
    /// </summary>
    public sealed class OcultaLight : MechanicBehaviour
    {
        private const float PanelM = 1.5f;            // m de lado do painel
        private const float PanelThickM = 0.08f;
        private const float FrameM = 1.7f;            // m de lado da moldura
        private const float GlowRadiusM = 9f;         // m de alcance da luz
        private const float GlowDownM = 1.3f;         // m abaixo do teto onde a luz mora (clareia chão e paredes)
        private const float FlickerEveryS = 3.2f;     // s, em média, entre uma piscada e outra
        private const float FlickerS = 0.35f;         // s de uma piscada (com duas falhas dentro)
        private const float BuzzRadiusM = 7f;         // m: mais perto que isto a piscada faz um tique
        private const float BuzzVolume = 0.12f;

        private GlowSource _glow;
        private MeshRenderer _panel;
        private bool _flicker;
        private string _signal;
        private float _next;
        private float _blink;
        private bool _shown;
        private IDisposable _sub;

        /// <summary>Verdadeiro com a luz ligada (mesmo no meio de uma piscada).</summary>
        public bool Lit { get; private set; }

        protected override void OnInit(Params args)
        {
            _flicker = args.GetBool("flicker", false);
            _signal = args.GetString("signal", "");
            Lit = !args.GetBool("off", false) && _signal == "";
            var top = OcultaKit.CeilingM;
            OcultaKit.Box(transform, new Vector3(0f, top - PanelThickM * 0.25f, 0f), new Vector3(FrameM, PanelThickM * 0.5f, FrameM), OcultaKit.Frame, false, false, 0.02f);
            _panel = OcultaKit.Box(transform, new Vector3(0f, top - PanelThickM * 0.5f, 0f), new Vector3(PanelM, PanelThickM, PanelM), OcultaKit.PanelOn, false, true, 0.03f)
                .GetComponent<MeshRenderer>();
            _glow = GlowSource.Add(transform, new Vector3(0f, top - GlowDownM, 0f), GlowRadiusM, OcultaKit.LightTint, 0f);
            _next = FlickerEveryS * (0.4f + CastleKit.Hash(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z)));
            _shown = !Lit;
            Show(Lit);
            if (_signal != "") _sub = Game.Events.Subscribe<Signal>(e => { if (ElementArt.Is(e, _signal)) Lit = true; });
        }

        private void Update()
        {
            var on = Lit;
            if (Lit && _flicker)
            {
                _next -= Time.deltaTime;
                if (_next <= 0f)
                {
                    _next = FlickerEveryS * (0.5f + UnityEngine.Random.value);
                    _blink = FlickerS;
                    if (PlayerWithin(transform.position + Vector3.up, BuzzRadiusM)) Game.Audio.Play(Cue.Tick, transform.position + Vector3.up * OcultaKit.CeilingM, BuzzVolume);
                }
                if (_blink > 0f)
                {
                    _blink -= Time.deltaTime;
                    // Duas falhas curtas dentro da piscada: apaga, volta, apaga, volta.
                    var u = 1f - _blink / FlickerS;
                    on = (u > 0.25f && u < 0.5f) || u > 0.75f;
                }
            }
            Show(on);
        }

        private void Show(bool on)
        {
            if (on == _shown) return;
            _shown = on;
            _panel.sharedMaterial = OcultaKit.Mat(on ? OcultaKit.PanelOn : OcultaKit.PanelOff, on);
            _glow.Strength = on ? 1f : 0f;
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
