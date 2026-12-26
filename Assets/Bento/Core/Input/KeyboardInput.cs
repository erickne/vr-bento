using UnityEngine;
using UnityEngine.InputSystem;

namespace Bento.Core
{
    /// <summary>Teclado e mouse (para testar no Mac): WASD/setas, Espaço, F (ação), E, Q, Esc, Shift.</summary>
    public sealed class KeyboardInput : IInputSource
    {
        private const float LookDegPerPixel = 0.15f; // sensibilidade do mouse com botão direito apertado

        public InputDeviceKind Device => InputDeviceKind.Keyboard;

        public InputFrame Read()
        {
            var frame = new InputFrame();
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                        - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                        - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                frame.Move = Vector2.ClampMagnitude(new Vector2(x, y), 1f);

                frame.JumpPressed = kb.spaceKey.wasPressedThisFrame;
                frame.JumpHeld = kb.spaceKey.isPressed;
                // F é o botão de ação (o Usar fica com o mouse), como o X do joystick.
                frame.ActionPressed = kb.fKey.wasPressedThisFrame;
                frame.ActionHeld = kb.fKey.isPressed;
                frame.InteractPressed = kb.eKey.wasPressedThisFrame;
                frame.SwitchToolPressed = kb.qKey.wasPressedThisFrame;
                frame.ItemPrevPressed = kb.leftBracketKey.wasPressedThisFrame;
                frame.ItemNextPressed = kb.rightBracketKey.wasPressedThisFrame;
                frame.PausePressed = kb.escapeKey.wasPressedThisFrame;
                frame.Run = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame; // interruptor
                // Teclas 1 a 4: as dancinhas (no joystick é o direcional).
                frame.Dance = kb.digit1Key.wasPressedThisFrame ? 1 : kb.digit2Key.wasPressedThisFrame ? 2
                            : kb.digit3Key.wasPressedThisFrame ? 3 : kb.digit4Key.wasPressedThisFrame ? 4 : 0;
            }

            if (mouse != null)
            {
                frame.UsePressed |= mouse.leftButton.wasPressedThisFrame;
                frame.UseHeld |= mouse.leftButton.isPressed;
                if (mouse.rightButton.isPressed && Time.unscaledDeltaTime > 0f)
                {
                    // Pixels por quadro viram graus por segundo, que é o que o InputFrame carrega.
                    var delta = mouse.delta.ReadValue() * LookDegPerPixel / Time.unscaledDeltaTime;
                    frame.Look = delta;
                }
            }
            return frame;
        }
    }
}
