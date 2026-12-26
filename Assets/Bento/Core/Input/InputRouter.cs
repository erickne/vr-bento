using UnityEngine;

namespace Bento.Core
{
    /// <summary>Junta as fontes de comando e entrega ao jogo só o quadro da fonte que a criança está usando.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class InputRouter : MonoBehaviour, IInput
    {
        private const float ActivityThreshold = 0.01f; // Move/Look acima disso conta como atividade

        private GameContext _game;
        private IInputSource[] _sources = new IInputSource[0];
        private int _active;

        public InputFrame Frame { get; private set; }
        public InputDeviceKind Device => _sources.Length > 0 ? _sources[_active].Device : InputDeviceKind.Touch;

        /// <summary>
        /// Borda esquerda (pixels de tela) da área ocupada pelos botões de toque, ou o infinito se eles não aparecem.
        /// A barra de ferramentas fica à esquerda dela para nunca ficar atrás de um botão.
        /// </summary>
        public float TouchControlsTopPx
        {
            get
            {
                foreach (var source in _sources)
                    if (source is TouchInput touch && touch.ControlsShown) return touch.ControlsTopPx;
                return 0f;
            }
        }

        /// <summary>Borda esquerda dos botões de toque (pixels de tela); infinito sem toque.</summary>
        public float TouchControlsLeftEdgePx
        {
            get
            {
                foreach (var source in _sources)
                    if (source is TouchInput touch && touch.ControlsShown) return touch.ControlsLeftEdgePx;
                return float.PositiveInfinity;
            }
        }

        /// <summary>Cria o roteador, registra em game.Input e começa na primeira fonte.</summary>
        public static InputRouter Create(GameContext game, Transform parent, params IInputSource[] sources)
        {
            var go = new GameObject("InputRouter");
            if (parent != null) go.transform.SetParent(parent, false);
            var router = go.AddComponent<InputRouter>();
            router._game = game;
            router._sources = sources ?? new IInputSource[0];
            game.Input = router;
            return router;
        }

        /// <summary>Toque, joystick e teclado, nessa ordem; os controles de toque só aparecem no modo toque.</summary>
        public static InputRouter CreateDefault(GameContext game, Transform parent)
        {
            var touch = TouchInput.Create(game, parent);
            var router = Create(game, parent, touch, new GamepadInput(), new KeyboardInput());
            touch.SetVisible(router.Device == InputDeviceKind.Touch);
            game.Events.Subscribe<InputDeviceChanged>(e =>
            {
                if (touch != null) touch.SetVisible(e.Device == InputDeviceKind.Touch);
            });
            return router;
        }

        private void Update()
        {
            if (_sources.Length == 0) return;

            // Barra de ferramentas: com ela, os ombros do joystick trocam de ferramenta em vez de usar/correr.
            var cycles = _game?.Items != null && _game.Items.Mode != BarMode.Free;
            foreach (var source in _sources)
                if (source is GamepadInput pad) pad.ShouldersCycleItems = cycles;

            // Lê todas uma vez só: "Pressed" some depois do quadro.
            var frames = new InputFrame[_sources.Length];
            int firstActive = -1;
            for (int i = 0; i < _sources.Length; i++)
            {
                frames[i] = _sources[i].Read();
                if (firstActive < 0 && HasActivity(frames[i])) firstActive = i;
            }

            // No óculos o celular fica preso no suporte, que encosta na tela o tempo todo: o toque parece sempre
            // em uso e o joystick nunca assumia. Ali, joystick ou teclado com atividade mandam sempre.
            var goggles = _game?.Camera != null && _game.Camera.Goggles;
            if (goggles)
                for (int i = 0; i < _sources.Length; i++)
                    if (_sources[i].Device != InputDeviceKind.Touch && HasActivity(frames[i])) { firstActive = i; break; }

            if (firstActive >= 0 && firstActive != _active)
            {
                // Se a fonte atual também teve atividade, ela continua mandando (menos o toque no óculos).
                if (!HasActivity(frames[_active]) || (goggles && _sources[_active].Device == InputDeviceKind.Touch))
                {
                    var before = Device;
                    _active = firstActive;
                    if (Device != before) _game.Events.Publish(new InputDeviceChanged { Device = Device });
                }
            }
            var frame = frames[_active];
            if (goggles && _sources[_active].Device != InputDeviceKind.Touch)
            {
                // O botão do óculos (toque na tela) continua valendo como pulo junto com o joystick.
                for (int i = 0; i < _sources.Length; i++)
                {
                    if (_sources[i].Device != InputDeviceKind.Touch) continue;
                    frame.JumpPressed |= frames[i].JumpPressed;
                    frame.JumpHeld |= frames[i].JumpHeld;
                }
            }
            Frame = frame;
        }

        private static bool HasActivity(InputFrame f) =>
            f.Move.magnitude > ActivityThreshold || f.Look.magnitude > ActivityThreshold
            || f.JumpPressed || f.JumpHeld || f.UsePressed || f.UseHeld || f.InteractPressed
            || f.ActionPressed || f.ActionHeld || f.Run
            || f.SwitchToolPressed || f.ItemPrevPressed || f.ItemNextPressed || f.PausePressed || f.Dance > 0;
    }
}
