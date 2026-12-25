using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Mapa de cima da fase na pausa: chão, água, bandeiras, alvos das tarefas e a criança. Sai da grade do nível, sem foto.</summary>
    internal sealed class PauseMap
    {
        private const float MarkerPx = 34f;
        private const float PlayerPx = 40f;
        private const float PulseHz = 1.4f;
        private static readonly Color WaterColor = new Color32(64, 170, 230, 255);
        private static readonly Color WallColor = new Color32(48, 34, 84, 255);
        private static readonly Color FloorLow = new Color32(120, 208, 112, 255);
        private static readonly Color FloorHigh = new Color32(236, 224, 150, 255);

        private readonly LevelBrief _brief;
        private readonly RectTransform _area;
        private readonly RectTransform _player;
        private Texture2D _texture;

        /// <summary>A área do desenho do mapa (para testes).</summary>
        public RectTransform Area => _area;
        /// <summary>O marcador da criança (para testes).</summary>
        public RectTransform Player => _player;
        /// <summary>Quantos marcadores de bandeira e de alvo foram postos.</summary>
        public int Markers { get; }

        /// <summary>Monta o mapa dentro de parent, num quadrado de size px que enquadra a fase inteira.</summary>
        public PauseMap(Transform parent, LevelBrief brief, Vector2 anchor, Vector2 pivot, Vector2 position, float size)
        {
            _brief = brief;
            var def = brief.Level.Def;
            var columns = Mathf.Max(1, def.Columns); var rows = Mathf.Max(1, def.Rows);
            // O quadro acompanha o desenho da fase (comprida fica baixa), com uma borda de 12 px.
            var fit = (size - 24f) / Mathf.Max(columns, rows);
            var frame = Estilo.Well(parent, "Map", anchor, pivot, position, new Vector2(columns * fit + 24f, rows * fit + 24f));
            var mid = new Vector2(0.5f, 0.5f);
            _area = UiKit.Anchored("Area", frame.transform, mid, mid, Vector2.zero, new Vector2(columns * fit, rows * fit));
            _texture = Paint(def, columns, rows);
            var raw = _area.gameObject.AddComponent<RawImage>();
            raw.texture = _texture;
            raw.raycastTarget = false;

            var corner = Vector2.zero;
            foreach (var spot in brief.Targets)
            {
                var at = brief.ToMap(spot);
                Marker("Target", "star", at, MarkerPx);
                Markers++;
            }
            foreach (var spot in brief.Checkpoints)
            {
                var at = brief.ToMap(spot);
                Marker("Flag", "flag", at, MarkerPx);
                Markers++;
            }
            _player = UiKit.Picture("Player", _area, Estilo.SpriteDisc(Estilo.Accent), corner, mid, Vector2.zero, Vector2.one * PlayerPx).rectTransform;
            UiKit.Picture("Dot", _player, Icons.Get("robot"), mid, mid, new Vector2(0f, 1f), Vector2.one * PlayerPx * 0.72f);
        }

        /// <summary>Põe a criança no mapa e a faz pulsar. Chamado a cada quadro com a pausa aberta.</summary>
        public void Refresh(Vector3 playerWorld, float time)
        {
            var at = _brief.ToMap(playerWorld);
            _player.anchoredPosition = new Vector2(at.x * _area.sizeDelta.x, at.y * _area.sizeDelta.y);
            var k = 1f + 0.12f * Mathf.Sin(time * PulseHz * Mathf.PI * 2f);
            _player.localScale = new Vector3(k, k, 1f);
        }

        /// <summary>Solta a textura do mapa.</summary>
        public void Dispose()
        {
            if (_texture != null) Object.Destroy(_texture);
            _texture = null;
        }

        private void Marker(string name, string icon, Vector2 at, float size)
        {
            var image = UiKit.Picture(name, _area, Estilo.Glyph(icon), Vector2.zero, new Vector2(0.5f, 0.35f),
                new Vector2(at.x * _area.sizeDelta.x, at.y * _area.sizeDelta.y), Vector2.one * size);
            image.raycastTarget = false;
        }

        private static Texture2D Paint(LevelDef def, int columns, int rows)
        {
            var tex = new Texture2D(columns, rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PauseMap" };
            var top = 1;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < columns; c++) top = Mathf.Max(top, Mathf.Max(0, Mathf.Min(def.HeightAt(r, c), 9)));
            var px = new Color[columns * rows];
            for (var r = 0; r < rows; r++)
            for (var c = 0; c < columns; c++)
            {
                var h = def.HeightAt(r, c);
                Color color;
                if (h < 0) color = new Color(0f, 0f, 0f, 0f);                               // buraco: some
                else if (def.IsWater(r, c)) color = WaterColor;
                else if (h >= def.WallSteps) color = WallColor;
                else color = Color.Lerp(FloorLow, FloorHigh, Mathf.Clamp01((float)h / top));
                // Linha 0 é o norte: fica em cima, que é a última linha da textura.
                px[(rows - 1 - r) * columns + c] = color;
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
