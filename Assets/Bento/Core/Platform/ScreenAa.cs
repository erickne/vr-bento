using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Suavização de borda da tela. O jogo roda com o que a qualidade do aparelho pede; o óculos e a tela inicial
    /// pedem mais, porque neles a borda serrilhada aparece (lentes que ampliam; cena parada vista de perto).
    /// Um dono só para o valor: quem pede não precisa saber quem mais pediu.
    /// </summary>
    public static class ScreenAa
    {
        private const int Smooth = 4; // amostras quando alguém pede borda suave
        private static int _base = -1;
        private static bool _goggles;
        private static bool _title;

        public static void Goggles(bool on) { _goggles = on; Apply(); }

        public static void Title(bool on) { _title = on; Apply(); }

        private static void Apply()
        {
#if !UNITY_EDITOR
            if (_base < 0) _base = QualitySettings.antiAliasing;
            var want = _goggles || _title ? Mathf.Max(_base, Smooth) : _base;
            if (QualitySettings.antiAliasing != want) QualitySettings.antiAliasing = want;
#endif
        }
    }
}
