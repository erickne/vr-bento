using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Caminho único das fotos de robô, bicho e item (guarda-roupa, álbum, lojinha; o palco do título desenha na tela): textura do tamanho do que aparece
    /// na tela, serrilhado 4x, profundidade de 24 bits e contorno com a espessura do jogo. Antes cada tela criava a sua
    /// textura pequena, sem serrilhado e com 16 bits de profundidade, e o contorno (que mede pixels da textura) ficava
    /// fino demais ou se desmanchava em rabiscos.
    /// </summary>
    public static class PreviewShot
    {
        /// <summary>Bits de profundidade de toda foto (16 bits fazia o contorno brigar com o corpo).</summary>
        public const int DepthBits = 24;
        /// <summary>Amostras do serrilhado no visual completo/médio/leve; o nível Off usa menos.</summary>
        public const int Samples = 4;
        /// <summary>Amostras no nível Off: barato, mas sem escada.</summary>
        public const int SamplesOff = 2;
        /// <summary>Contorno do jogo em pixels por mil pixels de altura da imagem (o mesmo número do shader).</summary>
        public const float GameOutlinePerMille = 2.4f;
        /// <summary>Contorno mínimo de uma foto pequena, em pixels da textura: abaixo disso ele vira pontilhado.</summary>
        public const float MinOutlinePx = 1.7f;

        /// <summary>Lado máximo de uma foto supersampleada (px): acima disso fica no tamanho pedido.</summary>
        public const int MaxSuperSide = 2048;
        // Marca no nome da textura feita no dobro do tamanho (sem serrilhado no aparelho): o contorno dobra junto.
        private const string SuperSuffix = "@2x";

        private static readonly int OutlinePxId = Shader.PropertyToID("_VrOutlinePx");
        // Diagnóstico: cada nome de foto é anotado uma vez no info.txt (só com o DebugCapture ligado).
        private static readonly System.Collections.Generic.HashSet<string> Logged = new System.Collections.Generic.HashSet<string>();

        /// <summary>Amostras de serrilhado em uso: 4x (2x no nível Off), cortadas no que o aparelho aguenta.</summary>
        public static int Msaa(int width, int height, int samples = 0)
        {
            var want = samples > 0 ? samples : Grafico.Tier == Grafico.Level.Off ? SamplesOff : Samples;
            var desc = new RenderTextureDescriptor(Mathf.Max(width, 1), Mathf.Max(height, 1), RenderTextureFormat.ARGB32, DepthBits);
            var max = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc));
            return Mathf.Min(want, max);
        }

        /// <summary>
        /// Tamanho em texels para uma imagem que aparece com uiPx pixels de interface numa tela de altura de referência
        /// referenceHeight: o tamanho real dela no aparelho, entre min e max (a memória do iPad manda no max).
        /// </summary>
        public static int Texels(float uiPx, float referenceHeight, int min, int max)
        {
            if (Grafico.Tier == Grafico.Level.Off) max = Mathf.Max(min, max * 2 / 3);   // Off: barato, mas sem pixelão
            var scale = Screen.height > 0 && referenceHeight > 0f ? Screen.height / referenceHeight : 1f;
            return Mathf.Clamp(Mathf.CeilToInt(uiPx * scale), min, max);
        }

        /// <summary>
        /// Uma textura de foto: cor sRGB, 24 bits de profundidade, serrilhado, filtro suave. O serrilhado de textura (MSAA)
        /// o Unity resolve sozinho no Metal ao mostrar; se o aparelho não tiver nenhum, a foto sai no dobro do tamanho e o
        /// RawImage a reduz com filtro suave (supersample 2x), e o contorno dobra junto (Render).
        /// </summary>
        public static RenderTexture Create(string name, int width, int height, int samples = 0)
        {
            width = Mathf.Max(width, 16); height = Mathf.Max(height, 16);
            var msaa = Msaa(width, height, samples);
            var super = msaa < 2 && width * 2 <= MaxSuperSide && height * 2 <= MaxSuperSide;
            if (super) { width *= 2; height *= 2; }
            var rt = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = super ? name + SuperSuffix : name,
                antiAliasing = msaa,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
            };
            rt.Create();
            if (DebugCapture.On && Logged.Add(name.Split('_')[0]))
                DebugCapture.Info("foto " + rt.name + " " + rt.width + "x" + rt.height + " aa=" + rt.antiAliasing + " supersample=" + super
                                  + " grafico=" + Grafico.Tier + " tela=" + Screen.width + "x" + Screen.height);
            return rt;
        }

        /// <summary>Solta a textura de volta para a placa de vídeo (aceita nulo).</summary>
        public static void Release(RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            Object.Destroy(rt);
        }

        /// <summary>Contorno de uma foto de altura heightPx: o do jogo, sem passar de fino demais (MinOutlinePx).</summary>
        public static float OutlinePx(float heightPx) => Mathf.Max(MinOutlinePx, GameOutlinePerMille * heightPx / 1000f);

        /// <summary>Câmera de foto: ortogonal, sem serrilhado próprio (vale o da textura), tolerância curta de profundidade.</summary>
        public static void Setup(Camera cam, float orthoSize, float nearM, float farM)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = nearM;
            cam.farClipPlane = farM;
            cam.allowMSAA = true;
            cam.allowHDR = false;
        }

        /// <summary>Fotografa agora (a câmera fica desligada) com o contorno em outlinePx pixels da textura.</summary>
        public static void Render(Camera cam, RenderTexture rt, float outlinePx)
        {
            cam.targetTexture = rt;
            if (rt != null && rt.name.EndsWith(SuperSuffix)) outlinePx *= 2f;
            Shader.SetGlobalFloat(OutlinePxId, outlinePx);
            cam.Render();
            Shader.SetGlobalFloat(OutlinePxId, 0f);   // zero = o shader volta a medir o contorno pela altura da tela
            cam.targetTexture = null;
        }
    }
}
