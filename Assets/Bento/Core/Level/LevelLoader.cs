using UnityEngine;

namespace Bento.Core
{
    /// <summary>Lê o JSON de um nível em Resources/Stories.</summary>
    public static class LevelLoader
    {
        /// <summary>Devolve null (com erro no log) se o nível não existir.</summary>
        public static LevelDef Load(string story, string level)
        {
            var asset = Resources.Load<TextAsset>($"Stories/{story}/levels/{level}");
            if (asset == null)
            {
                Debug.LogError($"Bento: nível '{story}/{level}' não encontrado.");
                return null;
            }
            return LevelDef.FromJson(asset.text);
        }

        /// <summary>Os níveis de uma historinha, na ordem do story.json (vazio se não existir).</summary>
        public static string[] Levels(string story)
        {
            var asset = Resources.Load<TextAsset>($"Stories/{story}/story");
            var def = asset != null ? JsonUtility.FromJson<StoryDef>(asset.text) : null;
            return def?.levels ?? new string[0];
        }

        /// <summary>O texto de todos os story.json de Resources/Stories (uma entrada por historinha que tem um).</summary>
        public static string[] StoryFiles()
        {
            var texts = new System.Collections.Generic.List<string>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Stories"))
                if (asset.name == "story") texts.Add(asset.text);
            return texts.ToArray();
        }

        /// <summary>O texto de um arquivo da pasta da historinha (sem extensão), ou null se não existe.</summary>
        public static string StoryFile(string story, string file)
        {
            var asset = Resources.Load<TextAsset>($"Stories/{story}/{file}");
            return asset != null ? asset.text : null;
        }

        [System.Serializable]
        private sealed class StoryDef
        {
            public string[] levels;
        }
    }
}
