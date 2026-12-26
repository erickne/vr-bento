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

        // O direcional dança só depois que o analógico esquerdo já mexeu: controle só de direcional continua andando por ele.
        private bool _analogSeen;
        /// <summary>O analógico esquerdo já foi usado: o direcional faz dancinhas em vez de andar.</summary>
        public bool DpadDances => _analogSeen;
        /// <summary>
        /// Com a barra de ferramentas (normal e difícil) os ombros trocam de ferramenta: L1 anterior, R1 próxima.
        /// Usar fica só no gatilho direito (a mochila a jato também) e correr no gatilho esquerdo ou no clique do analógico.
        /// No fácil nada muda: ombro direito usa, ombro esquerdo corre.
        /// </summary>
        public bool ShouldersCycleItems { get; set; }

        public InputFrame Read()
        {
            var frame = new InputFrame();
            var pad = Gamepad.current;
            if (pad != null)
            {
                // Analógico esquerdo ou direcional: vale o de maior tamanho.
                var stick = pad.leftStick.ReadValue();
                var dpad = pad.dpad.ReadValue();
                if (stick.magnitude >= DeadZone) _analogSeen = true;
                var fromDpad = dpad.sqrMagnitude > stick.sqrMagnitude;
                frame.Move = ApplyDeadZone(fromDpad ? dpad : stick);
                if (_analogSeen)
                {
                    // Cima, direita, baixo, esquerda: dancinhas 1 a 4. Os menus ainda navegam pelo direcional (Move).
                    frame.MoveIsDpad = fromDpad && frame.Move.sqrMagnitude > 0f;
                    frame.Dance = pad.dpad.up.wasPressedThisFrame ? 1 : pad.dpad.right.wasPressedThisFrame ? 2
                                : pad.dpad.down.wasPressedThisFrame ? 3 : pad.dpad.left.wasPressedThisFrame ? 4 : 0;
                }

                var look = pad.rightStick.ReadValue();
                if (look.magnitude >= DeadZone)
                    frame.Look = new Vector2(look.x * LookYawDegPerSec, look.y * LookPitchDegPerSec);

                // O jogo é definido em letras: A pula (e confirma nos menus), B interage (e volta), X age, Y troca a ferramenta.
                // A tabela diz em que posição física cada letra está neste controle.
                var map = PadLayouts.Current();
                LogOnce(pad, map);
                var a = map.Button(pad, PadLabel.A);
                frame.JumpPressed = a.wasPressedThisFrame;
                frame.JumpHeld = a.isPressed;
                // X (a ação) fica numa posição só dela; o Usar fica no gatilho direito.
                // O botão de ombro vale igual ao gatilho: em alguns controles o gatilho é duro ou não existe.
                var shoulderUses = !ShouldersCycleItems;
                frame.UsePressed = pad.rightTrigger.wasPressedThisFrame || (shoulderUses && pad.rightShoulder.wasPressedThisFrame);
                frame.UseHeld = pad.rightTrigger.isPressed || (shoulderUses && pad.rightShoulder.isPressed);
                if (ShouldersCycleItems)
                {
                    frame.ItemPrevPressed = pad.leftShoulder.wasPressedThisFrame;
                    frame.ItemNextPressed = pad.rightShoulder.wasPressedThisFrame;
                }
                var x = map.Button(pad, PadLabel.X);
                frame.ActionPressed = x.wasPressedThisFrame;
                frame.ActionHeld = x.isPressed;
                frame.InteractPressed = map.Button(pad, PadLabel.B).wasPressedThisFrame;
                frame.SwitchToolPressed = map.Button(pad, PadLabel.Y).wasPressedThisFrame;
                frame.PausePressed = pad.startButton.wasPressedThisFrame;
                // Correr é interruptor: um toque no gatilho ou no ombro esquerdo, ou um clique no analógico, liga e desliga.
                frame.Run = pad.leftTrigger.wasPressedThisFrame || (shoulderUses && pad.leftShoulder.wasPressedThisFrame) || pad.leftStickButton.wasPressedThisFrame;
            }

            var joy = Joystick.current;
            if (joy != null)
            {
                var move = ApplyDeadZone(joy.stick.ReadValue());
                if (move.sqrMagnitude > frame.Move.sqrMagnitude) { frame.Move = move; frame.MoveIsDpad = false; }
                frame.JumpPressed |= joy.trigger.wasPressedThisFrame;
                frame.JumpHeld |= joy.trigger.isPressed;
            }

            return frame;
        }

        private Gamepad _logged;

        // Só em build de desenvolvimento: anota uma vez por controle o nome, o tipo e a tabela escolhida.
        private void LogOnce(Gamepad pad, PadMap map)
        {
            if (pad == _logged) return;
            _logged = pad;
            if (Debug.isDebugBuild) Debug.Log(PadLayouts.Describe(pad));
        }

        /// <summary>Zera dentro da zona morta e limita o tamanho a 1.</summary>
        private static Vector2 ApplyDeadZone(Vector2 v) =>
            v.magnitude < DeadZone ? Vector2.zero : Vector2.ClampMagnitude(v, 1f);
    }
}
