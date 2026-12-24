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

        /// <summary>Liga ou desliga o vídeo estéreo de todos os subsistemas de tela.</summary>
        public static void Set(bool on)
        {
#if !UNITY_EDITOR
            _on = on;
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays)
            {
                if (on) d.Start(); else d.Stop();
            }
            // Recentraliza sozinho ao entrar: o gatilho fica livre para pular (toque) e sair (segurar).
            if (on) Api.Recenter();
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
