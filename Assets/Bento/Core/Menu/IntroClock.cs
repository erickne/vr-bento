using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Relógio de animação de entrada: só começa a contar quando a tela já aparece de verdade
    /// (logo do Unity acabou e os primeiros quadros, que carregam e compilam tudo, já passaram)
    /// e nunca pula mais que um passo curto num quadro travado. Sem isso o primeiro segundo some.
    /// </summary>
    public sealed class IntroClock
    {
        /// <summary>Quadros depois do Restart que não contam: o do pedido e o primeiro desenho (o mais lento).</summary>
        public const int WarmupFrames = 2;
        /// <summary>Maior avanço num quadro (s): um quadro travado deixa a animação mais lenta, não a corta.</summary>
        public const float MaxStepSeconds = 0.05f;

        private int _warm;

        /// <summary>Segundos de animação que a criança de fato viu desde o Restart.</summary>
        public float Time { get; private set; }
        /// <summary>Verdadeiro depois que o relógio passou a contar.</summary>
        public bool Started => _warm >= WarmupFrames;

        /// <summary>A tela já aparece? No aparelho, falso enquanto o logo do Unity ainda está na frente.</summary>
        public static bool ScreenReady => Application.isEditor || SplashScreen.isFinished;

        /// <summary>Volta ao zero e espera de novo os quadros de aquecimento.</summary>
        public void Restart()
        {
            Time = 0f;
            _warm = 0;
        }

        /// <summary>Um quadro: devolve quantos segundos a animação deve andar agora (0 enquanto aquece).</summary>
        public float Tick(float rawDelta, bool screenReady = true)
        {
            if (!screenReady) return 0f;
            if (_warm < WarmupFrames)
            {
                _warm++;
                return 0f;
            }
            var step = Mathf.Clamp(rawDelta, 0f, MaxStepSeconds);
            Time += step;
            return step;
        }
    }
}
