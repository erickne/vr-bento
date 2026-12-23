using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Três botões grandes para escolher a dificuldade, só desenho: carinha tranquila com coração e infinito (fácil),
    /// cinco corações (normal), três corações e um raio (difícil). O escolhido fica destacado e é guardado no perfil.
    /// </summary>
    public sealed class DifficultyPicker : MonoBehaviour
    {
        // Tamanhos em pixels da tela de referência 1920x1080.
        private const float ButtonPx = 300f;
        private const float GapPx = 36f;
        private const float ChosenScale = 1.1f;
        private const float DimAlpha = 0.72f;
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);
        private static readonly Color[] Backs =
        {
            new Color(0.45f, 0.82f, 0.5f), new Color(1f, 0.74f, 0.28f), new Color(0.95f, 0.42f, 0.35f),
        };

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        private ISaveStore _store;
        private readonly Image[] _rings = new Image[3];
        private readonly Image[] _cards = new Image[3];

        /// <summary>Dificuldade escolhida agora.</summary>
        public DifficultyLevel Level { get; private set; }
        /// <summary>Perfil cuja dificuldade é mostrada.</summary>
        public int Slot { get; private set; }
        /// <summary>Os três botões, na ordem fácil, normal, difícil (para testes).</summary>
        public Button[] Buttons { get; } = new Button[3];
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
                var ring = UiKit.Panel("Chosen" + i, transform, Yellow, center, center, new Vector2(x, 0f), new Vector2(ButtonPx + 36f, ButtonPx + 36f));
                _rings[i] = ring;
                var card = UiKit.Card("Button" + i, transform, Backs[i], center, center, new Vector2(x, 0f), new Vector2(ButtonPx, ButtonPx));
                card.raycastTarget = true;
                _cards[i] = card;
                Buttons[i] = card.gameObject.AddComponent<Button>();
                Buttons[i].targetGraphic = card;
                var level = (DifficultyLevel)i;
                Buttons[i].onClick.AddListener(() => Select(level));
                Decorate(level, card.transform);
            }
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

        private static void Decorate(DifficultyLevel level, Transform card)
        {
            if (level == DifficultyLevel.Easy)
            {
                Place(card, Face(), new Vector2(0f, 46f), 150f);
                Place(card, Icons.Get("heart"), new Vector2(-48f, -82f), 74f);
                Place(card, Infinity(), new Vector2(54f, -82f), 96f);
            }
            else if (level == DifficultyLevel.Normal)
            {
                for (var i = 0; i < 5; i++)
                {
                    var top = i < 3;
                    var col = top ? i - 1 : i - 3;
                    var x = top ? col * 84f : (col + 0.5f) * 84f;
                    Place(card, Icons.Get("heart"), new Vector2(x, top ? 50f : -50f), 82f);
                }
            }
            else
            {
                for (var i = 0; i < 3; i++) Place(card, Icons.Get("heart"), new Vector2((i - 1) * 84f, 62f), 82f);
                Place(card, Bolt(), new Vector2(0f, -56f), 110f);
            }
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

        /// <summary>Carinha tranquila: olhos fechados sorrindo e um sorriso largo.</summary>
        private static Sprite Face() => Cached("face", r =>
        {
            var ink = new Color(0.25f, 0.15f, 0.3f);
            r.Circle(64, 64, 56, new Color(1f, 0.9f, 0.45f));
            r.Capsule(new Vector2(36, 78), new Vector2(54, 78), 4.5f, ink);
            r.Capsule(new Vector2(74, 78), new Vector2(92, 78), 4.5f, ink);
            r.Ring(64, 58, 30, 8, ink);
            r.Box(64, 80, 50, 26, 0, 0, default, true);
            r.Circle(30, 56, 8, new Color(1f, 0.6f, 0.55f, 0.8f));
            r.Circle(98, 56, 8, new Color(1f, 0.6f, 0.55f, 0.8f));
        });

        /// <summary>Infinito: dois aros emendados.</summary>
        private static Sprite Infinity() => Cached("infinity", r =>
        {
            var blue = new Color(0.2f, 0.45f, 0.9f);
            r.Ring(40, 64, 26, 14, blue);
            r.Ring(88, 64, 26, 14, blue);
        });

        /// <summary>Raio amarelo.</summary>
        private static Sprite Bolt() => Cached("bolt", r =>
            r.SmoothPoly(new[]
            {
                new Vector2(76, 120), new Vector2(26, 62), new Vector2(56, 62), new Vector2(46, 8),
                new Vector2(104, 76), new Vector2(72, 76),
            }, 3, new Color(1f, 0.88f, 0.15f)));
    }
}
