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

            // Lê todas uma vez só: "Pressed" some depois do quadro.
            var frames = new InputFrame[_sources.Length];
            int firstActive = -1;
            for (int i = 0; i < _sources.Length; i++)
            {
                frames[i] = _sources[i].Read();
                if (firstActive < 0 && HasActivity(frames[i])) firstActive = i;
            }

            if (firstActive >= 0 && firstActive != _active)
            {
                // Se a fonte atual também teve atividade, ela continua mandando.
                if (!HasActivity(frames[_active]))
                {
                    var before = Device;
                    _active = firstActive;
                    if (Device != before) _game.Events.Publish(new InputDeviceChanged { Device = Device });
                }
            }
            Frame = frames[_active];
        }

        private static bool HasActivity(InputFrame f) =>
            f.Move.magnitude > ActivityThreshold || f.Look.magnitude > ActivityThreshold
            || f.JumpPressed || f.JumpHeld || f.UsePressed || f.UseHeld || f.InteractPressed
            || f.ActionPressed || f.ActionHeld || f.Run
            || f.SwitchToolPressed || f.PausePressed;
    }
}
