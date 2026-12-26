using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Barra do desafio (cartão 123), logo abaixo do cartão da missão: ícone do tipo, barra (tempo, vida da fogueira,
    /// caminho até a saída) e bolinhas (argolas, ondas). Só desenho e números. Vive dentro do Hud, que chama Tick.
    /// </summary>
    public sealed class ChallengeCard : IDisposable
    {
        private const float WidthPx = 400f, HeightPx = 84f, BarWidthPx = 250f, BarHeightPx = 26f;
        private const float ChipPx = 58f, GlyphPx = 42f;
        private const float PipPx = 16f, PipGapPx = 6f;
        private const int MaxPips = 10;
        private const float BlinkHz = 3f;        // a barra pisca quando está acabando

        private readonly GameObject _root;
        private readonly Image _glyph;
        private readonly Estilo.Bar _bar;
        private readonly RectTransform _pipRow;
        private readonly List<Image> _pips = new List<Image>();
        private readonly IDisposable _sub;
        private readonly Action<bool, float> _onShow;
        private bool _low;
        private float _blink;

        /// <summary>A barra aparece.</summary>
        public bool Shown => _root != null && _root.activeSelf;
        /// <summary>Tipo do desafio na barra (race, escape, chase, defend).</summary>
        public string Kind { get; private set; } = "";
        /// <summary>Ícone mostrado.</summary>
        public string Icon { get; private set; } = "";
        /// <summary>Quanto a barra está cheia, 0 a 1.</summary>
        public float Fill => _bar.Target;
        /// <summary>Quantas bolinhas a barra mostra.</summary>
        public int Pips { get; private set; }
        /// <summary>Quantas bolinhas estão cheias.</summary>
        public int PipsDone { get; private set; }
        /// <summary>A barra está vermelha (tempo ou vida acabando).</summary>
        public bool Low => _low;

        /// <summary>Monta a barra em parent, a topPx abaixo do topo; onShow avisa quando aparece ou some (e a altura).</summary>
        public ChallengeCard(GameContext game, Transform parent, float topPx, Action<bool, float> onShow)
        {
            _onShow = onShow;
            var top = new Vector2(0.5f, 1f);
            var mid = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0f, 0.5f);
            var bg = Estilo.Panel(parent, "ChallengeCard", Estilo.Surface, top, top, new Vector2(0f, -topPx), new Vector2(WidthPx, HeightPx), 0.94f);
            _root = bg.gameObject;
            var chip = UiKit.Picture("Chip", _root.transform, Estilo.SpriteDisc(Estilo.Cream), left, left, new Vector2(14f, 3f), Vector2.one * ChipPx);
            _glyph = UiKit.Picture("Glyph", chip.transform, Icons.Get("race"), mid, mid, new Vector2(0f, 2f), Vector2.one * GlyphPx);
            _bar = Estilo.ProgressBar(_root.transform, "Bar", Estilo.Accent, left, left, new Vector2(88f, 12f), new Vector2(BarWidthPx, BarHeightPx));
            _pipRow = UiKit.Anchored("Pips", _root.transform, left, left, new Vector2(90f, -22f), new Vector2(BarWidthPx, PipPx));
            for (var i = 0; i < MaxPips; i++)
            {
                var pip = UiKit.Picture("Pip" + i, _pipRow, Estilo.SpriteDisc(Color.white), left, left, new Vector2(i * (PipPx + PipGapPx), 0f), Vector2.one * PipPx);
                pip.gameObject.SetActive(false);
                _pips.Add(pip);
            }
            _root.SetActive(false);
            _sub = game.Events.Subscribe<ChallengeMeter>(OnMeter);
        }

        private void OnMeter(ChallengeMeter e)
        {
            var show = e.Visible;
            if (show != _root.activeSelf)
            {
                _root.SetActive(show);
                _onShow?.Invoke(show, HeightPx);
                if (show) _bar.Set(Mathf.Clamp01(e.Fill), true);
            }
            if (!show) return;
            var recolor = e.Kind != Kind || e.Low != _low;
            Kind = e.Kind ?? "";
            _low = e.Low;
            if (recolor) _bar.SetColor(_low ? Estilo.Bad : ColorOf(Kind));
            if (e.Icon != Icon)
            {
                Icon = e.Icon ?? "";
                _glyph.sprite = Icons.Get(Icon);
            }
            _bar.Set(Mathf.Clamp01(e.Fill));
            Pips = Mathf.Clamp(e.Pips, 0, MaxPips);
            PipsDone = Mathf.Clamp(e.PipsDone, 0, Pips);
            for (var i = 0; i < _pips.Count; i++)
            {
                _pips[i].gameObject.SetActive(i < Pips);
                _pips[i].color = i < PipsDone ? Estilo.Good : Estilo.Locked;
            }
        }

        // Cor da barra cheia por tipo: tempo amarelo, vida verde, caminho azul.
        private static Color ColorOf(string kind)
        {
            switch (kind)
            {
                case ChallengeKinds.Defend: return Estilo.Good;
                case ChallengeKinds.Escape: return Estilo.Primary;
                case ChallengeKinds.Chase: return Estilo.Warn;
                default: return Estilo.Accent;
            }
        }

        /// <summary>Anima a barra; pisca quando está acabando.</summary>
        public void Tick(float dt)
        {
            _bar.Tick(dt);
            if (!Shown) return;
            _blink += dt;
            var a = _low ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(_blink * Mathf.PI * BlinkHz)) : 1f;
            var c = _bar.Fill.color;
            if (!Mathf.Approximately(c.a, a)) { c.a = a; _bar.Fill.color = c; }
        }

        /// <summary>Solta a inscrição.</summary>
        public void Dispose() => _sub?.Dispose();
    }
}
