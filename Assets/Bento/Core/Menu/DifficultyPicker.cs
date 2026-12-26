using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Três botões grandes para escolher a dificuldade, só desenho: carinha tranquila e 1 estrela (fácil, verde),
    /// carinha animada e 2 estrelas (normal, amarelo), carinha brava e 3 estrelas (difícil, vermelho).
    /// O escolhido fica destacado e é guardado no perfil.
    /// </summary>
    public sealed class DifficultyPicker : MonoBehaviour
    {
        // Tamanhos em pixels da tela de referência 1920x1080.
        private const float ButtonPx = 300f;
        private const float GapPx = 36f;
        private const float ChosenScale = 1.1f;
        private const float DimAlpha = 0.72f;
        private const float FacePx = 190f;
        private const float StarPx = 76f;
        private const float StarGapPx = 78f;
        private static readonly Color Yellow = MenuKit.Yellow;
        private static readonly Color[] Backs =
        {
            new Color(0.45f, 0.82f, 0.5f), new Color(1f, 0.74f, 0.28f), MenuKit.Red,
        };

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        private const float HelpPx = 170f;           // o "?" (vira 93 px na tela, acima do toque mínimo)
        private ISaveStore _store;
        private DifficultyGuide _guide;
        private Estilo.Btn _help;
        private int _autoShownSlot = -1;
        private readonly Image[] _rings = new Image[3];
        private readonly Image[] _cards = new Image[3];

        /// <summary>Dificuldade escolhida agora.</summary>
        public DifficultyLevel Level { get; private set; }
        /// <summary>Perfil cuja dificuldade é mostrada.</summary>
        public int Slot { get; private set; }
        /// <summary>Os três botões, na ordem fácil, normal, difícil (para testes).</summary>
        public Button[] Buttons { get; } = new Button[3];
        /// <summary>A explicação está aberta (a tela de título para de ouvir o joystick).</summary>
        public bool GuideOpen => _guide != null && _guide.IsOpen;
        /// <summary>A explicação desta tela (para testes).</summary>
        public DifficultyGuide Guide => _guide;
        /// <summary>O botão "?" que reabre a explicação (para testes).</summary>
        public Button HelpButton => _help.Button;
        /// <summary>Avisa quando a criança troca de nível (já guardado no perfil).</summary>
        public event Action<DifficultyLevel> Changed;

        /// <summary>Monta os botões como filhos de parent e lê o nível guardado no perfil slot.</summary>
        public static DifficultyPicker Create(Transform parent, ISaveStore store, int slot)
        {
            var center = new Vector2(0.5f, 0.5f);
            var root = UiKit.Anchored("DifficultyPicker", parent, center, center, Vector2.zero,
                new Vector2(ButtonPx * 3f + GapPx * 2f, ButtonPx));
            var picker = root.gameObject.AddComponent<DifficultyPicker>();
            picker.Init(store, slot);
            return picker;
        }

        /// <summary>Troca o perfil mostrado (a tela de título chama ao trocar de perfil) e lê o nível dele.</summary>
        public void SetSlot(int slot)
        {
            Slot = slot;
            Level = Difficulty.Load(_store, slot);
            Refresh();
        }

        /// <summary>Escolhe o nível, guarda no perfil e avisa. Escolher o mesmo nível não faz nada.</summary>
        public void Select(DifficultyLevel level)
        {
            if (level == Level) return;
            Level = level;
            Difficulty.Save(_store, Slot, level);
            Refresh();
            Changed?.Invoke(level);
            // Trocar de nível explica de novo o que muda nas ferramentas.
            ShowGuide();
        }

        /// <summary>Abre a explicação do nível de agora e guarda no perfil que ela foi vista (contadores tip:difficulty e tip:difficulty0..2).</summary>
        public void ShowGuide()
        {
            if (_guide == null) return;
            _guide.Open(Level);
            Difficulty.SaveCounter(_store, Slot, Difficulty.GuideKind, 1);
            var kind = Difficulty.GuideKind + (int)Level;
            Difficulty.SaveCounter(_store, Slot, kind, Difficulty.LoadCounter(_store, Slot, kind) + 1);
        }

        // A tela do seletor some (começou a fase): a explicação não fica para trás.
        private void OnDisable() { if (_guide != null && _guide.IsOpen) _guide.Close(); }

        // Primeira vez de cada perfil: a explicação abre sozinha. Se a tela do seletor some, a explicação some junto.
        private void Update()
        {
            if (_guide == null) return;
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) { if (_guide.IsOpen) _guide.Close(); return; }
            if (_autoShownSlot != Slot)
            {
                _autoShownSlot = Slot;
                if (Difficulty.LoadCounter(_store, Slot, Difficulty.GuideKind) == 0) ShowGuide();
            }
        }

        private void Init(ISaveStore store, int slot)
        {
            _store = store;
            Slot = slot;
            Level = Difficulty.Load(store, slot);
            var center = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * (ButtonPx + GapPx);
                var ring = MenuKit.Toy("Chosen" + i, transform, Yellow, center, center, new Vector2(x, 0f), new Vector2(ButtonPx + 36f, ButtonPx + 36f));
                _rings[i] = ring;
                var card = MenuKit.Toy("Button" + i, transform, Backs[i], center, center, new Vector2(x, 0f), new Vector2(ButtonPx, ButtonPx));
                card.raycastTarget = true;
                card.gameObject.AddComponent<MenuPress>();
                _cards[i] = card;
                Buttons[i] = card.gameObject.AddComponent<Button>();
                Buttons[i].targetGraphic = card;
                var level = (DifficultyLevel)i;
                Buttons[i].onClick.AddListener(() => Select(level));
                Decorate(level, card.transform);
            }
            _guide = DifficultyGuide.Create(transform.root);
            // O "?" fica no canto de cima do último cartão, sem tomar espaço de ninguém.
            _help = Estilo.Button(transform, "Help", Estilo.Primary, "question", center, center,
                new Vector2(ButtonPx * 1.5f + GapPx - 24f, ButtonPx * 0.5f - 6f), HelpPx);
            _help.Button.onClick.AddListener(ShowGuide);
            Refresh();
        }

        private void Refresh()
        {
            for (var i = 0; i < 3; i++)
            {
                var chosen = (int)Level == i;
                _rings[i].enabled = chosen;
                _cards[i].rectTransform.localScale = Vector3.one * (chosen ? ChosenScale : 1f);
                var c = Backs[i];
                _cards[i].color = chosen ? c : new Color(c.r, c.g, c.b, DimAlpha);
            }
        }

        // ---- desenhos ----

        // Uma carinha grande por nível e 1, 2 ou 3 estrelas embaixo: lê bem mesmo com o botão pequeno.
        private static void Decorate(DifficultyLevel level, Transform card)
        {
            var stars = (int)level + 1;
            Place(card, level == DifficultyLevel.Easy ? Calm() : level == DifficultyLevel.Normal ? Eager() : Fierce(), new Vector2(0f, 42f), FacePx);
            for (var i = 0; i < stars; i++)
                Place(card, Icons.Get("star"), new Vector2((i - (stars - 1) * 0.5f) * StarGapPx, -100f), StarPx);
        }

        private static void Place(Transform parent, Sprite sprite, Vector2 pos, float size)
        {
            var c = new Vector2(0.5f, 0.5f);
            UiKit.Picture("Art", parent, sprite, c, c, pos, new Vector2(size, size));
        }

        private static Sprite Cached(string name, Action<Raster> paint)
        {
            if (Sprites.TryGetValue(name, out var s) && s != null) return s;
            var r = new Raster(128);
            paint(r);
            r.Stylize(new Color(0.16f, 0.09f, 0.24f), 4.5f, 0.4f, 0.2f);
            var tex = r.ToTexture();
            tex.name = "Picker_" + name;
            s = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
            s.name = tex.name;
            Sprites[name] = s;
            return s;
        }

        private static readonly Color Ink = new Color(0.25f, 0.15f, 0.3f);

        private static void Stroke(Raster r, float thick, Color c, params Vector2[] pts)
        {
            for (var i = 0; i + 1 < pts.Length; i++) r.Capsule(pts[i], pts[i + 1], thick, c);
        }

        private static void Eye(Raster r, float x, float y)
        {
            r.Circle(x, y, 9f, Ink);
            r.Circle(x + 3f, y + 3f, 3f, Color.white);
        }

        /// <summary>Fácil: carinha tranquila, olhos fechados sorrindo e bochechas rosadas.</summary>
        internal static Sprite Calm() => Cached("calm", r =>
        {
            r.Circle(64, 64, 56, new Color(1f, 0.92f, 0.5f));
            Stroke(r, 4.5f, Ink, new Vector2(30, 72), new Vector2(40, 80), new Vector2(50, 72));
            Stroke(r, 4.5f, Ink, new Vector2(78, 72), new Vector2(88, 80), new Vector2(98, 72));
            Stroke(r, 4.5f, Ink, new Vector2(42, 50), new Vector2(52, 42), new Vector2(64, 39), new Vector2(76, 42), new Vector2(86, 50));
            r.Circle(26, 54, 8, new Color(1f, 0.6f, 0.55f, 0.8f));
            r.Circle(102, 54, 8, new Color(1f, 0.6f, 0.55f, 0.8f));
        });

        /// <summary>Normal: carinha animada, olhos abertos e sorriso largo de boca aberta.</summary>
        internal static Sprite Eager() => Cached("eager", r =>
        {
            r.Circle(64, 64, 56, new Color(1f, 0.85f, 0.3f));
            Eye(r, 42, 78);
            Eye(r, 86, 78);
            r.Box(64, 44, 26, 13, 12, 0, Ink);
            r.Box(64, 50, 20, 5, 4, 0, Color.white);
            r.Circle(64, 37, 8, new Color(0.95f, 0.4f, 0.4f));
        });

        /// <summary>Difícil: carinha brava, sobrancelhas inclinadas e dentes cerrados.</summary>
        internal static Sprite Fierce() => Cached("fierce", r =>
        {
            r.Circle(64, 64, 56, new Color(1f, 0.6f, 0.3f));
            Stroke(r, 6f, Ink, new Vector2(24, 98), new Vector2(54, 84));
            Stroke(r, 6f, Ink, new Vector2(104, 98), new Vector2(74, 84));
            Eye(r, 42, 72);
            Eye(r, 86, 72);
            r.Box(64, 40, 28, 12, 6, 0, Ink);
            r.Box(64, 40, 23, 7, 3, 0, Color.white);
            for (var x = 52f; x <= 76f; x += 12f) Stroke(r, 1.6f, Ink, new Vector2(x, 33), new Vector2(x, 47));
        });
    }
}
