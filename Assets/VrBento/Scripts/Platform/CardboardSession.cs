using System.Collections;
using System.Collections.Generic;
using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.XR;

namespace VrBento
{
    /// <summary>
    /// Celular: tela dividida para o óculos. Tablet (não cabe no óculos): tela cheia,
    /// mantendo o rastreamento da cabeça.
    /// </summary>
    public sealed class CardboardSession : MonoBehaviour
    {
#if !UNITY_EDITOR
        // Perfil padrão: o óculos usado não tem QR code.
        private const string DefaultViewer = "https://g.co/cardboard";
        private const float TabletInches = 6.9f;

        private IEnumerator Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.brightness = 1f;
            if (!Api.HasDeviceParams())
            {
                Api.SaveDeviceParams(DefaultViewer);
                Api.ReloadDeviceParams();
            }

            // O subsistema de vídeo só existe depois que o XR termina de iniciar.
            yield return new WaitForSeconds(1f);
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            var inches = Screen.dpi > 0f ? new Vector2(Screen.width, Screen.height).magnitude / Screen.dpi : 0f;
            var tablet = inches >= TabletInches;
            Debug.Log($"VrBento: tela {Screen.width}x{Screen.height} ({inches:F1}\"), tablet={tablet}, " +
                      $"estéreo={displays.Exists(d => d.running)}, olho={UnityEngine.XR.XRSettings.eyeTextureWidth}");
            if (tablet) displays.ForEach(d => d.Stop());
        }

        private void Update()
        {
            if (Api.IsCloseButtonPressed) Application.Quit();
            if (Api.IsTriggerHeldPressed) Api.Recenter();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
            Api.UpdateScreenParams();
        }
#endif
    }
}
