using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os personagens que a criança pode ser. Sem personagens no story.json valem os três robôs de sempre
    /// (as cores dos perfis da abertura); uma historinha pode trazer os seus em "characters".
    /// </summary>
    public static class CharacterRoster
    {
        /// <summary>Macacão azul e mochila laranja: a criança dentro das fases de sempre.</summary>
        public static readonly Color ClassicMain = new Color(0.25f, 0.5f, 0.95f);
        public static readonly Color ClassicAccent = new Color(1f, 0.6f, 0.15f);

        private static readonly Color[] ProfileColors =
        {
            new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.55f, 0.95f), new Color(0.65f, 0.4f, 0.85f),
        };

        /// <summary>Os três robôs da abertura (laranja, azul e roxo). Só colorem os pedestais: nas fases fica o macacão azul.</summary>
        public static CharacterDef[] Builtin()
        {
            var ids = new[] { "laranja", "azul", "roxo" };
            var all = new CharacterDef[ProfileColors.Length];
            for (var i = 0; i < all.Length; i++)
                all[i] = new CharacterDef
                {
                    Id = ids[i], Main = ProfileColors[i], Accent = Color.Lerp(ProfileColors[i], Color.white, 0.55f), InGame = false,
                };
            return all;
        }

        /// <summary>Os personagens da historinha (os dela, ou os robôs de sempre).</summary>
        public static CharacterDef[] For(string story)
        {
            var info = StoryCatalog.Find(story);
            return info != null && info.Characters.Length > 0 ? info.Characters : Builtin();
        }

        /// <summary>O personagem do perfil: os personagens se repetem em roda pelos perfis.</summary>
        public static CharacterDef ForSlot(string story, int slot)
        {
            var all = For(story);
            return all[Mathf.Abs(slot) % all.Length];
        }

        /// <summary>Quem a criança veste dentro das fases; null mantém o macacão clássico.</summary>
        public static CharacterDef InGame(string story, int slot)
        {
            var c = ForSlot(story, slot);
            return c.InGame ? c : null;
        }
    }
}
