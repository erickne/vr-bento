using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Base dos mini games do modo Fácil: tela própria sobre a fase, o Bipe explica antes (com a mãozinha mostrando o toque),
    /// botão de pular sempre à mostra, barra grande e comemoração. Sem derrota, sem texto e sem nada no save.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        // Medidas em pixels da tela de referência; tempos em segundos.
        private const int CanvasOrder = 150;                 // acima do HUD e dos filmes, abaixo da troca de tela
        private const float FallbackIntroSeconds = 2f;       // sem áudio: o mesmo tempo só com a mãozinha
        private const float CheerSeconds = 2.2f;
        private const float BarWidthPx = 700f, BarHeightPx = 48f;
        private const float StarPx = 420f, FingerPx = 230f, FocusPx = 40f;
        private const float TapHz = 0.9f, FingerTravelPx = 60f;
        private static readonly Color Back = new Color(0.07f, 0.09f, 0.24f);

        private GameContext _game;
        private Action _done;
        private AudioSource _voice;
        private Estilo.Bar _bar;
        private RectTransform _finger, _focus;
        private GameObject _events;
        private readonly List<GameObject> _choices = new List<GameObject>();
        private float _intro, _cheer = -1f, _t;
        private int _goal, _hits;

        /// <summary>Área do jogo (tela segura inteira).</summary>
        protected RectTransform Area { get; private set; }
        /// <summary>O Bipe ainda está explicando: o toque não vale.</summary>
        public bool Explaining => _intro > 0f;
        /// <summary>O Bipe está falando (para abaixar a música).</summary>
        public bool Talking => _voice != null && _voice.isPlaying;
        /// <summary>Ainda na tela.</summary>
        public bool Running => _done != null;

        /// <summary>Nome do áudio em Resources/Voice com a explicação.</summary>
        protected abstract string VoiceLine { get; }
        /// <summary>Quantos acertos terminam o jogo.</summary>
        protected abstract int Goal { get; }
        /// <summary>Monta as peças do jogo dentro de Area.</summary>
        protected abstract void Build();
        /// <summary>Um quadro do jogo (tempo real).</summary>
        protected virtual void Step(float seconds) { }

        /// <summary>Abre o mini game sobre a fase; done roda uma vez, ao terminar ou ao pular.</summary>
        public static T Open<T>(GameContext game, Transform parent, float volume, Action done) where T : MiniGame
        {
            var canvas = UiKit.OverlayCanvas(typeof(T).Name, parent, CanvasOrder, true);
            var mini = canvas.gameObject.AddComponent<T>();
            mini._game = game;
            mini._done = done;
            game.Pause.Hold(mini);   // a fase fica parada atrás: nenhum bicho tira coração durante a brincadeira
            mini.Setup(canvas.transform, volume);
            return mini;
        }

        private void Setup(Transform canvas, float volume)
        {
            _events = MenuKit.EnsureEventSystem(transform.parent);
            var back = MenuKit.Stretch("Back", canvas).gameObject.AddComponent<Image>();
            back.color = Back;   // opaco: esconde a fase e segura os toques
            var safe = MenuKit.SafeArea("Safe", canvas);
            Area = MenuKit.Stretch("Area", safe);
            var top = new Vector2(0.5f, 1f);
            _bar = Estilo.ProgressBar(safe, "Bar", Estilo.Good, top, top, new Vector2(0f, -MenuKit.MarginPx), new Vector2(BarWidthPx, BarHeightPx));
            _goal = Goal;
            Build();

            var size = MenuKit.OrbPx;
            var skip = MenuKit.Orb("Skip", safe, new Vector2(1f, 0f),
                new Vector2(-MenuKit.MarginPx - size * 0.5f, MenuKit.MarginPx + size * 0.5f), size, Color.white, "play", 0f, Back);
            Touch(skip.gameObject, Close, false);

            var mid = new Vector2(0.5f, 0.5f);
            _focus = UiKit.Picture("Focus", safe, Estilo.SpriteRing(10f), mid, mid, Vector2.zero, Vector2.one).rectTransform;
            _focus.GetComponent<Image>().color = Estilo.Accent;
            _focus.GetComponent<Image>().raycastTarget = false;
            _focus.gameObject.SetActive(false);
            _finger = UiKit.Picture("Finger", safe, Estilo.Glyph("finger"), mid, mid, Vector2.zero, Vector2.one * FingerPx).rectTransform;
            _finger.GetComponent<Image>().raycastTarget = false;

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _voice.volume = volume;
            var clip = Voice.Line(VoiceLine);
            _intro = clip != null ? clip.length : FallbackIntroSeconds;
            if (clip != null) { _voice.clip = clip; _voice.Play(); }
        }

        /// <summary>Faz a peça reagir no instante em que o dedo encosta (ou no botão de ação do joystick).</summary>
        protected void Touch(GameObject piece, Action act, bool afterIntro = true)
        {
            piece.GetComponent<Image>().raycastTarget = true;
            var selectable = piece.AddComponent<Selectable>();
            selectable.transition = Selectable.Transition.None;
            var trigger = piece.AddComponent<EventTrigger>();
            void Run(BaseEventData _) { if (Running && (!afterIntro || !Explaining && _cheer < 0f)) act(); }
            foreach (var type in new[] { EventTriggerType.PointerDown, EventTriggerType.Submit })
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(Run);
                trigger.triggers.Add(entry);
            }
            _choices.Add(piece);
        }

        /// <summary>Conta um acerto: enche a barra e, no último, comemora.</summary>
        protected void Hit(string cue)
        {
            _game.Audio?.Play(cue);
            _hits++;
            _bar.Set(_hits / (float)_goal);
            if (_hits < _goal || _cheer >= 0f) return;
            _cheer = CheerSeconds;
            var mid = new Vector2(0.5f, 0.5f);
            var star = UiKit.Picture("Cheer", Area, Icons.Get("star"), mid, mid, Vector2.zero, Vector2.one * StarPx);
            MenuKit.Pop(star.gameObject);
            _game.Audio?.Play(Cue.ConfettiPop);
            var done = Voice.Line("done");
            if (done != null) _voice.PlayOneShot(done);
        }

        /// <summary>Fecha já (pular ou fim).</summary>
        public void Close()
        {
            var done = _done;
            Stop();
            done?.Invoke();
        }

        /// <summary>Some sem chamar o done (quem troca de tela por fora).</summary>
        public void Stop()
        {
            if (_done == null) return;
            _done = null;
            _game.Pause.Release(this);
            if (_events != null) UiKit.Kill(_events);
            UiKit.Kill(gameObject);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _t += dt;
            if (_intro > 0f) _intro -= dt;
            _finger.gameObject.SetActive(Explaining && _choices.Count > 0);
            if (_finger.gameObject.activeSelf)
            {
                var tap = Mathf.Max(0f, Mathf.Sin(_t * TapHz * Mathf.PI * 2f));
                _finger.position = _choices[0].transform.position;
                _finger.anchoredPosition += new Vector2(1f, -1f) * (FingerPx * 0.35f + FingerTravelPx * (1f - tap));
            }
            else Step(dt);
            _bar.Tick(dt);
            Focus();
            if (_cheer < 0f) return;
            _cheer -= dt;
            if (_cheer <= 0f) Close();
        }

        // Com joystick, um aro marca a peça escolhida; a primeira já vem marcada.
        private void Focus()
        {
            var events = EventSystem.current;
            var on = events != null && Gamepad.current != null && !Explaining && _cheer < 0f;
            if (on && (events.currentSelectedGameObject == null || !_choices.Contains(events.currentSelectedGameObject)))
                events.SetSelectedGameObject(_choices.Find(c => c != null && c.activeInHierarchy));
            var picked = on ? events.currentSelectedGameObject : null;
            _focus.gameObject.SetActive(picked != null);
            if (picked == null) return;
            var rt = (RectTransform)picked.transform;
            _focus.position = rt.position;
            _focus.sizeDelta = rt.rect.size + Vector2.one * FocusPx;
        }

        /// <summary>Tira a peça da escolha (já resolvida).</summary>
        protected void Retire(GameObject piece) => _choices.Remove(piece);
    }
}
