using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if !UNITY_EDITOR
using Google.XR.Cardboard;
#endif

namespace Bento.Core
{
    /// <summary>Liga e desliga a imagem dividida do Cardboard. No editor não faz nada.</summary>
    public static class GogglesDisplay
    {
        // Telas a partir deste tamanho não cabem no óculos.
        private const float MaxGogglesInches = 6.9f;
        // Perfil padrão: o óculos usado não tem QR code.
        private const string DefaultViewer = "https://g.co/cardboard";

#if !UNITY_EDITOR
        // Só o aparelho precisa saber se o óculos está ligado (para o Tick).
        private static bool _on;
#endif

        /// <summary>Verdadeiro se este aparelho pode mostrar a imagem dividida (nunca no editor).</summary>
        public static bool Supported
        {
            get
            {
#if UNITY_EDITOR
                return false;
#else
                if (Screen.dpi <= 0f) return true;
                var inches = new Vector2(Screen.width, Screen.height).magnitude / Screen.dpi;
                return inches < MaxGogglesInches;
#endif
            }
        }

        /// <summary>Verdadeiro se, no aparelho, o vídeo estéreo está de fato rodando.</summary>
        public static bool Running
        {
            get
            {
#if UNITY_EDITOR
                return false;
#else
                var displays = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                foreach (var d in displays) if (d.running) return true;
                return false;
#endif
            }
        }

        /// <summary>Liga ou desliga o vídeo estéreo de todos os subsistemas de tela.</summary>

        public static void Set(bool on)
        {
#if !UNITY_EDITOR
            _on = on;
            // No óculos as lentes ampliam a imagem: sem suavização as bordas ficam serrilhadas e "fervem" a cada
            // movimento de cabeça. Na tela vale o que a qualidade do aparelho pede.
            ScreenAa.Goggles(on);
            var settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            var manager = settings != null ? settings.Manager : null;
            if (manager == null)
            {
                Note("Bento: sem configuração de XR neste aparelho; o modo óculos fica sem imagem dividida.");
                _on = false;
                return;
            }
            // Mesmo caminho do exemplo oficial do Cardboard: o carregador inteiro sobe ao entrar no óculos e
            // desce ao sair. Parar só o subsistema de tela e religar depois não devolvia a imagem dividida.
            if (on)
            {
                if (manager.activeLoader == null) manager.InitializeLoaderSync();
                if (manager.activeLoader == null)
                {
                    Note("Bento: o Cardboard não iniciou; o modo óculos fica sem imagem dividida.");
                    _on = false;
                    return;
                }
                manager.StartSubsystems();
                // Recentraliza sozinho ao entrar: o gatilho fica livre para pular (toque) e sair (segurar).
                Api.Recenter();
            }
            else if (manager.activeLoader != null)
            {
                manager.StopSubsystems();
                manager.DeinitializeLoader();
            }
            Report(on ? "ligar" : "desligar");
#endif
        }

        /// <summary>
        /// Garante o XR desligado e a tela inteira. Chamado na abertura do app, antes do primeiro quadro:
        /// o óculos nunca começa sozinho (só quando a criança aperta o botão), e a escolha não é lembrada.
        /// </summary>
        public static void ForceOff()
        {
#if !UNITY_EDITOR
            _on = false;
            var settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            var manager = settings != null ? settings.Manager : null;
            if (manager == null || manager.activeLoader == null) return;
            Note("Bento: XR estava ligado na abertura; desligando antes do primeiro quadro.");
            manager.StopSubsystems();
            manager.DeinitializeLoader();
#endif
        }

        /// <summary>Estado do XR numa linha, para o diagnóstico: carregador ativo ou não, subsistemas de tela rodando.</summary>
        public static string XrLine()
        {
#if UNITY_EDITOR
            return "xr=editor";
#else
            var settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            var manager = settings != null ? settings.Manager : null;
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            return "xr=" + (manager != null && manager.activeLoader != null ? "ativo:" + manager.activeLoader.name : "desligado")
                   + " xrIniciaNaAbertura=" + (settings != null && settings.InitManagerOnStart)
                   + " xrTelas=" + displays.Count + " xrRodando=" + displays.Exists(d => d.running)
                   + " xrHabilitado=" + UnityEngine.XR.XRSettings.enabled;
#endif
        }

        /// <summary>Escreve no log do aparelho o estado do XR (para diagnosticar o óculos sem o Xcode na mão).</summary>
        public static void Report(string when)
        {
#if !UNITY_EDITOR
            var settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            var manager = settings != null ? settings.Manager : null;
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            var inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            var hmd = UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRHMD>();
            Note($"BentoXR {when}: settings={(settings != null)} loader={(manager != null && manager.activeLoader != null ? manager.activeLoader.name : "nenhum")} " +
                      $"telas={displays.Count} rodando={displays.Exists(d => d.running)} entradas={inputs.Count} entradaRodando={inputs.Exists(i => i.running)} " +
                      $"xrEnabled={UnityEngine.XR.XRSettings.enabled} olho={UnityEngine.XR.XRSettings.eyeTextureWidth}x{UnityEngine.XR.XRSettings.eyeTextureHeight} hmd={(hmd != null ? hmd.name : "nenhum")} " +
                      $"tela={Screen.width}x{Screen.height} dpi={Screen.dpi}");
#endif
        }

        /// <summary>Faz a frente do visor ser a frente do jogo de novo (ao entrar numa fase). Sem óculos não faz nada.</summary>
        public static void Recenter()
        {
#if !UNITY_EDITOR
            if (_on) Api.Recenter();
#endif
        }

        /// <summary>Verdadeiro se o arquivo-marcador de diagnóstico está no aparelho (posto pelo cabo).</summary>
        public static bool AutoTest => System.IO.File.Exists(System.IO.Path.Combine(Application.persistentDataPath, "auto-goggles"));

        /// <summary>Apaga o arquivo-marcador: o diagnóstico automático roda uma vez só.</summary>
        public static void EndAutoTest()
        {
            try { System.IO.File.Delete(System.IO.Path.Combine(Application.persistentDataPath, "auto-goggles")); }
            catch (System.Exception) { }
        }

        /// <summary>Escreve no log e num arquivo do aparelho, que dá para buscar pelo cabo depois.</summary>
        public static void Note(string line)
        {
            Debug.Log(line);
#if !UNITY_EDITOR
            try
            {
                System.IO.File.AppendAllText(System.IO.Path.Combine(Application.persistentDataPath, "xr-log.txt"),
                    System.DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + "\n");
            }
            catch (System.Exception) { /* diagnóstico nunca derruba o jogo */ }
#endif
        }

        /// <summary>Grava o perfil padrão do visor, uma vez, se o aparelho ainda não tem um.</summary>
        public static void Prepare()
        {
#if !UNITY_EDITOR
            if (Api.HasDeviceParams()) return;
            Api.SaveDeviceParams(DefaultViewer);
            Api.ReloadDeviceParams();
#endif
        }

        /// <summary>Chamar todo quadro: mantém os parâmetros da tela atualizados.</summary>
        public static void Tick()
        {
#if !UNITY_EDITOR
            if (!_on) return;
            Api.UpdateScreenParams();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
#endif
        }
    }
}
