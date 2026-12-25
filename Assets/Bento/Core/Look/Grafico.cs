using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Chave do gráfico novo (cartão 90): escolhe o nível de qualidade e liga o visual da fase.
    /// Desligado, os shaders usam a variante de sempre e nada daqui roda: o jogo fica igual ao de antes.
    /// </summary>
    public static class Grafico
    {
        /// <summary>Níveis de qualidade, do visual antigo ao completo.</summary>
        public enum Level
        {
            /// <summary>Visual de antes do cartão 90.</summary>
            Off = 0,
            /// <summary>Luz com mais contraste, sombra de contato, água, céu e folhas. Sem passada de tela (óculos).</summary>
            Leve = 1,
            /// <summary>O leve mais cor, contraste e cantos escuros numa passada de tela.</summary>
            Medio = 2,
            /// <summary>O médio mais o brilho em volta do que é claro.</summary>
            Completo = 3,
        }

        /// <summary>Variável de ambiente que fixa o nível (0 a 3) e desliga a queda automática. Serve a fotos e testes.</summary>
        public const string EnvName = "BENTO_GRAFICO";
        /// <summary>Nível com que o jogo começa.</summary>
        public const Level Default = Level.Completo;
        /// <summary>Nível máximo no óculos: duas vistas por quadro não pagam a passada de tela.</summary>
        public const Level GogglesMax = Level.Leve;
        /// <summary>Palavra-chave dos shaders: só com ela a variante nova é usada.</summary>
        public const string Keyword = "BENTO_FX";

        /// <summary>Chave do PlayerPrefs com o nível que o pai escolheu (como o volume da música).</summary>
        public const string PrefsKey = "bento.visual";

        // Configuração do aparelho (como ToyLook.Off), não estado de partida.
        private static Level _tier = Default;
        private static Level _chosen = Default;
        private static bool _locked;

        /// <summary>Nível pedido. Off volta ao visual antigo na hora, também no meio da fase.</summary>
        public static Level Tier { get => _tier; set => _tier = value; }

        /// <summary>Nível que o pai escolheu: teto do jogo. A queda automática pode descer dele, nunca subir.</summary>
        public static Level Chosen => _chosen;

        /// <summary>Nível guardado no aparelho (Completo se o pai nunca escolheu).</summary>
        public static Level Saved => (Level)Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, (int)Default), 0, 3);

        /// <summary>O pai escolheu um nível: vale na hora (também no meio da fase) e fica guardado no aparelho.</summary>
        public static void Choose(Level level)
        {
            _chosen = _tier = level;
            PlayerPrefs.SetInt(PrefsKey, (int)level);
            PlayerPrefs.Save();
        }

        /// <summary>Próximo nível do botão: Completo, Médio, Leve, Off e de volta ao Completo.</summary>
        public static Level Next(Level level) => level == Level.Off ? Level.Completo : level - 1;

        /// <summary>Qualidade dos efeitos de partícula (Fx.Quality, 0 a 3) que combina com o nível.</summary>
        // No celular e no tablet o teto é 2: o nível 3 de efeitos nunca foi medido num aparelho.
        public static int FxQuality(Level level) => Application.isMobilePlatform ? Mathf.Min((int)level, 2) : (int)level;

        /// <summary>Verdadeiro trava o nível: a queda automática por quadros lentos não mexe.</summary>
        public static bool Locked { get => _locked; set => _locked = value; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            // Em lote (testes, fotos) vale o padrão; no aparelho, o que o pai escolheu.
            _tier = _chosen = Application.isBatchMode ? Default : Saved;
            // Em lote (testes, fotos) os quadros são lentos por outros motivos: a queda automática fica parada.
            _locked = Application.isBatchMode;
            var env = System.Environment.GetEnvironmentVariable(EnvName);
            if (!string.IsNullOrEmpty(env) && int.TryParse(env, out var n))
            {
                _tier = _chosen = (Level)Mathf.Clamp(n, 0, 3);
                _locked = true;
            }
            Shader.DisableKeyword(Keyword);
            GraficoLevel.ResetGlobals();
        }

        /// <summary>Nível que vale agora nesta partida (o óculos tem teto próprio).</summary>
        public static Level Effective(GameContext game)
        {
            var goggles = game?.Camera != null && game.Camera.Goggles;
            return goggles && _tier > GogglesMax ? GogglesMax : _tier;
        }

        /// <summary>Desce um nível (quadros lentos). Devolve falso se já está no visual antigo ou travado.</summary>
        public static bool Drop()
        {
            if (_locked || _tier == Level.Off) return false;
            _tier = _tier - 1;
            Debug.Log("Bento: gráfico desceu para " + _tier + " (quadros lentos).");
            return true;
        }

        /// <summary>Liga o gráfico novo na fase recém-montada. O componente mora na raiz da fase e some com ela.</summary>
        public static GraficoLevel Apply(GameContext game, LevelTheme theme, Transform root, Bounds ground)
        {
            if (root == null || theme == null) return null;
            var level = root.gameObject.AddComponent<GraficoLevel>();
            level.Init(game, theme, ground);
            return level;
        }
    }
}
