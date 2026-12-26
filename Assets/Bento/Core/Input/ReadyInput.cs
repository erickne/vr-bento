using UnityEngine;
using UnityEngine.InputSystem;

namespace Bento.Core
{
    /// <summary>
    /// "Estou pronto" (cartão 113): qualquer botão de rosto ou gatilho do joystick, o gatilho do óculos, uma batida no
    /// teclado ou um toque na tela. Vale só no quadro em que desceu. Pausa e o canto do botão de pausa nunca contam.
    /// </summary>
    public static class ReadyInput
    {
        private const float PauseCornerOfHeight = 0.16f;   // lado do canto do botão de pausa (alto, direita), fração da altura da tela

        /// <summary>Algo foi apertado neste quadro (fora a pausa). input pode ser null (só os aparelhos crus).</summary>
        public static bool Pressed(IInput input)
        {
            var frame = input != null ? input.Frame : default;
            if (frame.PausePressed) return false;
            if (frame.JumpPressed || frame.UsePressed || frame.InteractPressed || frame.ActionPressed || frame.SwitchToolPressed) return true;
            var pad = Gamepad.current;
            if (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                || pad.rightTrigger.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame
                || pad.rightShoulder.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame)) return true;
            var screen = Touchscreen.current;
            if (screen != null && screen.primaryTouch.press.wasPressedThisFrame && !InPauseCorner(screen.primaryTouch.position.ReadValue())) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !InPauseCorner(mouse.position.ReadValue())) return true;
            var key = Keyboard.current;
            return key != null && (key.spaceKey.wasPressedThisFrame || key.enterKey.wasPressedThisFrame);
        }

        /// <summary>O ponto (pixels, de baixo para cima) está no canto do botão de pausa?</summary>
        public static bool InPauseCorner(Vector2 at)
        {
            var side = Screen.height * PauseCornerOfHeight;
            return at.x > Screen.width - side && at.y > Screen.height - side;
        }
    }
}
