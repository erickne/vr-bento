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

        /// <summary>Quem fala quando a fala não diz: o Bipe.</summary>
        public const string Bipe = "bipe";
        /// <summary>O robô que a criança escolheu.</summary>
        public const string Hero = "heroi";
        /// <summary>O Rei Magma.</summary>
        public const string Magma = "magma";
        /// <summary>O Ferrugem.</summary>
        public const string Ferrugem = "ferrugem";
        /// <summary>O Grão-Capuz (o coelhinho de capuz).</summary>
        public const string Capuz = "capuz";
        /// <summary>O Zuca.</summary>
        public const string Zuca = "zuca";

        /// <summary>Prefixo das cenas de transição de fase (cartão 126): transicao-&lt;fase&gt;-entrada / -saida.</summary>
        public const string TransitionPrefix = "transicao-";
        /// <summary>Fim do id da parte da transição que toca ao terminar a fase (a outra termina em TransitionInEnd).</summary>
        public const string TransitionOutEnd = "-saida";
        /// <summary>Fim do id da parte da transição que toca ao entrar na fase seguinte.</summary>
        public const string TransitionInEnd = "-entrada";

        /// <summary>Quem diz a fala (vazio = o Bipe).</summary>
        public static string SpeakerOf(NarrationLine line) => line == null || string.IsNullOrEmpty(line.speaker) ? Bipe : line.speaker;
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
        /// <summary>Quem diz (Narration.Bipe, Hero, Magma...); vazio = o Bipe.</summary>
        public string speaker;
        /// <summary>Nos filmes: tomada da fala, a partir de 1 (várias falas na mesma tomada viram um diálogo); 0 = a da vez.</summary>
        public int shot;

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
        /// <summary>Filmes de capítulo e do final (cap2..cap8, final): cada um com a fase que o abre e as falas por tomada.</summary>
        public NarrationFilm[] films = Array.Empty<NarrationFilm>();

        /// <summary>Lê o JSON; vazio ou inválido devolve um manifesto vazio.</summary>
        public static NarrationBook FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new NarrationBook();
            try
            {
                var book = JsonUtility.FromJson<NarrationBook>(json) ?? new NarrationBook();
                book.lines ??= Array.Empty<NarrationLine>();
                book.opening ??= Array.Empty<NarrationLine>();
                book.films ??= Array.Empty<NarrationFilm>();
                foreach (var film in book.films)
                    if (film != null)
                    {
                        film.lines ??= Array.Empty<NarrationLine>();
                        film.cast ??= Array.Empty<string>();
                        film.shots ??= Array.Empty<NarrationShot>();
                    }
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

        /// <summary>O filme com esse id, ou null.</summary>
        public NarrationFilm Film(string id)
        {
            foreach (var film in films)
                if (film != null && film.id == id) return film;
            return null;
        }

        /// <summary>A parte da transição de fase (cartão 126) que toca nesta fase: a do fim (exit) ou a do começo.</summary>
        public NarrationFilm Transition(string level, bool exit)
        {
            var end = exit ? Narration.TransitionOutEnd : Narration.TransitionInEnd;
            foreach (var film in films)
                if (film?.id != null && film.level == level && film.id.StartsWith(Narration.TransitionPrefix, StringComparison.Ordinal)
                    && film.id.EndsWith(end, StringComparison.Ordinal)) return film;
            return null;
        }

        /// <summary>O filme que abre esta fase (a primeira do capítulo), ou null; as transições não contam.</summary>
        public NarrationFilm FilmAt(string level)
        {
            foreach (var film in films)
                if (film != null && !string.IsNullOrEmpty(level) && film.level == level
                    && (film.id == null || !film.id.StartsWith(Narration.TransitionPrefix, StringComparison.Ordinal))) return film;
            return null;
        }
    }

    /// <summary>Um filme de história (capítulo ou final): id da cena, a fase onde toca e as falas de cada tomada.</summary>
    [Serializable]
    public sealed class NarrationFilm
    {
        /// <summary>Id da cena (cap2..cap8, final); também é a chave de "já vista" no save.</summary>
        public string id;
        /// <summary>Fase que toca o filme na primeira entrada (vazio no final, que toca depois da última fase).</summary>
        public string level;
        /// <summary>As falas, em ordem; shot diz a tomada de cada uma.</summary>
        public NarrationLine[] lines = Array.Empty<NarrationLine>();
        /// <summary>Transição que já conta o filme de capítulo deste id (cap2..cap8): os dois não tocam.</summary>
        public string chapter;
        /// <summary>Cenas montadas só por dados: quem está na cena além do herói e do Bipe (magma, ferrugem, capuz, zuca ou um desenho de StoryProps).</summary>
        public string[] cast = Array.Empty<string>();
        /// <summary>Cenas montadas só por dados: uma entrada por tomada (o jeito de encenar e a câmera).</summary>
        public NarrationShot[] shots = Array.Empty<NarrationShot>();
    }

    /// <summary>Uma tomada de cena montada por dados: preset de encenação, câmera, para onde olhar e o tempo mínimo.</summary>
    [Serializable]
    public sealed class NarrationShot
    {
        /// <summary>conversa (padrão), chegada, vilao, festa ou horizonte.</summary>
        public string preset;
        /// <summary>Vazio = a do preset; ou dois, close, ombro, sobe, aberto.</summary>
        public string camera;
        /// <summary>Para onde o par olha em horizonte/ombro: engrenagem (padrão), nave ou elenco.</summary>
        public string look;
        /// <summary>Tempo mínimo da tomada (s); a fala mais longa manda. 0 = 3 s.</summary>
        public float seconds;
    }
}
