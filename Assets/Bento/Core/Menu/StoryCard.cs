using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Abertura e final da historinha, sem texto: cenas curtas de tela cheia feitas só com formas da interface.
    /// Cada cena é uma lista de quadros (StoryFrames) que a historinha escolhe; sem lista, a nave do Bipe.
    /// </summary>
    public sealed class StoryCard : MonoBehaviour
    {
        /// <summary>Acima do mapa (140), do título (150) e dos pais (160); abaixo da pausa (200).</summary>
        private const int SortingOrder = 180;
        /// <summary>Antes disso um toque não pula a cena (a criança nem viu o que era).</summary>
        private const float SkipAfterSeconds = 1f;

        private const int StarCount = 30;
        private const int StarSeed = 7;
        private const int SmokeCount = 12;
        private const int ConfettiCount = 24;
        private const int ConfettiSeed = 31;
        private const float GroundPx = 280f;
        /// <summary>Altura do centro do foguete em pé: topo do chão (-260 do centro) mais metade do corpo.</summary>
        private const float RocketRestY = -110f;
        private const float WorldY = 330f;
        private const float WorldPx = 170f;
        private const float GearPx = 90f;
        private const float GearOnRocketPx = 56f;
        private const float ArcPx = 220f;

        // Abertura (segundos).
        private const float FlightEnd = 2.2f;
        private const float ShakeStart = 1f;
        private const float SettleSeconds = 0.4f;
        private const float SettleAngle = -20f;
        private const float FlashSeconds = 0.35f;
        private const float GearLaunchStart = 2.3f;
        private const float GearLaunchGap = 0.12f;
        private const float GearFlySeconds = 1.3f;
        private const float BipeIntroAt = 3.8f;
        private const float ArrowAt = 6f;
        private const float SmokeGap = 0.17f;
        private const float SmokeLife = 1.3f;

        // Final (segundos).
        private const float GearBackStart = 0.5f;
        private const float GearBackGap = 1f;
        private const float GearBackSeconds = 0.8f;
        private const float SparkleSeconds = 0.6f;
        private const float EngineAt = 4.6f;
        private const float LiftAt = 5.6f;
        private const float LiftSeconds = 1.6f;
        private const float LiftPx = 1400f;
        private const float RainAt = 5.8f;
        private const float BipeEndAt = 6f;

        // Decolagem (segundos).
        private const float LiftoffBipeAt = 0.3f;
        private const float LiftoffBipeLeaves = 1.5f;
        private const float LiftoffEngineAt = 1.6f;
        private const float LiftoffLiftAt = 2.6f;
        private const float LiftoffSmokeGap = 0.15f;

        // Viagem entre planetas.
        private const float CruiseFromX = -1150f;
        private const float CruiseToX = 1150f;
        private const float CruiseWavePx = 40f;
        private const float CruisePlanetDriftPx = 260f;
        private const float CruiseSmokeGap = 0.25f;
        private static readonly Vector2[] CruisePlanets =
        {
            new Vector2(-520f, 300f), new Vector2(-80f, -330f), new Vector2(380f, 260f), new Vector2(760f, -250f),
        };
        private static readonly float[] CruisePlanetPx = { 230f, 150f, 190f, 120f };

        private static readonly Color Sky = new Color(0.05f, 0.08f, 0.25f);
        private static readonly Color Grass = new Color(0.3f, 0.74f, 0.38f);
        private static readonly Color GrassDark = new Color(0.18f, 0.55f, 0.32f);
        private static readonly Color GrassLight = new Color(0.45f, 0.84f, 0.45f);
        private static readonly Color Red = new Color(0.9f, 0.2f, 0.2f);
        private static readonly Color GearYellow = new Color(1f, 0.85f, 0.15f);
        private static readonly Color BipeBlue = new Color(0.55f, 0.82f, 1f);
        private static readonly Color Dark = new Color(0.1f, 0.12f, 0.3f);
        private static readonly Color[] WorldColors =
        {
            new Color(0.3f, 0.8f, 0.4f), new Color(0.62f, 0.38f, 0.88f), new Color(0.25f, 0.55f, 0.95f), Color.white,
        };
        private static readonly Color[] ConfettiColors =
        {
            Red, GearYellow, new Color(0.3f, 0.8f, 0.4f), new Color(0.25f, 0.55f, 0.95f),
            new Color(1f, 0.5f, 0.75f), new Color(1f, 0.6f, 0.15f),
        };
        private static readonly Vector2 IntroStart = new Vector2(-1000f, 800f);
        private static readonly Vector2 IntroLand = new Vector2(200f, RocketRestY);
        private static readonly Vector2[] GearSlots =
        {
            new Vector2(-38f, -20f), new Vector2(38f, -20f), new Vector2(-38f, -80f), new Vector2(38f, -80f),
        };

        private Canvas _canvas;
        private GameObject _eventSystem;
        private IAudio _audio;
        private Action _done;
        private float _duration;
        private string[] _frames = Array.Empty<string>();
        private float[] _starts = Array.Empty<float>();
        private GameObject _ground;
        private readonly IntroClock _clock = new IntroClock();
        private float _beganReal;
        private int _beganFrame;
        private bool _shotOne;

        private Image[] _worlds, _gears, _smoke, _sparkles, _confetti;
        private RectTransform _rocket, _flameRoot, _bipe, _arm;
        private Image[] _eyes;
        private Image _arrow, _flash;
        private float[] _confettiX, _confettiDelay, _confettiSpeed, _confettiSize;

        /// <summary>Verdadeiro enquanto uma cena toca.</summary>
        public bool Playing { get; private set; }
        /// <summary>"intro", "ending" ou "" sem cena.</summary>
        public string Scene { get; private set; } = "";
        /// <summary>Segundos da cena atual.</summary>
        public float Elapsed { get; private set; }
        /// <summary>Quadros da cena atual, na ordem (vazio sem cena).</summary>
        public System.Collections.Generic.IReadOnlyList<string> Frames => _frames;
        /// <summary>O quadro que aparece agora (um de StoryFrames), ou "" sem cena.</summary>
        public string Frame => Playing ? _frames[FrameIndex(Elapsed)] : "";
        /// <summary>Verdadeiro com a tela visível.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;

        /// <summary>Cria a tela, escondida, como filha de parent. O áudio é opcional.</summary>
        public static StoryCard Create(Transform parent, IAudio audio = null)
        {
            var canvas = UiKit.OverlayCanvas("StoryCard", parent, SortingOrder, true);
            var card = canvas.gameObject.AddComponent<StoryCard>();
            card.Init(canvas, audio);
            return card;
        }

        /// <summary>Toca a abertura de sempre (a nave cai). done é chamado uma vez, ao fim ou ao pular.</summary>
        public void PlayIntro(Action done) => PlayIntro(null, done);

        /// <summary>Toca a abertura com estes quadros (null ou vazio: a de sempre).</summary>
        public void PlayIntro(string[] frames, Action done) => Begin("intro", StoryFrames.Clean(frames, StoryFrames.DefaultIntro), done);

        /// <summary>Toca o final de sempre (a nave decola). done é chamado uma vez, ao fim ou ao pular.</summary>
        public void PlayEnding(Action done) => PlayEnding(null, done);

        /// <summary>Toca o final com estes quadros (null ou vazio: o de sempre).</summary>
        public void PlayEnding(string[] frames, Action done) => Begin("ending", StoryFrames.Clean(frames, StoryFrames.DefaultEnding), done);

        /// <summary>Pula a cena (toque). Não faz nada no primeiro segundo nem sem cena.</summary>
        public void Skip()
        {
            if (!Playing || Elapsed < SkipAfterSeconds) return;
            Finish(false, "pulada (toque)");
        }

        /// <summary>Avança a cena por seconds. O Update usa isto; os testes também.</summary>
        public void Advance(float seconds)
        {
            if (!Playing || seconds <= 0f) return;
            var before = Elapsed;
            Elapsed = Mathf.Min(Elapsed + seconds, _duration);
            Render();
            PlaySounds(before, Elapsed);
            if (DebugCapture.On && !_shotOne && Elapsed >= 1f) { _shotOne = true; DebugCapture.SceneShot("historinha " + Scene + " +1 s"); }
            if (Elapsed >= _duration) Finish(true, "acabou");
        }

        // O relógio segura a cena enquanto a tela acaba de aparecer e não deixa um quadro travado cortar o começo.
        private void Update() => Advance(_clock.Tick(Time.unscaledDeltaTime, IntroClock.ScreenReady));

        private void OnDestroy()
        {
            if (_eventSystem != null) Destroy(_eventSystem);
        }

        private void Begin(string scene, string[] frames, Action done)
        {
            // Uma cena nova termina a antiga: o done dela sai uma vez só.
            if (Playing) Finish(false, "outra cena começou");
            Scene = scene;
            _frames = frames;
            _starts = new float[frames.Length];
            _duration = 0f;
            for (var i = 0; i < frames.Length; i++)
            {
                _starts[i] = _duration;
                _duration += StoryFrames.Seconds(frames[i]);
            }
            _done = done;
            Elapsed = 0f;
            _clock.Restart();
            Playing = true;
            _canvas.gameObject.SetActive(true);
            Render();
            _beganReal = Time.realtimeSinceStartup;
            _beganFrame = Time.frameCount;
            _shotOne = false;
            if (DebugCapture.On)
            {
                DebugCapture.Scene("cena começou id=historinha-" + scene + " quadros=" + string.Join(",", frames) + " duracao=" + _duration.ToString("0.00") + " s");
                DebugCapture.SceneShot("historinha " + scene + " começo", 0.1f);
            }
        }

        private void Finish(bool natural, string why)
        {
            if (DebugCapture.On)
            {
                DebugCapture.Scene("cena acabou id=historinha-" + Scene + " motivo=" + why + " relogioCena=" + Elapsed.ToString("0.00") + " s de " + _duration.ToString("0.00")
                                   + " tempoReal=" + (Time.realtimeSinceStartup - _beganReal).ToString("0.00") + " s quadros=" + (Time.frameCount - _beganFrame));
                DebugCapture.SceneShot("historinha " + Scene + " fim");
            }
            var done = _done;
            var wasEnding = Scene == "ending";
            _done = null;
            Playing = false;
            Scene = "";
            _canvas.gameObject.SetActive(false);
            if (natural && wasEnding) _audio?.Play(Cue.LevelDone);
            done?.Invoke();
        }

        /// <summary>Spring na batida da nave e em cada decolagem, uma vez por quadro.</summary>
        private void PlaySounds(float before, float now)
        {
            for (var i = 0; i < _frames.Length; i++)
            {
                var mark = _starts[i] + SoundAt(_frames[i]);
                if (before < mark && now >= mark) _audio?.Play(Cue.Spring);
            }
        }

        private static float SoundAt(string frame)
        {
            switch (frame)
            {
                case StoryFrames.Crash: return FlightEnd;
                case StoryFrames.Repair: return LiftAt;
                case StoryFrames.Liftoff: return LiftoffLiftAt;
                default: return float.MaxValue;
            }
        }

        // O quadro do instante t: o último cujo começo já passou.
        private int FrameIndex(float t)
        {
            var i = 0;
            while (i + 1 < _starts.Length && t >= _starts[i + 1]) i++;
            return i;
        }

        // ---------------------------------------------------------------- montagem

        private void Init(Canvas canvas, IAudio audio)
        {
            _canvas = canvas;
            _audio = audio;
            _eventSystem = MenuKit.EnsureEventSystem(transform);

            var c = new Vector2(0.5f, 0.5f);
            // Céu de noite do mesmo jeito das outras telas (degradê, estrelas, nebulosas); tocar nele pula.
            MenuKit.NightSky(transform, StarSeed, StarCount, out var sky);
            // Pula no instante em que o dedo encosta (um toque novo): um botão do joystick que a tela anterior deixou
            // selecionado ("Submit") ou um dedo que já estava na tela antes da cena não pulam, como pulavam com Button.
            var tap = sky.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => Skip());
            tap.triggers.Add(down);

            BuildGround();

            _worlds = new Image[4];
            for (var i = 0; i < 4; i++)
            {
                _worlds[i] = UiKit.Picture("World" + i, transform, Icons.Get("circle"), c, c, Vector2.zero, Vector2.one * WorldPx);
                _worlds[i].color = WorldColors[i];
                MenuKit.PlanetLook(_worlds[i]);
            }
            _smoke = Pool("Smoke", SmokeCount, "circle", new Color(0.75f, 0.77f, 0.82f));
            BuildRocket();
            _gears = Pool("Gear", 4, "gear", GearYellow);
            BuildBipe();

            _arrow = UiKit.Picture("Arrow", transform, Icons.Get("play"), c, c, Vector2.zero, Vector2.one * 150f);
            _arrow.color = GearYellow;
            _sparkles = Pool("Sparkle", 4, "star", Color.white);
            BuildConfetti();
            _flash = MenuKit.Stretch("Flash", transform).gameObject.AddComponent<Image>();
            _flash.color = Color.white;
            _flash.raycastTarget = false;

            canvas.gameObject.SetActive(false);
        }

        private Image[] Pool(string prefix, int count, string icon, Color color)
        {
            var c = new Vector2(0.5f, 0.5f);
            var list = new Image[count];
            for (var i = 0; i < count; i++)
            {
                list[i] = UiKit.Picture(prefix + i, transform, Icons.Get(icon), c, c, Vector2.zero, Vector2.one * 50f);
                list[i].color = color;
            }
            return list;
        }

        // Chão: morro largo e macio (duas elipses de grama, a de trás mais escura) com a beirada clara no alto.
        private void BuildGround()
        {
            var bottom = new Vector2(0.5f, 0f);
            _ground = UiKit.Anchored("Ground", transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject;
            var holder = (RectTransform)_ground.transform;
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            var width = MenuKit.CanvasSize().x;
            var back = UiKit.Picture("Back", holder, Icons.Get("circle"), bottom, new Vector2(0.5f, 0.5f), new Vector2(width * 0.28f, GroundPx + 50f - GroundPx * 1.3f),
                new Vector2(width * 1.3f, GroundPx * 2.6f));
            back.color = GrassDark;
            var front = UiKit.Picture("Front", holder, Icons.Get("circle"), bottom, new Vector2(0.5f, 0.5f), new Vector2(-width * 0.12f, GroundPx - GroundPx * 1.55f),
                new Vector2(width * 1.9f, GroundPx * 3.1f));
            front.color = Grass;
            var rim = UiKit.Picture("Rim", front.transform, Icons.Get("circle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f),
                front.rectTransform.sizeDelta - new Vector2(60f, 90f));
            rim.color = GrassLight;
        }

        /// <summary>O foguete das duas cenas: aletas, bico, corpo, janela e a chama (escondida).</summary>
        private void BuildRocket()
        {
            var c = new Vector2(0.5f, 0.5f);
            _rocket = UiKit.Anchored("Rocket", transform, c, c, Vector2.zero, new Vector2(150f, 300f));

            // Chama primeiro, para ficar atrás do corpo. Pivô no topo: a escala cresce para baixo.
            _flameRoot = UiKit.Anchored("Flame", _rocket, c, new Vector2(0.5f, 1f), new Vector2(0f, -140f), Vector2.zero);
            var top = new Vector2(0.5f, 1f);
            Flame("Fire", new Color(1f, 0.5f, 0.1f), new Vector2(90f, 190f), top);
            Flame("FireMid", new Color(1f, 0.85f, 0.2f), new Vector2(60f, 130f), top);
            Flame("FireCore", new Color(1f, 1f, 0.8f), new Vector2(30f, 70f), top);

            var left = UiKit.Panel("FinLeft", _rocket, Red, c, c, new Vector2(-85f, -105f), new Vector2(54f, 100f));
            left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var right = UiKit.Panel("FinRight", _rocket, Red, c, c, new Vector2(85f, -105f), new Vector2(54f, 100f));
            right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            var nose = UiKit.Picture("Nose", _rocket, Icons.Get("circle"), c, c, new Vector2(0f, 150f), new Vector2(150f, 150f));
            nose.color = Red;
            var body = UiKit.Panel("Body", _rocket, Color.white, c, c, Vector2.zero, new Vector2(150f, 300f));
            var edge = body.gameObject.AddComponent<Shadow>();
            edge.effectColor = new Color(0.1f, 0.08f, 0.3f, 0.45f);
            edge.effectDistance = new Vector2(0f, -8f);
            // Lado de sombra, faixa vermelha e brilho: o mesmo jeito de brinquedo dos botões.
            var shade = UiKit.Panel("Shade", body.transform, new Color(0.35f, 0.4f, 0.7f, 0.28f), c, c, new Vector2(52f, 0f), new Vector2(40f, 280f));
            shade.raycastTarget = false;
            UiKit.Panel("Band", body.transform, Red, c, c, new Vector2(0f, -70f), new Vector2(150f, 26f)).raycastTarget = false;
            UiKit.Panel("Gloss", body.transform, new Color(1f, 1f, 1f, 0.7f), c, c, new Vector2(-44f, 20f), new Vector2(14f, 190f)).raycastTarget = false;
            UiKit.Picture("WindowRim", _rocket, Icons.Get("circle"), c, c, new Vector2(0f, 60f), new Vector2(92f, 92f)).color =
                new Color(0.75f, 0.78f, 0.85f);
            var window = UiKit.Picture("Window", _rocket, Icons.Get("circle"), c, c, new Vector2(0f, 60f), new Vector2(72f, 72f));
            window.color = new Color(0.25f, 0.55f, 0.95f);
            UiKit.Picture("Glint", window.transform, Icons.Get("circle"), c, c, new Vector2(-14f, 14f), new Vector2(22f, 14f)).color = new Color(1f, 1f, 1f, 0.6f);
        }

        private void Flame(string name, Color color, Vector2 size, Vector2 pivot)
        {
            var img = UiKit.Picture(name, _flameRoot, Icons.Get("circle"), new Vector2(0.5f, 0.5f), pivot, Vector2.zero, size);
            img.color = color;
        }

        /// <summary>O Bipe: carinha redonda azul-clara, dois olhos, boca e um braço (só o final usa).</summary>
        private void BuildBipe()
        {
            var c = new Vector2(0.5f, 0.5f);
            _bipe = UiKit.Anchored("Bipe", transform, c, c, Vector2.zero, Vector2.one * 200f);
            _arm = UiKit.Anchored("Arm", _bipe, c, new Vector2(0.5f, 0f), new Vector2(105f, -20f), new Vector2(50f, 120f));
            var armImg = _arm.gameObject.AddComponent<Image>();
            armImg.sprite = UiKit.Round;
            armImg.type = Image.Type.Sliced;
            armImg.color = BipeBlue;
            armImg.raycastTarget = false;

            var face = _bipe.gameObject.AddComponent<Image>();
            face.sprite = Icons.Get("circle");
            face.color = BipeBlue;
            face.raycastTarget = false;

            _eyes = new Image[2];
            for (var i = 0; i < 2; i++)
            {
                _eyes[i] = UiKit.Picture("Eye" + i, _bipe, Icons.Get("circle"), c, c, new Vector2(i == 0 ? -36f : 36f, 16f), new Vector2(32f, 40f));
                _eyes[i].color = Dark;
            }
            UiKit.Panel("Mouth", _bipe, Dark, c, c, new Vector2(0f, -36f), new Vector2(46f, 14f));
        }

        private void BuildConfetti()
        {
            _confetti = Pool("Confetti", ConfettiCount, "star", Color.white);
            _confettiX = new float[ConfettiCount];
            _confettiDelay = new float[ConfettiCount];
            _confettiSpeed = new float[ConfettiCount];
            _confettiSize = new float[ConfettiCount];
            var rng = new System.Random(ConfettiSeed);
            for (var i = 0; i < ConfettiCount; i++)
            {
                _confetti[i].color = ConfettiColors[i % ConfettiColors.Length];
                _confettiX[i] = -820f + 1640f * (float)rng.NextDouble();
                _confettiDelay[i] = 1.2f * (float)rng.NextDouble();
                _confettiSpeed[i] = 450f + 300f * (float)rng.NextDouble();
                _confettiSize[i] = 50f + 40f * (float)rng.NextDouble();
            }
        }

        // ---------------------------------------------------------------- animação

        private static float Smooth(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        /// <summary>Põe a imagem num lugar, ou a esconde. Tamanho quadrado em pixels do canvas.</summary>
        private static void Put(Graphic g, bool on, Vector2 pos, float size, float rot = 0f, float alpha = 1f)
        {
            var go = g.gameObject;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            var rt = g.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, rot);
            var color = g.color;
            color.a = alpha;
            g.color = color;
        }

        private static Vector2 WorldPos(int i) => new Vector2(-450f + 300f * i, WorldY);

        private static Vector2 Arc(Vector2 from, Vector2 to, float u) =>
            Vector2.Lerp(from, to, Smooth(u)) + new Vector2(0f, ArcPx * Mathf.Sin(Mathf.PI * u));

        private void Render()
        {
            if (!Playing || _frames.Length == 0) return;
            var i = FrameIndex(Elapsed);
            var t = Elapsed - _starts[i];
            var frame = _frames[i];
            _ground.SetActive(frame != StoryFrames.Cruise);
            switch (frame)
            {
                case StoryFrames.Crash: RenderIntro(t); break;
                case StoryFrames.Repair: RenderEnding(t); break;
                case StoryFrames.Liftoff: RenderLiftoff(t); break;
                case StoryFrames.Cruise: RenderCruise(t); break;
                case StoryFrames.Party: RenderParty(t); break;
            }
        }

        /// <summary>Posição e giro do foguete caindo; depois da batida fica parado e inclinado.</summary>
        private static void IntroRocket(float t, out Vector2 pos, out float angle)
        {
            var flight = Mathf.Clamp01(t / FlightEnd);
            pos = new Vector2(Mathf.Lerp(IntroStart.x, IntroLand.x, flight), Mathf.Lerp(IntroStart.y, IntroLand.y, flight * flight));
            var dx = IntroLand.x - IntroStart.x;
            var dy = (IntroLand.y - IntroStart.y) * 2f * flight;
            var heading = Mathf.Atan2(-dx, dy) * Mathf.Rad2Deg;
            if (t < FlightEnd)
            {
                angle = heading;
                if (t > ShakeStart)
                {
                    angle += 3f * Mathf.Sin(t * 60f);
                    pos.x += 5f * Mathf.Sin(t * 70f);
                }
            }
            else
            {
                var landed = Mathf.Atan2(-dx, (IntroLand.y - IntroStart.y) * 2f) * Mathf.Rad2Deg;
                angle = Mathf.Lerp(landed, SettleAngle, Smooth((t - FlightEnd) / SettleSeconds));
            }
        }

        private void RenderIntro(float t)
        {
            IntroRocket(t, out var rocketPos, out var rocketAngle);
            _rocket.anchoredPosition = rocketPos;
            _rocket.localRotation = Quaternion.Euler(0f, 0f, rocketAngle);
            _flameRoot.gameObject.SetActive(false);
            var landPos = new Vector2(IntroLand.x, IntroLand.y);

            // Fumaça: cada bolinha nasce onde o foguete estava e some sozinha.
            for (var k = 0; k < SmokeCount; k++)
            {
                var born = k * SmokeGap;
                var age = t - born;
                var on = age >= 0f && age < SmokeLife && born < FlightEnd;
                IntroRocket(Mathf.Min(born, FlightEnd), out var at, out _);
                Put(_smoke[k], on, at, 60f + age * 80f, 0f, 0.6f * (1f - age / SmokeLife));
            }

            var popAge = t - FlightEnd;
            for (var i = 0; i < 4; i++)
            {
                Put(_worlds[i], popAge >= 0f, WorldPos(i), WorldPx * Smooth(popAge / 0.3f));
                var start = GearLaunchStart + i * GearLaunchGap;
                var u = (t - start) / GearFlySeconds;
                var flying = Mathf.Clamp01(u);
                var pos = Arc(landPos, WorldPos(i), flying);
                Put(_gears[i], u >= 0f, pos, GearPx, flying < 1f ? t * 360f : 15f * i);
            }

            var flash = t >= FlightEnd && t < FlightEnd + FlashSeconds ? 1f - (t - FlightEnd) / FlashSeconds : 0f;
            Put(_flash, flash > 0f, Vector2.zero, 0f, 0f, flash);
            if (flash > 0f) _flash.rectTransform.sizeDelta = Vector2.zero;

            RenderBipe(t >= BipeIntroAt, t - BipeIntroAt, new Vector2(-120f, -150f), 190f, false);

            var arrowOn = t >= ArrowAt;
            var bob = 20f * Mathf.Sin(t * 6f);
            Put(_arrow, arrowOn, WorldPos(0) + new Vector2(0f, -170f + bob), 150f, 90f, 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 5f)));

            for (var i = 0; i < 4; i++) _sparkles[i].gameObject.SetActive(false);
            for (var i = 0; i < ConfettiCount; i++) _confetti[i].gameObject.SetActive(false);
        }

        private void RenderEnding(float t)
        {
            var rocketPos = new Vector2(0f, RocketRestY);
            var angle = 0f;
            if (t >= EngineAt)
            {
                var strength = t < LiftAt ? 6f : 3f;
                rocketPos.x += strength * Mathf.Sin(t * 70f);
                angle = 1.5f * Mathf.Sin(t * 55f);
            }
            if (t >= LiftAt) rocketPos.y += LiftPx * Mathf.Pow(Mathf.Clamp01((t - LiftAt) / LiftSeconds), 2f);
            _rocket.anchoredPosition = rocketPos;
            _rocket.localRotation = Quaternion.Euler(0f, 0f, angle);

            var flameOn = t >= EngineAt;
            _flameRoot.gameObject.SetActive(flameOn);
            if (flameOn)
            {
                var grow = t < LiftAt ? 0.6f : 1.2f;
                var flicker = 1f + 0.15f * Mathf.Sin(t * 40f);
                _flameRoot.localScale = new Vector3(1f, grow * flicker, 1f);
            }

            for (var i = 0; i < SmokeCount; i++) _smoke[i].gameObject.SetActive(false);
            Put(_flash, false, Vector2.zero, 0f);

            for (var i = 0; i < 4; i++)
            {
                Put(_worlds[i], true, WorldPos(i), WorldPx);
                var start = GearBackStart + i * GearBackGap;
                var u = (t - start) / GearBackSeconds;
                var flying = Mathf.Clamp01(u);
                var slot = rocketPos + GearSlots[i];
                var pos = flying < 1f ? Arc(WorldPos(i), slot, flying) : slot;
                var size = Mathf.Lerp(GearPx, GearOnRocketPx, Smooth(flying));
                Put(_gears[i], true, pos, size, flying < 1f ? t * 360f : 0f);

                var spark = (t - (start + GearBackSeconds)) / SparkleSeconds;
                var sparkOn = spark >= 0f && spark < 1f;
                Put(_sparkles[i], sparkOn, slot, 40f + 140f * spark, spark * 90f, 1f - spark);
            }

            RenderBipe(t >= BipeEndAt, t - BipeEndAt, new Vector2(0f, -40f), 300f, true);

            RenderConfetti(t - RainAt);
            Put(_arrow, false, Vector2.zero, 0f);
        }

        /// <summary>Confete caindo; since é quanto tempo faz que a chuva começou (negativo: ainda não).</summary>
        private void RenderConfetti(float since)
        {
            for (var i = 0; i < ConfettiCount; i++)
            {
                var age = since - _confettiDelay[i];
                var y = 640f - Mathf.Max(age, 0f) * _confettiSpeed[i];
                Put(_confetti[i], age >= 0f && y > -640f, new Vector2(_confettiX[i], y), _confettiSize[i], age * 180f);
            }
        }

        // Esconde o que um quadro novo não usa (cada quadro desenha só o seu).
        private void HideAll(Image[] list)
        {
            for (var i = 0; i < list.Length; i++) if (list[i].gameObject.activeSelf) list[i].gameObject.SetActive(false);
        }

        /// <summary>A nave em pé liga o motor e sobe; o Bipe acena e some (entrou na nave) antes do motor.</summary>
        private void RenderLiftoff(float t)
        {
            var rocketPos = new Vector2(0f, RocketRestY);
            var angle = 0f;
            if (t >= LiftoffEngineAt)
            {
                var strength = t < LiftoffLiftAt ? 6f : 3f;
                rocketPos.x += strength * Mathf.Sin(t * 70f);
                angle = 1.5f * Mathf.Sin(t * 55f);
            }
            if (t >= LiftoffLiftAt) rocketPos.y += LiftPx * Mathf.Pow(Mathf.Clamp01((t - LiftoffLiftAt) / LiftSeconds), 2f);
            _rocket.anchoredPosition = rocketPos;
            _rocket.localRotation = Quaternion.Euler(0f, 0f, angle);
            var flameOn = t >= LiftoffEngineAt;
            _flameRoot.gameObject.SetActive(flameOn);
            if (flameOn) _flameRoot.localScale = new Vector3(1f, (t < LiftoffLiftAt ? 0.6f : 1.2f) * (1f + 0.15f * Mathf.Sin(t * 40f)), 1f);

            // Fumaça no pé da nave: nasce no chão e se espalha para os lados.
            for (var k = 0; k < SmokeCount; k++)
            {
                var born = LiftoffEngineAt + k * LiftoffSmokeGap;
                var age = t - born;
                var on = age >= 0f && age < SmokeLife;
                var side = k % 2 == 0 ? -1f : 1f;
                var at = new Vector2(side * (40f + age * 220f), RocketRestY - 140f + age * 30f);
                Put(_smoke[k], on, at, 70f + age * 90f, 0f, 0.7f * (1f - age / SmokeLife));
            }

            HideAll(_worlds);
            HideAll(_gears);
            HideAll(_sparkles);
            HideAll(_confetti);
            Put(_flash, false, Vector2.zero, 0f);
            Put(_arrow, false, Vector2.zero, 0f);
            var bipeOn = t >= LiftoffBipeAt && t < LiftoffBipeLeaves;
            RenderBipe(bipeOn, t - LiftoffBipeAt, new Vector2(-300f, -150f), 180f, true);
        }

        /// <summary>A nave voa deitada da esquerda para a direita; os planetas passam devagar para trás.</summary>
        private void RenderCruise(float t)
        {
            var seconds = StoryFrames.Seconds(StoryFrames.Cruise);
            var u = Mathf.Clamp01(t / seconds);
            var rocketPos = new Vector2(Mathf.Lerp(CruiseFromX, CruiseToX, u), CruiseWavePx * Mathf.Sin(t * 2.4f));
            _rocket.anchoredPosition = rocketPos;
            _rocket.localRotation = Quaternion.Euler(0f, 0f, -90f + 6f * Mathf.Cos(t * 2.4f));
            _flameRoot.gameObject.SetActive(true);
            _flameRoot.localScale = new Vector3(1f, 1f + 0.15f * Mathf.Sin(t * 40f), 1f);

            for (var i = 0; i < _worlds.Length; i++)
            {
                var at = CruisePlanets[i % CruisePlanets.Length] - new Vector2(CruisePlanetDriftPx * u, 0f);
                Put(_worlds[i], true, at, CruisePlanetPx[i % CruisePlanetPx.Length]);
            }

            // Rastro: bolinhas que ficam para trás onde a nave passou.
            for (var k = 0; k < SmokeCount; k++)
            {
                var born = k * CruiseSmokeGap;
                var age = Mathf.Repeat(t - born, SmokeCount * CruiseSmokeGap);
                var bornAt = t - age;
                var on = bornAt >= 0f && age < SmokeLife;
                var at = new Vector2(Mathf.Lerp(CruiseFromX, CruiseToX, Mathf.Clamp01(bornAt / seconds)) - 170f,
                    CruiseWavePx * Mathf.Sin(bornAt * 2.4f));
                Put(_smoke[k], on, at, 40f + age * 50f, 0f, 0.5f * (1f - age / SmokeLife));
            }

            HideAll(_gears);
            HideAll(_sparkles);
            HideAll(_confetti);
            Put(_flash, false, Vector2.zero, 0f);
            Put(_arrow, false, Vector2.zero, 0f);
            RenderBipe(false, 0f, Vector2.zero, 0f, false);
        }

        /// <summary>Festa no chão: a nave parada de lado, o Bipe grande acenando e confete caindo.</summary>
        private void RenderParty(float t)
        {
            _rocket.anchoredPosition = new Vector2(520f, RocketRestY);
            _rocket.localRotation = Quaternion.identity;
            _flameRoot.gameObject.SetActive(false);
            HideAll(_worlds);
            HideAll(_gears);
            HideAll(_sparkles);
            HideAll(_smoke);
            Put(_flash, false, Vector2.zero, 0f);
            Put(_arrow, false, Vector2.zero, 0f);
            RenderBipe(true, t, new Vector2(-80f, -40f), 300f, true);
            RenderConfetti(t);
        }

        /// <summary>O Bipe aparece crescendo, pisca de vez em quando e, no final, acena.</summary>
        private void RenderBipe(bool on, float age, Vector2 pos, float size, bool wave)
        {
            if (_bipe.gameObject.activeSelf != on) _bipe.gameObject.SetActive(on);
            if (!on) return;
            var pop = Smooth(age / 0.4f);
            var bob = 8f * Mathf.Sin(age * 4f);
            _bipe.anchoredPosition = pos + new Vector2(0f, bob);
            _bipe.sizeDelta = new Vector2(size, size);
            _bipe.localScale = new Vector3(pop, pop, 1f);
            var blink = Mathf.Repeat(age, 1.1f) < 0.12f;
            for (var i = 0; i < 2; i++) _eyes[i].rectTransform.localScale = new Vector3(1f, blink ? 0.1f : 1f, 1f);
            _arm.gameObject.SetActive(wave);
            if (wave) _arm.localRotation = Quaternion.Euler(0f, 0f, -25f + 30f * Mathf.Sin(age * 10f));
        }
    }
}
