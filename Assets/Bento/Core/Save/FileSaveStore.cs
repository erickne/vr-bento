using System;
using System.IO;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Guarda cada perfil num arquivo save-&lt;slot&gt;.json com versão, gravando com troca segura.</summary>
    public sealed class FileSaveStore : ISaveStore
    {
        /// <summary>Versão do formato gravada nos arquivos; versão maior que esta é tratada como ilegível.</summary>
        public const int CurrentVersion = 2;

        private readonly string _folder;

        /// <summary>O app passa Application.persistentDataPath.</summary>
        public FileSaveStore(string folder) => _folder = folder;

        private string PathOf(int slot) => System.IO.Path.Combine(_folder, "save-" + slot + ".json");

        /// <summary>Lê o perfil. Ausente devolve null; arquivo quebrado ou de versão nova vira .bad-N.json e devolve null.</summary>
        public SaveData Load(int slot)
        {
            var path = PathOf(slot);
            try
            {
                if (!File.Exists(path)) return null;
                var data = SaveData.FromJson(File.ReadAllText(path));
                if (data != null && data.version <= CurrentVersion) return data;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Save ilegível: " + e.Message);
                return null;
            }
            Quarantine(slot, path);
            return null;
        }

        /// <summary>Grava em .tmp e troca pelo arquivo final, para queda de energia não corromper.</summary>
        public void Save(int slot, SaveData data)
        {
            var path = PathOf(slot);
            var tmp = path + ".tmp";
            // Grava uma cópia com a versão do formato, sem mexer no objeto de quem chamou.
            var copy = SaveData.FromJson(data.ToJson());
            copy.version = CurrentVersion;
            try
            {
                Directory.CreateDirectory(_folder);
                File.WriteAllText(tmp, copy.ToJson());
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Não consegui gravar o save: " + e.Message);
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { }
            }
        }

        /// <summary>Apaga o perfil.</summary>
        public void Delete(int slot)
        {
            try
            {
                var path = PathOf(slot);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Não consegui apagar o save: " + e.Message);
            }
        }

        /// <summary>Verdadeiro se existe arquivo do perfil.</summary>
        public bool Exists(int slot) => File.Exists(PathOf(slot));

        /// <summary>Copia cada perfil que existe em from e ainda não existe em to; não apaga nada.</summary>
        public static void Migrate(ISaveStore from, ISaveStore to)
        {
            for (var slot = 0; slot < ParentsPanel.ProfileCount; slot++)
            {
                if (!from.Exists(slot) || to.Exists(slot)) continue;
                var data = from.Load(slot);
                if (data != null) to.Save(slot, data);
            }
        }

        // Guarda o arquivo ruim ao lado, em vez de apagar, para dar para consertar à mão.
        private void Quarantine(int slot, string path)
        {
            try
            {
                var n = 1;
                string bad;
                while (File.Exists(bad = System.IO.Path.Combine(_folder, "save-" + slot + ".bad-" + n + ".json"))) n++;
                File.Move(path, bad);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Não consegui separar o save quebrado: " + e.Message);
            }
        }
    }
}
