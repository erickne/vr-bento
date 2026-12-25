using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Rastro do pé (cartão 110): a cada passo uma pegada que desbota (areia, neve, lama, cinza, doce, lua; grama só um
    /// leve amassado) e uma nuvenzinha do chão; correndo, poeira atrás; no pouso, na derrapada e na virada brusca, uma
    /// rajada e um risco. Cada chão tem a sua cara (poeira, pó de neve, respingo de lama, folhinhas, ondas na água).
    /// Usa o mesmo raio do som do passo e o pool de partículas do kit (respeita o teto e a qualidade).
    /// </summary>
    public sealed class FootFx : MonoBehaviour
    {
        private const float RunMps = 4.5f;            // m/s a partir de quando é corrida (poeira atrás)
        private const float RunEveryS = 0.25f;        // s entre duas nuvenzinhas do rastro da corrida
        private const float StandStillMps = 0.4f;     // abaixo disto não anda: não há passo
        private const float FootSideM = 0.13f;        // m do pé para o lado do eixo do corpo (só no pouso)
        // Bota do robô (a caixa do pé em PlayerAvatar.Leg: 0,16 x 0,25 m, centro 0,045 m à frente do tornozelo) e quanto dela
        // a sola desenhada ocupa do quadro (0,52 de largura por 0,8 de comprimento).
        private const float BootWidthM = 0.16f, BootLengthM = 0.25f, BootAheadM = 0.045f;
        private const float SoleWidthShare = 0.52f, SoleLengthShare = 0.8f;
        private const float RunPrintSize = 1.15f;     // correndo a marca é um pouco maior e mais funda
        private const float TurnMinMps = 3.2f;        // m/s: só vira "brusco" quem já vinha rápido
        private const float TurnDegrees = 80f;        // graus de mudança de direção que contam como virada brusca
        private const float TurnCoolS = 0.5f;         // s entre duas viradas que deixam marca
        private const float SkidEveryM = 0.75f;       // m entre dois riscos de uma escorregada
        private const float MinLandMps = 2.2f;        // m/s de queda a partir de quando o pouso levanta chão
        private const float HardLandMps = 7f;         // m/s: pouso forte, mais poeira e marca maior

        private GameContext _game;
        private Transform _fx;
        private Footprints _prints;
        private readonly Dictionary<int, SurfaceSense.Kind> _cache = new Dictionary<int, SurfaceSense.Kind>();
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private Ground _terrain = Ground.Grass;
        private Surface _place = Surface.Grass;
        private Color _top = new Color(0.4f, 0.65f, 0.3f);
        private float _runTimer, _turnCool;
        private PlayerAvatar _avatar;
        private Vector3 _lastVel;
        private Vector3 _skidAt = new Vector3(1e6f, 0f, 0f);

        /// <summary>As pegadas desta fase (os testes e a medida usam).</summary>
        public Footprints Prints => _prints;
        /// <summary>O chão do terreno do tema atual.</summary>
        public Ground Terrain => _terrain;
        /// <summary>Quantos passos já deixaram rastro (os testes contam).</summary>
        public int Steps { get; private set; }

        /// <summary>Cria o rastro sob fx (a raiz dos efeitos) e escuta pouso e escorregada.</summary>
        public static FootFx Create(GameContext game, Transform fx)
        {
            var go = new GameObject("FootFx");
            if (fx != null) go.transform.SetParent(fx, false);
            var foot = go.AddComponent<FootFx>();
            foot._game = game;
            foot._fx = fx;
            foot._prints = new Footprints(fx);
            foot._subs.Add(game.Events.Subscribe<ActionMove>(foot.OnAction));
            return foot;
        }

        /// <summary>Tema da fase: troca o chão do terreno e as cores, e apaga as marcas da fase anterior.</summary>
        public void SetTheme(string theme)
        {
            var def = ThemeRegistry.Get(theme);
            _terrain = FootGround.ForTheme(theme);
            _place = SurfaceSense.ForPlace(def.Ambience);
            _top = def.Look.Top;
            _cache.Clear();
            _prints.Clear();
        }

        /// <summary>
        /// Pouso: rajada do chão (e marcas dos dois pés se o chão marca). Devolve falso quando o rastro está desligado
        /// (qualidade 0): aí o diretor faz a poeira de sempre.
        /// </summary>
        public bool Land(PlayerLanded v)
        {
            if (Fx.Quality < 1) return false;
            var fall = Mathf.Abs(v.FallSpeed);
            if (fall < MinLandMps) return true;
            var f = SurfaceSense.Probe(v.Position, _place, _cache);
            var g = FootGround.Resolve(f, _terrain);
            if (g == Ground.None) return true;
            var strong = fall >= HardLandMps;
            if (g == Ground.Water) { Fx.Splash(_fx, f.Point, strong ? 0.5f : 0.3f); return true; }
            var yaw = YawOf(_game.Player);
            if (FootGround.Prints(g, f.Kind.Terrain))
            {
                var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                var size = strong ? 1.6f : 1.35f;
                for (var side = -1; side <= 1; side += 2)
                    _prints.Add(f.Point + right * side * FootSideM * 1.4f, f.Normal, yaw, BootWidthM / SoleWidthShare * size, BootLengthM / SoleLengthShare * size, FootGround.PrintColor(g, _top),
                        Mathf.Min(1f, FootGround.PrintAlpha(g) * 1.15f), FootGround.PrintSeconds(g), false, Time.time);
            }
            Ring(g, f.Point, strong ? 8 : 5, strong ? 2.6f : 1.8f, 1.2f);
            return true;
        }

        private void OnAction(ActionMove v)
        {
            if (v.Kind != "slide" || Fx.Quality < 1 || Fx.Paused) return;
            var p = _game.Player;
            if (p == null || p.Body == null || !p.Grounded) return;
            var flat = v.Position; flat.y = 0f;
            var last = _skidAt; last.y = 0f;
            if ((flat - last).magnitude < SkidEveryM) return;
            _skidAt = v.Position;
            var vel = p.Velocity; vel.y = 0f;
            Skid(v.Position, vel, 1f);
        }

        private void Update()
        {
            _prints.Tick(Time.time);
            var p = _game != null ? _game.Player : null;
            if (_avatar == null && p != null && p.Body != null)
            {
                _avatar = p.Body.GetComponentInChildren<PlayerAvatar>();
                if (_avatar != null) _avatar.FootDown += OnContact;
            }
            if (p == null || p.Body == null || Fx.Paused || Fx.Quality < 1 || p.Frozen || p.Held || !p.Grounded)
            {
                _runTimer = 0f; _lastVel = Vector3.zero;
                return;
            }
            var dt = Time.deltaTime;
            var vel = p.Velocity; vel.y = 0f;
            var speed = vel.magnitude;
            _turnCool -= dt;

            // Virada brusca em velocidade: rajada de lado e um risco curto.
            if (_lastVel.magnitude > TurnMinMps && speed > 1f && _turnCool <= 0f && Vector3.Angle(_lastVel, vel) > TurnDegrees)
            {
                _turnCool = TurnCoolS;
                Skid(p.Body.position, _lastVel, 0.7f);
            }
            _lastVel = vel;
            if (speed < StandStillMps) { _runTimer = 0f; return; }

            if (speed >= RunMps)
            {
                _runTimer -= dt;
                if (_runTimer <= 0f) { _runTimer = RunEveryS; RunPuff(p, vel); }
            }
            else _runTimer = 0f;
        }

        // O pé encostou (mesma fase da animação das pernas): a marca fica embaixo da bota, com o giro dela, e a nuvenzinha nasce ali.
        private void OnContact(PlayerAvatar.FootContact c)
        {
            var p = _game != null ? _game.Player : null;
            if (p == null || p.Body == null || Fx.Paused || Fx.Quality < 1 || p.Frozen || p.Held || !p.Grounded) return;
            var f = SurfaceSense.Probe(c.Ankle, _place, _cache);
            var g = FootGround.Resolve(f, _terrain);
            if (g == Ground.None) return;
            var running = c.Speed >= RunMps;
            var yaw = Mathf.Atan2(c.Forward.x, c.Forward.z) * Mathf.Rad2Deg;
            var at = f.Point + c.Forward * (BootAheadM * c.Scale);
            Steps++;
            if (FootGround.Prints(g, f.Kind.Terrain))
            {
                var size = c.Scale * (running ? RunPrintSize : 1f);
                var alpha = FootGround.PrintAlpha(g) * (running ? 1f : 0.85f);
                _prints.Add(at, f.Normal, yaw, BootWidthM / SoleWidthShare * size, BootLengthM / SoleLengthShare * size,
                    FootGround.PrintColor(g, _top), alpha, FootGround.PrintSeconds(g), false, Time.time);
            }
            // Os pés encostam umas 6 vezes por segundo: andando só o esquerdo levanta a nuvem.
            if (running || c.Side == 0)
            {
                var vel = p.Velocity; vel.y = 0f;
                Kick(g, f.Point, vel, running ? 1.6f : 0.8f);
            }
        }

        // Correndo: nuvenzinha de poeira atrás do pé, de tempos em tempos (o rastro maior; o passo já deu a sua).
        private void RunPuff(IPlayer p, Vector3 vel)
        {
            var feet = p.Body.position;
            var f = SurfaceSense.Probe(feet, _place, _cache);
            var g = FootGround.Resolve(f, _terrain);
            if (g == Ground.None || g == Ground.Water) { if (g == Ground.Water) Kick(g, f.Point, vel, 1.6f); return; }
            var field = FxField.For(_fx);
            var back = -vel.normalized;
            var tint = FootGround.PuffColor(g, _top);
            var size = g == Ground.Hard ? 0.34f : 0.5f;
            field.Emit(FxField.Shot.Dust, f.Point + back * 0.25f + Vector3.up * 0.1f, back * 0.5f + Vector3.up * 0.4f,
                size * UnityEngine.Random.Range(0.8f, 1.2f), UnityEngine.Random.Range(0.5f, 0.75f), tint);
        }

        // Rajada de um passo (power 1 = andando, 2 = correndo): o jeito de cada chão.
        private void Kick(Ground g, Vector3 at, Vector3 vel, float power)
        {
            var field = FxField.For(_fx);
            if (field == null) return;
            var back = vel.sqrMagnitude > 0.01f ? -vel.normalized : Vector3.back;
            var tint = FootGround.PuffColor(g, _top);
            tint.a *= power > 1.5f ? 0.75f : 0.5f;                 // andando a nuvem é discreta
            at += back * 0.22f;                                    // nasce um pouco atrás: não cobre a pegada
            var n = Mathf.Max(1, Mathf.RoundToInt(power * Fx.RateScale * 1.2f));
            switch (g)
            {
                case Ground.Snow:
                    // Pó de neve: nuvem branca que sobe e flocos soltos que caem devagar.
                    field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.06f, back * 0.3f + Vector3.up * 0.6f, 0.22f * power + 0.1f, 0.7f, tint);
                    for (var i = 0; i < n + 1; i++)
                        field.Emit(FxField.Shot.BitsLight, at + Vector3.up * 0.1f, Spray(back, 1.2f * power, 1.4f), UnityEngine.Random.Range(0.05f, 0.09f), 0.7f, Color.white);
                    break;
                case Ground.Mud:
                    // Respingo escuro: gotas de lama que voltam ao chão e uma nuvem baixa.
                    field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.05f, back * 0.2f + Vector3.up * 0.3f, 0.2f * power + 0.08f, 0.5f, tint);
                    for (var i = 0; i < n + 1; i++)
                        field.Emit(FxField.Shot.Drops, at + Vector3.up * 0.05f, Spray(back, 1.5f * power, 2.2f), UnityEngine.Random.Range(0.07f, 0.12f), 0.6f, new Color(0.30f, 0.21f, 0.13f, 0.95f));
                    break;
                case Ground.Grass:
                    // Folhinhas e capim: pedaços verdes que saltam e caem.
                    for (var i = 0; i < n + 1; i++)
                        field.Emit(FxField.Shot.Drops, at + Vector3.up * 0.05f, Spray(back, 1.0f * power, 2.0f),
                            UnityEngine.Random.Range(0.07f, 0.11f), 0.65f, Color.Lerp(new Color(0.34f, 0.62f, 0.2f), new Color(0.7f, 0.82f, 0.3f), UnityEngine.Random.value));
                    if (power > 1.5f) field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.05f, back * 0.3f + Vector3.up * 0.3f, 0.26f, 0.5f, tint);
                    break;
                case Ground.Water:
                    // Marolinha no raso e gotinhas.
                    field.Emit(FxField.Shot.Ring, at + Vector3.up * 0.03f, Vector3.zero, 0.9f * power, 0.7f, new Color(1f, 1f, 1f, 0.7f));
                    for (var i = 0; i < n + 1; i++)
                        field.Emit(FxField.Shot.Drops, at + Vector3.up * 0.03f, Spray(back, 0.8f, 2.6f), UnityEngine.Random.Range(0.06f, 0.1f), 0.6f, new Color(0.85f, 0.95f, 1f, 0.95f));
                    break;
                case Ground.Moon:
                    // Gravidade baixa: poeira lenta que sobe e demora a cair.
                    field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.05f, back * 0.2f + Vector3.up * 0.7f, 0.26f * power + 0.1f, 1.1f, tint);
                    break;
                case Ground.Hard:
                    if (power > 1.5f) field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.05f, back * 0.3f + Vector3.up * 0.25f, 0.2f, 0.4f, tint);
                    break;
                default:
                    // Areia, cinza e doce: nuvenzinha do tom do chão.
                    field.Emit(FxField.Shot.Dust, at + Vector3.up * 0.05f, back * 0.35f + Vector3.up * 0.45f, 0.22f * power + 0.1f, 0.65f, tint);
                    if (power > 1.5f) field.Emit(FxField.Shot.Dust, at + back * 0.15f + Vector3.up * 0.08f, back * 0.6f + Vector3.up * 0.3f, 0.3f, 0.7f, tint);
                    break;
            }
        }

        // Anel de poeira em volta de at (pouso): count nuvenzinhas que saem para os lados.
        private void Ring(Ground g, Vector3 at, int count, float speed, float size)
        {
            var field = FxField.For(_fx);
            if (field == null) return;
            var tint = FootGround.PuffColor(g, _top);
            var n = Mathf.Max(2, Mathf.RoundToInt(count * Mathf.Max(0.5f, Fx.RateScale)));
            var start = UnityEngine.Random.value * Mathf.PI * 2f;
            for (var i = 0; i < n; i++)
            {
                var a = start + i * Mathf.PI * 2f / n;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var small = g == Ground.Hard ? 0.7f : 1f;
                var shot = g == Ground.Mud ? FxField.Shot.Drops : g == Ground.Snow && i % 2 == 0 ? FxField.Shot.BitsLight : FxField.Shot.Dust;
                if (shot == FxField.Shot.Dust)
                    field.Emit(shot, at + dir * 0.15f + Vector3.up * 0.06f, dir * speed + Vector3.up * (g == Ground.Moon ? 1.2f : 0.3f), 0.3f * size * small, g == Ground.Moon ? 1.2f : 0.6f, tint);
                else
                    field.Emit(shot, at + dir * 0.15f + Vector3.up * 0.06f, dir * speed + Vector3.up * 1.6f, 0.08f, 0.6f, g == Ground.Mud ? new Color(0.3f, 0.21f, 0.13f, 0.95f) : Color.white);
            }
        }

        // Risco de derrapada na direção de dir mais uma rajada de lado (escorregada e virada brusca).
        private void Skid(Vector3 at, Vector3 dir, float strength)
        {
            var f = SurfaceSense.Probe(at, _place, _cache);
            var g = FootGround.Resolve(f, _terrain);
            if (g == Ground.None) return;
            dir.y = 0f;
            var yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : YawOf(_game.Player);
            if (FootGround.Prints(g, f.Kind.Terrain) && g != Ground.Grass)
                _prints.Add(f.Point, f.Normal, yaw, 0.95f, 1.3f * strength + 0.5f, FootGround.PrintColor(g, _top), FootGround.PrintAlpha(g) * 0.9f, FootGround.PrintSeconds(g), true, Time.time);
            Ring(g, f.Point, 4, 1.6f * strength, 0.9f);
        }

        // Para onde o corpo olha, em graus (a pegada vira junto).
        private static float YawOf(IPlayer p) => p != null && p.Body != null ? p.Body.eulerAngles.y : 0f;

        // Velocidade de um respingo: para trás e para cima, com um pouco de abertura.
        private static Vector3 Spray(Vector3 back, float side, float up) =>
            back * UnityEngine.Random.Range(0.2f, 0.8f) * side + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)) * 0.4f * side
            + Vector3.up * UnityEngine.Random.Range(0.5f, 1f) * up;

        private void OnDestroy()
        {
            if (_avatar != null) _avatar.FootDown -= OnContact;
            foreach (var s in _subs) s.Dispose();
            _subs.Clear();
            _prints?.Destroy();
        }
    }
}
