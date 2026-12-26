using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Onde a criança parou numa fase: missão, passo e ponto de volta.</summary>
    [Serializable]
    public sealed class LevelPoint
    {
        public string level;
        public string mission;
        public int step;
        public float x, y, z;
    }

    /// <summary>Tudo que a criança já conquistou num perfil. Vai e volta por JSON.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public string story;
        public string level;
        public string mission;
        public int step;
        public string[] abilities = Array.Empty<string>();
        public Counter[] inventory = Array.Empty<Counter>();
        public string[] completedLevels = Array.Empty<string>();
        public float respawnX, respawnY, respawnZ;
        /// <summary>O último ponto de cada fase jogada (cada fase guarda o próprio). Save antigo não tem: vazio.</summary>
        public LevelPoint[] levelPoints = Array.Empty<LevelPoint>();
        public bool hasRespawn;
        /// <summary>O progresso das outras historinhas do perfil (a de cima é a que está sendo jogada).</summary>
        public StorySlot[] stories = Array.Empty<StorySlot>();
        /// <summary>Itens de uso que a criança achou (sem a bolha, que é de sempre). Save antigo não tem: vale só a bolha.</summary>
        public string[] items = Array.Empty<string>();
        /// <summary>O último item escolhido no cinto (vazio = bolha).</summary>
        public string activeItem;
        /// <summary>Falas da narração já ouvidas nesta historinha (Narration.ClipName). Save antigo não tem: nada ouvido.</summary>
        public string[] heard = Array.Empty<string>();
        /// <summary>Em que jornada da história o perfil está (JourneyRestart). Save de antes da ordem nova não tem: 0.</summary>
        public int journey = JourneyRestart.Current;
        /// <summary>Cenas de história já vistas nesta historinha (id da cena). Save antigo não tem: nenhuma vista.</summary>
        public string[] seen = Array.Empty<string>();

        /// <summary>Um tipo de coisa e quantas a criança tem.</summary>
        [Serializable]
        public struct Counter { public string kind; public int total; }

        /// <summary>O progresso guardado de uma historinha que não é a atual, como JSON de SaveData.</summary>
        [Serializable]
        public struct StorySlot { public string story; public string data; }

        /// <summary>
        /// Esquece as cenas vistas da historinha story (aqui e no progresso guardado das outras historinhas do perfil),
        /// para que voltem a tocar quando a jornada recomeça.
        /// </summary>
        public void ClearSeen(string story)
        {
            if (string.IsNullOrEmpty(story) || this.story == story) seen = Array.Empty<string>();
            if (stories == null) return;
            for (var i = 0; i < stories.Length; i++)
            {
                if (!string.IsNullOrEmpty(story) && stories[i].story != story) continue;
                var inner = FromJson(stories[i].data);
                if (inner == null || inner.seen == null || inner.seen.Length == 0) continue;
                inner.seen = Array.Empty<string>();
                stories[i].data = inner.ToJson();
            }
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Lê o JSON; texto vazio ou inválido devolve null.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                // Campo ausente no JSON é save de antes da ordem nova das fases: a jornada é a 0.
                if (data != null && !json.Contains("\"journey\"")) data.journey = 0;
                return data;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
