using UnityEngine;

namespace Bento.Core
{
    /// <summary>Guarda cada perfil no PlayerPrefs, na chave bento.save.&lt;slot&gt;.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        private static string Key(int slot) => "bento.save." + slot;

        public SaveData Load(int slot) => SaveData.FromJson(PlayerPrefs.GetString(Key(slot), ""));

        public void Save(int slot, SaveData data)
        {
            PlayerPrefs.SetString(Key(slot), data.ToJson());
            // Grava já: a criança pode fechar o app a qualquer momento.
            PlayerPrefs.Save();
        }

        public void Delete(int slot)
        {
            PlayerPrefs.DeleteKey(Key(slot));
            PlayerPrefs.Save();
        }

        public bool Exists(int slot) => PlayerPrefs.HasKey(Key(slot));
    }
}
