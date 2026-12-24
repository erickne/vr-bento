using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>O que a criança vê por cima do jogo: porcas, missão atual e efeitos ativos. Só ícones e números.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private const float CheckBarPx = 14f;      // altura da barra de progresso de cada tarefa
        private const float CheckBarGapPx = 4f;    // vão entre o ícone e a barra
        // Ajustes (tempos em segundos, tamanhos em pixels da tela de referência 1920x1080).
        private const float PopScale = 1.3f;
        private const float PopSeconds = 0.2f;
        private const int MaxDots = 8;
        private const float MissionStarSeconds = 2f;
        private const float LevelStarsSeconds = 4f;
        private const float PauseCornerPx = 160f;
        private const float DotPx = 32f;
        private static readonly Color Glass = new Color(0.06f, 0.05f, 0.12f, 0.62f);

        // Corações (só nos níveis com vidas).
        private const float HeartPx = 52f;
        private const float HeartGapPx = 4f;
        private const float HeartPadPx = 10f;
        private const float HeartsRightPx = PauseCornerPx + 10f;
        private const float HeartShakeSeconds = 0.6f;
        private const float HeartShakePx = 10f;
        private const float HeartBlinkHz = 8f;
        private static readonly Color EmptyHeart = new Color(0.2f, 0.16f, 0.26f, 0.6f);

        // Recarga do disparo e fôlego da corrida, embaixo no meio. Sem texto: anel que enche e barra.
        private const float RechargePx = 72f;
        private const float StaminaWidthPx = 260f;
        private const float StaminaHeightPx = 22f;
        private const float StatusBottomPx = 40f;
        private const float RechargeDimAlpha = 0.35f;
        private static readonly Color StaminaColor = new Color(0.35f, 0.9f, 0.4f, 1f);
        private static readonly Color StaminaTiredColor = new Color(0.95f, 0.35f, 0.3f, 1f);
        private static readonly Color RingColor = new Color(1f, 0.85f, 0.2f, 1f);

        private static readonly string[] EffectStats = { Stat.Speed, Stat.Jump, Stat.Magnet };

        private sealed class Effect
        {
            public string Stat;
            public GameObject Root;
            public RectTransform Fill;
            public float Total;
            public float Elapsed;
        }

        private GameContext _game;
        private Canvas _canvas;
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        private Text _nutText, _gearText, _packText;
        private GameObject _packPill;
        /// <summary>Vilões na mochila mostrados no HUD.</summary>
        public int ShownVillains { get; private set; }
        private GameObject _gearPill;
        private float _nutPop = PopSeconds, _gearPop = PopSeconds;

        private GameObject _card;
        private Image _cardIcon, _cardStar;
        private RectTransform _dotsRow;
        private Text _countText;
        private readonly List<Image> _dots = new List<Image>();
        private float _cardTimer;
        private GameObject _levelStars;
        private float _levelTimer;

        private RectTransform _checklist;
        private readonly List<GameObject> _checkItems = new List<GameObject>();
        private string[] _checkIcons = Array.Empty<string>();

        /// <summary>Quantas missões da lista já têm o visto.</summary>
        public int ChecklistDone { get; private set; }
        /// <summary>Quantas missões a lista mostra.</summary>
        public int ChecklistCount => _checkIcons.Length;
        /// <summary>Quanto da tarefa atual já foi feito, de 0 a 1: enche a barra embaixo do ícone dela.</summary>
        public float ChecklistFraction { get; private set; }
        /// <summary>Quantas barras de progresso a lista mostra (uma por tarefa).</summary>
        public int ChecklistBars { get; private set; }

        private RectTransform _hearts;
        private readonly List<Image> _heartIcons = new List<Image>();
        private float _heartShake = HeartShakeSeconds;
        private int _heartLost = -1;

        private RectTransform _abilityRow, _effectStack;
        private readonly HashSet<string> _abilityIcons = new HashSet<string>();
        private readonly List<Effect> _effects = new List<Effect>();

        /// <summary>Quantas porcas aparecem agora (para os testes).</summary>
        public int ShownNuts { get; private set; }
        /// <summary>Quantas engrenagens aparecem agora.</summary>
        public int ShownGears { get; private set; }
        /// <summary>Nome do ícone do passo de missão mostrado.</summary>
        public string MissionIcon { get; private set; } = "";
        /// <summary>Quantas bolinhas a missão atual tem (0 se o passo é único).</summary>
        public int MissionDots { get; private set; }
        /// <summary>Quantas bolinhas já viraram visto.</summary>
        public int MissionDotsDone { get; private set; }
        /// <summary>Quantos efeitos temporários estão na tela.</summary>
        public int ActiveEffects => _effects.Count;
        /// <summary>Quantos corações cheios aparecem (0 se a fileira está escondida).</summary>
        public int ShownHearts { get; private set; }
        /// <summary>Quantos lugares de coração a fileira tem (0 no nível fácil, que não mostra nada).</summary>
        public int ShownHeartSlots { get; private set; }
        /// <summary>Verdadeiro enquanto a fileira de corações aparece.</summary>
        public bool HeartsVisible => _hearts != null && _hearts.gameObject.activeSelf;
        /// <summary>Verdadeiro enquanto a fileira treme e o coração perdido pisca.</summary>
        public bool HeartsShaking => _heartShake < HeartShakeSeconds;
        /// <summary>Quantas habilidades permanentes têm ícone fixo.</summary>
        public int AbilityIcons => _abilityIcons.Count;
        /// <summary>Verdadeiro enquanto as três estrelas de fim de nível aparecem.</summary>
        public bool LevelStarsShown => _levelStars != null && _levelStars.activeSelf;
        /// <summary>O ícone de bolha com anel de recarga aparece (joystick, teclado e óculos; no toque o anel fica no botão).</summary>
        public bool RechargeShown => _rechargeRoot != null && _rechargeRoot.activeSelf;
        /// <summary>Quanto o anel de recarga está cheio, 0 a 1. 1 = pode disparar.</summary>
        public float ShownRecharge { get; private set; } = 1f;
        /// <summary>A barra de fôlego aparece (só quando o fôlego não está cheio).</summary>
        public bool StaminaShown => _staminaRoot != null && _staminaRoot.activeSelf;
        /// <summary>Fôlego mostrado na barra, 0 a 1.</summary>
        public float ShownStamina { get; private set; } = 1f;
        /// <summary>A barra está vermelha: o fôlego acabou e ainda não dá para correr.</summary>
        public bool ShownExhausted { get; private set; }

        private GameObject _rechargeRoot, _staminaRoot;
        private Image _rechargeIcon, _rechargeRing, _staminaFill;
        private bool _sawRecharge;

        /// <summary>A fileira de ícones do cinto de itens.</summary>
        public ItemBar ItemBar { get; private set; }
        /// <summary>Ícone do item na mão, no anel de recarga (o painel do óculos lê daqui).</summary>
        public string ActiveItemIcon { get; private set; } = "bubble";

        // O anel de recarga mostra o item que está na mão.
        private void ShowActiveItem(string item)
        {
            ActiveItemIcon = _game.Items.IconOf(item);
            if (_rechargeIcon != null) _rechargeIcon.sprite = Icons.Get(ActiveItemIcon);
        }

        /// <summary>Cria o HUD como filho de parent e já o liga aos eventos da partida.</summary>
        public static Hud Create(GameContext game, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("Hud", parent, 50, false);
            var hud = canvas.gameObject.AddComponent<Hud>();
            hud.Init(game, canvas);
            return hud;
        }

        /// <summary>Mostra ou esconde tudo (some durante cenas). No óculos vale para o painel do óculos.</summary>
        public void SetVisible(bool visible)
        {
            Shown = visible;
            SyncGoggles();
        }

        /// <summary>O que o jogo pediu (SetVisible), valha para a tela ou para o óculos.</summary>
        public bool Shown { get; private set; } = true;
        /// <summary>Verdadeiro enquanto o HUD de tela (overlay) aparece. No óculos fica sempre escondido.</summary>
        public bool ScreenVisible => _canvas != null && _canvas.enabled;
        /// <summary>O painel do óculos, só enquanto a câmera é a do óculos (null na tela, inclusive em primeira pessoa).</summary>
        public GogglesHud Goggles => _goggles != null ? _goggles : null;
        /// <summary>Os ícones da lista de tarefas, na ordem (o painel do óculos lê daqui).</summary>
        public IReadOnlyList<string> ChecklistIcons => _checkIcons;

        private GogglesHud _goggles;
        private Transform _gogglesPivot;

        // Imagem dividida não mostra overlay direito: no óculos o overlay some e um painel no mundo, preso ao corpo, toma o lugar.
        private void SyncGoggles()
        {
            // Só o óculos troca de HUD: a primeira pessoa na tela usa o HUD de tela, como a terceira.
            var fp = _game?.Camera as FirstPersonCamera;
            var pivot = fp != null && fp.Goggles ? fp.transform : null;
            if (pivot != _gogglesPivot || (pivot != null && _goggles == null))
            {
                if (_goggles != null) Destroy(_goggles.gameObject);
                _goggles = pivot != null ? GogglesHud.Create(this, pivot) : null;
                _gogglesPivot = pivot;
            }
            if (_canvas != null) _canvas.enabled = Shown && pivot == null;
        }

        private void Init(GameContext game, Canvas canvas)
        {
            _game = game;
            _canvas = canvas;
            BuildCounters();
            BuildMissionCard();
            BuildLevelStars();
            BuildRightColumn();
            BuildHearts();
            BuildStatus();
            ItemBar = ItemBar.Create(game, transform);
            _subs.Add(game.Events.Subscribe<BeltChanged>(e => ShowActiveItem(e.Active)));
            _checklist = UiKit.Anchored("Checklist", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -146f), new Vector2(120f, 700f));

            _subs.Add(game.Events.Subscribe<InventoryChanged>(OnInventory));
            _subs.Add(game.Events.Subscribe<MissionStepStarted>(OnStepStarted));
            _subs.Add(game.Events.Subscribe<MissionProgressed>(OnProgressed));
            _subs.Add(game.Events.Subscribe<MissionCompleted>(OnMissionCompleted));
            _subs.Add(game.Events.Subscribe<LevelCompleted>(OnLevelCompleted));
            _subs.Add(game.Events.Subscribe<LivesChanged>(OnLivesChanged));
            _subs.Add(game.Events.Subscribe<BuffStarted>(OnBuff));
            _subs.Add(game.Events.Subscribe<AbilityGranted>(e => AddAbilityIcon(e.Ability)));
            _subs.Add(game.Events.Subscribe<ToolRecharge>(e => { _sawRecharge = true; ShownRecharge = 1f - Mathf.Clamp01(e.Left); }));
            SyncGoggles();

            // O que já existia antes do HUD nascer.
            ShowNuts(game.Inventory.Get("nut"), false);
            ShowGears(game.Inventory.Get("gear"), false);
            ShowVillains(game.Inventory.Get("villain"));
            if (game.Player != null)
                foreach (var ability in game.Player.Abilities.Permanent) AddAbilityIcon(ability);
        }

        /// <summary>
        /// A lista de tarefas do nível, na ordem: um ícone por missão. As feitas ganham visto,
        /// a atual fica grande e acesa, as próximas ficam apagadas.
        /// </summary>
        public void SetChecklist(string[] icons, int done)
        {
            _checkIcons = icons ?? Array.Empty<string>();
            ChecklistDone = Mathf.Clamp(done, 0, _checkIcons.Length);
            ChecklistFraction = 0f;
            DrawChecklist();
        }

        private void DrawChecklist()
        {
            foreach (var item in _checkItems) UiKit.Kill(item);
            _checkItems.Clear();
            ChecklistBars = 0;
            var corner = new Vector2(0f, 1f);
            var middle = new Vector2(0.5f, 0.5f);
            var y = 0f;
            for (var i = 0; i < _checkIcons.Length; i++)
            {
                var current = i == ChecklistDone;
                var done = i < ChecklistDone;
                var size = current ? 104f : 76f;
                var back = current ? new Color(1f, 1f, 1f, 0.96f) : done ? new Color(0.2f, 0.62f, 0.3f, 0.9f) : Glass;
                var chip = UiKit.Panel("Task" + i, _checklist, back, corner, corner, new Vector2(0f, y), new Vector2(size, size));
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(_checkIcons[i]), middle, middle, Vector2.zero, Vector2.one * size * 0.7f);
                if (!current && !done) icon.color = new Color(1f, 1f, 1f, 0.45f);
                if (done)
                    UiKit.Picture("Check", chip.transform, Icons.Get("check"), new Vector2(1f, 0f), middle, new Vector2(-8f, 8f), new Vector2(44f, 44f));
                _checkItems.Add(chip.gameObject);
                // Barra de progresso de cada tarefa: cheia nas feitas, parcial na atual, vazia nas próximas.
                var track = UiKit.Panel("Bar" + i, _checklist, new Color(0f, 0f, 0f, 0.45f), corner, corner, new Vector2(0f, y - size - CheckBarGapPx), new Vector2(size, CheckBarPx));
                var part = done ? 1f : current ? ChecklistFraction : 0f;
                if (part > 0f)
                    UiKit.Panel("Fill", track.transform, new Color(0.35f, 0.9f, 0.4f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(Mathf.Max(6f, (size - 4f) * part), CheckBarPx - 4f));
                _checkItems.Add(track.gameObject);
                ChecklistBars = i + 1;
                y -= size + CheckBarGapPx + CheckBarPx + 10f;
            }
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        // ---- montagem ----

        private void BuildCounters()
        {
            // Uma pastilha por coisa, estreitas: num iPad (4:3) o cartão da missão cabe ao lado sem encostar.
            _nutText = Counter("Nuts", "nut", 30f, out _);
            _gearText = Counter("Gears", "gear", 240f, out _gearPill);
            // Engrenagem só aparece depois da primeira: um "0" não diz nada a quem não lê.
            _gearPill.SetActive(false);
            // Mochila: vilões que a criança encolheu. Também só aparece depois do primeiro.
            _packText = Counter("Pack", "backpack", 30f, out _packPill);
            // Embaixo das porcas: ao lado não cabe num iPad sem encostar no cartão da missão.
            ((RectTransform)_packPill.transform).anchoredPosition = new Vector2(30f, -136f);
            _packPill.SetActive(false);
        }

        private Text Counter(string name, string icon, float x, out GameObject pill)
        {
            var corner = new Vector2(0f, 1f);
            var bg = UiKit.Panel(name, transform, Glass, corner, corner, new Vector2(x, -30f), new Vector2(200f, 96f));
            pill = bg.gameObject;
            var left = new Vector2(0f, 0.5f);
            UiKit.Picture("Icon", bg.transform, Icons.Get(icon), left, left, new Vector2(14f, 0f), new Vector2(72f, 72f));
            return UiKit.Label("Count", bg.transform, left, left, new Vector2(98f, 0f), new Vector2(96f, 90f));
        }

        private void BuildMissionCard()
        {
            var top = new Vector2(0.5f, 1f);
            var bg = UiKit.Panel("MissionCard", transform, Glass,
                top, top, new Vector2(0f, -30f), new Vector2(460f, 96f));
            _card = bg.gameObject;
            var left = new Vector2(0f, 0.5f);
            _cardIcon = UiKit.Picture("StepIcon", _card.transform, Icons.Get("circle"), left, left, new Vector2(16f, 0f), new Vector2(72f, 72f));
            _dotsRow = UiKit.Anchored("Dots", _card.transform, left, left, new Vector2(108f, 0f), new Vector2(340f, 80f));
            var layout = _dotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            _countText = UiKit.Label("DoneOfCount", _card.transform, left, left, new Vector2(118f, 0f), new Vector2(320f, 90f));
            var center = new Vector2(0.5f, 0.5f);
            _cardStar = UiKit.Picture("BigStar", _card.transform, Icons.Get("star"), center, center, Vector2.zero, new Vector2(84f, 84f));
            _card.SetActive(false);
        }

        private void BuildLevelStars()
        {
            var center = new Vector2(0.5f, 0.5f);
            _levelStars = UiKit.Anchored("LevelStars", transform, center, center, Vector2.zero, new Vector2(900f, 300f)).gameObject;
            var star = Icons.Get("star");
            UiKit.Picture("StarA", _levelStars.transform, star, center, center, new Vector2(-300f, -20f), new Vector2(260f, 260f));
            UiKit.Picture("StarB", _levelStars.transform, star, center, center, new Vector2(0f, 30f), new Vector2(300f, 300f));
            UiKit.Picture("StarC", _levelStars.transform, star, center, center, new Vector2(300f, -20f), new Vector2(260f, 260f));
            _levelStars.SetActive(false);
        }

        private void BuildHearts()
        {
            // No alto, à esquerda do botão de pausa; escondida até o app dizer que há corações (LivesChanged com Max > 0).
            var topRight = new Vector2(1f, 1f);
            _hearts = UiKit.Panel("Hearts", transform, Glass, topRight, topRight,
                new Vector2(-HeartsRightPx, -30f), new Vector2(100f, HeartPx + HeartPadPx * 2f)).rectTransform;
            _hearts.gameObject.SetActive(false);
        }

        private void BuildRightColumn()
        {
            var topRight = new Vector2(1f, 1f);
            var column = UiKit.Anchored("Right", transform, topRight, topRight, new Vector2(-30f, -PauseCornerPx), new Vector2(320f, 800f));
            var vertical = column.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.spacing = 14f;
            vertical.childAlignment = TextAnchor.UpperRight;
            vertical.childControlWidth = false;
            vertical.childControlHeight = false;
            vertical.childForceExpandWidth = false;
            vertical.childForceExpandHeight = false;

            _abilityRow = UiKit.Anchored("Abilities", column, topRight, topRight, Vector2.zero, new Vector2(320f, 64f));
            var row = _abilityRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            _effectStack = UiKit.Anchored("Effects", column, topRight, topRight, Vector2.zero, new Vector2(320f, 600f));
            var stack = _effectStack.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 12f;
            stack.childAlignment = TextAnchor.UpperRight;
            stack.childControlWidth = false;
            stack.childControlHeight = false;
            stack.childForceExpandWidth = false;
            stack.childForceExpandHeight = false;
        }

        // ---- eventos ----

        private void OnInventory(InventoryChanged e)
        {
            if (e.Kind == "nut") ShowNuts(e.Total, true);
            else if (e.Kind == "gear") ShowGears(e.Total, true);
            else if (e.Kind == "villain") ShowVillains(e.Total);
        }

        private void ShowNuts(int total, bool pop)
        {
            if (pop && total != ShownNuts) _nutPop = 0f;
            ShownNuts = total;
            _nutText.text = total.ToString();
        }

        private void ShowVillains(int total)
        {
            ShownVillains = total;
            _packText.text = total.ToString();
            _packPill.SetActive(total > 0);
        }

        private void ShowGears(int total, bool pop)
        {
            if (pop && total != ShownGears) _gearPop = 0f;
            ShownGears = total;
            _gearText.text = total.ToString();
            if (total > 0) _gearPill.SetActive(true);
        }

        private void OnLivesChanged(LivesChanged e)
        {
            if (e.Max <= 0)
            {
                ShownHearts = 0;
                ShownHeartSlots = 0;
                _hearts.gameObject.SetActive(false);
                return;
            }
            if (_heartIcons.Count != e.Max)
            {
                foreach (var icon in _heartIcons) UiKit.Kill(icon.gameObject);
                _heartIcons.Clear();
                var left = new Vector2(0f, 0.5f);
                for (var i = 0; i < e.Max; i++)
                {
                    var x = HeartPadPx + i * (HeartPx + HeartGapPx);
                    _heartIcons.Add(UiKit.Picture("Heart" + i, _hearts, Icons.Get("heart"), left, left, new Vector2(x, 0f), new Vector2(HeartPx, HeartPx)));
                }
                _hearts.sizeDelta = new Vector2(HeartPadPx * 2f + e.Max * HeartPx + (e.Max - 1) * HeartGapPx, HeartPx + HeartPadPx * 2f);
            }
            var leftHearts = Mathf.Clamp(e.Left, 0, e.Max);
            // Perdeu: o último coração cheio que ficou vazio pisca e a fileira treme.
            if (leftHearts < ShownHearts && ShownHeartSlots == e.Max)
            {
                _heartLost = leftHearts;
                _heartShake = 0f;
            }
            ShownHearts = leftHearts;
            ShownHeartSlots = e.Max;
            for (var i = 0; i < _heartIcons.Count; i++) _heartIcons[i].color = i < leftHearts ? Color.white : EmptyHeart;
            _hearts.gameObject.SetActive(true);
        }

        private void UpdateHearts(float dt)
        {
            if (_heartShake >= HeartShakeSeconds) return;
            _heartShake += dt;
            var done = _heartShake >= HeartShakeSeconds;
            var x = done ? 0f : Mathf.Sin(_heartShake * 60f) * HeartShakePx * (1f - _heartShake / HeartShakeSeconds);
            _hearts.anchoredPosition = new Vector2(-HeartsRightPx + x, -30f);
            if (_heartLost >= 0 && _heartLost < _heartIcons.Count)
            {
                var blink = !done && Mathf.Sin(_heartShake * HeartBlinkHz * Mathf.PI * 2f) > 0f;
                _heartIcons[_heartLost].color = blink ? Color.white : EmptyHeart;
            }
        }

        private void OnStepStarted(MissionStepStarted e)
        {
            _cardTimer = 0f;
            _card.SetActive(true);
            _cardStar.gameObject.SetActive(false);
            _cardIcon.gameObject.SetActive(true);
            MissionIcon = e.Icon ?? "";
            _cardIcon.sprite = Icons.Get(e.Icon);
            MissionDots = e.Count > 1 ? e.Count : 0;
            MissionDotsDone = 0;

            foreach (var dot in _dots) UiKit.Kill(dot.gameObject);
            _dots.Clear();
            if (MissionDots > 0 && MissionDots <= MaxDots)
            {
                for (var i = 0; i < MissionDots; i++)
                {
                    var dot = UiKit.Picture("Dot" + i, _dotsRow, Icons.Get("circle"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(DotPx, DotPx));
                    _dots.Add(dot);
                }
            }
            _dotsRow.gameObject.SetActive(true);
            RefreshDots(e.Count);
        }

        private void OnProgressed(MissionProgressed e)
        {
            MissionDotsDone = Mathf.Clamp(e.Done, 0, Mathf.Max(e.Count, 0));
            if (MissionDots == 0 && e.Count > 1) MissionDots = e.Count;
            RefreshDots(e.Count);
            var part = e.Count > 0 ? Mathf.Clamp01((float)e.Done / e.Count) : 0f;
            if (!Mathf.Approximately(part, ChecklistFraction)) { ChecklistFraction = part; DrawChecklist(); }
        }

        private void RefreshDots(int count)
        {
            for (var i = 0; i < _dots.Count; i++)
            {
                var done = i < MissionDotsDone;
                _dots[i].sprite = Icons.Get(done ? "check" : "circle");
                _dots[i].color = done ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
            var useNumbers = MissionDots > MaxDots;
            _countText.gameObject.SetActive(useNumbers);
            if (useNumbers) _countText.text = MissionDotsDone + "/" + Mathf.Max(count, MissionDots);
        }

        private void OnMissionCompleted(MissionCompleted e)
        {
            ChecklistFraction = 0f;
            if (ChecklistDone < _checkIcons.Length) { ChecklistDone++; DrawChecklist(); }
            _card.SetActive(true);
            _cardIcon.gameObject.SetActive(false);
            _dotsRow.gameObject.SetActive(false);
            _countText.gameObject.SetActive(false);
            _cardStar.gameObject.SetActive(true);
            _cardTimer = MissionStarSeconds;
        }

        private void OnLevelCompleted(LevelCompleted e)
        {
            _levelStars.SetActive(true);
            _levelTimer = LevelStarsSeconds;
        }

        private void OnBuff(BuffStarted e)
        {
            if (Array.IndexOf(EffectStats, e.Stat) < 0) return;
            var effect = _effects.Find(x => x.Stat == e.Stat);
            if (effect == null)
            {
                effect = BuildEffect(e.Stat);
                _effects.Add(effect);
            }
            // O mesmo efeito pego de novo renova o tempo.
            effect.Total = Mathf.Max(e.Seconds, 0.01f);
            effect.Elapsed = 0f;
            SetFill(effect, 1f);
        }

        private Effect BuildEffect(string stat)
        {
            var topRight = new Vector2(1f, 1f);
            var root = UiKit.Panel("Effect_" + stat, _effectStack, Glass, topRight, topRight, Vector2.zero, new Vector2(112f, 128f)).rectTransform;
            var top = new Vector2(0.5f, 1f);
            UiKit.Picture("Icon", root, Icons.Get(stat), top, top, new Vector2(0f, -10f), new Vector2(80f, 80f));
            var bottom = new Vector2(0.5f, 0f);
            UiKit.Panel("BarBack", root, new Color(0f, 0f, 0f, 0.5f), bottom, bottom, new Vector2(0f, 12f), new Vector2(88f, 16f));
            var fill = UiKit.Panel("BarFill", root.Find("BarBack"), new Color(0.4f, 0.9f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(100f, 18f));
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            return new Effect { Stat = stat, Root = root.gameObject, Fill = fillRect, Total = 1f };
        }

        private static void SetFill(Effect effect, float fraction) =>
            effect.Fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);

        private void AddAbilityIcon(string ability)
        {
            string icon;
            if (ability == Ability.DoubleJump) icon = "jump";
            else if (ability == Ability.Glide) icon = "wing";
            else return;
            if (!_abilityIcons.Add(ability)) return;
            var right = new Vector2(1f, 0.5f);
            UiKit.Picture("Ability_" + ability, _abilityRow, Icons.Get(icon), right, right, Vector2.zero, new Vector2(56f, 56f));
        }

        // ---- quadro a quadro ----

        private void Update()
        {
            SyncGoggles();
            var dt = Time.deltaTime;
            _nutPop = Pop(_nutText, _nutPop, dt);
            _gearPop = Pop(_gearText, _gearPop, dt);
            UpdateHearts(dt);
            UpdateStatus();

            if (_cardTimer > 0f)
            {
                _cardTimer -= dt;
                if (_cardTimer <= 0f) _card.SetActive(false);
            }
            if (_levelTimer > 0f)
            {
                _levelTimer -= dt;
                if (_levelTimer <= 0f) _levelStars.SetActive(false);
            }

            var abilities = _game.Player?.Abilities;
            for (var i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.Elapsed += dt;
                var left = abilities != null ? abilities.SecondsLeft(effect.Stat) : 0f;
                // Também some pelo relógio próprio, caso ninguém chame Tick nos efeitos.
                if (left <= 0f || effect.Elapsed >= effect.Total + 0.05f)
                {
                    UiKit.Kill(effect.Root);
                    _effects.RemoveAt(i);
                    continue;
                }
                SetFill(effect, left / effect.Total);
            }
        }

        private void BuildStatus()
        {
            var bottom = new Vector2(0.5f, 0f);
            var status = UiKit.Anchored("Status", transform, bottom, bottom, new Vector2(0f, StatusBottomPx), new Vector2(600f, 120f));
            var middle = new Vector2(0.5f, 0.5f);
            _rechargeRoot = UiKit.Panel("Recharge", status, Glass, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero,
                Vector2.one * (RechargePx + 16f)).gameObject;
            _rechargeIcon = UiKit.Picture("Bubble", _rechargeRoot.transform, Icons.Get("bubble"), middle, middle, Vector2.zero, Vector2.one * RechargePx * 0.7f);
            _rechargeRing = UiKit.Picture("Ring", _rechargeRoot.transform, TouchSprites.Rim, middle, middle, Vector2.zero, Vector2.one * RechargePx);
            _rechargeRing.color = RingColor;
            _rechargeRing.type = Image.Type.Filled;
            _rechargeRing.fillMethod = Image.FillMethod.Radial360;
            _rechargeRing.fillOrigin = (int)Image.Origin360.Top;
            _rechargeRoot.SetActive(false);

            _staminaRoot = UiKit.Panel("Stamina", status, Glass, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, RechargePx + 28f), new Vector2(StaminaWidthPx + 12f, StaminaHeightPx + 12f)).gameObject;
            _staminaFill = UiKit.Panel("Fill", _staminaRoot.transform, StaminaColor, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(6f, 0f), new Vector2(StaminaWidthPx, StaminaHeightPx));
            _staminaRoot.SetActive(false);
        }

        // Anel de recarga (fora do toque, que tem o anel no próprio botão) e barra de fôlego (só quando não está cheio).
        private void UpdateStatus()
        {
            var touch = _game.Input != null && _game.Input.Device == InputDeviceKind.Touch;
            var goggles = _game.Camera != null && _game.Camera.Goggles;
            var showRecharge = _sawRecharge && (!touch || goggles);
            if (_rechargeRoot.activeSelf != showRecharge) _rechargeRoot.SetActive(showRecharge);
            _rechargeRing.fillAmount = ShownRecharge;
            _rechargeRing.enabled = ShownRecharge < 1f;
            var icon = _rechargeIcon.color;
            icon.a = ShownRecharge < 1f ? RechargeDimAlpha : 1f;
            _rechargeIcon.color = icon;

            var motor = _game.Player as PlayerMotor;
            ShownStamina = motor != null ? motor.Stamina : 1f;
            ShownExhausted = motor != null && motor.Exhausted;
            var showStamina = ShownStamina < 0.999f;
            if (_staminaRoot.activeSelf != showStamina) _staminaRoot.SetActive(showStamina);
            _staminaFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(StaminaHeightPx, StaminaWidthPx * ShownStamina), StaminaHeightPx);
            _staminaFill.color = ShownExhausted ? StaminaTiredColor : StaminaColor;
        }

        private static float Pop(Text text, float time, float dt)
        {
            if (time >= PopSeconds) return time;
            time += dt;
            var scale = Mathf.Lerp(PopScale, 1f, Mathf.Clamp01(time / PopSeconds));
            text.rectTransform.localScale = new Vector3(scale, scale, 1f);
            return time;
        }
    }
}
