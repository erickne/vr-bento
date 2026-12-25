using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Espelho barato da água (cartão 95): uma câmera de reflexo desenha a fase de ponta-cabeça numa imagem pequena,
    /// só de tantos em tantos quadros, e o shader Bento/Lake mistura essa imagem no reflexo. Toda a água da grade fica
    /// na mesma altura, então um espelho só serve para todos os lagos. A qualidade segue o nível do gráfico
    /// (Grafico.Effective): no Off e no Leve (que é o teto do óculos) ele desliga e a água fica com o reflexo de céu
    /// e margens, que é só conta de pixel.
    /// </summary>
    public sealed class WaterMirror : MonoBehaviour
    {
        /// <summary>Qualidade do reflexo.</summary>
        public enum Tier
        {
            /// <summary>Sem espelho: céu em degradê e margens escuras (gráfico Off ou Leve, óculos, sem placa de vídeo).</summary>
            Sky,
            /// <summary>Espelho a um quarto da tela, a cada 4 quadros (gráfico Médio, aparelhos fracos).</summary>
            Low,
            /// <summary>Espelho a meia tela, a cada 3 quadros (gráfico Completo).</summary>
            High,
        }

        /// <summary>Camada da água (a "Water" que todo projeto Unity já tem): o espelho não desenha a própria água.</summary>
        public const int WaterLayer = 4;
        /// <summary>Divisor da resolução da tela no espelho, por qualidade.</summary>
        public const int HighDivisor = 2, LowDivisor = 4;
        /// <summary>De quantos em quantos quadros o espelho é redesenhado, por qualidade.</summary>
        public const int HighEvery = 3, LowEvery = 4;
        /// <summary>Até onde o espelho enxerga, em metros: mais longe a neblina já cobre o reflexo, e cada peça a menos é custo a menos.</summary>
        public const float FarM = 45f;
        /// <summary>Memória abaixo disto (MB) conta como aparelho fraco.</summary>
        public const int LowMemoryMB = 3000;
        /// <summary>Câmera mais longe que isto da água (m) não redesenha o espelho.</summary>
        public const float RangeM = 70f;
        /// <summary>Folga do plano de corte do espelho acima da água, em metros (sem fresta na margem).</summary>
        public const float ClipOffsetM = 0.05f;

        private static readonly int MirrorId = Shader.PropertyToID("_BentoMirror");
        private static readonly int MirrorOnId = Shader.PropertyToID("_BentoMirrorOn");

        private GameContext _game;
        private Renderer _renderer;
        private Camera _mirror;
        private RenderTexture _image;
        private int _lastFrame = -999;
        private bool _rendering;

        /// <summary>Quantas vezes o espelho foi desenhado (testes e medição).</summary>
        public int Renders { get; private set; }
        /// <summary>A qualidade usada no último quadro.</summary>
        public Tier Current { get; private set; }

        /// <summary>Liga o espelho à superfície de água (com Renderer) deste objeto.</summary>
        public void Init(GameContext game)
        {
            _game = game;
            _renderer = GetComponent<Renderer>();
            gameObject.layer = WaterLayer;
            Shader.SetGlobalFloat(MirrorOnId, 0f);
        }

        /// <summary>
        /// Qualidade para o nível do gráfico em uso (Grafico.Effective, que já baixa o óculos para Leve): sem espelho
        /// no Off, no Leve e sem placa de vídeo; o menor no Médio e em aparelho fraco.
        /// </summary>
        public static Tier Choose(Grafico.Level level)
        {
            if (level <= Grafico.Level.Leve || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return Tier.Sky;
            return level == Grafico.Level.Medio || SystemInfo.systemMemorySize < LowMemoryMB ? Tier.Low : Tier.High;
        }

        // Chamado uma vez por câmera que vai desenhar a água: é a hora de atualizar o espelho dela.
        private void OnWillRenderObject()
        {
            if (_rendering || _game == null) return;
            var main = _game.Camera?.Camera;
            if (main == null || Camera.current != main) return;
            Current = Choose(Grafico.Effective(_game));
            if (Current == Tier.Sky || !Near(main.transform.position)) { Shader.SetGlobalFloat(MirrorOnId, 0f); return; }
            var every = Current == Tier.High ? HighEvery : LowEvery;
            if (_image != null && Time.frameCount - _lastFrame < every) return;
            _lastFrame = Time.frameCount;
            Draw(main, Current == Tier.High ? HighDivisor : LowDivisor);
        }

        /// <summary>Desenha o espelho agora para a câmera dada (a medição de custo chama direto).</summary>
        public void Draw(Camera main, int divisor)
        {
            var width = Mathf.Max(64, main.pixelWidth / divisor);
            var height = Mathf.Max(64, main.pixelHeight / divisor);
            if (_image == null || _image.width != width || _image.height != height)
            {
                if (_image != null) { _image.Release(); Destroy(_image); }
                _image = new RenderTexture(width, height, 16) { name = "WaterMirror", hideFlags = HideFlags.DontSave };
            }
            if (_mirror == null)
            {
                var go = new GameObject("WaterMirrorCamera") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                _mirror = go.AddComponent<Camera>();
                _mirror.enabled = false;
            }
            _rendering = true;
            var shadows = QualitySettings.shadows;
            var lights = QualitySettings.pixelLightCount;
            try
            {
                _mirror.CopyFrom(main);
                _mirror.targetTexture = _image;
                _mirror.cullingMask = main.cullingMask & ~(1 << WaterLayer);
                _mirror.allowMSAA = false;
                _mirror.allowHDR = false;
                _mirror.useOcclusionCulling = false;
                _mirror.depthTextureMode = DepthTextureMode.None;
                _mirror.farClipPlane = Mathf.Min(main.farClipPlane, FarM);

                var h = transform.TransformPoint(new Vector3(0f, TerrainMesher.WaterSurfaceY, 0f)).y;
                var reflection = Reflection(h);
                _mirror.worldToCameraMatrix = main.worldToCameraMatrix * reflection;
                _mirror.transform.position = reflection.MultiplyPoint(main.transform.position);
                var clip = CameraPlane(_mirror, new Vector3(0f, h, 0f), Vector3.up);
                _mirror.projectionMatrix = main.CalculateObliqueMatrix(clip);

                // Reflexo sem sombra e sem luz por pixel: metade do custo, e ninguém nota na onda.
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.pixelLightCount = 0;
                GL.invertCulling = true;
                _mirror.Render();
                Renders++;
            }
            finally
            {
                GL.invertCulling = false;
                QualitySettings.shadows = shadows;
                QualitySettings.pixelLightCount = lights;
                _rendering = false;
            }
            Shader.SetGlobalTexture(MirrorId, _image);
            Shader.SetGlobalFloat(MirrorOnId, 1f);
        }

        private bool Near(Vector3 eye)
        {
            if (_renderer == null) return false;
            var b = _renderer.bounds;
            return b.SqrDistance(eye) < RangeM * RangeM;
        }

        // Espelho no plano horizontal y = h.
        private static Matrix4x4 Reflection(float h)
        {
            var m = Matrix4x4.identity;
            m.m11 = -1f;
            m.m13 = 2f * h;
            return m;
        }

        // Plano da água no espaço da câmera do espelho, um pouco acima para não abrir fresta na margem.
        private static Vector4 CameraPlane(Camera camera, Vector3 point, Vector3 normal)
        {
            var at = point + normal * ClipOffsetM;
            var m = camera.worldToCameraMatrix;
            var p = m.MultiplyPoint(at);
            var n = m.MultiplyVector(normal).normalized;
            return new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n));
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(MirrorOnId, 0f);
        }

        private void OnDestroy()
        {
            if (_image != null) { _image.Release(); Destroy(_image); }
            if (_mirror != null) Destroy(_mirror.gameObject);
        }
    }
}
