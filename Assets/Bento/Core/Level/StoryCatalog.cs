using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Uma historinha como a abertura e o app a enxergam (lida do story.json).</summary>
    public sealed class StoryInfo
    {
        public string Id;
        /// <summary>Nome para quem programa; a criança nunca lê.</summary>
        public string Title;
        /// <summary>Ícone grande do seletor da abertura (nome de Icons).</summary>
        public string Icon = "star";
        /// <summary>Cor do botão da historinha no seletor.</summary>
        public Color Color = new Color(0.3f, 0.55f, 0.95f);
        /// <summary>Aparece para a criança escolher.</summary>
        public bool Listed;
        /// <summary>Historinha de teste: nunca aparece no jogo, só quando o teste pede.</summary>
        public bool Test;
        /// <summary>Ordem no seletor (menor primeiro; empate pelo id).</summary>
        public int Order = 100;
        public string[] Levels = Array.Empty<string>();
        /// <summary>Nomes de mecânicas que as fases usam (para avisar se faltar algum pacote).</summary>
        public string[] Mechanics = Array.Empty<string>();
        /// <summary>Personagens próprios; vazio usa os robôs de sempre (CharacterRoster.Builtin).</summary>
        public CharacterDef[] Characters = Array.Empty<CharacterDef>();
        /// <summary>Quadros da abertura (nomes de StoryFrames); o padrão é a nave do Bipe caindo.</summary>
        public string[] Intro = StoryFrames.DefaultIntro;
        /// <summary>Quadros do final (nomes de StoryFrames); o padrão é a nave do Bipe consertada indo embora.</summary>
        public string[] Ending = StoryFrames.DefaultEnding;
        /// <summary>Quantas fases cabem numa tela do mapa (um mundo).</summary>
        public int LevelsPerPage = DefaultLevelsPerPage;

        /// <summary>Fases por tela do mapa quando o story.json não diz.</summary>
        public const int DefaultLevelsPerPage = 5;
        /// <summary>O mapa não cabe mais que isto numa tela.</summary>
        public const int MaxLevelsPerPage = 7;
    }

    /// <summary>
    /// As historinhas de Resources/Stories que têm story.json. Lido uma vez (é só texto) e guardado.
    /// </summary>
    public static class StoryCatalog
    {
        /// <summary>A historinha de sempre, usada quando nenhuma outra é escolhida.</summary>
        public const string Default = "nave-do-bipe";

        private static List<StoryInfo> _all;

        /// <summary>Todas as historinhas com story.json, listadas ou não, inclusive as de teste.</summary>
        public static IReadOnlyList<StoryInfo> All
        {
            get
            {
                if (_all != null) return _all;
                _all = new List<StoryInfo>();
                foreach (var text in LevelLoader.StoryFiles())
                {
                    var info = Parse(text);
                    if (info == null) continue;
                    if (_all.Exists(s => s.Id == info.Id)) { Debug.LogWarning($"Bento: historinha '{info.Id}' repetida."); continue; }
                    _all.Add(info);
                }
                _all.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Id, b.Id));
                return _all;
            }
        }

        /// <summary>As historinhas que a criança pode escolher; includeTests junta as de teste (só para testes).</summary>
        public static StoryInfo[] Listed(bool includeTests = false) =>
            ((List<StoryInfo>)All).FindAll(s => s.Listed && (includeTests || !s.Test)).ToArray();

        /// <summary>A historinha pelo id, ou null.</summary>
        public static StoryInfo Find(string id)
        {
            foreach (var s in All) if (s.Id == id) return s;
            return null;
        }

        /// <summary>Lê um story.json; null (com aviso) se não tem id.</summary>
        public static StoryInfo Parse(string json)
        {
            StoryJson raw;
            try { raw = JsonUtility.FromJson<StoryJson>(json); }
            catch (ArgumentException) { raw = null; }
            if (raw == null || string.IsNullOrEmpty(raw.id))
            {
                Debug.LogWarning("Bento: story.json sem id; historinha ignorada.");
                return null;
            }
            var info = new StoryInfo
            {
                Id = raw.id,
                Title = raw.title,
                Listed = raw.listed,
                Test = raw.test,
                Order = raw.order,
                Levels = raw.levels ?? Array.Empty<string>(),
                Mechanics = raw.mechanics ?? Array.Empty<string>(),
            };
            if (!string.IsNullOrEmpty(raw.icon))
            {
                if (Icons.Has(raw.icon)) info.Icon = raw.icon;
                else Debug.LogWarning($"Bento: historinha '{raw.id}' cita o ícone '{raw.icon}', que não existe.");
            }
            if (TryColor(raw.color, out var color)) info.Color = color;
            info.Intro = StoryFrames.Clean(raw.intro, StoryFrames.DefaultIntro, $"a historinha '{raw.id}'");
            info.Ending = StoryFrames.Clean(raw.ending, StoryFrames.DefaultEnding, $"a historinha '{raw.id}'");
            if (raw.levelsPerPage > 0) info.LevelsPerPage = Mathf.Min(raw.levelsPerPage, StoryInfo.MaxLevelsPerPage);
            var characters = new List<CharacterDef>();
            foreach (var c in raw.characters ?? Array.Empty<CharacterJson>())
            {
                if (string.IsNullOrEmpty(c.id)) continue;
                // Cartão 127: o mesmo boneco das fases, nas mesmas proporções (o macacão inteiro e o tamanho maior
                // deixavam os robôs do modo estrela "gordos"). Do personagem ficam só as cores, o visor e a cabeça.
                var def = new CharacterDef
                {
                    Id = c.id, Main = CharacterRoster.ClassicMain, Accent = CharacterRoster.ClassicAccent, FullSuit = false,
                };
                if (TryColor(c.body, out var body)) def.Main = body;
                if (TryColor(c.accent, out var accent)) def.Accent = accent;
                if (TryColor(c.visor, out var visor)) def.Visor = visor;
                if (!string.IsNullOrEmpty(c.head))
                {
                    if (HeadShape.Exists(c.head)) def.Head = c.head;
                    else Debug.LogWarning($"Bento: personagem '{c.id}' pede a cabeça '{c.head}', que não existe.");
                }
                // "scale" do story.json fica ignorado pelo mesmo motivo: todo robô tem o tamanho do robô das fases.
                characters.Add(def);
            }
            info.Characters = characters.ToArray();
            return info;
        }

        /// <summary>Cor "#RRGGBB" (o "#" é opcional); falso se vazio ou inválido.</summary>
        public static bool TryColor(string text, out Color color)
        {
            color = Color.white;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            return ColorUtility.TryParseHtmlString(text.StartsWith("#") ? text : "#" + text, out color);
        }

        [Serializable]
        private sealed class StoryJson
        {
            public string id;
            public string title;
            public bool listed;
            public bool test;
            public int order = 100;
            public string icon;
            public string color;
            public string[] levels;
            public string[] mechanics;
            public CharacterJson[] characters;
            public string[] intro;
            public string[] ending;
            public int levelsPerPage;
        }

        [Serializable]
        private sealed class CharacterJson
        {
            public string id;
            public string body;
            public string accent;
            public string visor;
            public string head;
            public float scale;
        }
    }
}
