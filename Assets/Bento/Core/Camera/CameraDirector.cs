using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bento.Core
{
    /// <summary>Mantém uma única câmera viva (terceira pessoa, primeira pessoa na tela ou óculos) e a entrega em game.Camera.</summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        // O subsistema de vídeo só existe depois que o XR termina de iniciar.
        private const float XrStartDelay = 1f; // s
        private const float RecenterDelay = 0.6f; // s
        // Segurar o gatilho do visor (a tela) por isso volta para a tela, sem tirar o celular do óculos.
        public const float ExitHoldSeconds = 2f;

        private float _triggerHeld;

        private GameContext _game;
        private GameObject _rigObject;
        private IPlayer _followed;

        public ViewMode Mode { get; private set; }

        public static CameraDirector Create(GameContext game, Transform parent, ViewMode mode = ViewMode.Screen)
        {
            var go = new GameObject("CameraDirector");
            go.transform.SetParent(parent, false);
            var director = go.AddComponent<CameraDirector>();
            director._game = game;
            director.Mode = Resolve(mode);
            director.Build();
            return director;
        }

        /// <summary>Troca de câmera. Pedir óculos num aparelho que não suporta mantém a tela.</summary>
        public void Switch(ViewMode mode)
        {
            mode = Resolve(mode);
            if (mode == Mode && _rigObject != null) return;
            GogglesDisplay.Note("BentoXR troca de vista: " + Mode + " para " + mode);
            Mode = mode;
            Build();
            GogglesDisplay.Set(Mode == ViewMode.Goggles);
            if (Mode == ViewMode.Goggles) StartCoroutine(RecenterSoon());
        }

        /// <summary>Alinha a frente do visor com a frente do personagem (ao entrar numa fase).</summary>
        public void Recenter()
        {
            if (Mode == ViewMode.Goggles) StartCoroutine(RecenterSoon());
        }

        // O sensor leva um instante para subir: recentralizar na hora de ligar ainda não pega.
        private IEnumerator RecenterSoon()
        {
            yield return new WaitForSecondsRealtime(RecenterDelay);
            GogglesDisplay.Recenter();
        }

        private static ViewMode Resolve(ViewMode mode)
        {
#if UNITY_EDITOR
            return mode;
#else
            return mode == ViewMode.Goggles && !GogglesDisplay.Supported ? ViewMode.Screen : mode;
#endif
        }

        private void Build()
        {
            if (_rigObject != null)
            {
                // Desliga já: o Destroy só vale no fim do quadro e dois AudioListener juntos dão aviso.
                _rigObject.SetActive(false);
                Destroy(_rigObject);
            }
            ICameraRig rig;
            if (Mode == ViewMode.Goggles || Mode == ViewMode.FirstPerson)
            {
                // Mesma câmera nos olhos; só o óculos liga sensor, vinheta e estéreo.
                var fp = FirstPersonCamera.Create(_game, transform, Mode == ViewMode.Goggles);
                _rigObject = fp.gameObject;
                rig = fp;
            }
            else
            {
                var tp = ThirdPersonCamera.Create(_game, transform);
                _rigObject = tp.gameObject;
                rig = tp;
            }
            _game.Camera = rig;
            _followed = _game.Player;
            if (_followed != null)
            {
                rig.Follow(_followed);
                rig.Snap();
            }
        }

        private IEnumerator Start()
        {
            GogglesDisplay.Prepare();
#if !UNITY_EDITOR
            yield return new WaitForSeconds(XrStartDelay);
#endif
            GogglesDisplay.Set(Mode == ViewMode.Goggles);
            yield break;
        }

        private void Update()
        {
            GogglesDisplay.Tick();
            if (Mode != ViewMode.Goggles) { _triggerHeld = 0f; return; }
            var screen = Touchscreen.current;
            var pressed = screen != null && screen.primaryTouch.press.isPressed;
            if (HoldToExit(pressed, Time.unscaledDeltaTime, ref _triggerHeld))
            {
                GogglesDisplay.Note("BentoXR saiu do óculos: dedo segurado na tela");
                Switch(ViewMode.Screen);
            }
        }

        /// <summary>Conta o tempo do gatilho segurado; devolve verdadeiro no quadro em que passa de ExitHoldSeconds.</summary>
        public static bool HoldToExit(bool pressed, float dt, ref float held)
        {
            if (!pressed) { held = 0f; return false; }
            var before = held;
            held += dt;
            return before < ExitHoldSeconds && held >= ExitHoldSeconds;
        }

        private void LateUpdate()
        {
            // A criança pode nascer depois da câmera (o nível carrega por último).
            if (_game.Player == null || _game.Player == _followed || _game.Camera == null) return;
            _followed = _game.Player;
            _game.Camera.Follow(_followed);
            _game.Camera.Snap();
        }
    }
}
