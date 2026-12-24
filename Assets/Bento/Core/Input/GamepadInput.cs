using UnityEngine;
using UnityEngine.InputSystem;

namespace Bento.Core
{
    /// <summary>Lê joystick Bluetooth (gamepad) ou controle HID genérico e devolve o InputFrame.</summary>
    public sealed class GamepadInput : IInputSource
    {
        private const float DeadZone = 0.2f;          // tamanho mínimo do analógico para contar
        private const float LookYawDegPerSec = 120f;  // analógico direito x
        private const float LookPitchDegPerSec = 80f; // analógico direito y

        public InputDeviceKind Device => InputDeviceKind.Gamepad;

        public InputFrame Read()
        {
            var frame = new InputFrame();
            var pad = Gamepad.current;
            if (pad != null)
            {
                // Analógico esquerdo ou direcional: vale o de maior tamanho.
                var stick = pad.leftStick.ReadValue();
                var dpad = pad.dpad.ReadValue();
                frame.Move = ApplyDeadZone(dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick);

                var look = pad.rightStick.ReadValue();
                if (look.magnitude >= DeadZone)
                    frame.Look = new Vector2(look.x * LookYawDegPerSec, look.y * LookPitchDegPerSec);

                frame.JumpPressed = pad.buttonSouth.wasPressedThisFrame;
                frame.JumpHeld = pad.buttonSouth.isPressed;
                // Oeste (X/quadrado) é a ação; o Usar fica no gatilho direito.
                // O botão de ombro vale igual ao gatilho: em alguns controles o gatilho é duro ou não existe.
                frame.UsePressed = pad.rightTrigger.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;
                frame.UseHeld = pad.rightTrigger.isPressed || pad.rightShoulder.isPressed;
                frame.ActionPressed = pad.buttonWest.wasPressedThisFrame;
                frame.ActionHeld = pad.buttonWest.isPressed;
                frame.InteractPressed = pad.buttonEast.wasPressedThisFrame;
                frame.SwitchToolPressed = pad.buttonNorth.wasPressedThisFrame;
                frame.PausePressed = pad.startButton.wasPressedThisFrame;
                // Correr é interruptor: um toque no gatilho ou no ombro esquerdo, ou um clique no analógico, liga e desliga.
                frame.Run = pad.leftTrigger.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame || pad.leftStickButton.wasPressedThisFrame;
            }

            var joy = Joystick.current;
            if (joy != null)
            {
                var move = ApplyDeadZone(joy.stick.ReadValue());
                if (move.sqrMagnitude > frame.Move.sqrMagnitude) frame.Move = move;
                frame.JumpPressed |= joy.trigger.wasPressedThisFrame;
                frame.JumpHeld |= joy.trigger.isPressed;
            }

            return frame;
        }

        /// <summary>Zera dentro da zona morta e limita o tamanho a 1.</summary>
        private static Vector2 ApplyDeadZone(Vector2 v) =>
            v.magnitude < DeadZone ? Vector2.zero : Vector2.ClampMagnitude(v, 1f);
    }
}
