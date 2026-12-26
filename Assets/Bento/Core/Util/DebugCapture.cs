using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Diagnóstico no aparelho, desligado por padrão: só liga se existir Documents/debug-capture.txt (persistentDataPath)
    /// quando o app abre, ou a variável BENTO_DEBUG_CAPTURE=pasta (editor e testes). Ligado, grava em Documents/debug/
    /// fotos da tela (boot-N.png, cena-N.png), info.txt (tela, nível do gráfico, câmeras, relógios) e cenas.txt
    /// (começo e fim de cada cena). Nunca toca no save. Desligado, custa um File.Exists na primeira consulta.
    /// </summary>
    public static class DebugCapture
    {
        /// <summary>Arquivo-marcador em persistentDataPath (no iPhone/iPad: Documents do app).</summary>
        public const string FlagFile = "debug-capture.txt";
        /// <summary>Pasta das saídas, dentro de persistentDataPath.</summary>
        public const string Folder = "debug";
        /// <summary>Variável de ambiente que liga o diagnóstico e escolhe a pasta (editor e testes).</summary>
        public const string EnvName = "BENTO_DEBUG_CAPTURE";
        /// <summary>Arquivo de informações gerais.</summary>
        public const string InfoFile = "info.txt";
        /// <summary>Arquivo das cenas (abertura, final, cenas de história, entrada de chefão).</summary>
        public const string ScenesFile = "cenas.txt";

        // Configuração do aparelho lida uma vez (como Grafico), não estado de partida.
        private static bool _checked, _on;
        private static string _dir = "";
        private static int _boot, _scene, _burst;
        private static DebugCaptureRunner _runner;

        /// <summary>Verdadeiro com o marcador presente (lido uma vez por abertura do app).</summary>
        public static bool On
        {
            get
            {
                if (!_checked) Init();
                return _on;
            }
        }

        /// <summary>Pasta onde as saídas vão (vazia desligado).</summary>
        public static string Dir => On ? _dir : "";

        /// <summary>Esquece a leitura (testes que ligam e desligam pela variável).</summary>
        public static void Reset()
        {
            _checked = false;
            _on = false;
            _boot = _scene = _burst = 0;
        }

        private static void Init()
        {
            _checked = true;
            try
            {
                var env = System.Environment.GetEnvironmentVariable(EnvName);
                if (!string.IsNullOrEmpty(env)) _dir = env;
                else if (File.Exists(Path.Combine(Application.persistentDataPath, FlagFile))) _dir = Path.Combine(Application.persistentDataPath, Folder);
                else return;
                Directory.CreateDirectory(_dir);
                _on = true;
                var head = "BentoDebug " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " app=" + Application.version
                           + " unity=" + Application.unityVersion + "\n";
                File.WriteAllText(Path.Combine(_dir, InfoFile), head);
                File.WriteAllText(Path.Combine(_dir, ScenesFile), head);
                Application.logMessageReceived += OnLog;
                Info(DeviceLine());
            }
            catch (System.Exception e)
            {
                _on = false;
                Debug.LogWarning("BentoDebug: não deu para ligar o diagnóstico: " + e.Message);
            }
        }

        /// <summary>Tela, aparelho, qualidade e gráfico, numa linha só.</summary>
        public static string DeviceLine()
        {
            return "aparelho modelo=" + SystemInfo.deviceModel + " gpu=" + SystemInfo.graphicsDeviceName + " api=" + SystemInfo.graphicsDeviceType
                   + " memoria=" + SystemInfo.systemMemorySize + "MB tela=" + Screen.width + "x" + Screen.height
                   + " resolucao=" + Screen.currentResolution.width + "x" + Screen.currentResolution.height + " dpi=" + Screen.dpi.ToString("0")
                   + " orientacao=" + Screen.orientation + " qualidade=" + QualitySettings.GetQualityLevel() + "(" + QualitySettings.names[QualitySettings.GetQualityLevel()] + ")"
                   + " aaTela=" + QualitySettings.antiAliasing + " vsync=" + QualitySettings.vSyncCount + " alvoFps=" + Application.targetFrameRate
                   + " grafico=" + Grafico.Tier + " escolhido=" + Grafico.Chosen + " guardado=" + Grafico.Saved + " travado=" + Grafico.Locked
                   + " msaaRT4=" + SystemInfo.GetRenderTextureSupportedMSAASampleCount(new RenderTextureDescriptor(256, 256, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4 })
                   + " logoUnity=" + (SplashScreen.isFinished ? "acabou" : "na frente")
                   + " " + GogglesDisplay.XrLine() + " " + CameraRects();
        }

        /// <summary>Carimbo de tempo: segundos reais desde a abertura e quadro.</summary>
        public static string Stamp => "[t=" + Time.realtimeSinceStartup.ToString("0.000") + " q=" + Time.frameCount + "]";

        /// <summary>Uma linha em info.txt (só ligado).</summary>
        public static void Info(string line) => Append(InfoFile, line);

        /// <summary>Uma linha em cenas.txt (só ligado).</summary>
        public static void Scene(string line) => Append(ScenesFile, line);

        private static void Append(string file, string line)
        {
            if (!On) return;
            Raw(file, Stamp + " " + line);
        }

        // Escreve sem tocar em nada do Unity (vale fora da linha principal, como a foto em PNG). Um de cada vez.
        private static readonly object FileLock = new object();

        /// <summary>Uma linha pronta (com carimbo já feito) no arquivo; pode ser chamado de outra linha de execução.</summary>
        public static void Raw(string file, string text)
        {
            if (!_on) return;
            lock (FileLock)
            {
                try { File.AppendAllText(Path.Combine(_dir, file), text + "\n"); }
                catch (System.Exception) { /* diagnóstico nunca derruba o jogo */ }
            }
        }

        // Erros e exceções também vão para o info.txt: uma exceção engolida no aparelho aparece aqui.
        private static void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            Append(InfoFile, "ERRO " + type + ": " + text + " | " + (stack ?? "").Replace("\n", " / "));
        }

        /// <summary>Foto da tela inteira no fim deste quadro (resolução nativa): boot-N.png. Devolve o nome (vazio desligado).</summary>
        public static string BootShot(string label, float afterSeconds = 0f) => Shot("boot", ++_boot, label, afterSeconds, InfoFile);

        /// <summary>Foto da tela para as cenas: cena-N.png, anotada em cenas.txt. Devolve o nome (vazio desligado).</summary>
        public static string SceneShot(string label, float afterSeconds = 0f) => Shot("cena", ++_scene, label, afterSeconds, ScenesFile);

        /// <summary>Rajada: count fotos em quadros seguidos (rajada-N-K.png), para ver o que treme de um quadro para o outro. Devolve o prefixo (vazio desligado).</summary>
        public static string Burst(string label, int count)
        {
            if (!On || count < 1) return "";
            var n = ++_burst;
            Append(ScenesFile, "rajada " + n + " de " + count + " quadros seguidos: " + label);
            Runner().Burst(_dir, "rajada-" + n, count, ScenesFile);
            return "rajada-" + n;
        }

        private static string Shot(string prefix, int n, string label, float afterSeconds, string log)
        {
            if (!On) return "";
            var name = prefix + "-" + n + ".png";
            Append(log, "foto " + name + (afterSeconds > 0f ? " (daqui a " + afterSeconds.ToString("0.0") + " s)" : "") + ": " + label);
            Runner().Capture(Path.Combine(_dir, name), afterSeconds, log, name);
            return name;
        }

        private static DebugCaptureRunner Runner()
        {
            if (_runner != null) return _runner;
            var go = new GameObject("BentoDebugCapture") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<DebugCaptureRunner>();
            return _runner;
        }

        /// <summary>Descrição de uma câmera para o info.txt: alvo (tela ou textura), tamanho, serrilhado, ordem.</summary>
        public static string CameraLine(string name, Camera cam)
        {
            if (cam == null) return name + " camera=nenhuma";
            var rt = cam.targetTexture;
            return name + " alvo=" + (rt == null ? "tela" : "textura " + rt.name + " " + rt.width + "x" + rt.height + " aa=" + rt.antiAliasing)
                   + " pixels=" + cam.pixelWidth + "x" + cam.pixelHeight + " aspecto=" + cam.aspect.ToString("0.000") + " msaa=" + cam.allowMSAA
                   + " hdr=" + cam.allowHDR + " ordem=" + cam.depth + " ligada=" + cam.isActiveAndEnabled;
        }

        /// <summary>Retângulo (rect) e pixels de cada câmera ligada: metade da largura na tela indica imagem dividida.</summary>
        public static string CameraRects()
        {
            var sb = new System.Text.StringBuilder("cameras=");
            var all = Camera.allCameras;
            for (var i = 0; i < all.Length; i++)
            {
                var c = all[i];
                if (i > 0) sb.Append(',');
                sb.Append(c.name).Append("[rect=").Append(c.rect.x.ToString("0.##")).Append(' ').Append(c.rect.y.ToString("0.##")).Append(' ')
                  .Append(c.rect.width.ToString("0.##")).Append('x').Append(c.rect.height.ToString("0.##"))
                  .Append(" px=").Append(c.pixelWidth).Append('x').Append(c.pixelHeight)
                  .Append(" olho=").Append(c.stereoTargetEye).Append(']');
            }
            return sb.ToString();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!On) return;
            Info("abertura do app: logo do Unity " + (SplashScreen.isFinished ? "já acabou" : "na frente") + " " + GogglesDisplay.XrLine() + " " + CameraRects());
            Runner().WatchBoot();
        }
    }
}
