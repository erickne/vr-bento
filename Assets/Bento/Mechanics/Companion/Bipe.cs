using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>O Bipe, robô companheiro: voa ao lado da criança e mostra num balão com ícone o que fazer agora.</summary>
    public sealed class Bipe : MonoBehaviour
    {
        /// <summary>Raio e altura (m) da bola que faz sombra nas luzes de ponto.</summary>
        private const float ShadowRadiusM = 0.35f, ShadowHeightM = 0.3f;

        // Seguir (metros e segundos)
        private const float RightM = 1.1f;
        private const float AboveFeetM = 1.4f;
        private const float FirstPersonAheadM = 1.6f;
        private const float FirstPersonRightM = 0.9f;
        private const float FirstPersonHeightM = 1.2f;
        private const float FollowSmoothS = 0.35f;
        private const float BobAmplitudeM = 0.08f;
        private const float BobHz = 1.5f;
        private const float SpinS = 0.5f;
        // Dança junto com a criança (cartão 65).
        private const float DanceBounceM = 0.18f;      // pulinho a cada batida
        private const float DanceSwayDegrees = 40f;    // vira de um lado ao outro
        private const float DanceTiltDegrees = 20f;

        // Balão
        private const float BalloonSizeM = 0.5f;
        private const float BalloonAboveHeadM = 0.55f;
        // Faixa da tela onde o balão pode ficar: fora da fila de cima do HUD (contadores, vidas, pausa) e dos botões do polegar.
        private const float BalloonMaxViewY = 0.74f;
        private const float BalloonMinViewX = 0.10f;
        private const float BalloonMaxViewX = 0.78f;
        private const float StagedBalloonScreen = 0.14f;   // em cena de história: o balão ocupa esta fração da altura da tela, de qualquer distância (teto de 18%)
        private const float StagedBalloonMinScale = 0.3f;
        private const float IconSizeM = 0.3f;
        private const float DotSizeM = 0.06f;
        private const float DotSpacingM = 0.09f;
        private const int MaxDots = 8;
        private const float StepShowS = 6f;
        private const float OverrideShowS = 3f;
        private const float ItemHintShowS = 5f;     // item do cinto perto: o balão fica mais tempo
        private const float ReminderEveryS = 20f;
        private const float ReminderShowS = 4f;
        private const int BackdropPx = 64;
        private const float BackdropPixelsPerUnit = 128f; // 64 px = 0,5 m

        private static readonly Color BodyColor = new Color(0.55f, 0.82f, 1f);
        private static readonly Color EyeColor = new Color(0f, 0.9f, 0.95f);
        private static readonly Color Screen = new Color(0.1f, 0.14f, 0.26f);
        private static readonly Color Metal = new Color(0.62f, 0.66f, 0.74f);
        private static readonly Color Cheek = new Color(1f, 0.55f, 0.7f);
        private const float BodySizeM = 0.6f;
        private const float LookPitchFactor = 0.3f;   // quanto do desnível vira inclinação do corpo
        private const float CheerS = 1.2f;            // tempo comemorando depois de um passo da missão
        private const float TalkHz = 3f;              // sílabas por segundo quando a narração fala
        private const float TalkSquash = 0.08f;       // quanto o corpo achata e estica ao "falar"

        private static readonly Color DotDone = new Color(0.2f, 0.75f, 0.3f);
        private static readonly Color DotTodo = new Color(0.6f, 0.6f, 0.6f);

        private static Sprite _backdrop;
        private static Material _spriteMaterial;

        private GameContext _game;
        private Transform _visual;      // parte que gira, balança e olha para a criança
        private Vector3? _stageAt;      // cena de história: para onde ir
        private Vector3? _stageLook;    // cena de história: para onde olhar (apontar)
        private Rig _rig;
        private float _cheerT;
        private Transform _balloon;
        private SpriteRenderer _icon;
        private readonly List<SpriteRenderer> _dots = new List<SpriteRenderer>();
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private Vector3 _velocity;

        private string _stepIcon = "";
        private int _count, _done;
        private float _stepShowT;       // tempo restante do balão do passo
        private string _override = "";
        private float _overrideT;
        private float _sinceProgress;
        private float _spinT = -1f;
        private string[] _lesson;       // sequência de ícones do balão (cartão 111)
        private float _lessonT;
        private const float LessonStepS = 1.8f;

        /// <summary>Nome do ícone no balão agora; vazio quando escondido.</summary>
        public string BalloonIcon { get; private set; } = "";
        /// <summary>O balão está aparecendo.</summary>
        public bool BalloonVisible => BalloonIcon.Length > 0;
        /// <summary>Quantas piruetas o Bipe já deu (para testes).</summary>
        public int Spins { get; private set; }
        /// <summary>Está dançando junto com a criança.</summary>
        public bool Dancing { get; private set; }
        /// <summary>A narração está falando: o corpo pulsa como quem fala.</summary>
        public bool Talking { get; set; }

        /// <summary>Filme de história: o balão de cima da cabeça fica escondido (o filme põe os próprios balões ao lado).</summary>
        public bool BalloonHeld { get; set; }

        /// <summary>Mostra um ícone no balão por alguns segundos (a narração usa para os ícones da fala).</summary>
        public void ShowIcon(string icon)
        {
            if (!string.IsNullOrEmpty(icon)) ShowOverride(icon);
        }

        // A criança está dançando? (só o motor de verdade dança; o de teste não)
        private PlayerMotor DancingMotor => _game.Player is PlayerMotor m && m.Dancing ? m : null;

        /// <summary>Cria o Bipe e o liga à partida. O App chama quando a partida começa.</summary>
        public static Bipe Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("Bipe");
            go.transform.SetParent(parent, false);
            var bipe = go.AddComponent<Bipe>();
            bipe._game = game;
            bipe.Build();
            // Faz sombra nas tochas e fogueiras por perto (cartão 79).
            LightBlocker.Attach(go.transform, ShadowRadiusM, ShadowHeightM);
            bipe.Listen();
            if (game.Player != null) go.transform.position = bipe.TargetPosition();
            return bipe;
        }

        private void Build()
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            BuildBody();

            _balloon = new GameObject("Balloon").transform;
            _balloon.SetParent(transform, false);
            _balloon.localPosition = new Vector3(0f, 0.3f + BalloonAboveHeadM, 0f);

            var back = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            back.transform.SetParent(_balloon, false);
            back.sprite = Backdrop();
            back.sharedMaterial = SpriteMaterial();
            back.sortingOrder = 100;

            _icon = NewSprite("Icon", new Vector3(0f, 0.02f, -0.001f), 101);
            for (var i = 0; i < MaxDots; i++)
            {
                var dot = NewSprite("Dot" + i, Vector3.zero, 101);
                dot.sprite = Icons.Get("circle");
                dot.transform.localScale = Vector3.one * (DotSizeM / 1.28f);
                dot.gameObject.SetActive(false);
                _dots.Add(dot);
            }
            _balloon.gameObject.SetActive(false);
        }

        /// <summary>Robozinho voador: cabeça de tela com olhos que piscam, antena mole, bracinhos e um jato embaixo.</summary>
        private void BuildBody()
        {
            _rig = Rig.Create(_visual, RigGait.Float, BodySizeM, 0.1f);
            var hips = _rig.AddJoint(RigJoint.Hips, null, Vector3.zero);
            Shapes.Egg(hips, new Vector3(0f, -0.08f, 0f), new Vector3(0.3f, 0.26f, 0.28f), 0.25f, BodyColor, true);
            Shapes.Ball(hips, new Vector3(0f, -0.07f, 0.11f), new Vector3(0.15f, 0.13f, 0.07f), Color.white);
            Shapes.Spike(hips, new Vector3(0f, -0.18f, 0f), 0.09f, 0.07f, Metal).transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Shapes.Ball(hips, new Vector3(0f, -0.27f, 0f), new Vector3(0.08f, 0.05f, 0.08f), EyeColor);

            var head = _rig.AddJoint(RigJoint.Head, hips, new Vector3(0f, 0.06f, 0f));
            Shapes.Box(head, new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.3f, 0.32f), 0.11f, Color.white, true);
            Shapes.Box(head, new Vector3(0f, 0.13f, 0.14f), new Vector3(0.33f, 0.22f, 0.06f), 0.06f, Screen);
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = Shapes.Egg(head, new Vector3(side * 0.075f, 0.15f, 0.175f), new Vector3(0.085f, 0.125f, 0.02f), 0f, EyeColor).transform;
                _rig.AddEye(eye);
                Shapes.Ball(head, new Vector3(side * 0.125f, 0.08f, 0.172f), new Vector3(0.04f, 0.022f, 0.01f), Cheek);
                Shapes.Ball(head, new Vector3(side * 0.22f, 0.13f, 0f), new Vector3(0.05f, 0.11f, 0.11f), BodyColor, true);
                var arm = _rig.AddJoint(side < 0 ? RigJoint.ArmL : RigJoint.ArmR, hips, new Vector3(side * 0.15f, -0.03f, 0f), new Vector3(0f, 0f, side * 10f));
                Shapes.Limb(arm, Vector3.zero, 0.09f, 0.028f, 0.032f, BodyColor);
                Shapes.Ball(arm, new Vector3(0f, -0.12f, 0f), 0.065f * Vector3.one, Color.white, true);
            }
            // Boca: um tracinho normal, um sorriso largo quando comemora.
            var mouth = Shapes.Box(head, new Vector3(0f, 0.075f, 0.175f), new Vector3(0.05f, 0.014f, 0.01f), 0.005f, EyeColor);
            var smile = Shapes.Egg(head, new Vector3(0f, 0.07f, 0.175f), new Vector3(0.1f, 0.035f, 0.01f), 0f, EyeColor);
            _rig.AddFace(RigFace.Neutral, mouth);
            _rig.AddFace(RigFace.Happy, smile);
            Boca.Criar(head, new Vector3(0f, 0.072f, 0.178f), 0.09f, EyeColor, mouth, smile);
            var antenna = _rig.AddJoint(RigJoint.Antenna, head, new Vector3(0f, 0.28f, 0f));
            Shapes.Limb(antenna, new Vector3(0f, 0.1f, 0f), 0.1f, 0.012f, 0.012f, Metal);
            Shapes.Ball(antenna, new Vector3(0f, 0.12f, 0f), 0.065f * Vector3.one, Color.red, true);
            _rig.AddSoft(antenna, 1.5f);
        }

        private SpriteRenderer NewSprite(string name, Vector3 localPosition, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(_balloon, false);
            sr.transform.localPosition = localPosition;
            sr.sharedMaterial = SpriteMaterial();
            sr.sortingOrder = order;
            return sr;
        }

        private static Material SpriteMaterial() =>
            _spriteMaterial != null ? _spriteMaterial : (_spriteMaterial = new Material(Shader.Find("Sprites/Default")));

        /// <summary>Quadrado arredondado branco, desenhado uma vez por código.</summary>
        private static Sprite Backdrop()
        {
            if (_backdrop != null) return _backdrop;
            var tex = new Texture2D(BackdropPx, BackdropPx, TextureFormat.RGBA32, false) { name = "BipeBalloon" };
            const float radius = 14f;
            var half = BackdropPx / 2f;
            for (var y = 0; y < BackdropPx; y++)
            for (var x = 0; x < BackdropPx; x++)
            {
                // distância ao retângulo arredondado
                var dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - radius), 0f);
                var dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - radius), 0f);
                var inside = Mathf.Sqrt(dx * dx + dy * dy) <= radius;
                tex.SetPixel(x, y, inside ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
            tex.Apply();
            _backdrop = Sprite.Create(tex, new Rect(0, 0, BackdropPx, BackdropPx), new Vector2(0.5f, 0.5f), BackdropPixelsPerUnit);
            return _backdrop;
        }

        private void Listen()
        {
            var events = _game.Events;
            _subs.Add(events.Subscribe<MissionStepStarted>(e =>
            {
                _stepIcon = e.Icon ?? "";
                _count = e.Count;
                _done = 0;
                _stepShowT = StepShowS;
                _sinceProgress = 0f;
                Refresh();
            }));
            _subs.Add(events.Subscribe<MissionProgressed>(e =>
            {
                _done = e.Done;
                if (e.Count > 0) _count = e.Count;
                _sinceProgress = 0f;
                Spins++;
                _spinT = 0f;
                _cheerT = CheerS;
                _rig.Play(RigShot.Hop);
                _game.Audio?.Play(Cue.BipeHappy, transform.position, 0.5f);
                Refresh();
            }));
            _subs.Add(events.Subscribe<MissionCompleted>(e => ShowOverride("star")));
            _subs.Add(events.Subscribe<CreatureEscaped>(e => { ShowOverride("bubble"); _rig.Play(RigShot.Look); }));
            _subs.Add(events.Subscribe<Signal>(e =>
            {
                if (e.Name == "workshop_need") ShowOverride("nut");
                // Cartão 123: dica em figuras de um desafio (corrida, fuga, perseguição, defesa).
                else if (ChallengeHint.Parse(e.Name) is string[] hint)
                { _lesson = hint; _lessonT = LessonStepS * _lesson.Length; _rig.Play(RigShot.Hop); Refresh(); }
                else if (e.Name != null && e.Name.StartsWith(ItemLessons.SignalPrefix, StringComparison.Ordinal) && ItemLessons.IconsOf(e.Name.Substring(ItemLessons.SignalPrefix.Length)) is string[] icons)
                { _lesson = icons; _lessonT = LessonStepS * _lesson.Length; _rig.Play(RigShot.Hop); Refresh(); }
                // Cartão 106: a criança chegou perto de um item do cinto. O Bipe mostra o ícone dele e comemora.
                else if (e.Name != null && e.Name.StartsWith(ItemPickup.HintSignalPrefix, StringComparison.Ordinal))
                {
                    ShowOverride(_game.Items.IconOf(e.Name.Substring(ItemPickup.HintSignalPrefix.Length)), ItemHintShowS);
                    _rig.Play(RigShot.Hop);
                }
            }));
        }

        private void ShowOverride(string icon, float seconds = OverrideShowS)
        {
            _game.Audio?.Play(Cue.BipeChirp, transform.position, 0.5f);
            _override = icon;
            _overrideT = seconds;
            Refresh();
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        /// <summary>Cena de história: o Bipe vai para at (voando macio) e olha para lookAt; (null, null) volta à criança.</summary>
        public void Stage(Vector3? at, Vector3? lookAt)
        {
            _stageAt = at;
            _stageLook = lookAt;
        }

        /// <summary>A cena de história mandou o Bipe para algum lugar.</summary>
        public bool Staged => _stageAt.HasValue;

        /// <summary>Onde o Bipe quer estar agora, em relação à criança e à frente da câmera.</summary>
        private Vector3 TargetPosition()
        {
            if (_stageAt.HasValue) return _stageAt.Value;
            var feet = _game.Player.Body.position;
            var camera = _game.Camera;
            var forward = camera != null ? camera.PlanarForward : Vector3.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            if (camera != null && camera.FirstPerson)
            {
                // Dançando em primeira pessoa o robô não aparece: o Bipe vem para o meio, na frente da câmera.
                var side = DancingMotor != null ? 0f : FirstPersonRightM;
                return feet + forward * FirstPersonAheadM + right * side + Vector3.up * FirstPersonHeightM;
            }
            return feet + right * RightM + Vector3.up * AboveFeetM;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (_game.Player != null) Follow(dt);
            Tick(dt);
            FaceCamera();
        }

        private void Follow(float dt)
        {
            transform.position = Vector3.SmoothDamp(transform.position, TargetPosition(), ref _velocity, FollowSmoothS, Mathf.Infinity, dt);

            var bob = Mathf.Sin(Time.time * BobHz * Mathf.PI * 2f) * BobAmplitudeM;
            var dancer = DancingMotor;
            Dancing = dancer != null;
            var beat = Dancing ? dancer.DanceTime / PlayerAvatar.DanceBeatSeconds : 0f;
            if (Dancing) bob = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * DanceBounceM;
            _visual.localPosition = new Vector3(0f, bob, 0f);
            var talk = Talking ? TalkSquash * Mathf.Abs(Mathf.Sin(Time.time * TalkHz * Mathf.PI)) : 0f;
            _visual.localScale = new Vector3(1f + talk * 0.5f, 1f - talk, 1f + talk * 0.5f);

            var look = (_stageLook ?? _game.Player.Center) - transform.position;
            look.y *= LookPitchFactor;   // olha a criança sem tombar a cabeça para baixo
            var rotation = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look) : Quaternion.identity;
            if (_spinT >= 0f)
            {
                _spinT += dt;
                if (_spinT >= SpinS) _spinT = -1f;
                else rotation = Quaternion.Euler(0f, 360f * _spinT / SpinS, 0f) * rotation;
            }
            if (Dancing)
            {
                // No ritmo da criança: vira de um lado ao outro e inclina.
                var sway = Mathf.Sin(beat * Mathf.PI);
                rotation = rotation * Quaternion.Euler(0f, DanceSwayDegrees * sway, DanceTiltDegrees * sway);
            }
            _visual.rotation = rotation;
            _rig.LookTarget = _stageLook.HasValue ? null : _game.Player.Body;
            if (_rig.Viewer == null && _game.Camera?.Camera != null) _rig.Viewer = _game.Camera.Camera.transform;
        }

        private void Tick(float dt)
        {
            if (_stepShowT > 0f) _stepShowT -= dt;
            if (_overrideT > 0f) _overrideT -= dt;
            if (_lessonT > 0f) _lessonT -= dt;
            if (_cheerT > 0f) _cheerT -= dt;
            _rig.SetMode(_cheerT > 0f ? RigMode.Cheer : RigMode.Normal);
            _sinceProgress += dt;
            // lembrete: a cada 20 s sem progresso o balão do passo volta por 4 s
            if (_stepIcon.Length > 0 && _sinceProgress >= ReminderEveryS)
            {
                _sinceProgress = 0f;
                _stepShowT = ReminderShowS;
            }
            Refresh();
        }

        /// <summary>Decide o que o balão mostra e atualiza os sprites.</summary>
        private void Refresh()
        {
            string icon = "";
            var withDots = false;
            if (_lessonT > 0f && _lesson != null)
            {
                // Sequência sem texto: cada ícone um tempo, com um pio na troca.
                var step = Mathf.Min(_lesson.Length - 1, (int)((LessonStepS * _lesson.Length - _lessonT) / LessonStepS));
                icon = _lesson[step];
                if (icon != BalloonIcon) _game.Audio?.Play(Cue.BipeChirp, transform.position, 0.5f);
            }
            else if (_overrideT > 0f) icon = _override;
            else if (_stepShowT > 0f && _stepIcon.Length > 0) { icon = _stepIcon; withDots = _count > 1; }

            if (BalloonHeld) icon = "";
            var changed = icon != BalloonIcon;
            BalloonIcon = icon;
            if (_balloon == null) return;
            _balloon.gameObject.SetActive(icon.Length > 0);
            if (icon.Length == 0) return;

            if (changed) _icon.sprite = Icons.Get(icon);
            _icon.transform.localScale = Vector3.one * (IconSizeM / 1.28f);
            _icon.transform.localPosition = new Vector3(0f, withDots ? 0.04f : 0f, -0.001f);

            var shown = withDots ? Mathf.Min(_count, MaxDots) : 0;
            for (var i = 0; i < _dots.Count; i++)
            {
                var dot = _dots[i];
                dot.gameObject.SetActive(i < shown);
                if (i >= shown) continue;
                var x = (i - (shown - 1) * 0.5f) * DotSpacingM;
                dot.transform.localPosition = new Vector3(x, -BalloonSizeM * 0.5f + 0.07f, -0.001f);
                dot.color = i < _done ? DotDone : DotTodo;
            }
        }

        private void FaceCamera()
        {
            var cam = _game.Camera?.Camera;
            if (cam == null || _balloon == null || !_balloon.gameObject.activeSelf) return;
            _balloon.localPosition = new Vector3(0f, 0.3f + BalloonAboveHeadM, 0f);
            // Em tela (câmera de 3ª pessoa) o balão é preso à faixa livre do HUD: puxa pelo plano da câmera, na mesma distância.
            if (_game.Camera is not FirstPersonCamera)
            {
                var view = cam.WorldToViewportPoint(_balloon.position);
                if (view.z > 0f)
                {
                    var clamped = new Vector3(Mathf.Clamp(view.x, BalloonMinViewX, BalloonMaxViewX), Mathf.Min(view.y, BalloonMaxViewY), view.z);
                    _balloon.position = cam.ViewportToWorldPoint(clamped);
                }
            }
            var away = _balloon.position - cam.transform.position;
            if (away.sqrMagnitude > 0.0001f) _balloon.rotation = Quaternion.LookRotation(away);
            // A câmera da cena fica perto do Bipe: o balão de 0,5 m enchia a tela. Na cena ele tem tamanho constante na tela.
            var scale = 1f;
            if (Staged && cam.fieldOfView > 1f)
                scale = Mathf.Max(StagedBalloonMinScale, StagedBalloonScreen * 2f * away.magnitude * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / BalloonSizeM);
            _balloon.localScale = Vector3.one * scale;
        }
    }
}
