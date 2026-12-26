using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os nomes da narração do Bipe por convenção: Resources/Stories/&lt;historinha&gt;/narration/&lt;fase&gt;-intro,
    /// -outro e -m&lt;missão&gt;. Qualquer áudio que o Unity importe serve; arquivo que falta é silêncio.
    /// </summary>
    public static class Narration
    {
        /// <summary>Fala do começo da fase, depois da animação de entrada.</summary>
        public const string Intro = "intro";
        /// <summary>Fala da fase terminada, antes de voltar ao mapa.</summary>
        public const string Outro = "outro";
        /// <summary>Fala do começo de uma missão.</summary>
        public const string Mission = "mission";
        /// <summary>Nome do manifesto (sem extensão) dentro da pasta narration.</summary>
        public const string ManifestName = "narration";

        /// <summary>Nome do arquivo de áudio pela convenção (também é a chave de "já ouvida" no save).</summary>
        public static string ClipName(string level, string kind, string mission = null) =>
            kind == Mission ? level + "-m" + mission : level + "-" + kind;

        /// <summary>Pasta da narração dentro de Resources.</summary>
        public static string Folder(string story) => "Stories/" + story + "/narration/";

        /// <summary>Caminho de Resources.Load de um áudio.</summary>
        public static string ClipPath(string story, string clip) => Folder(story) + clip;
    }

    /// <summary>Uma fala do manifesto: o texto é para quem gera a voz (a criança nunca o vê).</summary>
    [Serializable]
    public sealed class NarrationLine
    {
        /// <summary>Id da fase (o mesmo do story.json).</summary>
        public string level;
        /// <summary>"intro", "outro" ou "mission".</summary>
        public string kind;
        /// <summary>Id da missão, só para kind "mission".</summary>
        public string mission;
        /// <summary>Nome do áudio; vazio usa a convenção.</summary>
        public string clip;
        /// <summary>O que o Bipe diz (para o TTS e, no futuro, para legendas em ícones).</summary>
        public string text;
        /// <summary>Ícones (de Icons) que o balão do Bipe mostra enquanto ele fala, em partes iguais da fala.</summary>
        public string[] icons = Array.Empty<string>();
        /// <summary>Id da cena (cutscene) que já diz esta fala: a narração não a toca, para não repetir.</summary>
        public string cutscene;

        /// <summary>O áudio que esta fala usa.</summary>
        public string Clip => string.IsNullOrEmpty(clip) ? Narration.ClipName(level, kind, mission) : clip;
    }

    /// <summary>O manifesto narration.json de uma historinha. Sem manifesto a convenção basta.</summary>
    [Serializable]
    public sealed class NarrationBook
    {
        /// <summary>Id da historinha (só informativo).</summary>
        public string story;
        /// <summary>As falas.</summary>
        public NarrationLine[] lines = Array.Empty<NarrationLine>();
        /// <summary>Falas da abertura em 3D (uma por tomada, só clip, texto e ícones); vazio = a historinha não tem abertura.</summary>
        public NarrationLine[] opening = Array.Empty<NarrationLine>();

        /// <summary>Lê o JSON; vazio ou inválido devolve um manifesto vazio.</summary>
        public static NarrationBook FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new NarrationBook();
            try
            {
                var book = JsonUtility.FromJson<NarrationBook>(json) ?? new NarrationBook();
                book.lines ??= Array.Empty<NarrationLine>();
                book.opening ??= Array.Empty<NarrationLine>();
                return book;
            }
            catch (ArgumentException) { return new NarrationBook(); }
        }

        /// <summary>A fala dessa fase e tipo (e missão), ou null.</summary>
        public NarrationLine Find(string level, string kind, string mission = null)
        {
            foreach (var line in lines)
            {
                if (line == null || line.level != level || line.kind != kind) continue;
                if (kind == Narration.Mission && line.mission != mission) continue;
                return line;
            }
            return null;
        }
    }
}
