using System;
using System.Linq;

namespace Bento.Tests
{
    /// <summary>
    /// Tolerâncias e exceções da varredura de sobreposição (cartão 91), todas num lugar só.
    /// Um contato de desenho (peça encostada, porta no batente) fica abaixo de ToleranceM; o resto está listado aqui com o porquê.
    /// </summary>
    public static class SobreposicaoRegras
    {
        /// <summary>m: entrar menos que isto em outra coisa é encostar, não atravessar.</summary>
        public const float ToleranceM = 0.05f;
        /// <summary>m: tampo de peça a menos disto do topo do chão, em pé, briga pelo mesmo pixel (z-fighting).</summary>
        public const float CoplanarM = 0.005f;
        /// <summary>m: tampo menor que isto não conta para z-fighting (detalhe miúdo).</summary>
        public const float CoplanarMinSizeM = 0.3f;
        /// <summary>s de jogo simulados por fase: mais que o ciclo mais longo das peças que se mexem sozinhas.</summary>
        public const float CycleS = 32f;
        /// <summary>s por passo da simulação.</summary>
        public const float StepS = 0.02f;
        /// <summary>Passos entre duas medidas.</summary>
        public const int SampleEvery = 4;

        /// <summary>
        /// Peças que a varredura não cobra, e por quê: bichos, vilões, ladrões, rivais e escondidos andam por conta própria
        /// (IA e física de corpo), não por um trajeto fixo; o chão deles é cuidado pelos testes de cada um. São as que
        /// a bolha pega (IBubbleTarget) e estes tipos:
        /// </summary>
        public static readonly string[] AiTypes = { "Creature", "Racer", "Hider", "Hooded" };

        /// <summary>Verdadeiro se a peça anda por IA (ver AiTypes).</summary>
        public static bool IsAi(UnityEngine.GameObject root) =>
            root != null && root.GetComponents<UnityEngine.MonoBehaviour>().Any(m =>
                m is Bento.Mechanics.IBubbleTarget || (m != null && AiTypes.Contains(m.GetType().Name)));

        /// <summary>
        /// Contatos de desenho entre um tipo que se mexe e o que ele encosta ("tipo>alvo", alvo = chão, cenário, borda ou
        /// o tipo da outra peça; '*' vale qualquer um), até quantos metros, e o porquê.
        /// </summary>
        public static readonly (string pair, float maxM, string why)[] ExemptContacts =
        {
            ("gate>chão", float.MaxValue, "as barras do portão descem para dentro do chão ao abrir e somem: é o desenho do portão"),
            ("geyser>chão", 0.1f, "as pedras da boca do gêiser ficam meio enterradas e só tremem no lugar quando a água sobe"),
            ("lavatide>chão", 0.7f, "a lava que sobe e desce é uma folha que encosta nas paredes do poço; a beira fica escondida na margem"),
            ("lavahop>chão", 0.1f, "as bolhas de lava nascem rentes à beira do poço"),
            ("logroll>chão", 0.35f, "o tronco que rola apoia as duas pontas nas margens do rio"),
            ("ladder>deck", 0.2f, "o patamar de cima da escada encaixa na beira do deque (cartão 76 cuida da travessia)"),
            ("deck>ladder", 0.2f, "o mesmo encaixe, visto do deque"),
            ("vinewall>deck", 0.2f, "o patamar de cima do cipó encaixa na beira do deque (cartão 76)"),
            ("deck>vinewall", 0.2f, "o mesmo encaixe, visto do deque"),
        };

        /// <summary>
        /// Contatos de desenho que dependem da hora, conferidos no momento da medida:
        /// - bola gigante (boulder) afundando no buraco de pedra desenhado no fim do corredor (fora do aviso e da rolada).
        /// </summary>
        public static bool ExemptNow(UnityEngine.GameObject root, string target)
        {
            if (root == null) return false;
            var boulder = root.GetComponent<Bento.Mechanics.Boulder>();
            if (boulder != null && target == "chão" && !boulder.Rolling && !boulder.Warning) return true;
            return false;
        }

        /// <summary>
        /// Tampos rentes ao chão que a regra FlushLift não alcança, porque a peça repõe as tábuas a cada quadro, e o porquê.
        /// </summary>
        public static readonly (string kind, string why)[] CoplanarExempt =
        {
            ("bridge", "a ponte repõe as tábuas a cada quadro (balanço); as pontas deitadas na margem são do cartão 76"),
            ("arena", "o portão da arena é posto pelo próprio chefe a cada quadro (cartão 88)"),
        };

        /// <summary>Verdadeiro se o z-fighting desta linha ("kind#id: ...") está na lista acima.</summary>
        public static bool CoplanarExempted(string line) =>
            CoplanarExempt.Any(e => line.StartsWith(e.kind + "#", StringComparison.OrdinalIgnoreCase));

        /// <summary>Verdadeiro se o contato entre kind e target, com esta profundidade, está na lista de contatos de desenho.</summary>
        public static bool ContactExempt(string kind, string target, float depth) =>
            ExemptContacts.Any(e =>
            {
                var parts = e.pair.Split('>');
                return (parts[0] == "*" || parts[0].Equals(kind, StringComparison.OrdinalIgnoreCase))
                    && (parts[1] == "*" || parts[1].Equals(target, StringComparison.OrdinalIgnoreCase))
                    && depth <= e.maxM;
            });
    }
}
