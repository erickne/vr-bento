using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Cartão 126: o manifesto lê filmes e transições, e acha cada parte pela fase.</summary>
    public sealed class Cenas126LivroTests
    {
        private const string Json = @"{""lines"": [], ""films"": [
            {""id"": ""cap2"", ""level"": ""lago-2"", ""lines"": [{""clip"": ""cap2-01-bipe"", ""speaker"": ""bipe"", ""shot"": 1, ""text"": ""Oi""}]},
            {""id"": ""transicao-05-06-saida"", ""level"": ""lago-1"", ""cast"": [""heroi"", ""bipe""], ""shots"": [{""preset"": ""nave"", ""camera"": ""close"", ""look"": """", ""seconds"": 5}], ""lines"": []},
            {""id"": ""transicao-05-06-entrada"", ""level"": ""lago-2"", ""chapter"": ""cap2"", ""cast"": [""heroi"", ""bipe"", ""capuz=bunny""], ""lines"": []}
        ]}";

        [Test]
        public void Cenas126_filme_de_capitulo_ignora_as_transicoes_da_mesma_fase()
        {
            var book = NarrationBook.FromJson(Json);
            Assert.AreEqual("cap2", book.FilmAt("lago-2").id);
        }

        [Test]
        public void Cenas126_acha_a_parte_de_saida_e_a_de_entrada()
        {
            var book = NarrationBook.FromJson(Json);
            Assert.AreEqual("transicao-05-06-saida", book.Transition("lago-1", true).id);
            Assert.AreEqual("transicao-05-06-entrada", book.Transition("lago-2", false).id);
            Assert.IsNull(book.Transition("lago-1", false));
            Assert.AreEqual("cap2", book.Transition("lago-2", false).chapter);
        }

        [Test]
        public void Cenas126_listas_vazias_nunca_sao_nulas()
        {
            var book = NarrationBook.FromJson(Json);
            var entry = book.Transition("lago-2", false);
            Assert.IsNotNull(entry.shots);
            Assert.AreEqual(0, entry.shots.Length);
            Assert.AreEqual(3, entry.cast.Length);
            Assert.AreEqual("nave", book.Transition("lago-1", true).shots[0].preset);
        }
    }
}
