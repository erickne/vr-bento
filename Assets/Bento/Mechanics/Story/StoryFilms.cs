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
                default: return null;
            }
        }
    }
}
