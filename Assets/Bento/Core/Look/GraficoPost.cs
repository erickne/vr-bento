using UnityEngine;

namespace Bento.Core
{
    /// <summary>Passada de tela do gráfico novo na câmera do jogo: brilho, contraste, cor e cantos (shader Bento/GraficoPost).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GraficoPost : MonoBehaviour
    {
        /// <summary>Ajuste da passada de tela para um tema.</summary>
        public struct Look
        {
            /// <summary>Claro a partir do qual a imagem brilha (0 a 1) e a largura da passagem.</summary>
            public float Threshold, Knee;
            /// <summary>Força do brilho somado e ganho do que é emissivo (fogo, cristal, lava).</summary>
            public float Bloom, EmissiveGain;
            /// <summary>Exposição, contraste (0 = nenhum), saturação (1 = igual) e escurecimento dos cantos.</summary>
            public float Exposure, Contrast, Saturation, Vignette;
            /// <summary>Tom que multiplica o escuro e o claro da imagem (branco = nada).</summary>
            public Color ShadowTint, LightTint;
        }

        private const int BloomSteps = 4;         // reduções depois da meia tela
        private const int MinBloomSidePx = 16;    // abaixo disto não reduz mais

        private static readonly int BloomId = Shader.PropertyToID("_FxBloom");
        private static readonly int GradeId = Shader.PropertyToID("_FxGrade");
        private static readonly int ShadowTintId = Shader.PropertyToID("_FxShadowTint");
        private static readonly int LightTintId = Shader.PropertyToID("_FxLightTint");
        private static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");
        private static readonly int HighTexId = Shader.PropertyToID("_HighTex");

        private Material _material;
        private readonly RenderTexture[] _chain = new RenderTexture[BloomSteps + 1];

        /// <summary>Com brilho (nível completo) ou só cor e contraste (nível médio).</summary>
        public bool Bloom { get; set; } = true;

        /// <summary>Ajuste em uso.</summary>
        public Look Current { get; private set; }

        /// <summary>Troca o ajuste (tema da fase).</summary>
        public void Set(Look look)
        {
            Current = look;
            if (_material == null)
            {
                var shader = Resources.Load<Shader>("Shaders/GraficoPost");
                if (shader == null || !shader.isSupported) return;
                _material = new Material(shader) { name = "GraficoPost", hideFlags = HideFlags.HideAndDontSave };
            }
            _material.SetVector(BloomId, new Vector4(look.Threshold, look.Knee, look.Bloom, look.EmissiveGain));
            _material.SetVector(GradeId, new Vector4(look.Exposure, look.Contrast, look.Saturation, look.Vignette));
            // Metade do tom: o shader multiplica por 2 (cor de material não passa de 1 em todo aparelho).
            _material.SetColor(ShadowTintId, look.ShadowTint * 0.5f);
            _material.SetColor(LightTintId, look.LightTint * 0.5f);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (_material == null) { Graphics.Blit(source, destination); return; }
            if (!Bloom || Current.Bloom <= 0f) { Graphics.Blit(source, destination, _material, 4); return; }

            int w = Mathf.Max(MinBloomSidePx, source.width / 2), h = Mathf.Max(MinBloomSidePx, source.height / 2);
            var steps = 0;
            _chain[0] = Temp(w, h);
            Graphics.Blit(source, _chain[0], _material, 0);
            for (var i = 1; i <= BloomSteps; i++)
            {
                w /= 2; h /= 2;
                if (w < MinBloomSidePx || h < MinBloomSidePx) break;
                _chain[i] = Temp(w, h);
                Graphics.Blit(_chain[i - 1], _chain[i], _material, 1);
                steps = i;
            }
            // Sobe somando: cada degrau junta o brilho largo de baixo com o fino do seu tamanho.
            var low = _chain[steps];
            for (var i = steps - 1; i >= 0; i--)
            {
                var up = Temp(_chain[i].width, _chain[i].height);
                _material.SetTexture(HighTexId, _chain[i]);
                Graphics.Blit(low, up, _material, 2);
                if (low != _chain[steps]) RenderTexture.ReleaseTemporary(low);
                low = up;
            }
            _material.SetTexture(BloomTexId, low);
            Graphics.Blit(source, destination, _material, 3);
            if (low != _chain[steps]) RenderTexture.ReleaseTemporary(low);
            for (var i = 0; i <= steps; i++) { RenderTexture.ReleaseTemporary(_chain[i]); _chain[i] = null; }
        }

        private static RenderTexture Temp(int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            return rt;
        }

        private void OnDestroy()
        {
            if (_material == null) return;
            if (Application.isPlaying) Destroy(_material); else DestroyImmediate(_material);
        }
    }
}
