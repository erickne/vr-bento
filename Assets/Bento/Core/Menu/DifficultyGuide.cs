using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Explicação da dificuldade sem texto (cartão 112): três cartões lado a lado, um por nível, cada um com um
    /// desenho que se mexe. Fácil: o robô usa as ferramentas à vontade e não há barra. Normal: barra de 5 lugares,
    /// ombros do joystick trocam, dedo toca. Difícil: barra de 3 e um interruptor liga e desliga cada ferramenta.
    /// O nível de agora fica com um aro amarelo. Fecha no ✓ (toque), no botão de pular ou no Enter.
    /// </summary>
    public sealed class DifficultyGuide : MonoBehaviour
    {
        private static readonly Vector2 StagePx = new Vector2(1800f, 800f);
        private const float CardW = 560f, CardH = 620f, CardGap = 40f, CardY = 50f;
        private const float OkPx = 130f, OkY = -350f;
        private const float SlotPx = 76f, SlotGap = 8f;
        private const float FingerPx = 102f;          // mão do toque (a ponta do dedo fica no alto à esquerda do desenho)
        private const float CycleS = 0.9f;                 // tempo em cada ferramenta da barra de exemplo
        private const float IgnoreInputS = 0.35f;          // o botão que abriu a tela não a fecha de volta
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly string[] Tools = { "umbrella", "jetpack", "shield", "magnet", "lantern" };

        private Canvas _canvas;
        private Estilo.Btn _ok;
        private Image _north, _okHint;
        private readonly Image[] _rings = new Image[3];
        private readonly List<System.Action<float>> _anim = new List<System.Action<float>>();
        private float _openedAt;

        /// <summary>A explicação está na tela.</summary>
        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Botão ✓ que fecha (para testes).</summary>
        public Button OkButton => _ok.Button;

        /// <summary>Cria a explicação, fechada, numa tela própria por cima de tudo.</summary>
        public static DifficultyGuide Create(Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("DifficultyGuide", parent, 300, true);
            var guide = canvas.gameObject.AddComponent<DifficultyGuide>();
            guide._canvas = canvas;
            guide.Build();
            canvas.gameObject.SetActive(false);
            return guide;
        }

        /// <summary>Abre a explicação com o cartão de <paramref name="level"/> destacado.</summary>
        public void Open(DifficultyLevel level)
        {
            for (var i = 0; i < 3; i++) _rings[i].enabled = i == (int)level;
            _openedAt = Time.unscaledTime;
            // Os desenhos do controle seguem a tabela de agora (A embaixo ou à direita).
            var map = PadLayouts.Current();
            if (_north != null) _north.sprite = Estilo.PadFace(map, "Y");
            if (_okHint != null) _okHint.sprite = Estilo.PadFace(map, "A");
            _canvas.gameObject.SetActive(true);
            _ok.SetFocus(true);
        }

        /// <summary>Fecha a explicação.</summary>
        public void Close() => _canvas.gameObject.SetActive(false);

        private void Update()
        {
            if (!IsOpen) return;
            var t = Time.unscaledTime - _openedAt;
            foreach (var a in _anim) a(t);
            if (t < IgnoreInputS) return;
            var pad = Gamepad.current;
            var key = Keyboard.current;
            var map = PadLayouts.Current();
            // A confirma e B volta: qualquer um dos dois fecha, sejam quais forem as posições.
            if ((pad != null && (map.Button(pad, PadLabel.A).wasPressedThisFrame || map.Button(pad, PadLabel.B).wasPressedThisFrame))
                || (key != null && (key.enterKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame || key.escapeKey.wasPressedThisFrame)))
                Close();
        }

        private void Build()
        {
            // Véu liso sobre a tela toda (Image sem desenho = retângulo).
            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            dim.transform.SetParent(_canvas.transform, false);
            dim.color = new Color(0.05f, 0.03f, 0.1f, 0.88f);
            dim.raycastTarget = true;
            var dr = dim.rectTransform;
            dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
            var stage = new GameObject("Stage", typeof(RectTransform), typeof(StageFit));
            stage.transform.SetParent(_canvas.transform, false);
            stage.GetComponent<StageFit>().Set(StagePx);
            var st = (RectTransform)stage.transform;
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * (CardW + CardGap);
                _rings[i] = Estilo.Panel(st, "Ring" + i, Estilo.Accent, Mid, Mid, new Vector2(x, CardY), new Vector2(CardW + 28f, CardH + 28f));
                var card = Estilo.Panel(st, "Card" + i, Estilo.Surface, Mid, Mid, new Vector2(x, CardY), new Vector2(CardW, CardH));
                BuildCard((DifficultyLevel)i, card.rectTransform);
            }
            _ok = Estilo.Button(st, "Ok", Estilo.Good, "check", Mid, Mid, new Vector2(0f, OkY), OkPx);
            _ok.Button.onClick.AddListener(Close);
            // A letra A acesa ao lado do ✓: é o botão que fecha.
            _okHint = UiKit.Picture("OkHint", st, Estilo.PadFace(PadLayouts.Current(), "A"), Mid, Mid, new Vector2(OkPx + 30f, OkY), Estilo.PadBox(170f));
        }

        // ---- um cartão por nível ----

        private void BuildCard(DifficultyLevel level, RectTransform card)
        {
            // Em cima: o rosto do nível e os corações (sem fim no fácil, o número no normal e no difícil).
            var faceColor = level == DifficultyLevel.Easy ? Estilo.Good : level == DifficultyLevel.Normal ? Estilo.Accent : Estilo.Bad;
            UiKit.Picture("Band", card, Estilo.SpriteDisc(faceColor), Mid, Mid, new Vector2(0f, 245f), new Vector2(92f, 92f));
            for (var i = 0; i <= (int)level; i++)
                UiKit.Picture("Star", card, Icons.Get("star"), Mid, Mid, new Vector2(-225f + i * 56f, 245f), Vector2.one * 52f);
            var hearts = Difficulty.Hearts(level);
            UiKit.Picture("Heart", card, Icons.Get("heart"), Mid, Mid, new Vector2(80f, 245f), Vector2.one * 84f);
            if (hearts == 0) UiKit.Picture("Endless", card, Estilo.Glyph("infinity"), Mid, Mid, new Vector2(185f, 245f), new Vector2(110f, 70f));
            else Estilo.Number(card, "Count", Mid, Mid, new Vector2(185f, 245f), new Vector2(110f, 80f), Estilo.NumberBig, TextAnchor.MiddleLeft);
            if (hearts > 0) card.Find("Count").GetComponent<Text>().text = hearts.ToString();

            if (level == DifficultyLevel.Easy) BuildEasy(card);
            else if (level == DifficultyLevel.Normal) BuildNormal(card);
            else BuildHard(card);
        }

        // Fácil: o robô e as ferramentas dando voltas, e uma barra riscada (não existe).
        private void BuildEasy(RectTransform card)
        {
            var robot = UiKit.Picture("Robot", card, Icons.Get("robot"), Mid, Mid, new Vector2(0f, 30f), Vector2.one * 170f);
            var items = new Image[Tools.Length - 2];
            for (var i = 0; i < items.Length; i++)
                items[i] = UiKit.Picture("Tool" + i, card, Estilo.Glyph(Tools[i]), Mid, Mid, Vector2.zero, Vector2.one * 84f);
            _anim.Add(t =>
            {
                robot.rectTransform.anchoredPosition = new Vector2(0f, 30f + Mathf.Sin(t * 3f) * 8f);
                for (var i = 0; i < items.Length; i++)
                {
                    var a = t * 1.4f + i * Mathf.PI * 2f / items.Length;
                    items[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a) * 190f, 30f + Mathf.Sin(a) * 110f);
                }
            });
            var bar = BarMock(card, new Vector2(0f, -200f), 5, null);
            foreach (var s in bar) s.Disc.color = new Color(1f, 1f, 1f, 0.35f);
            UiKit.Picture("NoBar", card, Estilo.Glyph("no"), Mid, Mid, new Vector2(0f, -200f), Vector2.one * 140f);
        }

        // Normal: barra de 5, ombros que trocam e o dedo que toca.
        private void BuildNormal(RectTransform card)
        {
            var bar = BarMock(card, new Vector2(0f, -30f), 5, Tools);
            var l = UiKit.Picture("L1", card, Estilo.Glyph("bumper-l"), Mid, Mid, new Vector2(-165f, 105f), Vector2.one * 130f);
            var r = UiKit.Picture("R1", card, Estilo.Glyph("bumper-r"), Mid, Mid, new Vector2(165f, 105f), Vector2.one * 130f);
            var finger = UiKit.Picture("Finger", card, Estilo.Glyph("finger"), Mid, Mid, Vector2.zero, Vector2.one * FingerPx);
            UiKit.Picture("Use", card, Estilo.Glyph("trigger-r"), Mid, Mid, new Vector2(0f, -215f), Vector2.one * 140f);
            _anim.Add(t =>
            {
                var step = Mathf.FloorToInt(t / CycleS);
                var sel = step % 5;
                var phase = (t / CycleS) % 1f;
                Highlight(bar, sel);
                var pulse = phase < 0.3f ? 1.15f : 1f;
                r.rectTransform.localScale = Vector3.one * pulse;
                l.rectTransform.localScale = Vector3.one * (step % 4 == 3 && phase < 0.3f ? 1.15f : 1f);
                // O dedo desce sobre o lugar da vez em passos alternados (toque escolhe também).
                var tapping = step % 2 == 1;
                finger.enabled = tapping;
                var tap = Mathf.Sin(Mathf.Clamp01(phase / 0.5f) * Mathf.PI);
                PlaceFinger(finger, bar[sel].Pos, tap);
                PulseGlow(bar, sel, tapping, tap);
                r.color = tapping ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            });
        }

        // Difícil: barra de 3 e interruptores; um liga e desliga e a ferramenta fica cinza.
        private void BuildHard(RectTransform card)
        {
            var bar = BarMock(card, new Vector2(0f, 0f), 3, Tools);
            var switches = new Image[3];
            var swGlow = new Image[3];
            for (var i = 0; i < 3; i++)
            {
                swGlow[i] = UiKit.Picture("SwGlow" + i, card, Estilo.SpriteDisc(Color.white), Mid, Mid, bar[i].Pos + new Vector2(0f, -66f), Vector2.one * 84f);
                swGlow[i].color = new Color(1f, 1f, 1f, 0f);
                switches[i] = UiKit.Picture("Sw" + i, card, Estilo.Glyph("switch-on"), Mid, Mid, bar[i].Pos + new Vector2(0f, -66f), new Vector2(64f, 38f));
            }
            var n = UiKit.Picture("North", card, Estilo.PadFace(PadLayouts.Current(), "Y"), Mid, Mid, new Vector2(0f, 120f), Estilo.PadBox(170f));
            _north = n;
            var l = UiKit.Picture("L1", card, Estilo.Glyph("bumper-l"), Mid, Mid, new Vector2(-190f, 120f), Vector2.one * 110f);
            var r = UiKit.Picture("R1", card, Estilo.Glyph("bumper-r"), Mid, Mid, new Vector2(190f, 120f), Vector2.one * 110f);
            UiKit.Picture("Use", card, Estilo.Glyph("trigger-r"), Mid, Mid, new Vector2(0f, -245f), Vector2.one * 110f);
            var finger = UiKit.Picture("Finger", card, Estilo.Glyph("finger"), Mid, Mid, Vector2.zero, Vector2.one * FingerPx);
            _anim.Add(t =>
            {
                var step = Mathf.FloorToInt(t / CycleS);
                var phase = (t / CycleS) % 1f;
                var sel = step % 3;
                Highlight(bar, sel);
                // A cada dois passos a ferramenta da vez é desligada e depois ligada de novo.
                var off = step % 4 >= 2;
                var target = sel;
                for (var i = 0; i < 3; i++)
                {
                    var thisOff = off && i == target;
                    switches[i].sprite = Estilo.Glyph(thisOff ? "switch-off" : "switch-on");
                    bar[i].Icon.color = thisOff ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
                    Paint(bar[i].Disc, thisOff ? Estilo.Locked : (i == sel ? Estilo.Accent : Estilo.Cream));
                    bar[i].Disc.rectTransform.localScale = Vector3.one * (i == sel ? 1.18f : 1f);
                }
                n.rectTransform.localScale = Vector3.one * (step % 2 == 0 && phase < 0.35f ? 1.18f : 1f);
                var tap = Mathf.Sin(Mathf.Clamp01(phase / 0.5f) * Mathf.PI);
                finger.enabled = step % 2 == 1;
                PlaceFinger(finger, switches[sel].rectTransform.anchoredPosition, tap, 19f);
                var tapping = step % 2 == 1;
                for (var i = 0; i < 3; i++)
                {
                    var show = tapping && i == sel;
                    swGlow[i].color = new Color(1f, 1f, 1f, show ? 0.3f + 0.5f * tap : 0f);
                    swGlow[i].rectTransform.localScale = Vector3.one * (show ? 1f + 0.15f * tap : 1f);
                }
                l.rectTransform.localScale = r.rectTransform.localScale = Vector3.one * (phase < 0.3f ? 1.1f : 1f);
            });
        }

        // ---- barra de mentira ----

        private sealed class MockSlot { public Image Disc, Icon, Glow; public Vector2 Pos; }

        private static List<MockSlot> BarMock(RectTransform card, Vector2 center, int count, string[] tools)
        {
            var w = count * SlotPx + (count - 1) * SlotGap + 28f;
            Estilo.Pill(card, "Bar", Estilo.WellColor, Mid, Mid, center, new Vector2(w, SlotPx + 26f));
            var list = new List<MockSlot>();
            for (var i = 0; i < count; i++)
            {
                var pos = center + new Vector2((i - (count - 1) * 0.5f) * (SlotPx + SlotGap), 0f);
                var glow = UiKit.Picture("Glow" + i, card, Estilo.SpriteRing(9f), Mid, Mid, pos, Vector2.one * SlotPx * 1.45f);
                glow.color = new Color(1f, 1f, 1f, 0f);
                var disc = UiKit.Picture("Slot" + i, card, Estilo.SpriteDisc(Estilo.Cream), Mid, Mid, pos, Vector2.one * SlotPx);
                var icon = UiKit.Picture("Icon", disc.transform, Estilo.Glyph(tools != null ? tools[i % tools.Length] : Tools[i % Tools.Length]), Mid, Mid, Vector2.zero, Vector2.one * SlotPx * 0.74f);
                list.Add(new MockSlot { Disc = disc, Icon = icon, Glow = glow, Pos = pos });
            }
            return list;
        }

        // A ponta do dedo (70,188 de 256) vai ao alvo; o toque é a mão chegando de baixo à direita e apertando (tap 0..1).
        // Anel claro que pulsa atrás do ícone tocado; os outros ficam apagados.
        private static void PulseGlow(List<MockSlot> bar, int index, bool on, float tap)
        {
            for (var i = 0; i < bar.Count; i++)
            {
                var g = bar[i].Glow;
                var show = on && i == index;
                g.color = new Color(1f, 1f, 1f, show ? 0.35f + 0.6f * tap : 0f);
                g.rectTransform.localScale = Vector3.one * (show ? 1f + 0.18f * tap : 1f);
            }
        }

        private static void PlaceFinger(Image finger, Vector2 target, float tap, float halfHeight = SlotPx * 0.5f)
        {
            var k = FingerPx / 256f;
            var tipFromCenter = new Vector2(70f - 128f, 188f - 128f) * k;
            // A ponta encosta na borda de baixo do ícone (não cobre o desenho) e chega de baixo à direita.
            var away = new Vector2(1f, -1f) * (10f * (1f - tap));
            finger.rectTransform.anchoredPosition = target + new Vector2(0f, -halfHeight) - tipFromCenter + away;
            finger.rectTransform.localScale = Vector3.one * (1f - 0.06f * tap);
        }

        private static void Paint(Image disc, Color c) { disc.sprite = Estilo.SpriteDisc(c); }

        private static void Highlight(List<MockSlot> bar, int selected)
        {
            for (var i = 0; i < bar.Count; i++)
            {
                Paint(bar[i].Disc, i == selected ? Estilo.Accent : Estilo.Cream);
                bar[i].Disc.rectTransform.localScale = Vector3.one * (i == selected ? 1.18f : 1f);
            }
        }
    }
}
