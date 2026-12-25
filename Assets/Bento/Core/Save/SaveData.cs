using System;
using UnityEngine;

namespace Bento.Core
{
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

        /// <summary>Um tipo de coisa e quantas a criança tem.</summary>
        [Serializable]
        public struct Counter { public string kind; public int total; }

        /// <summary>O progresso guardado de uma historinha que não é a atual, como JSON de SaveData.</summary>
        [Serializable]
        public struct StorySlot { public string story; public string data; }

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
