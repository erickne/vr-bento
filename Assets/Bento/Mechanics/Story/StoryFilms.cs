namespace Bento.Mechanics
{
    /// <summary>Os roteiros dos filmes de história pelo id da cena (o mesmo do narration.json e do save).</summary>
    public static class StoryFilms
    {
        /// <summary>Id do filme do final (toca depois da última fase).</summary>
        public const string Final = "final";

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
    }
}
