using UnityEngine;

namespace Bento.Core
{
    public enum InputDeviceKind { Touch, Gamepad, Keyboard }

    /// <summary>
    /// O que a criança pediu neste quadro, igual para toque, joystick e teclado.
    /// "Pressed" vale só no quadro em que o botão desceu; "Held" vale enquanto está apertado.
    /// </summary>
    public struct InputFrame
    {
        /// <summary>Andar: x = direita, y = frente, tamanho entre 0 e 1.</summary>
        public Vector2 Move;
        /// <summary>Olhar: x = girar (graus por segundo já escalados), y = inclinar. Zero se a criança não mexeu.</summary>
        public Vector2 Look;
        public bool Run;
        public bool JumpPressed;
        public bool JumpHeld;
        public bool UsePressed;
        public bool UseHeld;
        public bool InteractPressed;
        /// <summary>Botão de ação: barrigada no ar, arrancada andando, rolar parado.</summary>
        public bool ActionPressed;
        public bool ActionHeld;
        public bool SwitchToolPressed;
        /// <summary>Barra de ferramentas (cartão 112): ombro esquerdo/direito do joystick, teclas [ e ]. Só valem no normal e no difícil.</summary>
        public bool ItemPrevPressed;
        public bool ItemNextPressed;
        public bool PausePressed;
        /// <summary>Verdadeiro quando a criança tocou num ponto do mundo (só no toque). AimPoint é esse ponto.</summary>
        public bool HasAimPoint;
        public Vector3 AimPoint;
        /// <summary>Dancinha pedida neste quadro: 0 nenhuma, 1 a 4 (direcional do joystick, teclas 1 a 4, segurar o robô no toque).</summary>
        public int Dance;
        /// <summary>Move veio do direcional de um joystick que tem analógico: os menus usam, o robô não anda com ele (dança).</summary>
        public bool MoveIsDpad;
    }

    /// <summary>Uma fonte de comandos (toque, joystick, teclado ou um teste).</summary>
    public interface IInputSource
    {
        InputDeviceKind Device { get; }
        /// <summary>Lê o quadro atual. Chamado uma vez por quadro pelo roteador.</summary>
        InputFrame Read();
    }

    /// <summary>O comando do quadro, já escolhido entre as fontes. Leia Frame em Update.</summary>
    public interface IInput
    {
        InputFrame Frame { get; }
        /// <summary>Última fonte que a criança realmente usou.</summary>
        InputDeviceKind Device { get; }
    }
}
