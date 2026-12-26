using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Os roteiros dos filmes de história pelo id da cena (o mesmo do narration.json e do save).</summary>
    public static class StoryFilms
    {
        /// <summary>Id do filme do final (toca depois da última fase).</summary>
        public const string Final = "final";

        /// <summary>O id do filme do final da historinha: "final" na primeira; nas outras, "&lt;historinha&gt;-final".</summary>
        public static string FinalOf(string story) => string.IsNullOrEmpty(story) || story == "nave-do-bipe" ? Final : story + FinalSuffix;

        private const string FinalSuffix = "-final";

        /// <summary>Um roteiro novo para o filme id, ou null se ele não tem roteiro em 3D.</summary>
        public static FilmScript Script(string id)
        {
            switch (id)
            {
                case "cap2": return new Cap2Film();
                case "cap3": return new Cap3Film();
                case "cap4": return new Cap4Film();
                case "cap5": return new Cap5Film();
                case "cap6": return new Cap6Film();
                case "cap7": return new Cap7Film();
                case "cap8": return new Cap8Film();
                case Final: return new FinalFilm();
                default: return null;
            }
        }

        /// <summary>O roteiro de def: o feito à mão, se houver; senão a cena montada pelos dados (tomadas e falas).</summary>
        public static FilmScript For(NarrationFilm def)
        {
            if (def == null) return null;
            if (Script(def.id) is FilmScript made) return made;
            // Montados só pelos dados: as transições entre fases e o final de cada historinha.
            var fromData = def.id != null && (def.id.StartsWith(Narration.TransitionPrefix, System.StringComparison.Ordinal)
                                              || def.id.EndsWith(FinalSuffix, System.StringComparison.Ordinal));
            return fromData && DataFilm.Buildable(def) ? new DataFilm(def) : null;
        }
    }
}
