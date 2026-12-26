using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>
    /// Progresso por historinha dentro de um perfil. O topo do SaveData é a historinha escolhida;
    /// as outras ficam guardadas em SaveData.stories e voltam quando a criança troca de historinha.
    /// </summary>
    public static class StoryProgress
    {
        /// <summary>O progresso da historinha no perfil, ou null se ela nunca foi jogada nele.</summary>
        public static SaveData ForStory(SaveData profile, string story)
        {
            if (profile == null || string.IsNullOrEmpty(story)) return null;
            if (profile.story == story) return profile;
            foreach (var slot in profile.stories ?? Array.Empty<SaveData.StorySlot>())
                if (slot.story == story) return SaveData.FromJson(slot.data);
            return null;
        }

        /// <summary>
        /// Junta o progresso novo da historinha atual ao perfil gravado: a historinha que estava no topo,
        /// se for outra, vai para a lista; a lista segue sem a atual.
        /// </summary>
        public static SaveData Merge(SaveData saved, SaveData current)
        {
            if (current == null) return saved;
            var kept = new List<SaveData.StorySlot>();
            foreach (var slot in saved?.stories ?? Array.Empty<SaveData.StorySlot>())
                if (slot.story != current.story) kept.Add(slot);
            if (saved != null && saved.story != current.story)
            {
                // Perfil recém-criado ainda não tem historinha: não há o que guardar na lista.
                if (!string.IsNullOrEmpty(saved.story))
                {
                    kept.RemoveAll(s => s.story == saved.story);
                    var stash = SaveData.FromJson(saved.ToJson());
                    stash.stories = Array.Empty<SaveData.StorySlot>();
                    kept.Add(new SaveData.StorySlot { story = saved.story, data = stash.ToJson() });
                }
                // A dificuldade e a vista são do perfil, não da historinha: vêm junto na troca.
                Carry(saved, current, Difficulty.SaveKind);
                Carry(saved, current, ViewChoice.SaveKind);
            }
            current.stories = kept.ToArray();
            return current;
        }

        /// <summary>
        /// Troca a historinha escolhida do perfil (que já existe) sem apagar nenhuma: a outra vai para a lista
        /// e a escolhida sobe para o topo (vazia, se nunca foi jogada).
        /// </summary>
        public static void Switch(ISaveStore store, int slot, string story)
        {
            if (store == null || string.IsNullOrEmpty(story) || !store.Exists(slot)) return;
            var saved = store.Load(slot);
            if (saved == null || saved.story == story) return;
            var top = ForStory(saved, story) ?? new SaveData { story = story };
            top.story = story;
            // A escolha de agora vale: a dificuldade guardada com a outra historinha é antiga.
            Forget(top, Difficulty.SaveKind, saved);
            Forget(top, ViewChoice.SaveKind, saved);
            store.Save(slot, Merge(saved, top));
        }

        // Tira de "to" o contador que "current" também tem, para o Carry trazer o atual.
        private static void Forget(SaveData to, string kind, SaveData current)
        {
            if (!Array.Exists(current.inventory ?? Array.Empty<SaveData.Counter>(), c => c.kind == kind)) return;
            to.inventory = Array.FindAll(to.inventory ?? Array.Empty<SaveData.Counter>(), c => c.kind != kind);
        }

        private static void Carry(SaveData from, SaveData to, string kind)
        {
            var inventory = new List<SaveData.Counter>(to.inventory ?? Array.Empty<SaveData.Counter>());
            if (inventory.Exists(c => c.kind == kind)) return;
            foreach (var counter in from.inventory ?? Array.Empty<SaveData.Counter>())
                if (counter.kind == kind) { inventory.Add(counter); break; }
            to.inventory = inventory.ToArray();
        }
    }
}
