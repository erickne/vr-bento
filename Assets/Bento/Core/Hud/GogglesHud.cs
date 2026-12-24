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
        private const float BarPx = 12f;
        private static readonly Color Glass = new Color(0.06f, 0.05f, 0.12f, 0.72f);
        private static readonly Color EmptyHeart = new Color(0.2f, 0.16f, 0.26f, 0.6f);
        // Desenha por cima da seta dos pés do guia (fila 4000, sem profundidade) e de parede perto; a vinheta vem depois.
        private const int PanelQueue = 4001;
        private static Material _panelMaterial;
        private static readonly Color DoneBack = new Color(0.2f, 0.62f, 0.3f, 0.9f);

        private Hud _source;
        private Canvas _canvas;
        private Text _nutText;
        private RectTransform _hearts, _tasks;
        private readonly List<GameObject> _drawnHearts = new List<GameObject>();
        private readonly List<GameObject> _drawnTasks = new List<GameObject>();
        private string _heartsKey, _tasksKey;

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
            var back = UiKit.Panel("Back", transform, Glass, center, center, Vector2.zero, new Vector2(PanelPx, PanelHighPx));
            var topLeft = new Vector2(0f, 1f);
            UiKit.Picture("NutIcon", back.transform, Icons.Get("nut"), topLeft, topLeft, new Vector2(PadPx, -PadPx), new Vector2(NutIconPx, NutIconPx));
            _nutText = UiKit.Label("NutCount", back.transform, topLeft, topLeft, new Vector2(PadPx + NutIconPx + 12f, -PadPx), new Vector2(200f, NutIconPx), TextAnchor.MiddleLeft, 64);
            var topRight = new Vector2(1f, 1f);
            _hearts = UiKit.Anchored("Hearts", back.transform, topRight, topRight, new Vector2(-PadPx, -PadPx - (NutIconPx - HeartPx) * 0.5f), new Vector2(400f, HeartPx));
            var bottomLeft = new Vector2(0f, 0f);
            _tasks = UiKit.Anchored("Tasks", back.transform, bottomLeft, bottomLeft, new Vector2(PadPx, PadPx), new Vector2(PanelPx - PadPx * 2f, TaskPx + BarPx + 6f));
        }

        private void LateUpdate() => Refresh();

        private static Material PanelMaterial()
        {
            if (_panelMaterial != null) return _panelMaterial;
            _panelMaterial = new Material(Canvas.GetDefaultCanvasMaterial()) { name = "GogglesHud", renderQueue = PanelQueue };
            _panelMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            return _panelMaterial;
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
                var back = current ? new Color(1f, 1f, 1f, 0.96f) : isDone ? DoneBack : Glass;
                var chip = UiKit.Panel("Task" + i, _tasks, back, bottomLeft, bottomLeft, new Vector2(x, BarPx + 6f), new Vector2(size, size));
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(icons[i]), middle, middle, Vector2.zero, Vector2.one * size * 0.7f);
                if (!current && !isDone) icon.color = new Color(1f, 1f, 1f, 0.45f);
                if (isDone)
                    UiKit.Picture("Check", chip.transform, Icons.Get("check"), new Vector2(1f, 0f), middle, new Vector2(-6f, 6f), new Vector2(34f, 34f));
                _drawnTasks.Add(chip.gameObject);
                var track = UiKit.Panel("Bar" + i, _tasks, new Color(0f, 0f, 0f, 0.45f), bottomLeft, bottomLeft, new Vector2(x, 0f), new Vector2(size, BarPx));
                var part = isDone ? 1f : current ? fraction : 0f;
                if (part > 0f)
                    UiKit.Panel("Fill", track.transform, new Color(0.35f, 0.9f, 0.4f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(Mathf.Max(6f, (size - 4f) * part), BarPx - 4f));
                _drawnTasks.Add(track.gameObject);
                ChecklistBars = i + 1;
                x += size + TaskGapPx;
            }
        }
    }
}
