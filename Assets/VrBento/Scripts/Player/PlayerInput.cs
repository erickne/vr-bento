using UnityEngine;
using UnityEngine.InputSystem;

namespace VrBento
{
    /// <summary>
    /// Lê joystick Bluetooth (gamepad ou HID genérico) e, para testar no PC, teclado.
    /// </summary>
    public static class PlayerInput
    {
        public static Vector2 Move
        {
            get
            {
                var move = Vector2.zero;
                if (Gamepad.current != null)
                    move = Larger(Gamepad.current.leftStick.ReadValue(), Gamepad.current.dpad.ReadValue());
                if (Joystick.current != null)
                    move = Larger(move, Joystick.current.stick.ReadValue());

                var keys = Keyboard.current;
                if (keys != null)
                {
                    var typed = new Vector2(
                        Axis(keys.dKey.isPressed, keys.aKey.isPressed),
                        Axis(keys.wKey.isPressed, keys.sKey.isPressed));
                    move = Larger(move, typed);
                }
                return move;
            }
        }

        /// <summary>Analógico direito, para a câmera no tablet.</summary>
        public static Vector2 Look => Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;

        /// <summary>Direcional direito (ou Q/E) para o giro em passos.</summary>
        public static float Turn
        {
            get
            {
                var turn = 0f;
                var pad = Gamepad.current;
                if (pad != null)
                {
                    turn = pad.rightStick.ReadValue().x;
                    if (pad.rightShoulder.isPressed) turn = 1f;
                    if (pad.leftShoulder.isPressed) turn = -1f;
                }
                var keys = Keyboard.current;
                if (keys != null)
                {
                    var typed = Axis(keys.eKey.isPressed, keys.qKey.isPressed);
                    if (typed != 0f) turn = typed;
                }
                return turn;
            }
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        private static Vector2 Larger(Vector2 a, Vector2 b) => b.sqrMagnitude > a.sqrMagnitude ? b : a;
    }
}
