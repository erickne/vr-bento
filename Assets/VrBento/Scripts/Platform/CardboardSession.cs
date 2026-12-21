using System.Collections;
using System.Collections.Generic;
using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.XR;

namespace VrBento
{
    /// <summary>
    /// Celular: tela dividida para o óculos. Tablet (não cabe no óculos): tela cheia,
    /// a câmera é controlada pelo joystick.
    /// </summary>
    public sealed class CardboardSession : MonoBehaviour
    {
        private const float TabletInches = 6.9f;

        /// <summary>Tela grande demais para o óculos.</summary>
        public static bool IsTablet =>
            !Application.isEditor && Screen.dpi > 0f &&
            new Vector2(Screen.width, Screen.height).magnitude / Screen.dpi >= TabletInches;

#if !UNITY_EDITOR
        // Perfil padrão: o óculos usado não tem QR code.
        private const string DefaultViewer = "https://g.co/cardboard";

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
            Debug.Log($"VrBento: tela {Screen.width}x{Screen.height} tablet={IsTablet}, " +
                      $"estéreo={displays.Exists(d => d.running)}, olho={UnityEngine.XR.XRSettings.eyeTextureWidth}");
            // No tablet a imagem é inteira e a câmera vem do analógico direito (ver PlayerRig).
            if (IsTablet) displays.ForEach(d => d.Stop());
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
