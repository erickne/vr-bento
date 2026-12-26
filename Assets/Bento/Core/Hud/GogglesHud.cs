using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// HUD do óculos: painel pequeno no mundo, preso ao pivô do corpo e abaixo da linha do olhar.
    /// A criança vê ao olhar para baixo. Mostra o mesmo que o HUD de tela (lido dele, sem regra própria).
    /// </summary>
    public sealed class GogglesHud : MonoBehaviour
    {
        // Onde fica, a partir do olho: 35 graus para baixo, 0,8 m de distância.
        private const float DownDegrees = 35f;
        private const float DistanceM = 0.8f;
        private const float PanelWidthM = 0.4f;
        private const float PanelPx = 800f;            // largura em pixels do canvas (escala = metros / pixels)
        private const float PanelHighPx = 300f;
        private const float PadPx = 18f;
        private const float NutIconPx = 96f;
        private const float HeartPx = 56f;
        private const float HeartGapPx = 6f;
        private const float TaskPx = 84f;              // tarefa atual
        private const float SmallTaskPx = 64f;         // feitas e próximas
        private const float TaskGapPx = 14f;
        private const float BarPx = 18f;
        private const float ToolPx = 64f;              // ferramenta da barra (normal e difícil), fileira do meio
        private const float ToolGapPx = 8f;
        private const float RechargePx = 76f;          // bolha com anel de recarga, canto de baixo à direita
        private const float StaminaWidthPx = 300f;     // barra de fôlego, no meio à direita
        private const float StaminaHeightPx = 20f;
        private const float ChallengeIconPx = 60f;     // desafio da missão (cartão 123): ícone e barra acima do fôlego
        private const float ChallengeBarPx = 230f;
        private const float ChallengeAbovePx = 58f;
        // Cores do Estilo. No óculos tudo é grande, de contorno escuro e alto contraste: cada olho vê uma imagem pequena.
        private static readonly Color EmptyHeart = new Color(0.3f, 0.24f, 0.4f, 0.9f);
        // Desenha por cima da seta dos pés do guia (fila 4000, sem profundidade) e de parede perto; a vinheta vem depois.
        private const int PanelQueue = 4001;
        private static Material _panelMaterial;

        private Hud _source;
        private Canvas _canvas;
        private Text _nutText;
        private RectTransform _hearts, _tasks;
        private readonly List<GameObject> _drawnHearts = new List<GameObject>();
        private readonly List<GameObject> _drawnTasks = new List<GameObject>();
        private string _heartsKey, _tasksKey, _toolsKey;
        private RectTransform _tools;
        private readonly List<GameObject> _drawnTools = new List<GameObject>();
        private Image _rechargeIcon, _rechargeRing;
        private Estilo.Bar _staminaBar;
        private bool _staminaWasTired;
        private GameObject _staminaRoot;
        private GameObject _challengeRoot;
        private Image _challengeIcon;
        private Estilo.Bar _challengeBar;
        private string _challengeKey;

        /// <summary>Porcas mostradas.</summary>
        public int ShownNuts { get; private set; }
        /// <summary>Corações cheios mostrados (0 se a dificuldade não tem vidas).</summary>
        public int ShownHearts { get; private set; }
        /// <summary>Lugares de coração mostrados.</summary>
        public int ShownHeartSlots { get; private set; }
        /// <summary>Ícones de missão mostrados.</summary>
        public int ChecklistCount { get; private set; }
        /// <summary>Barras de progresso mostradas (uma por missão).</summary>
        public int ChecklistBars { get; private set; }
        /// <summary>Quanto o anel de recarga está cheio, 0 a 1 (1 = pode disparar).</summary>
        public float ShownRecharge { get; private set; } = 1f;
        /// <summary>Ícone do item na mão mostrado no anel.</summary>
        public string ShownItemIcon { get; private set; } = "bubble";
        /// <summary>A barra de fôlego aparece.</summary>
        public bool StaminaShown => _staminaRoot != null && _staminaRoot.activeSelf;
        /// <summary>A barra do desafio aparece.</summary>
        public bool ChallengeShown => _challengeRoot != null && _challengeRoot.activeSelf;
        /// <summary>Quanto a barra do desafio está cheia, 0 a 1.</summary>
        public float ChallengeFill { get; private set; }
        /// <summary>Verdadeiro enquanto o painel aparece.</summary>
        public bool Visible => _canvas != null && _canvas.enabled;

        /// <summary>Cria o painel como filho de pivot (o corpo, não a cabeça), lendo os dados de source.</summary>
        public static GogglesHud Create(Hud source, Transform pivot)
        {
            var go = new GameObject("GogglesHud", typeof(RectTransform));
            go.transform.SetParent(pivot, false);
            var down = DownDegrees * Mathf.Deg2Rad;
            go.transform.localPosition = new Vector3(0f, FirstPersonCamera.EyeHeight - DistanceM * Mathf.Sin(down), DistanceM * Mathf.Cos(down));
            // A frente do canvas aponta do olho para o painel: o rosto dele olha para a criança.
            go.transform.localRotation = Quaternion.Euler(DownDegrees, 0f, 0f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(PanelPx, PanelHighPx);
            rt.localScale = Vector3.one * (PanelWidthM / PanelPx);
            var hud = go.AddComponent<GogglesHud>();
            hud._source = source;
            hud._canvas = canvas;
            hud.Build();
            hud.Refresh();
            return hud;
        }

        private void Build()
        {
            var center = new Vector2(0.5f, 0.5f);
            var back = Estilo.Panel(transform, "Back", Estilo.Surface, center, center, Vector2.zero, new Vector2(PanelPx, PanelHighPx), 0.94f);
            var topLeft = new Vector2(0f, 1f);
            var chip = UiKit.Picture("NutChip", back.transform, Estilo.SpriteDisc(Estilo.Cream), topLeft, topLeft, new Vector2(PadPx, -PadPx), new Vector2(NutIconPx, NutIconPx));
            UiKit.Picture("NutIcon", chip.transform, Icons.Get("nut"), center, center, new Vector2(0f, 3f), Vector2.one * NutIconPx * 0.74f);
            _nutText = Estilo.Number(back.transform, "NutCount", topLeft, topLeft, new Vector2(PadPx + NutIconPx + 14f, -PadPx), new Vector2(200f, NutIconPx), 72, TextAnchor.MiddleLeft);
            var topRight = new Vector2(1f, 1f);
            _hearts = UiKit.Anchored("Hearts", back.transform, topRight, topRight, new Vector2(-PadPx, -PadPx - (NutIconPx - HeartPx) * 0.5f), new Vector2(400f, HeartPx));
            var bottomLeft = new Vector2(0f, 0f);
            _tasks = UiKit.Anchored("Tasks", back.transform, bottomLeft, bottomLeft, new Vector2(PadPx, PadPx), new Vector2(PanelPx - PadPx * 2f, TaskPx + BarPx + 6f));

            var midLeft = new Vector2(0f, 0.5f);
            _tools = UiKit.Anchored("Tools", back.transform, midLeft, midLeft, new Vector2(PadPx, 8f), new Vector2(PanelPx * 0.55f, ToolPx + 12f));
            var bottomRight = new Vector2(1f, 0f);
            var recharge = UiKit.Anchored("Recharge", back.transform, bottomRight, bottomRight, new Vector2(-PadPx, PadPx), Vector2.one * RechargePx);
            _rechargeIcon = UiKit.Picture("Bubble", recharge, Icons.Get("bubble"), center, center, Vector2.zero, Vector2.one * RechargePx * 0.62f);
            _rechargeRing = Estilo.RingGauge(recharge, "Ring", Estilo.Accent, center, center, Vector2.zero, RechargePx).Fill;

            var right = new Vector2(1f, 0.5f);
            _staminaBar = Estilo.ProgressBar(back.transform, "Stamina", Estilo.Good, right, right, new Vector2(-PadPx, 0f), new Vector2(StaminaWidthPx, StaminaHeightPx + 8f));
            _staminaRoot = _staminaBar.Root.gameObject;

            _challengeRoot = UiKit.Anchored("Challenge", back.transform, right, right, new Vector2(-PadPx, ChallengeAbovePx),
                new Vector2(ChallengeBarPx + ChallengeIconPx + 10f, ChallengeIconPx)).gameObject;
            var chChip = UiKit.Picture("Chip", _challengeRoot.transform, Estilo.SpriteDisc(Estilo.Cream), midLeft, midLeft, Vector2.zero, Vector2.one * ChallengeIconPx);
            _challengeIcon = UiKit.Picture("Icon", chChip.transform, Icons.Get("race"), center, center, Vector2.zero, Vector2.one * ChallengeIconPx * 0.72f);
            _challengeBar = Estilo.ProgressBar(_challengeRoot.transform, "Bar", Estilo.Accent, right, right, Vector2.zero, new Vector2(ChallengeBarPx, StaminaHeightPx + 10f));
            _challengeRoot.SetActive(false);
        }

        private void LateUpdate() => Refresh();

        private static Material PanelMaterial()
        {
            if (_panelMaterial != null) return _panelMaterial;
            _panelMaterial = new Material(Canvas.GetDefaultCanvasMaterial()) { name = "GogglesHud", renderQueue = PanelQueue };
            _panelMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            return _panelMaterial;
        }

        // Barra compacta: a da mão em amarelo e maior, desligadas em cinza com ✕, a que serve agora com aro verde.
        private void DrawTools(List<(string Icon, bool Selected, bool Off, bool Useful)> chips)
        {
            foreach (var go in _drawnTools) if (go != null) UiKit.Kill(go);
            _drawnTools.Clear();
            if (chips == null) return;
            var mid = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0f, 0.5f);
            for (var i = 0; i < chips.Count; i++)
            {
                var c = chips[i];
                var size = ToolPx * (c.Selected ? 1.1f : 1f);
                var pos = new Vector2(ToolPx * 0.5f + i * (ToolPx + ToolGapPx), 0f);
                if (c.Useful)
                    _drawnTools.Add(UiKit.Picture("Glow", _tools, Estilo.SpriteRing(8f), left, mid, pos, Vector2.one * (size + 12f)).gameObject);
                var color = c.Off ? Estilo.Locked : c.Selected ? Estilo.Accent : Estilo.Cream;
                var chip = UiKit.Picture("Tool", _tools, Estilo.SpriteDisc(color), left, mid, pos, Vector2.one * size);
                var icon = UiKit.Picture("Icon", chip.transform, Estilo.Glyph(c.Icon), mid, mid, Vector2.zero, Vector2.one * size * 0.72f);
                if (c.Off) { icon.color = new Color(1f, 1f, 1f, 0.35f); UiKit.Picture("No", chip.transform, Estilo.Glyph("no"), mid, mid, Vector2.zero, Vector2.one * size * 0.8f); }
                _drawnTools.Add(chip.gameObject);
            }
        }

        private void UsePanelMaterial()
        {
            var material = PanelMaterial();
            foreach (var g in GetComponentsInChildren<Graphic>(true))
                g.material = material;
        }

        // Copia do HUD de tela o que mudou; redesenha só a parte que mudou.
        private void Refresh()
        {
            if (_source == null) return;
            _canvas.enabled = _source.Shown;
            if (ShownNuts != _source.ShownNuts || _nutText.text.Length == 0)
            {
                ShownNuts = _source.ShownNuts;
                _nutText.text = ShownNuts.ToString();
            }

            // O item na mão aparece no anel (o joystick troca).
            if (_rechargeIcon.sprite == null || _rechargeIcon.sprite.name != "Icon_" + _source.ActiveItemIcon)
            {
                _rechargeIcon.sprite = Icons.Get(_source.ActiveItemIcon);
                ShownItemIcon = _source.ActiveItemIcon;
            }
            // Recarga e fôlego: o mesmo do HUD de tela, mexendo só em tamanho e cor (sem refazer nada).
            ShownRecharge = _source.ShownRecharge;
            _rechargeRing.fillAmount = ShownRecharge;
            _rechargeRing.enabled = ShownRecharge < 1f;
            var icon = _rechargeIcon.color;
            icon.a = ShownRecharge < 1f ? 0.35f : 1f;
            _rechargeIcon.color = icon;
            if (_staminaRoot.activeSelf != _source.StaminaShown) _staminaRoot.SetActive(_source.StaminaShown);
            if (_source.ShownExhausted != _staminaWasTired || _staminaBar.Fill.sprite == null)
            {
                _staminaWasTired = _source.ShownExhausted;
                _staminaBar.SetColor(_staminaWasTired ? Estilo.Bad : Estilo.Good);
            }
            _staminaBar.Set(_source.ShownStamina, true);

            // Desafio: o mesmo da barra de tela (ícone, cor de "acabando" e quanto falta).
            var challenge = _source.Challenge;
            var showChallenge = challenge != null && challenge.Shown;
            if (_challengeRoot.activeSelf != showChallenge) _challengeRoot.SetActive(showChallenge);
            if (showChallenge)
            {
                var key = challenge.Icon + (challenge.Low ? "!" : "");
                if (key != _challengeKey)
                {
                    _challengeKey = key;
                    _challengeIcon.sprite = Icons.Get(challenge.Icon);
                    _challengeBar.SetColor(challenge.Low ? Estilo.Bad : Estilo.Accent);
                }
                ChallengeFill = challenge.Fill;
                _challengeBar.Set(ChallengeFill, true);
            }

            var chips = _source.ToolBar != null ? _source.ToolBar.Chips() : null;
            var toolsKey = chips == null ? "" : string.Join(";", chips.ConvertAll(c => c.Icon + (c.Selected ? "*" : "") + (c.Off ? "x" : "") + (c.Useful ? "!" : "")));
            if (toolsKey != _toolsKey)
            {
                _toolsKey = toolsKey;
                DrawTools(chips);
                UsePanelMaterial();
            }

            var heartsKey = _source.ShownHearts + "/" + _source.ShownHeartSlots;
            if (heartsKey != _heartsKey)
            {
                _heartsKey = heartsKey;
                DrawHearts(_source.ShownHearts, _source.ShownHeartSlots);
                UsePanelMaterial();
            }

            var icons = _source.ChecklistIcons;
            var tasksKey = string.Join(",", icons) + "|" + _source.ChecklistDone + "|" + Mathf.RoundToInt(_source.ChecklistFraction * 100f);
            if (tasksKey != _tasksKey)
            {
                _tasksKey = tasksKey;
                DrawTasks(icons, _source.ChecklistDone, _source.ChecklistFraction);
                UsePanelMaterial();
            }
        }

        private void DrawHearts(int full, int slots)
        {
            foreach (var h in _drawnHearts) UiKit.Kill(h);
            _drawnHearts.Clear();
            ShownHearts = slots > 0 ? full : 0;
            ShownHeartSlots = slots;
            var right = new Vector2(1f, 0.5f);
            for (var i = 0; i < slots; i++)
            {
                // Da direita para a esquerda; o primeiro coração fica mais à esquerda, como na tela.
                var x = -(slots - 1 - i) * (HeartPx + HeartGapPx);
                var heart = UiKit.Picture("Heart" + i, _hearts, Icons.Get("heart"), right, right, new Vector2(x, 0f), new Vector2(HeartPx, HeartPx));
                heart.color = i < full ? Color.white : EmptyHeart;
                _drawnHearts.Add(heart.gameObject);
            }
        }

        // Mesmo desenho da lista da tela, em fileira: feitas com visto, a atual maior, as próximas apagadas.
        private void DrawTasks(IReadOnlyList<string> icons, int done, float fraction)
        {
            foreach (var t in _drawnTasks) UiKit.Kill(t);
            _drawnTasks.Clear();
            ChecklistCount = icons.Count;
            ChecklistBars = 0;
            var bottomLeft = new Vector2(0f, 0f);
            var middle = new Vector2(0.5f, 0.5f);
            var x = 0f;
            for (var i = 0; i < icons.Count; i++)
            {
                var current = i == done;
                var isDone = i < done;
                var size = current ? TaskPx : SmallTaskPx;
                var back = current ? Estilo.Accent : isDone ? Estilo.Good : Estilo.Locked;
                var chip = UiKit.Picture("Task" + i, _tasks, Estilo.SpriteDisc(back), bottomLeft, bottomLeft, new Vector2(x, BarPx + 6f), new Vector2(size, size));
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(icons[i]), middle, middle, new Vector2(0f, size * 0.03f), Vector2.one * size * 0.66f);
                if (!current && !isDone) icon.color = new Color(1f, 1f, 1f, 0.45f);
                if (isDone)
                    UiKit.Picture("Check", chip.transform, Estilo.Glyph("tick"), new Vector2(1f, 0f), middle, new Vector2(-6f, 6f), new Vector2(34f, 34f));
                _drawnTasks.Add(chip.gameObject);
                var bar = Estilo.ProgressBar(_tasks, "Bar" + i, current ? Estilo.Accent : Estilo.Good, bottomLeft, bottomLeft, new Vector2(x, 0f), new Vector2(size, BarPx + 6f));
                bar.Set(isDone ? 1f : current ? fraction : 0f, true);
                _drawnTasks.Add(bar.Root.gameObject);
                ChecklistBars = i + 1;
                x += size + TaskGapPx;
            }
        }
    }
}
