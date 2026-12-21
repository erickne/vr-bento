using Google.XR.Cardboard;
using UnityEngine;

namespace VrBento
{
    /// <summary>Ritual do Cardboard no aparelho: perfil do óculos, recentralizar, botões.</summary>
    public sealed class CardboardSession : MonoBehaviour
    {
#if !UNITY_EDITOR
        private void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.brightness = 1f;
            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
        }

        private void Update()
        {
            if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
            if (Api.IsCloseButtonPressed) Application.Quit();
            if (Api.IsTriggerHeldPressed) Api.Recenter();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
            Api.UpdateScreenParams();
        }
#endif
    }
}
