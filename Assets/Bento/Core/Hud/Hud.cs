using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>O que a criança vê por cima do jogo: porcas, missão atual e efeitos ativos. Só ícones e números.</summary>
    public sealed class Hud : MonoBehaviour
    {
        // Medidas em pixels da tela de referência 1920x1080; cores e cantos vêm do Estilo.
        private const float CheckBarPx = 18f;      // altura da barra de progresso de cada tarefa
        private const float CheckBarGapPx = 6f;    // vão entre o ícone e a barra
        private const int MaxDots = 8;
        private const float MissionStarSeconds = 2f;
        private const float LevelStarsSeconds = 4f;
        private const float PauseCornerPx = 130f;  // lugar do botão de pausa (canvas do toque) no canto de cima
        private const float TopRowPx = Estilo.PillHeight;
        private const float CounterIconPx = 62f;
        private const float CounterTextXPx = 80f;   // onde o número começa, depois do ícone
        private const float CounterPadPx = 20f;     // sobra depois do último algarismo
        private const int CounterFontSize = Estilo.NumberBig - 16;
        private const float MissionCardWidthPx = 400f, MissionCardHeightPx = 92f;
        private const float MissionIconPx = 66f, MissionBarWidthPx = 190f;
        private const float BossCardWidthPx = MissionCardWidthPx, BossCardHeightPx = 84f, BossBarWidthPx = 230f;
        private const float RightColumnTopPx = 112f;
        private const float EffectWidthPx = 112f, EffectHeightPx = 124f;

        // Corações (só nos níveis com vidas).
        private const float HeartPx = 46f;
        private const float HeartGapPx = 4f;
        private const float HeartPadPx = 16f;
        private const float HeartsRightPx = PauseCornerPx + Estilo.Space3;
        private const float HeartShakeSeconds = 0.6f;
        private const float HeartShakePx = 10f;
        private const float HeartBlinkHz = 8f;
        
        // Recarga do disparo e fôlego da corrida, embaixo no meio. Sem texto: anel que enche e barra.
        private const float RechargePx = 84f;
        private const float StaminaWidthPx = 300f;
        private const float StaminaHeightPx = 26f;
        private const float StatusBottomPx = 0f;
        private const float RechargeDimAlpha = 0.35f;

        private static readonly string[] EffectStats = { Stat.Speed, Stat.Jump, Stat.Magnet };

        private sealed class Effect
        {
            public string Stat;
            public GameObject Root;
            public Estilo.Bar Bar;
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
        private float _nutPop = Estilo.PopSeconds, _gearPop = Estilo.PopSeconds;

        private GameObject _card, _cardBody;
        private Image _cardIcon, _cardStar;
        private Estilo.Bar _cardBar;
        private Text _countText;
        private RectTransform _safe;
        private GameObject _bossCard;
        private Estilo.Bar _bossBar;
        private Text _bossCount;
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

        private RectTransform _abilityRow, _effectStack, _counters;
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
        private Image _rechargeIcon, _rechargeRing;
        private Estilo.Bar _staminaBar;
        private bool _sawRecharge, _staminaWasTired;

        /// <summary>A barra de vida do chefão aparece (só durante a luta).</summary>
        public bool BossBarShown => _bossCard != null && _bossCard.activeSelf;
        /// <summary>Quanto da vida do chefão resta, 0 a 1 (alvo da barra).</summary>
        public float BossFraction => _bossBar != null ? _bossBar.Target : 0f;

        /// <summary>A barra do desafio da missão (corrida, fuga, perseguição, defesa), no lugar da barra do chefão.</summary>
        public ChallengeCard Challenge { get; private set; }

        /// <summary>A fileira de ícones do cinto de itens.</summary>
        public ItemBar ItemBar { get; private set; }
        /// <summary>A barra de ferramentas do normal e do difícil (embaixo no meio).</summary>
        public ToolBar ToolBar { get; private set; }
        private RectTransform _status;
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

        /// <summary>Cena de entrada de chefão tocando (cartão 113): o HUD de tela some inteiro (só o convite e a pausa ficam).</summary>
        public bool Cinema { get => _cinema; set { if (_cinema == value) return; _cinema = value; SyncGoggles(); } }
        private bool _cinema;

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
            if (_canvas != null) _canvas.enabled = Shown && !_cinema && pivot == null;
        }

        private void Init(GameContext game, Canvas canvas)
        {
            _game = game;
            _canvas = canvas;
            // Tudo mora dentro da área segura do aparelho mais a margem do Estilo: de 4:3 a 21:9 nada some atrás de entalhe.
            var safe = new GameObject("Safe", typeof(RectTransform), typeof(SafeArea));
            _safe = (RectTransform)safe.transform;
            _safe.SetParent(transform, false);
            BuildCounters();
            BuildMissionCard();
            BuildLevelStars();
            BuildRightColumn();
            BuildHearts();
            BuildBossBar();
            BuildStatus();
            ItemBar = ItemBar.Create(game, _safe);
            // Mesmo lugar da barra do chefão: chefão e desafio nunca aparecem juntos (são passos diferentes).
            Challenge = new ChallengeCard(game, _safe, MissionCardHeightPx + Estilo.Space3,
                (show, height) => ItemBar?.Lower(show ? height + Estilo.Space3 : 0f));
            _subs.Add(Challenge);
            ToolBar = ToolBar.Create(game, _safe);
            _subs.Add(game.Events.Subscribe<BeltChanged>(e => ShowActiveItem(e.Active)));
            _subs.Add(game.Events.Subscribe<BossHealthChanged>(OnBoss));
            _checklist = UiKit.Anchored("Checklist", _safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -(TopRowPx + Estilo.Space4)), new Vector2(120f, 700f));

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
                var size = current ? 96f : 70f;
                var back = current ? Estilo.Accent : done ? Estilo.Good : Estilo.Locked;
                var chip = UiKit.Picture("Task" + i, _checklist, Estilo.SpriteDisc(back), corner, corner, new Vector2(0f, y), new Vector2(size, size));
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(_checkIcons[i]), middle, middle, new Vector2(0f, size * 0.03f), Vector2.one * size * 0.66f);
                if (!current && !done) icon.color = new Color(1f, 1f, 1f, 0.5f);
                if (done)
                    UiKit.Picture("Check", chip.transform, Estilo.Glyph("tick"), new Vector2(1f, 0f), middle, new Vector2(-6f, 8f), new Vector2(38f, 38f));
                _checkItems.Add(chip.gameObject);
                // Barra de progresso de cada tarefa: cheia nas feitas, parcial na atual, vazia nas próximas.
                var bar = Estilo.ProgressBar(_checklist, "Bar" + i, current ? Estilo.Accent : Estilo.Good, corner, corner,
                    new Vector2(0f, y - size - CheckBarGapPx), new Vector2(size, CheckBarPx));
                bar.Set(done ? 1f : current ? ChecklistFraction : 0f, true);
                _checkItems.Add(bar.Root.gameObject);
                ChecklistBars = i + 1;
                y -= size + CheckBarGapPx + CheckBarPx + Estilo.Space2;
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
            // Uma pílula por coisa, em fila no canto de cima. Cada uma tem a largura do seu número (LayoutCounters).
            var corner = new Vector2(0f, 1f);
            _counters = UiKit.Anchored("Counters", _safe, corner, corner, Vector2.zero, new Vector2(0f, TopRowPx));
            _nutText = Counter("Nuts", "nut", out _);
            // Engrenagem e mochila só aparecem depois da primeira: um "0" não diz nada a quem não lê.
            _gearText = Counter("Gears", "gear", out _gearPill);
            _gearPill.SetActive(false);
            _packText = Counter("Pack", "backpack", out _packPill);
            _packPill.SetActive(false);
        }

        private Text Counter(string name, string icon, out GameObject pill)
        {
            var corner = new Vector2(0f, 1f);
            var bg = Estilo.Pill(_counters, name, Estilo.Surface, corner, corner, Vector2.zero, new Vector2(TopRowPx, TopRowPx), 0.94f);
            pill = bg.gameObject;
            var left = new Vector2(0f, 0.5f);
            var chip = UiKit.Picture("Icon", bg.transform, Estilo.SpriteDisc(Estilo.Cream), left, left, new Vector2(10f, 3f), Vector2.one * CounterIconPx);
            UiKit.Picture("Glyph", chip.transform, Icons.Get(icon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.one * CounterIconPx * 0.74f);
            return Estilo.Number(bg.transform, "Count", left, left, new Vector2(CounterTextXPx, 4f), new Vector2(Estilo.NumberBig * 1.7f, TopRowPx), CounterFontSize, TextAnchor.MiddleLeft);
        }

        // As pílulas crescem com o número e a fila nunca passa do cartão da missão, que fica no meio: se não cabe, encolhe junta.
        private void LayoutCounters()
        {
            var x = 0f;
            foreach (var text in new[] { _nutText, _gearText, _packText })
            {
                var pill = (RectTransform)text.transform.parent;
                if (!pill.gameObject.activeSelf) continue;
                var width = CounterTextXPx + text.preferredWidth + CounterPadPx;
                pill.sizeDelta = new Vector2(width, TopRowPx);
                pill.anchoredPosition = new Vector2(x, 0f);
                x += width + Estilo.Space3;
            }
            var room = _safe.rect.width * 0.5f - MissionCardWidthPx * 0.5f - Estilo.Space3;
            var used = x - Estilo.Space3;
            _counters.localScale = Vector3.one * (room > 0f && used > room ? room / used : 1f);
        }

        private void BuildMissionCard()
        {
            var top = new Vector2(0.5f, 1f);
            var mid = new Vector2(0.5f, 0.5f);
            var bg = Estilo.Panel(_safe, "MissionCard", Estilo.Surface, top, top, new Vector2(0f, 0f), new Vector2(MissionCardWidthPx, MissionCardHeightPx), 0.94f);
            _card = bg.gameObject;
            _cardBody = new GameObject("Body", typeof(RectTransform));
            var body = (RectTransform)_cardBody.transform;
            body.SetParent(_card.transform, false);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one; body.offsetMin = body.offsetMax = Vector2.zero;
            var left = new Vector2(0f, 0.5f);
            var chip = UiKit.Picture("Chip", body, Estilo.SpriteDisc(Estilo.Cream), left, left, new Vector2(16f, 3f), Vector2.one * MissionIconPx);
            _cardIcon = UiKit.Picture("StepIcon", chip.transform, Icons.Get("circle"), mid, mid, new Vector2(0f, 2f), Vector2.one * MissionIconPx * 0.74f);
            _cardBar = Estilo.ProgressBar(body, "Bar", Estilo.Accent, left, left, new Vector2(100f, 4f), new Vector2(MissionBarWidthPx, 26f));
            _countText = Estilo.Number(body, "DoneOfCount", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 4f), new Vector2(96f, 70f), Estilo.NumberSmall, TextAnchor.MiddleRight);
            _cardStar = UiKit.Picture("BigStar", _card.transform, Icons.Get("star"), mid, mid, new Vector2(0f, 2f), new Vector2(84f, 84f));
            _card.SetActive(false);
        }

        // Vida do chefão: logo abaixo do cartão da missão; a barra de itens desce enquanto ela está na tela.
        private void BuildBossBar()
        {
            var top = new Vector2(0.5f, 1f);
            var mid = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0f, 0.5f);
            var bg = Estilo.Panel(_safe, "BossCard", Estilo.Surface, top, top, new Vector2(0f, -(MissionCardHeightPx + Estilo.Space3)), new Vector2(BossCardWidthPx, BossCardHeightPx), 0.94f);
            _bossCard = bg.gameObject;
            var chip = UiKit.Picture("Crown", _bossCard.transform, Estilo.SpriteDisc(Estilo.Bad), left, left, new Vector2(14f, 3f), Vector2.one * 58f);
            UiKit.Picture("Glyph", chip.transform, Icons.Get("villain"), mid, mid, new Vector2(0f, 2f), Vector2.one * 42f);
            _bossBar = Estilo.ProgressBar(_bossCard.transform, "Bar", Estilo.Bad, left, left, new Vector2(84f, 4f), new Vector2(BossBarWidthPx, 30f));
            _bossCount = Estilo.Number(_bossCard.transform, "Count", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 4f), new Vector2(80f, 60f), Estilo.NumberSmall, TextAnchor.MiddleRight);
            _bossCard.SetActive(false);
        }

        private void OnBoss(BossHealthChanged e)
        {
            var show = e.Visible && e.Max > 0;
            if (show && !_bossCard.activeSelf) _bossBar.Set((float)e.Current / e.Max, true);
            _bossCard.SetActive(show);
            ItemBar?.Lower(show ? BossCardHeightPx + Estilo.Space3 : 0f);
            if (!show) return;
            _bossBar.Set((float)e.Current / e.Max);
            _bossCount.text = e.Current + "/" + e.Max;
        }

        private void BuildLevelStars()
        {
            var center = new Vector2(0.5f, 0.5f);
            _levelStars = UiKit.Anchored("LevelStars", _safe, center, center, Vector2.zero, new Vector2(900f, 300f)).gameObject;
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
            _hearts = Estilo.Pill(_safe, "Hearts", Estilo.Surface, topRight, topRight,
                new Vector2(-HeartsRightPx, 0f), new Vector2(100f, TopRowPx), 0.94f).rectTransform;
            _hearts.gameObject.SetActive(false);
        }

        private void BuildRightColumn()
        {
            var topRight = new Vector2(1f, 1f);
            var column = UiKit.Anchored("Right", _safe, topRight, topRight, new Vector2(0f, -RightColumnTopPx), new Vector2(320f, 800f));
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
                    _heartIcons.Add(UiKit.Picture("Heart" + i, _hearts, Icons.Get("heart"), left, left, new Vector2(x, 3f), new Vector2(HeartPx, HeartPx)));
                }
                _hearts.sizeDelta = new Vector2(HeartPadPx * 2f + e.Max * HeartPx + (e.Max - 1) * HeartGapPx, TopRowPx);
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
            for (var i = 0; i < _heartIcons.Count; i++) _heartIcons[i].sprite = Icons.Get(i < leftHearts ? "heart" : "heart-empty");
            _hearts.gameObject.SetActive(true);
        }

        private void UpdateHearts(float dt)
        {
            if (_heartShake >= HeartShakeSeconds) return;
            _heartShake += dt;
            var done = _heartShake >= HeartShakeSeconds;
            var x = done ? 0f : Mathf.Sin(_heartShake * 60f) * HeartShakePx * (1f - _heartShake / HeartShakeSeconds);
            _hearts.anchoredPosition = new Vector2(-HeartsRightPx + x, 0f);
            if (_heartLost >= 0 && _heartLost < _heartIcons.Count)
            {
                var blink = !done && Mathf.Sin(_heartShake * HeartBlinkHz * Mathf.PI * 2f) > 0f;
                _heartIcons[_heartLost].sprite = Icons.Get(blink ? "heart" : "heart-empty");
            }
        }

        private void OnStepStarted(MissionStepStarted e)
        {
            _cardTimer = 0f;
            _card.SetActive(true);
            _cardStar.gameObject.SetActive(false);
            _cardBody.SetActive(true);
            MissionIcon = e.Icon ?? "";
            _cardIcon.sprite = Icons.Get(e.Icon);
            MissionDots = e.Count > 1 ? e.Count : 0;
            MissionDotsDone = 0;
            RefreshDots(e.Count);
            // Passo novo começa do zero: a barra cheia do passo anterior não pode ficar.
            if (ChecklistFraction > 0f) { ChecklistFraction = 0f; DrawChecklist(); }
        }

        private void OnProgressed(MissionProgressed e)
        {
            MissionDotsDone = Mathf.Clamp(e.Done, 0, Mathf.Max(e.Count, 0));
            if (MissionDots == 0 && e.Count > 1) MissionDots = e.Count;
            RefreshDots(e.Count);
            var part = e.Count > 0 ? Mathf.Clamp01((float)e.Done / e.Count) : 0f;
            if (!Mathf.Approximately(part, ChecklistFraction)) { ChecklistFraction = part; DrawChecklist(); }
        }

        // A tarefa de agora: a barra enche e o número diz quantos já foram. Passo único mostra só a barra.
        private void RefreshDots(int count)
        {
            var total = Mathf.Max(count, MissionDots);
            _cardBar.Set(total > 0 ? (float)MissionDotsDone / total : 0f);
            var show = MissionDots > 1;
            _countText.gameObject.SetActive(show);
            if (show) _countText.text = MissionDotsDone + "/" + total;
        }

        private void OnMissionCompleted(MissionCompleted e)
        {
            ChecklistFraction = 0f;
            if (ChecklistDone < _checkIcons.Length) { ChecklistDone++; DrawChecklist(); }
            _card.SetActive(true);
            _cardBody.SetActive(false);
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
            var root = Estilo.Panel(_effectStack, "Effect_" + stat, Estilo.Surface, topRight, topRight, Vector2.zero, new Vector2(EffectWidthPx, EffectHeightPx), 0.94f).rectTransform;
            var top = new Vector2(0.5f, 1f);
            UiKit.Picture("Icon", root, Icons.Get(stat), top, top, new Vector2(0f, -14f), new Vector2(72f, 72f));
            var bottom = new Vector2(0.5f, 0f);
            var bar = Estilo.ProgressBar(root, "BarBack", Estilo.Good, bottom, bottom, new Vector2(0f, 18f), new Vector2(EffectWidthPx - 28f, Estilo.BarMedium));
            return new Effect { Stat = stat, Root = root.gameObject, Bar = bar, Total = 1f };
        }

        private static void SetFill(Effect effect, float fraction) =>
            effect.Bar.Set(fraction, true);

        private void AddAbilityIcon(string ability)
        {
            string icon;
            // O pulo duplo já vem liberado desde o começo: um ícone fixo só confundiria (cartão 125). Só o que se ganha depois aparece.
            if (ability == Ability.Glide) icon = "wing";
            else return;
            if (!_abilityIcons.Add(ability)) return;
            var right = new Vector2(1f, 0.5f);
            var mid = new Vector2(0.5f, 0.5f);
            var chip = UiKit.Picture("Ability_" + ability, _abilityRow, Estilo.SpriteDisc(Estilo.Surface), right, right, Vector2.zero, new Vector2(64f, 64f));
            UiKit.Picture("Icon", chip.transform, Icons.Get(icon), mid, mid, new Vector2(0f, 2f), new Vector2(44f, 44f));
        }

        // ---- quadro a quadro ----

        private void Update()
        {
            SyncGoggles();
            var dt = Time.deltaTime;
            _nutPop = Pop(_nutText, _nutPop, dt);
            _gearPop = Pop(_gearText, _gearPop, dt);
            UpdateHearts(dt);
            LayoutCounters();
            UpdateStatus();
            _cardBar.Tick(dt);
            _bossBar.Tick(dt);
            Challenge?.Tick(dt);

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
            var status = UiKit.Anchored("Status", _safe, bottom, bottom, new Vector2(0f, StatusBottomPx), new Vector2(600f, 140f));
            _status = status;
            var middle = new Vector2(0.5f, 0.5f);
            var recharge = UiKit.Picture("Recharge", status, Estilo.SpriteDisc(Estilo.Surface), bottom, bottom, Vector2.zero, Vector2.one * (RechargePx + 16f));
            _rechargeRoot = recharge.gameObject;
            _rechargeIcon = UiKit.Picture("Bubble", recharge.transform, Icons.Get("bubble"), middle, middle, new Vector2(0f, 3f), Vector2.one * RechargePx * 0.62f);
            var gauge = Estilo.RingGauge(recharge.transform, "Ring", Estilo.Accent, middle, middle, new Vector2(0f, 3f), RechargePx + 8f);
            _rechargeRing = gauge.Fill;
            _rechargeRoot.SetActive(false);

            _staminaBar = Estilo.ProgressBar(status, "Stamina", Estilo.Good, bottom, bottom,
                new Vector2(0f, RechargePx + 30f), new Vector2(StaminaWidthPx, StaminaHeightPx));
            _staminaRoot = _staminaBar.Root.gameObject;
            _staminaRoot.SetActive(false);
        }

        // Anel de recarga (fora do toque, que tem o anel no próprio botão) e barra de fôlego (só quando não está cheio).
        private void UpdateStatus()
        {
            // Com a barra de ferramentas embaixo, o anel de recarga e o fôlego sobem para ficar em cima dela.
            if (_status != null)
            {
                var lift = ToolBar != null && ToolBar.Shown ? ToolBar.HeightPx + Estilo.Space3 : 0f;
                if (!Mathf.Approximately(_status.anchoredPosition.y, StatusBottomPx + lift)) _status.anchoredPosition = new Vector2(0f, StatusBottomPx + lift);
            }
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
            // O cansaço pinta a barra de vermelho (troca o desenho só quando muda).
            if (ShownExhausted != _staminaWasTired || _staminaBar.Fill.sprite == null)
            {
                _staminaWasTired = ShownExhausted;
                _staminaBar.SetColor(ShownExhausted ? Estilo.Bad : Estilo.Good);
            }
            _staminaBar.Set(ShownStamina, true);
        }

        private static float Pop(Text text, float time, float dt)
        {
            if (time >= Estilo.PopSeconds) return time;
            time += dt;
            var scale = Mathf.Lerp(Estilo.PopScale, 1f, Mathf.Clamp01(time / Estilo.PopSeconds));
            text.rectTransform.localScale = new Vector3(scale, scale, 1f);
            return time;
        }
    }
}
