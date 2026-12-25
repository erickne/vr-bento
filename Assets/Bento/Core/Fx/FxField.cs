using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Campo de efeitos da raiz do nível (como o GlowField): guarda os emissores de tiro único (um por tipo, em
    /// espaço do mundo, sem GameObject por efeito), segura o teto de partículas vivas, deixa só os emissores
    /// contínuos mais perto da câmera soltarem tudo e congela tudo com Fx.Paused. Morre junto com a raiz.
    /// </summary>
    public sealed class FxField : MonoBehaviour
    {
        /// <summary>Tipos de tiro único que o campo sabe soltar.</summary>
        public enum Shot { Dust, Bits, BitsLight, BitsHeavy, BitsRise, Stars, Ring, Drops, Confetti }

        private const float PickEveryS = 0.25f;      // s entre duas escolhas de quem está perto
        private const float ResumeShare = 0.85f;     // passou do teto: só volta abaixo desta fração
        private static readonly int ShotCount = System.Enum.GetValues(typeof(Shot)).Length;
        /// <summary>Bege de poeira padrão (chão de terra).</summary>
        public static readonly Color Tan = new Color(0.86f, 0.78f, 0.64f, 0.8f);

        private readonly List<FxEmitter> _emitters = new List<FxEmitter>();
        private ParticleSystem[] _shots;
        private Transform _shotRoot;
        private GameContext _game;
        private float[] _dist = new float[16];
        private bool[] _near = new bool[16];
        private float _pick;
        private bool _paused;
        private bool _scene;                         // pausa de cena (GameContext.Pause): só os sinais param
        private bool _over;
        private Vector3 _wind = new Vector3(0.45f, 0f, 0.15f);

        /// <summary>Partículas vivas agora (contínuos e tiros), contadas no fim do último quadro e nos tiros deste.</summary>
        public int Live { get; private set; }
        /// <summary>Verdadeiro enquanto o teto está estourado (os enfeites param; sinais continuam).</summary>
        public bool OverBudget => _over;
        /// <summary>Emissores contínuos inscritos.</summary>
        public int Emitters => _emitters.Count;
        /// <summary>Emissores de tiro único já criados (o pool: no máximo um por tipo).</summary>
        public int Pooled { get { var n = 0; if (_shots != null) foreach (var s in _shots) if (s != null) n++; return n; } }
        /// <summary>Cor da poeira do chão deste nível (o diretor troca pelo tema).</summary>
        public Color DustTint = Tan;
        /// <summary>Vento do nível em m/s (fumaça, brasa e poeira no ar vão com ele).</summary>
        public Vector3 Wind
        {
            get => _wind;
            set { _wind = value; foreach (var e in _emitters) if (e != null) e.SetWind(_wind); }
        }

        /// <summary>O campo da raiz de t (criado se faltar). t nulo = nenhum.</summary>
        public static FxField For(Transform t)
        {
            if (t == null) return null;
            var root = t.root;
            var field = root.GetComponent<FxField>();
            return field != null ? field : root.gameObject.AddComponent<FxField>();
        }

        /// <summary>Liga o campo na raiz com a partida (a câmera decide quem está perto) e prepara o atlas.</summary>
        public static FxField Apply(GameContext game, Transform root)
        {
            var field = For(root);
            if (field == null) return null;
            field._game = game;
            _ = FxTextures.Atlas; // desenha o atlas agora, não no meio do pulo
            return field;
        }

        internal void Add(FxEmitter e)
        {
            if (e == null || _emitters.Contains(e)) return;
            _emitters.Add(e);
            e.SetWind(_wind);
            if (_paused && e.System != null) e.System.Pause(true);
        }

        internal void Remove(FxEmitter e) => _emitters.Remove(e);

        /// <summary>
        /// Solta uma partícula do tipo shot (posição e velocidade no mundo, tamanho em m, vida em s). Passou do teto,
        /// só passa se for sinal. Devolve falso se não soltou.
        /// </summary>
        public bool Emit(Shot shot, Vector3 position, Vector3 velocity, float size, float life, Color color, bool signal = false)
        {
            if (!signal && Live >= Fx.Budget) return false;
            var ps = ShotSystem(shot);
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = Mathf.Max(0.05f, life),
                startColor = color,
                rotation = Random.Range(0f, 360f),
                applyShapeToPosition = false,
            };
            ps.Emit(p, 1);
            Live++;
            return true;
        }

        /// <summary>Partículas que o pool consegue soltar agora sem passar do teto.</summary>
        public int Room => Mathf.Max(0, Fx.Budget - Live);

        // Um emissor por tipo, criado na primeira vez.
        private ParticleSystem ShotSystem(Shot shot)
        {
            if (_shots == null) _shots = new ParticleSystem[ShotCount];
            var i = (int)shot;
            if (_shots[i] != null) return _shots[i];
            if (_shotRoot == null)
            {
                _shotRoot = new GameObject("FxShots").transform;
                _shotRoot.SetParent(transform, false);
            }
            var ps = Fx.NewSystem("Shot" + shot, _shotRoot, Vector3.zero, 400);
            var main = ps.main;
            main.startLifetime = 1f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var rot = ps.rotationOverLifetime;
            switch (shot)
            {
                case Shot.Dust:
                    var damp = ps.limitVelocityOverLifetime;
                    damp.enabled = true;
                    damp.limit = 0f;
                    damp.dampen = 0.06f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.1f), new Keyframe(1f, 1.7f)));
                    col.color = Fx.Fade(1f, 0.08f, 0.3f);
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                    main.gravityModifier = -0.02f;
                    Fx.Style(ps, Fx.Look.Puff, true, false);
                    break;
                case Shot.Ring:
                    size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f, 0f, 2.4f), new Keyframe(1f, 1f, 0.2f, 0f)));
                    col.color = Fx.Fade(1f, 0.05f, 0.4f);
                    Fx.Style(ps, Fx.Look.Ring, false, false);
                    ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 3f;
                    break;
                case Shot.Stars:
                    main.gravityModifier = 6f / 9.81f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.45f, 0.5f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
                    col.color = Fx.Fade(1f, 0.05f, 0.75f);
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                    Fx.Style(ps, Fx.Look.Star, false, true, Fx.NoGround, 0.4f, 1.4f);
                    break;
                case Shot.Drops:
                    main.gravityModifier = 1f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.6f));
                    col.color = Fx.Fade(1f, 0.02f, 0.7f);
                    Fx.Style(ps, Fx.Look.Dot, true, false, Fx.NoGround, 0f, 1.15f);
                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.05f;
                    r.lengthScale = 1.3f;
                    break;
                case Shot.Confetti:
                    main.gravityModifier = 3f / 9.81f;
                    var air = ps.limitVelocityOverLifetime;
                    air.enabled = true;
                    air.limit = 1.2f;
                    air.dampen = 0.08f;
                    // Papel que vira no ar: a largura vai e volta.
                    size.separateAxes = true;
                    var flip = new AnimationCurve();
                    for (var k = 0; k <= 12; k++) flip.AddKey(k / 12f, k % 2 == 0 ? 1f : 0.15f);
                    size.x = new ParticleSystem.MinMaxCurve(1f, flip);
                    size.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
                    size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
                    col.color = Fx.Fade(1f, 0.02f, 0.8f);
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                    Fx.Style(ps, Fx.Look.Paper, true, false);
                    break;
                default:
                    // Pedacinhos (Burst): pontos macios que brilham, encolhem e caem com a gravidade do tipo.
                    main.gravityModifier = (shot == Shot.BitsLight ? 4f : shot == Shot.BitsHeavy ? 11f : shot == Shot.BitsRise ? -2f : 0f) / 9.81f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
                    col.color = Fx.Fade(1f, 0.02f, 0.6f);
                    Fx.Style(ps, Fx.Look.Dot, false, true, Fx.NoGround, 0.2f, 1.25f);
                    break;
            }
            ps.Play();
            if (_paused) ps.Pause(true);
            _shots[i] = ps;
            return ps;
        }

        /// <summary>O tiro de pedacinhos com a gravidade mais perto de gravity (m/s²; negativo sobe).</summary>
        public static Shot BitsFor(float gravity) =>
            gravity < -0.5f ? Shot.BitsRise : gravity < 2f ? Shot.Bits : gravity < 7.5f ? Shot.BitsLight : Shot.BitsHeavy;

        private void LateUpdate()
        {
            if (Fx.Paused != _paused)
            {
                SetPaused(Fx.Paused);
                if (!_paused && _scene) HoldSignals(true);
            }
            if (_paused) return;
            // Cena de história: fumaça e fogo seguem vivos (o mundo não morre), mas sinal de perigo congela
            // junto com a mecânica que ele anuncia (o gêiser parado não pode ficar avisando).
            var scene = _game != null && _game.Pause != null && _game.Pause.Active;
            if (scene != _scene) HoldSignals(scene);

            var live = 0;
            for (var i = _emitters.Count - 1; i >= 0; i--)
            {
                var e = _emitters[i];
                if (e == null || e.System == null) { _emitters.RemoveAt(i); continue; }
                live += e.System.particleCount;
            }
            if (_shots != null) foreach (var s in _shots) if (s != null) live += s.particleCount;
            Live = live;
            var budget = Fx.Budget;
            var wasOver = _over;
            _over = _over ? live >= budget * ResumeShare : live >= budget;

            _pick -= Time.deltaTime;
            if (_pick > 0f && wasOver == _over) return;
            _pick = PickEveryS;
            Pick();
        }

        // Só os NearEmitters contínuos mais perto da câmera soltam tudo; longe de CullM, para e some.
        private void Pick()
        {
            var n = _emitters.Count;
            if (_dist.Length < n) { _dist = new float[n * 2]; _near = new bool[n * 2]; }
            var eye = Eye(out var hasEye);
            for (var i = 0; i < n; i++)
            {
                _dist[i] = hasEye ? (_emitters[i].transform.position - eye).sqrMagnitude : 0f;
                _near[i] = false;
            }
            // Escolhe os k mais perto sem ordenar tudo (sem alocar).
            var k = hasEye ? Mathf.Min(Fx.NearEmitters, n) : n;
            var cull = Fx.CullM * Fx.CullM;
            for (var c = 0; c < k; c++)
            {
                var best = -1;
                for (var i = 0; i < n; i++)
                    if (!_near[i] && !_emitters[i].Signal && (best < 0 || _dist[i] < _dist[best])) best = i;
                if (best < 0 || _dist[best] > cull) break;
                _near[best] = true;
            }
            var rate = Fx.RateScale;
            for (var i = 0; i < n; i++)
            {
                var e = _emitters[i];
                var visible = _dist[i] <= cull * 1.4f;
                if (e.Signal) e.SetScale(Mathf.Max(Fx.SignalFloor, rate), true);
                else e.SetScale(_near[i] && !_over ? rate : 0f, visible);
            }
        }

        private Vector3 Eye(out bool has)
        {
            var cam = _game != null && _game.Camera != null ? _game.Camera.Camera : null;
            has = cam != null;
            return has ? cam.transform.position : Vector3.zero;
        }

        private void HoldSignals(bool hold)
        {
            _scene = hold;
            foreach (var e in _emitters)
                if (e != null && e.Signal && e.System != null) { if (hold) e.System.Pause(true); else e.System.Play(true); }
        }

        private void SetPaused(bool paused)
        {
            _paused = paused;
            foreach (var e in _emitters)
                if (e != null && e.System != null) { if (paused) e.System.Pause(true); else e.System.Play(true); }
            if (_shots != null)
                foreach (var s in _shots)
                    if (s != null) { if (paused) s.Pause(true); else s.Play(true); }
        }
    }
}
