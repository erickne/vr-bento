using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// O que a pausa conta da fase, só com ícones, barras e números: de onde estamos, corações, tempo,
    /// tarefas, achados, segredos, itens e o mapa. Monta uma vez por fase e só atualiza os valores depois.
    /// </summary>
    internal sealed class PauseInfo
    {
        // Palco 1400x920 (coordenadas a partir do centro).
        private const float TopY = 405f;
        private const float BodyY = 95f, BodyH = 480f;
        private const float CenterX = 0f, MinCardW = 420f, CenterW = 440f, CardGap = 40f, StageMargin = 20f;
        private const float TaskRowMax = 88f, TaskIcon = 64f, TaskBarW = 170f, TaskBarH = 22f;
        private const float CountRow = 72f, CountIcon = 60f, CountBarW = 130f;
        private const float StripH = 84f, StripGap = 14f, SlotMax = 78f, SlotIcon = 62f;
        private const float MapSize = 392f, MapY = 28f;
        private const int HeartsShown = 5;
        private const float HeartPx = 54f, HeartStep = 62f, StarPx = 46f;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        private readonly LevelBrief _brief;
        private readonly float _stageW, _cardW, _sideX;
        private readonly GameContext _game;
        private readonly List<Estilo.Bar> _bars = new List<Estilo.Bar>();
        private readonly List<System.Action<bool>> _updaters = new List<System.Action<bool>>();
        private Text _time;
        private PauseMap _map;

        /// <summary>A raiz de tudo isto (para apagar ao trocar de fase).</summary>
        public RectTransform Root { get; }
        /// <summary>O mapa, quando a fase tem grade (para testes).</summary>
        public PauseMap Map => _map;
        /// <summary>Quantas barras de progresso existem (tarefas e achados), para testes.</summary>
        public int BarCount => _bars.Count;

        private float Ex => _cardW - MinCardW;

        public PauseInfo(GameContext game, LevelBrief brief, Transform parent, float stageWidth)
        {
            // Telas largas: os painéis dos lados crescem para ocupar a largura, o mapa do meio fica do mesmo tamanho.
            _stageW = stageWidth;
            _cardW = Mathf.Max(MinCardW, (stageWidth - CenterW - CardGap * 2f - StageMargin * 2f) * 0.5f);
            _sideX = CenterW * 0.5f + CardGap + _cardW * 0.5f;
            _game = game;
            _brief = brief;
            Root = UiKit.Anchored("Info", parent, Mid, Mid, Vector2.zero, Vector2.zero);
            Root.anchorMin = Vector2.zero; Root.anchorMax = Vector2.one; Root.offsetMin = Root.offsetMax = Vector2.zero;
            BuildTop();
            BuildTasks();
            BuildMap();
            BuildFinds();
            Refresh(0f, true);
        }

        /// <summary>Atualiza números e barras; com instant as barras já nascem no valor.</summary>
        public void Refresh(float dt, bool instant)
        {
            _brief.Refresh();
            foreach (var update in _updaters) update(instant);
            foreach (var bar in _bars) bar.Tick(dt);
            if (_time != null)
            {
                var s = Mathf.FloorToInt(_brief.Seconds);
                _time.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
            }
            if (_map != null && _game.Player != null && _game.Player.Body != null)
                _map.Refresh(_game.Player.Body.position, Time.unscaledTime);
        }

        public void Dispose() => _map?.Dispose();

        // ---- barra de cima: bioma, número da fase, corações e dificuldade, tempo ----

        private void BuildTop()
        {
            var biome = UiKit.Picture("Biome", Root, Estilo.SpriteDisc(Estilo.BiomeColor(_brief.Theme)), Mid, Mid, new Vector2(-_sideX - _cardW * 0.5f + 52f, TopY), Vector2.one * 104f);
            UiKit.Picture("Glyph", biome.transform, Estilo.Glyph(Estilo.BiomeGlyph(_brief.Theme)), Mid, Mid, new Vector2(0f, 3f), Vector2.one * 72f).raycastTarget = false;
            if (_brief.Number > 0)
                Estilo.NumberBadge(Root, "Level", Estilo.Primary, Mid, Mid, new Vector2(-_sideX - _cardW * 0.5f + 157f, TopY - 4f), 80f, _brief.Number);

            // Corações e dificuldade juntos numa pílula.
            Estilo.Pill(Root, "HeartsPill", Estilo.Surface, Mid, Mid, new Vector2(15f, TopY), new Vector2(560f, 92f));
            var infinite = _brief.HeartsMax <= 0;
            var slots = infinite ? 1 : Mathf.Min(_brief.HeartsMax, HeartsShown);
            var startX = -105f - (slots - 1) * HeartStep * 0.5f;
            var hearts = new List<Image>();
            for (var i = 0; i < slots; i++)
            {
                var h = UiKit.Picture("Heart" + i, Root, Icons.Get("heart"), Mid, Mid, new Vector2(startX + i * HeartStep, TopY + 2f), Vector2.one * HeartPx);
                h.raycastTarget = false;
                hearts.Add(h);
            }
            if (infinite)
                Estilo.Number(Root, "Infinite", Mid, Mid, new Vector2(startX + 70f, TopY + 2f), new Vector2(90f, 80f), 70, TextAnchor.MiddleLeft, Estilo.Accent).text = "\u221E";
            _updaters.Add(_ =>
            {
                if (infinite) return;
                for (var i = 0; i < hearts.Count; i++)
                    hearts[i].color = i < _brief.HeartsLeft ? Color.white : new Color(0.3f, 0.24f, 0.4f, 0.85f);
            });
            var stars = (int)_brief.Difficulty + 1;
            for (var i = 0; i < 3; i++)
            {
                var star = UiKit.Picture("Star" + i, Root, Icons.Get("star"), Mid, Mid, new Vector2(170f + (i - 1) * 56f, TopY + 2f), Vector2.one * StarPx);
                star.raycastTarget = false;
                if (i >= stars) star.color = new Color(0.3f, 0.24f, 0.4f, 0.85f);
            }

            // Tempo.
            Estilo.Pill(Root, "TimePill", Estilo.Surface, Mid, Mid, new Vector2(_sideX + _cardW * 0.5f - 125f, TopY), new Vector2(250f, 92f));
            UiKit.Picture("Clock", Root, Icons.Get("clock"), Mid, Mid, new Vector2(_sideX + _cardW * 0.5f - 190f, TopY + 2f), Vector2.one * 60f).raycastTarget = false;
            _time = Estilo.Number(Root, "Time", Mid, Mid, new Vector2(_sideX + _cardW * 0.5f - 95f, TopY), new Vector2(130f, 80f), Estilo.NumberMid);
        }

        // ---- tarefas ----

        private void BuildTasks()
        {
            var card = Estilo.Panel(Root, "TasksCard", Estilo.Surface, Mid, Mid, new Vector2(-_sideX, BodyY), new Vector2(_cardW, BodyH));
            var tasks = _brief.Tasks;
            if (tasks.Count == 0) return;
            var rowH = Mathf.Min(TaskRowMax, (BodyH - 48f) / tasks.Count);
            var top = BodyH * 0.5f - 24f;
            for (var i = 0; i < tasks.Count; i++)
            {
                var index = i;
                var y = top - rowH * (i + 0.5f);
                var row = Estilo.Pill(card.transform, "Task" + i, Estilo.Accent, Mid, Mid, new Vector2(0f, y), new Vector2(_cardW - 30f, rowH - 8f), 0.32f);
                var chip = UiKit.Picture("Icon", card.transform, Estilo.SpriteDisc(Estilo.Cream), Mid, Mid, new Vector2(-140f - Ex * 0.5f, y + 2f), Vector2.one * TaskIcon);
                var icon = UiKit.Picture("Glyph", chip.transform, Estilo.Glyph(tasks[i].Icon), Mid, Mid, new Vector2(0f, 2f), Vector2.one * TaskIcon * 0.7f);
                var bar = Estilo.ProgressBar(card.transform, "Bar", Estilo.Primary, Mid, Mid, new Vector2(-10f, y), new Vector2(TaskBarW + Ex, TaskBarH));
                var tick = UiKit.Picture("Tick", card.transform, Estilo.Glyph("tick"), Mid, Mid, new Vector2(150f + Ex * 0.5f, y), Vector2.one * 56f);
                var count = Estilo.Number(card.transform, "Count", Mid, Mid, new Vector2(150f + Ex * 0.5f, y), new Vector2(90f, 60f), Estilo.NumberSmall);
                _bars.Add(bar);
                _updaters.Add(instant =>
                {
                    var t = _brief.Tasks[index];
                    row.gameObject.SetActive(t.Current);
                    var dim = !t.Done && !t.Current;
                    chip.color = dim ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                    icon.color = dim ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
                    bar.Fill.color = Color.white;
                    bar.Fill.sprite = Estilo.SpritePill(t.Done ? Estilo.Good : t.Current ? Estilo.Accent : Estilo.Primary);
                    bar.Set(t.Fraction, instant);
                    tick.gameObject.SetActive(t.Done);
                    count.gameObject.SetActive(t.Current && t.Count > 1);
                    count.text = t.Have + "/" + t.Count;
                });
            }
        }

        // ---- mapa ----

        private void BuildMap()
        {
            var card = Estilo.Panel(Root, "MapCard", Estilo.Surface, Mid, Mid, new Vector2(CenterX, BodyY), new Vector2(CenterW, BodyH));
            if (_brief.Level != null && _brief.Level.Def != null && _brief.Level.Def.Rows > 0)
                _map = new PauseMap(card.transform, _brief, Mid, Mid, new Vector2(0f, MapY), MapSize);
            // Legenda só com desenhos: você, bandeiras de volta, alvos das tarefas.
            var names = new[] { "robot", "flag", "star" };
            for (var i = 0; i < names.Length; i++)
                UiKit.Picture("Legend" + i, card.transform, Icons.Get(names[i]), Mid, Mid, new Vector2((i - 1) * 110f, -BodyH * 0.5f + 36f), Vector2.one * 48f).raycastTarget = false;
        }

        // ---- achados, segredos e itens ----

        private void BuildFinds()
        {
            var card = Estilo.Panel(Root, "FindsCard", Estilo.Surface, Mid, Mid, new Vector2(_sideX, BodyY), new Vector2(_cardW, BodyH));
            var y = BodyH * 0.5f - 24f;

            CountRow_(card.transform, "nut", () => _brief.NutsFound, () => _brief.NutsTotal, Estilo.Accent, ref y);
            CountRow_(card.transform, "gear", () => _brief.GearsFound, () => _brief.GearsTotal, Estilo.Primary, ref y);
            CountRow_(card.transform, "paw", () => _brief.CreaturesFound, () => _brief.CreaturesTotal, Estilo.Good, ref y);

            if (_brief.Secrets.Count > 0)
            {
                y -= StripGap;
                var cy = y - StripH * 0.5f;
                Estilo.Well(card.transform, "Secrets", Mid, Mid, new Vector2(0f, cy), new Vector2(_cardW - 40f, StripH));
                var n = _brief.Secrets.Count;
                var step = Mathf.Min(SlotMax, (_cardW - 80f) / n);
                for (var i = 0; i < n; i++)
                {
                    var x = (i - (n - 1) * 0.5f) * step;
                    var found = UiKit.Picture("Found" + i, card.transform, Estilo.SpriteDisc(Estilo.Accent), Mid, Mid, new Vector2(x, cy + 1f), Vector2.one * SlotIcon);
                    var hanger = UiKit.Picture("Hanger", found.transform, Icons.Get("hanger"), Mid, Mid, new Vector2(0f, 2f), Vector2.one * SlotIcon * 0.72f);
                    hanger.raycastTarget = false;
                    var locked = Estilo.LockedIcon(card.transform, "Pending" + i, "hanger", Mid, Mid, new Vector2(x, cy), SlotIcon);
                    var index = i;
                    _updaters.Add(_ =>
                    {
                        var f = _brief.Secrets[index].Found;
                        found.gameObject.SetActive(f);
                        locked.gameObject.SetActive(!f);
                    });
                }
                y -= StripH;
            }

            if (_game.Items.Mode != BarMode.Free && BuildToolbox(card.transform, ref y)) { }
            else if (_brief.Items.Count > 0)
            {
                y -= StripGap;
                var cy = y - StripH * 0.5f;
                Estilo.Well(card.transform, "Items", Mid, Mid, new Vector2(0f, cy), new Vector2(_cardW - 40f, StripH));
                var n = _brief.Items.Count;
                var step = Mathf.Min(SlotMax, (_cardW - 80f) / n);
                for (var i = 0; i < n; i++)
                {
                    var x = (i - (n - 1) * 0.5f) * step;
                    var icon = _brief.Items[i].Icon ?? "star";
                    var lit = UiKit.Picture("Owned" + i, card.transform, Estilo.SpriteDisc(Estilo.Cream), Mid, Mid, new Vector2(x, cy + 1f), Vector2.one * SlotIcon);
                    var glyph = UiKit.Picture("Glyph", lit.transform, Estilo.Glyph(icon), Mid, Mid, new Vector2(0f, 2f), Vector2.one * SlotIcon * 0.72f);
                    glyph.raycastTarget = false;
                    var locked = Estilo.LockedIcon(card.transform, "Missing" + i, icon, Mid, Mid, new Vector2(x, cy), SlotIcon);
                    var index = i;
                    _updaters.Add(_ =>
                    {
                        var owned = _brief.Items[index].Owned;
                        lit.gameObject.SetActive(owned);
                        locked.gameObject.SetActive(!owned);
                    });
                }
            }
        }

        // ---- caixa de ferramentas (cartão 112, normal e difícil) ----

        private const float BoxH = 128f, BoxChip = 50f, BoxStep = 58f;
        private const int BoxCols = 6;

        /// <summary>Chips da caixa de ferramentas que o joystick alcança (a pausa os põe no fim da ordem do foco).</summary>
        public readonly List<(Button Button, System.Action<bool> Focus)> Focusables = new List<(Button, System.Action<bool>)>();

        // Todas as ferramentas do jogo: as da criança viram botões (toque guarda na gaveta ou devolve à barra), as outras ficam
        // em silhueta. Em cima, um pontinho por lugar da barra: aceso = ocupado. Barra cheia e a criança quer pôr outra: balança.
        private bool BuildToolbox(Transform card, ref float y)
        {
            var belt = _game.Items;
            var tools = new List<string>();
            foreach (var item in belt.Registered) if (item != ItemBelt.Bubbler) tools.Add(item);
            if (tools.Count == 0) return false;
            y -= StripGap;
            var top = y;
            var cy = y - BoxH * 0.5f;
            Estilo.Well(card, "Toolbox", Mid, Mid, new Vector2(0f, cy), new Vector2(_cardW - 40f, BoxH));

            // Pontinhos dos lugares (a bolha ocupa o primeiro).
            var slots = belt.Slots;
            var dots = new Image[slots];
            for (var i = 0; i < slots; i++)
            {
                var x = (i - (slots - 1) * 0.5f) * 26f;
                dots[i] = UiKit.Picture("Dot" + i, card, Estilo.SpriteDisc(Estilo.Accent), Mid, Mid, new Vector2(x, top - 16f), Vector2.one * 18f);
            }
            var rows = (tools.Count + BoxCols - 1) / BoxCols;
            for (var i = 0; i < tools.Count; i++)
            {
                var item = tools[i];
                var row = i / BoxCols;
                var inRow = Mathf.Min(BoxCols, tools.Count - row * BoxCols);
                var x = ((i % BoxCols) - (inRow - 1) * 0.5f) * BoxStep;
                var ry = top - 34f - BoxChip * 0.5f - row * (BoxChip + 6f);
                var pos = new Vector2(x, ry);
                var chip = UiKit.Picture("Box_" + item, card, Estilo.SpriteDisc(Estilo.Cream), Mid, Mid, pos, Vector2.one * BoxChip);
                chip.raycastTarget = true;
                var glyph = UiKit.Picture("Glyph", chip.transform, Estilo.Glyph(belt.IconOf(item)), Mid, Mid, new Vector2(0f, 1.5f), Vector2.one * BoxChip * 0.72f);
                var drawer = UiKit.Picture("Drawer", chip.transform, Estilo.Glyph("drawer"), Mid, Mid, new Vector2(BoxChip * 0.3f, -BoxChip * 0.3f), Vector2.one * BoxChip * 0.46f);
                var focus = UiKit.Picture("Focus", chip.transform, Estilo.SpriteRing(7f), Mid, Mid, Vector2.zero, Vector2.one * BoxChip * 1.22f);
                focus.color = Estilo.Accent;
                focus.gameObject.SetActive(false);
                var locked = Estilo.LockedIcon(card, "Missing_" + item, belt.IconOf(item), Mid, Mid, pos, BoxChip);
                var button = chip.gameObject.AddComponent<Button>();
                button.targetGraphic = chip;
                button.transition = Selectable.Transition.None;
                chip.gameObject.AddComponent<PressFx>();
                var name = item;
                button.onClick.AddListener(() =>
                {
                    if (!belt.Owns(name)) return;
                    if (belt.OnBar(name)) belt.StoreAway(name);
                    else if (!belt.ReturnToBar(name)) _wobble = (chip.rectTransform, 0.35f);
                });
                Focusables.Add((button, on => focus.gameObject.SetActive(on)));
                var home = pos;
                _updaters.Add(_ =>
                {
                    var owned = belt.Owns(name);
                    chip.gameObject.SetActive(owned);
                    locked.gameObject.SetActive(!owned);
                    if (!owned) return;
                    var onBar = belt.OnBar(name);
                    chip.color = onBar ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                    glyph.color = onBar ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                    drawer.gameObject.SetActive(!onBar);
                    if (_wobble.Rect == chip.rectTransform && _wobble.Left > 0f)
                    {
                        _wobble.Left -= Time.unscaledDeltaTime;
                        chip.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(_wobble.Left * 60f) * 6f, 0f);
                    }
                    else chip.rectTransform.anchoredPosition = home;
                });
            }
            _updaters.Add(_ =>
            {
                var filled = belt.BarCount;
                for (var i = 0; i < dots.Length; i++) dots[i].color = i < filled ? Estilo.Accent : Estilo.Locked;
            });
            y = top - BoxH;
            return true;
        }

        private (RectTransform Rect, float Left) _wobble;

        // Uma linha de achado: ícone, barra e "achados/total". Some quando a fase não tem aquilo.
        private void CountRow_(Transform card, string icon, System.Func<int> found, System.Func<int> total, Color color, ref float y)
        {
            if (total() <= 0 && found() <= 0) return;
            var cy = y - CountRow * 0.5f;
            var chip = UiKit.Picture("Icon", card, Estilo.SpriteDisc(Estilo.Cream), Mid, Mid, new Vector2(-148f - Ex * 0.5f, cy + 2f), Vector2.one * CountIcon);
            UiKit.Picture("Glyph", chip.transform, Icons.Get(icon), Mid, Mid, new Vector2(0f, 2f), Vector2.one * CountIcon * 0.72f).raycastTarget = false;
            var bar = Estilo.ProgressBar(card, "Bar", color, Mid, Mid, new Vector2(-48f, cy), new Vector2(CountBarW + Ex, TaskBarH));
            var text = Estilo.Number(card, "Count", Mid, Mid, new Vector2(135f + Ex * 0.5f, cy), new Vector2(130f, 60f), Estilo.NumberSmall);
            _bars.Add(bar);
            _updaters.Add(instant =>
            {
                var t = Mathf.Max(1, total());
                bar.Set((float)found() / t, instant);
                text.text = found() + "/" + t;
            });
            y -= CountRow;
        }
    }
}
