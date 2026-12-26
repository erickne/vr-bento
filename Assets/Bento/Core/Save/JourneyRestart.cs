using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>
    /// A história aprovada em 24/12/2026 mudou a ordem das fases da nave do Bipe: o save de antes recomeça a jornada
    /// na primeira fase da ordem nova, com todas as fases para jogar de novo. Fica tudo o que a criança ganhou
    /// (inventário: porcas, álbum, roupas e o que veste, dificuldade, vista, tutorial; itens do cinto; habilidades)
    /// e a outra historinha. Só a posição na nave do Bipe (fase, missão, ponto de volta, fases feitas) e as falas
    /// já ouvidas dela voltam ao zero. Uma cópia do progresso antigo fica guardada no próprio perfil.
    /// Roda uma vez por perfil: o campo journey marca que já rodou.
    /// </summary>
    public static class JourneyRestart
    {
        /// <summary>A jornada atual. Save com journey menor recomeça a historinha Story.</summary>
        public const int Current = 1;
        /// <summary>A historinha que recomeça.</summary>
        public const string Story = "nave-do-bipe";
        /// <summary>Onde fica a cópia do progresso de antes (na lista de historinhas do perfil, que o jogo não abre).</summary>
        public const string BackupStory = Story + ":antes-da-ordem-nova";

        /// <summary>Recomeça a jornada do perfil gravado no slot, se ainda não recomeçou. Verdadeiro se mudou o save.</summary>
        public static bool Run(ISaveStore store, int slot, string firstLevel = null)
        {
            if (store == null || !store.Exists(slot)) return false;
            var data = store.Load(slot);
            if (!Run(data, firstLevel)) return false;
            store.Save(slot, data);
            return true;
        }

        /// <summary>Recomeça a jornada no próprio objeto. Falso (e nada muda) se o perfil já está na jornada atual.</summary>
        public static bool Run(SaveData profile, string firstLevel = null)
        {
            if (profile == null || profile.journey >= Current) return false;
            firstLevel ??= FirstLevel();
            var slots = new List<SaveData.StorySlot>(profile.stories ?? Array.Empty<SaveData.StorySlot>());
            if (profile.story == Story)
            {
                Backup(profile, slots);
                Reset(profile, firstLevel);
            }
            else
            {
                var at = slots.FindIndex(s => s.story == Story);
                var progress = at >= 0 ? SaveData.FromJson(slots[at].data) : null;
                if (progress != null)
                {
                    Backup(progress, slots);
                    Reset(progress, firstLevel);
                    progress.stories = Array.Empty<SaveData.StorySlot>();
                    slots[at] = new SaveData.StorySlot { story = Story, data = progress.ToJson() };
                }
            }
            profile.stories = slots.ToArray();
            profile.journey = Current;
            return true;
        }

        /// <summary>A primeira fase da ordem nova (do story.json).</summary>
        public static string FirstLevel()
        {
            var levels = LevelLoader.Levels(Story);
            return levels.Length > 0 ? levels[0] : "";
        }

        // Guarda o progresso como estava (sem a lista de historinhas), só na primeira vez.
        private static void Backup(SaveData progress, List<SaveData.StorySlot> slots)
        {
            if (slots.Exists(s => s.story == BackupStory)) return;
            var copy = SaveData.FromJson(progress.ToJson());
            copy.stories = Array.Empty<SaveData.StorySlot>();
            slots.Add(new SaveData.StorySlot { story = BackupStory, data = copy.ToJson() });
        }

        // Volta a posição para a primeira fase; o resto (inventário, itens, habilidades) fica.
        private static void Reset(SaveData progress, string firstLevel)
        {
            progress.level = firstLevel;
            progress.mission = "";
            progress.step = 0;
            progress.completedLevels = Array.Empty<string>();
            progress.respawnX = progress.respawnY = progress.respawnZ = 0f;
            progress.hasRespawn = false;
            // As falas da jornada nova tocam de novo.
            progress.heard = Array.Empty<string>();
            // As cenas de história também: as vistas na ordem antiga eram puladas para sempre (cartão 117).
            progress.seen = Array.Empty<string>();
            progress.journey = Current;
        }
    }
}
