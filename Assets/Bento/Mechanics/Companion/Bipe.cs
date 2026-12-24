using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>O Bipe, robô companheiro: voa ao lado da criança e mostra num balão com ícone o que fazer agora.</summary>
    public sealed class Bipe : MonoBehaviour
    {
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
        private const float IconSizeM = 0.3f;
        private const float DotSizeM = 0.06f;
        private const float DotSpacingM = 0.09f;
        private const int MaxDots = 8;
        private const float StepShowS = 6f;
        private const float OverrideShowS = 3f;
        private const float ReminderEveryS = 20f;
        private const float ReminderShowS = 4f;
        private const int BackdropPx = 64;
        private const float BackdropPixelsPerUnit = 128f; // 64 px = 0,5 m

        private static readonly Color BodyColor = new Color(0.55f, 0.82f, 1f);
        private static readonly Color EyeColor = new Color(0f, 0.9f, 0.95f);
        private static readonly Color DotDone = new Color(0.2f, 0.75f, 0.3f);
        private static readonly Color DotTodo = new Color(0.6f, 0.6f, 0.6f);

        private static Sprite _backdrop;
        private static Material _spriteMaterial;

        private GameContext _game;
        private Transform _visual;      // parte que gira, balança e olha para a criança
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

        /// <summary>Nome do ícone no balão agora; vazio quando escondido.</summary>
        public string BalloonIcon { get; private set; } = "";
        /// <summary>O balão está aparecendo.</summary>
        public bool BalloonVisible => BalloonIcon.Length > 0;
        /// <summary>Quantas piruetas o Bipe já deu (para testes).</summary>
        public int Spins { get; private set; }
        /// <summary>Está dançando junto com a criança.</summary>
        public bool Dancing { get; private set; }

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
            bipe.Listen();
            if (game.Player != null) go.transform.position = bipe.TargetPosition();
            return bipe;
        }

        private void Build()
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            Art.Part(PrimitiveType.Sphere, _visual, Vector3.zero, new Vector3(0.5f, 0.32f, 0.5f), BodyColor);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.24f, 0f), Vector3.one * 0.3f, Color.white);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(-0.07f, 0.26f, 0.12f), Vector3.one * 0.07f, EyeColor);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0.07f, 0.26f, 0.12f), Vector3.one * 0.07f, EyeColor);
            Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(0f, 0.44f, 0f), new Vector3(0.02f, 0.08f, 0.02f), Color.gray);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.53f, 0f), Vector3.one * 0.06f, Color.red);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(-0.28f, -0.02f, 0f), new Vector3(0.1f, 0.1f, 0.1f), BodyColor);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0.28f, -0.02f, 0f), new Vector3(0.1f, 0.1f, 0.1f), BodyColor);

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
                Refresh();
            }));
            _subs.Add(events.Subscribe<MissionCompleted>(e => ShowOverride("star")));
            _subs.Add(events.Subscribe<CreatureEscaped>(e => ShowOverride("bubble")));
            _subs.Add(events.Subscribe<Signal>(e => { if (e.Name == "workshop_need") ShowOverride("nut"); }));
        }

        private void ShowOverride(string icon)
        {
            _override = icon;
            _overrideT = OverrideShowS;
            Refresh();
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        /// <summary>Onde o Bipe quer estar agora, em relação à criança e à frente da câmera.</summary>
        private Vector3 TargetPosition()
        {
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

            var look = _game.Player.Center - transform.position;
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
        }

        private void Tick(float dt)
        {
            if (_stepShowT > 0f) _stepShowT -= dt;
            if (_overrideT > 0f) _overrideT -= dt;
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
            if (_overrideT > 0f) icon = _override;
            else if (_stepShowT > 0f && _stepIcon.Length > 0) { icon = _stepIcon; withDots = _count > 1; }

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
            var away = _balloon.position - cam.transform.position;
            if (away.sqrMagnitude > 0.0001f) _balloon.rotation = Quaternion.LookRotation(away);
        }
    }
}
