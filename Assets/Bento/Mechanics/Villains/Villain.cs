using System;
using System.Collections.Generic;
using System.Globalization;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum VillainState { Idle, Chase, Stunned, Return, Captured }

    /// <summary>Movimento simples rente ao chão, sem navegação, compartilhado por Villain e Thief.</summary>
    internal static class VillainMotion
    {
        public const float MaxStepM = 0.6f;            // maior degrau que sobe ou desce
        private const float TurnRateLerp = 10f;        // por segundo
        // Área de trabalho do raycast (não é estado de jogo).
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[16];

        /// <summary>Chão perto de at, de upM acima até downM abaixo de refY. Ignora gatilhos, bichos, bolhas e a criança.</summary>
        public static bool TryGround(Vector3 at, float refY, float upM, float downM, Transform ignore, out float y)
        {
            var from = new Vector3(at.x, refY + upM, at.z);
            var count = Physics.RaycastNonAlloc(from, Vector3.down, HitBuffer, upM + downM,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var bestY = refY;
            for (var i = 0; i < count; i++)
            {
                var hit = HitBuffer[i];
                if (hit.distance >= best) continue;
                var c = hit.collider;
                if (c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null) continue;
                if (ignore != null && c.transform.IsChildOf(ignore)) continue;
                best = hit.distance;
                bestY = hit.point.y;
            }
            y = bestY;
            return best < float.MaxValue;
        }

        /// <summary>
        /// Anda até next, virando para dir. O corpo (uma cápsula de radius e height) varre o caminho antes: parede na
        /// frente escorrega ao longo dela; caminho fechado ou sem chão firme dentro do degrau máximo: falso, fica parado.
        /// Vale para todo mundo que anda (vilões, ladrão, empurrão do golpe e das armas): é o único lugar que move rente ao chão.
        /// </summary>
        public static bool TryStep(Transform t, Vector3 next, Vector3 dir, float dt, Transform ignore,
            float radius = BodyRadiusM, float height = BodyHeightM) =>
            TryStep(t, next, dir, dt, ignore, out _, radius, height);

        /// <summary>Como TryStep; wall diz se parou numa parede (e não numa beirada sem chão).</summary>
        public static bool TryStep(Transform t, Vector3 next, Vector3 dir, float dt, Transform ignore, out bool wall,
            float radius = BodyRadiusM, float height = BodyHeightM)
        {
            wall = false;
            if (dir.sqrMagnitude > 0.0001f)
            {
                var look = Quaternion.LookRotation(dir, Vector3.up);
                t.rotation = Quaternion.Slerp(t.rotation, look, 1f - Mathf.Exp(-TurnRateLerp * dt));
            }
            var here = t.position;
            var move = Planar(next - here);
            if (!Sweep(here, ref move, radius, height, ignore, t)) { wall = true; return false; }
            next = here + move;
            if (!TryGround(next, here.y, MaxStepM, MaxStepM, ignore, out var y)) return false;
            next.y = y;
            t.position = next;
            return true;
        }

        public const float BodyRadiusM = 0.4f;         // corpo padrão (largura de uma criança grande)
        public const float MaxBodyRadiusM = 1f;        // os gigantes também passam numa porta larga
        public const float BodyHeightM = 1.5f;
        private const float MaxCheckHeightM = 2.2f;    // acima disto não procura teto (os grandes passam sob a verga)
        private const float SkinM = 0.05f;             // folga da parede
        private const float MinSlide = 0.15f;          // escorregar menos que isto do passo é estar travado
        private static readonly RaycastHit[] SweepBuffer = new RaycastHit[16];
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        /// <summary>
        /// Cabe o corpo em here + move? Varre a cápsula (acima do degrau) e confere o destino. Bateu: tenta escorregar
        /// ao longo da parede (move vira o resto). Falso se não dá para ir a lugar nenhum.
        /// </summary>
        public static bool Sweep(Vector3 here, ref Vector3 move, float radius, float height, Transform ignore, Transform self)
        {
            if (move.sqrMagnitude < 1e-12f) return true;   // quadros curtos (sem tela) dão passos de décimos de milímetro: conferir mesmo assim
            radius = Mathf.Clamp(radius, 0.1f, MaxBodyRadiusM);
            var lowY = MaxStepM + radius;
            var highY = Mathf.Max(lowY + 0.05f, Mathf.Min(height, MaxCheckHeightM) - radius);
            var a = here + Vector3.up * lowY;
            var b = here + Vector3.up * highY;
            if (Free(a, b, radius, move, ignore, self, out var normal)) return true;
            var n = Planar(normal);
            if (n.sqrMagnitude < 0.0001f) return false;
            n.Normalize();
            var slide = move - n * Vector3.Dot(move, n);
            if (slide.magnitude < move.magnitude * MinSlide) return false;
            if (!Free(a, b, radius, slide, ignore, self, out _)) return false;
            move = slide;
            return true;
        }

        // A cápsula vai de a/b até a+move/b+move sem bater, e cabe lá no fim? normal: de onde veio a batida.
        private static bool Free(Vector3 a, Vector3 b, float r, Vector3 move, Transform ignore, Transform self, out Vector3 normal)
        {
            normal = Vector3.zero;
            var dist = move.magnitude;
            var dir = move / dist;
            var count = Physics.CapsuleCastNonAlloc(a, b, r, dir, SweepBuffer, dist + SkinM,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var h = SweepBuffer[i];
                if (Skip(h.collider, ignore, self) || h.distance <= 0f) continue;   // distância 0: já encostado (o teste do fim decide)
                normal = h.normal;
                return false;
            }
            // Destino: um raio que nasce dentro de uma parede não a vê; a cápsula no fim vê.
            var mid = (a + b) * 0.5f;
            count = Physics.OverlapCapsuleNonAlloc(a + move, b + move, r, OverlapBuffer,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = OverlapBuffer[i];
                if (Skip(c, ignore, self)) continue;
                var from = Closest(c, mid);
                var to = Closest(c, mid + move);
                // Já estava encostado ou preso dentro (empurrado por alguém): deixa se afastar, nunca entrar mais.
                var dFrom = (mid - from).magnitude;
                var dTo = (mid + move - to).magnitude;
                if (dFrom <= r + SkinM && (dTo > dFrom + 0.001f || (dFrom > 0.01f && dTo >= dFrom - 0.001f))) continue;
                var away = Planar(mid + move - to);
                normal = away.sqrMagnitude > 0.0001f ? away : -dir;
                return false;
            }
            return true;
        }

        // Ponto do colisor mais perto de p (malha côncava: a caixa dela, que é o que dá para medir).
        private static Vector3 Closest(Collider c, Vector3 p) =>
            c is MeshCollider m && !m.convex ? c.bounds.ClosestPoint(p) : c.ClosestPoint(p);

        private static bool Skip(Collider c, Transform ignore, Transform self) =>
            (ignore != null && c.transform.IsChildOf(ignore)) || (self != null && c.transform.IsChildOf(self))
            || c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null;

        public const float FlyRadiusM = 0.4f;          // corpo de quem voa
        private const float FlyCenterM = 0.5f;         // centro do corpo acima do pé de quem voa
        private const float FloorNormalY = 0.7f;       // batida de cima para baixo é chão: pousar pode

        /// <summary>
        /// Voa delta, com o corpo (esfera) varrendo o caminho: parede e teto não deixam passar (escorrega ao longo),
        /// chão pode (os voadores descem até ele de propósito). Falso se ficou parado.
        /// </summary>
        public static bool Fly(Transform t, Vector3 delta, Transform ignore, float radius = FlyRadiusM)
        {
            if (delta.sqrMagnitude < 1e-12f) return true;
            var center = t.position + Vector3.up * FlyCenterM;
            if (!FlyHit(center, delta, radius, ignore, t, out var n)) { t.position += delta; return true; }
            var slide = delta - n * Vector3.Dot(delta, n);
            if (slide.magnitude < delta.magnitude * MinSlide || FlyHit(center, slide, radius, ignore, t, out _)) return false;
            t.position += slide;
            return true;
        }

        private static bool FlyHit(Vector3 center, Vector3 delta, float r, Transform ignore, Transform self, out Vector3 normal)
        {
            normal = Vector3.zero;
            var dist = delta.magnitude;
            var count = Physics.SphereCastNonAlloc(center, r, delta / dist, SweepBuffer, dist + SkinM,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var h = SweepBuffer[i];
                if (Skip(h.collider, ignore, self) || h.distance <= 0f || h.normal.y > FloorNormalY) continue;
                normal = h.normal;
                return true;
            }
            return false;
        }

        public static Vector3 Planar(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Lê "x,z" em metros. Falso se o texto não tem dois números.</summary>
        public static bool TryParsePoint(string text, out Vector3 offset)
        {
            offset = Vector3.zero;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Split(',');
            if (parts.Length != 2 ||
                !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var z)) return false;
            offset = new Vector3(x, 0f, z);
            return true;
        }
    }

    /// <summary>
    /// Vilão de pega-pega ("chaser" e "patrol"): vê a criança, avisa com um "!", corre atrás e,
    /// se pega, ela volta ao ponto seguro e perde até 3 porcas. Ninguém se machuca. Bolha ou barrigada o atordoam.
    /// </summary>
    public sealed class Villain : MechanicBehaviour, IBubbleTarget, INetPiece, IToyTarget
    {
        /// <summary>Raio e altura (m) da bola que faz sombra nas luzes de ponto.</summary>
        private const float ShadowRadiusM = 0.8f, ShadowHeightM = 0.9f;

        // Ajuste (padrões dos argumentos)
        private const float DefaultSpeedMps = 4.2f;
        private const float DefaultSightM = 9f;
        private const float DefaultLeashM = 18f;
        private const float PatrolSpeedMps = 2f;
        private const float ReturnSpeedMps = 2.5f;
        // Visão e pega
        private const float SightHeightM = 3f;           // diferença máxima de altura para ver a criança
        private const float GiveUpFactor = 1.5f;         // desiste fora de sight * isto
        private const float CatchRadiusM = 0.9f;
        private const float CatchHeightM = 1.5f;
        private const int NutsLostMax = 3;
        // Aviso
        private const float WarnS = 0.6f;
        private const float WarnBobM = 0.08f;
        private const float WarnBobHz = 6f;
        // Atordoamento
        private const float BubbleStunS = 4f;
        private const float PoundStunS = 2f;
        private const float PoundRadiusM = 2.5f;
        private const float StunHoverM = 0.3f;
        private const float StunHoverLerp = 8f;          // por segundo
        private const float BubbleDiameterM = 1.8f;
        private const float BubbleCenterM = 0.9f;
        private const float BubbleHitCenterM = 0.9f;
        // Outros
        private const float HomeArriveM = 0.3f;
        private const float AwayFromHomeM = 0.5f;
        private const float CalmAfterReturnS = 1.5f;     // folga depois de voltar para casa
        private const float FireScanS = 0.25f;           // de quanto em quanto tempo procura fogueiras
        private const string NutKind = "nut";
        private const string VillainKind = "villain";     // vale para metas "collect:villain"
        private const float HitStunS = 2f;               // atordoado depois de um golpe que não bastou
        private const float StompRadiusM = 1.0f;         // distância no chão para o pisão valer
        private const float StompAboveM = 0.5f;          // quanto abaixo do topo os pés ainda contam como "em cima"
        private const float StompFallMps = 1f;           // a criança precisa estar caindo
        private const float StompBounceMps = 9f;         // quique depois do pisão
        private const float ShrinkS = 0.6f;              // tempo encolhendo até a mochila

        private string _look;
        private float _speed;
        private float _sight;
        private float _leash;
        private Vector3 _home;
        private readonly List<Vector3> _path = new List<Vector3>();
        private int _pathIndex;
        private Transform _visual;
        private VillainLook _body;
        private GameObject _bubble;
        private Transform _mark;
        private float _stun;
        private float _warn;
        private bool _warning;
        private float _calm;
        private float _hover;
        private float _fireClock;
        private Health _health;
        private HealthView _healthView;
        private BaddieVoice _voice;
        private float _shrink;
        private Vector3 _shrinkFrom;
        private IDisposable _poundSub;
        private readonly List<Campfire> _fires = new List<Campfire>();
        // Movimentos novos (cartão 61): só existem se a fase pedir jump, superjump, sprint ou shoot.
        private MoveKit _moves;
        private Fairness _fair;
        private readonly DanceWatch _dance = new DanceWatch();

        public VillainState State { get; private set; } = VillainState.Idle;
        /// <summary>Índice do ponto da ronda para onde ele anda (0 se não há ronda).</summary>
        public int PatrolTarget => _pathIndex;
        /// <summary>Onde ele mora.</summary>
        public Vector3 Home => _home;
        /// <summary>Os movimentos especiais pedidos pela fase (null se nenhum: o vilão de sempre).</summary>
        public MoveKit Kit => _moves;
        /// <summary>Verdadeiro durante o aviso "!" antes de correr.</summary>
        public bool Warning => _warning;

        public Vector3 BubbleCenter => transform.position + Vector3.up * BubbleHitCenterM;
        public bool CanBeBubbled => State != VillainState.Captured;
        /// <summary>Golpes (pisão ou bolha) que ainda faltam para ele ir para a mochila.</summary>
        public int HitsLeft => _health.Left;
        /// <summary>Vida e bolinhas de vida (para testes e para quem conta golpes).</summary>
        public HealthView HealthView => _healthView;

        public override bool Answers(string goal) => State != VillainState.Captured && goal == "collect:" + VillainKind;

        /// <summary>Verdadeiro enquanto está parado olhando a criança dançar.</summary>
        public bool Distracted => _dance.Watching;

        // ---------- Armas de brinquedo: o efeito mora no ToyStatus (ele desliga o vilão enquanto dura) ----------

        public Vector3 ToyCenter => BubbleCenter;
        public bool CanBeHit => State != VillainState.Captured;
        public string ToyKind => VillainKind;
        public float ToyPower(string tool, float tablePower) => tablePower;
        public void OnToyHit(ToyHit hit) => ToyStatus.On(this).Apply(hit);

        protected override void OnInit(Params args)
        {
            _look = args.GetString("look", "deer").ToLowerInvariant();
            // Faz sombra nas tochas e fogueiras por perto (cartão 79).
            LightBlocker.Attach(transform, ShadowRadiusM, ShadowHeightM);
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", DefaultSpeedMps));
            // No difícil os vilões correm mais (a dificuldade do perfil chega pelo inventário).
            _speed *= Difficulty.VillainSpeed((DifficultyLevel)Mathf.Clamp(Game.Inventory.Get(Difficulty.SaveKind), 0, 2));
            _sight = Mathf.Max(0.5f, args.GetFloat("sight", DefaultSightM));
            _leash = Mathf.Max(0.5f, args.GetFloat("leash", DefaultLeashM));
            // Vida: pedido do dono (cartão 61), vários golpes por vilão; "hp=" na fase manda.
            _health = Health.From(args, BaddieSize.Normal, Game);
            // Antes do raycast: força a pose atual do chão recém-criado.
            Physics.SyncTransforms();
            if (VillainMotion.TryGround(transform.position, transform.position.y, 3f, 1f, null, out var y))
                transform.position = new Vector3(transform.position.x, y, transform.position.z);
            _home = transform.position;
            foreach (var text in args.GetString("path").Split('|'))
                if (VillainMotion.TryParsePoint(text, out var offset)) _path.Add(_home + offset);

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            var bodyParent = new GameObject("Body").transform;   // o que pisca no golpe
            bodyParent.SetParent(_visual, false);
            var blink = bodyParent;
            Transform pose = null;
            if (MoveKit.Wanted(args))
            {
                pose = new GameObject("Pose").transform;
                pose.SetParent(blink, false);
                bodyParent = pose;
            }
            _body = VillainLook.Build(bodyParent, _look);
            _bubble = SoapBubble.Build(_visual, BubbleDiameterM, BubbleCenterM);
            _bubble.SetActive(false);
            BuildMark();
            _healthView = new HealthView(Game, transform, blink, _health, _body.HeightM, false);
            _voice = new BaddieVoice(Game, transform, "chaser", false);
            _poundSub = Game.Events.Subscribe<ActionMove>(OnActionMove);
            if (pose != null)
            {
                _fair = new Fairness(Game);
                _moves = MoveKit.FromArgs(args, Game, transform, pose, _body.HeightM, _fair, _look, () => { if (!Player.Frozen) Catch(); });
            }
        }

        private void OnDestroy()
        {
            _poundSub?.Dispose();
            _moves?.Dispose();
            _fair?.Dispose();
        }

        private void BuildMark()
        {
            _mark = new GameObject("Alert").transform;
            _mark.SetParent(transform, false);
            _mark.localPosition = new Vector3(0f, _body.HeightM + 0.45f, 0f);
            var yellow = new Color(1f, 0.9f, 0.1f);
            Art.Part(PrimitiveType.Capsule, _mark, new Vector3(0f, 0.15f, 0f), new Vector3(0.14f, 0.18f, 0.14f), yellow);
            Art.Part(PrimitiveType.Sphere, _mark, Vector3.zero, Vector3.one * 0.15f, yellow);
            _mark.gameObject.SetActive(false);
        }

        // ---------- Bolha e barrigada ----------

        /// <summary>A bolha da criança acertou: conta como um golpe.</summary>
        public void OnBubbleHit()
        {
            Game.Audio.Play(Cue.BubbleCatch, transform.position);
            Hit(BubbleStunS);
        }

        private void OnActionMove(ActionMove move)
        {
            if (move.Kind != "pound" || State == VillainState.Captured) return;
            if (Vector3.Distance(move.Position, transform.position) <= PoundRadiusM) Hit(PoundStunS);
        }

        // Um golpe: se era o último, encolhe e vai para a mochila; senão fica atordoado.
        private void Hit(float stunSeconds)
        {
            if (State == VillainState.Captured) return;
            _moves?.Cancel();
            if (!_health.Take())
            {
                Stun(stunSeconds);
                _healthView.Hurt(Player.Body.position);
                _voice.Hit();
                return;
            }
            _healthView.Hide();
            _voice.Defeat();
            State = VillainState.Captured;
            _shrink = 0f;
            _shrinkFrom = transform.position;
            CancelWarning();
            _body.SetEyesClosed(true);
            _bubble.SetActive(true);
            Game.Audio.Play(Cue.PowerUp, transform.position);
        }

        // Pisão: a criança caindo em cima da cabeça dele. Dá um quique para cima.
        private bool Stomped()
        {
            if (Player.Grounded || Player.Velocity.y > -StompFallMps) return false;
            var feet = Player.Body.position;
            if (VillainMotion.Planar(feet - transform.position).magnitude > StompRadiusM) return false;
            var top = transform.position.y + _body.HeightM;
            if (feet.y < top - StompAboveM || feet.y > top + StompAboveM) return false;
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, StompBounceMps, v.z));
            Hit(HitStunS);
            return true;
        }

        // Encolhe voando até as costas da criança, some e entra na conta da mochila.
        private void UpdateCaptured(float dt)
        {
            _shrink += dt / ShrinkS;
            var t = Mathf.Clamp01(_shrink);
            var pack = Player.Center - Player.Body.forward * 0.3f;
            transform.position = Vector3.Lerp(_shrinkFrom, pack, t * t);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.08f, t);
            if (t < 1f) return;
            Game.Events.Publish(new VillainCaptured { Look = _look, Position = pack });
            Game.Events.Publish(new Collected { Kind = VillainKind, Amount = 1, Position = pack });
            Game.Inventory.Add(VillainKind + ":" + _look, 1);
            Destroy(gameObject);
        }

        /// <summary>O amigo venceu este vilão no aparelho dele: aqui ele vai direto para a mochila.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (action.Action != "villain" || State == VillainState.Captured) return false;
            State = VillainState.Captured;
            CancelWarning();
            var at = transform.position;
            Game.Events.Publish(new VillainCaptured { Look = _look, Position = at });
            Game.Events.Publish(new Collected { Kind = VillainKind, Amount = 1, Position = at });
            Game.Inventory.Add(VillainKind + ":" + _look, 1);
            Destroy(gameObject);
            return true;
        }

        public bool Owns(string action, string arg) => false;

        private void Stun(float seconds)
        {
            if (State == VillainState.Stunned) { _stun = Mathf.Max(_stun, seconds); return; }
            State = VillainState.Stunned;
            _stun = seconds;
            CancelWarning();
            _body.SetEyesClosed(true);
            _bubble.SetActive(true);
        }

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            if (Player == null) return;
            var dt = Time.deltaTime;
            RefreshFires(dt);
            _calm -= dt;
            if (State == VillainState.Captured) { UpdateCaptured(dt); return; }
            _healthView.Tick(dt, Player.Body);
            _voice.Tick(dt, State != VillainState.Stunned);
            if (Stomped()) return;
            if (WatchDance(dt)) return;
            var busy = false;
            if (_moves != null && State != VillainState.Stunned)
            {
                _fair.Tick(dt);
                _moves.Tick(dt, State == VillainState.Chase);
                busy = _moves.Busy;
            }
            if (!busy)
            {
                switch (State)
                {
                    case VillainState.Idle: UpdateIdle(dt); break;
                    case VillainState.Chase: UpdateChase(dt); break;
                    case VillainState.Stunned: UpdateStunned(dt); break;
                    default: UpdateReturn(dt); break;
                }
            }
            if (_moves != null) _mark.gameObject.SetActive(_warning || (_moves.Warning && State != VillainState.Captured));
            _body.LookAt(_warning || State == VillainState.Chase ? Player.Body : null);
            var hoverGoal = State == VillainState.Stunned ? StunHoverM : 0f;
            _hover = Mathf.Lerp(_hover, hoverGoal, 1f - Mathf.Exp(-StunHoverLerp * dt));
            _visual.localPosition = new Vector3(0f, _hover, 0f);
            if (_warning) _mark.localPosition = new Vector3(0f, _body.HeightM + 0.45f + Mathf.Abs(Mathf.Sin(Time.time * WarnBobHz)) * WarnBobM, 0f);
        }

        // Dancinha perto: para e olha (com teto de tempo); quem está tonto ou voltando para casa nem liga.
        private bool WatchDance(float dt)
        {
            var cares = State == VillainState.Idle || State == VillainState.Chase;
            var to = Player.Body.position - transform.position;
            if (!_dance.Tick(DanceWatch.Dancing(Player), VillainMotion.Planar(to).magnitude, to.y, dt, cares)) return false;
            _moves?.Cancel();
            CancelWarning();
            if (State == VillainState.Chase) State = VillainState.Idle;
            Face(to, dt);
            return true;
        }

        private void UpdateIdle(float dt)
        {
            var sees = _calm <= 0f && Sees();
            if (sees && !_warning) StartWarning();
            else if (!sees && _warning) CancelWarning();

            if (_warning)
            {
                _warn -= dt;
                Face(Player.Body.position - transform.position, dt);
                if (_warn <= 0f)
                {
                    CancelWarning();
                    State = VillainState.Chase;
                }
                return;
            }
            if (_path.Count > 0) Patrol(dt);
            else if (VillainMotion.Planar(transform.position - _home).magnitude > AwayFromHomeM) State = VillainState.Return;
        }

        private void Patrol(float dt)
        {
            var to = VillainMotion.Planar(_path[_pathIndex] - transform.position);
            if (to.magnitude < HomeArriveM) { _pathIndex = (_pathIndex + 1) % _path.Count; return; }
            Walk(to.normalized, PatrolSpeedMps, dt);
        }

        private void UpdateChase(float dt)
        {
            var toPlayer = VillainMotion.Planar(Player.Body.position - transform.position);
            var distance = toPlayer.magnitude;
            var tooFar = distance > _sight * GiveUpFactor || VillainMotion.Planar(transform.position - _home).magnitude > _leash;
            if (tooFar || InLight(Player.Body.position)) { State = VillainState.Return; return; }

            var height = Mathf.Abs(Player.Body.position.y - transform.position.y);
            if (distance < CatchRadiusM && height < CatchHeightM)
            {
                if (!Player.Frozen) Catch();
                return;
            }
            Walk(toPlayer.normalized, _speed * _health.Anger, dt);
        }

        private void UpdateStunned(float dt)
        {
            _stun -= dt;
            if (_stun > 0f) return;
            State = VillainState.Idle;
            _body.SetEyesClosed(false);
            _bubble.SetActive(false);
        }

        private void UpdateReturn(float dt)
        {
            var toHome = VillainMotion.Planar(_home - transform.position);
            if (toHome.magnitude < HomeArriveM)
            {
                State = VillainState.Idle;
                _calm = CalmAfterReturnS;
                return;
            }
            Walk(toHome.normalized, ReturnSpeedMps, dt);
        }

        private void Catch()
        {
            // Protegida (2 s depois de um golpe) ou parada numa cena: o vilão não pega de novo e nada é gasto.
            if (!Damage.CanHit(Game)) return;
            // A bolha-escudo segurou: o vilão desiste e volta para casa.
            if (ShieldTool.Absorb(Game)) { State = VillainState.Return; return; }
            // Um golpe tira um coração e empurra; a criança só volta ao ponto seguro quando os corações acabam (cartão 119).
            if (!Damage.Hit(Game, _look, transform.position)) return;
            var lost = Mathf.Min(NutsLostMax, Game.Inventory.Get(NutKind));
            if (lost > 0) Game.Inventory.Spend(NutKind, lost);
            State = VillainState.Return;
        }

        // ---------- Visão e aviso ----------

        private bool Sees()
        {
            var at = Player.Body.position;
            var to = VillainMotion.Planar(at - transform.position);
            return to.magnitude <= _sight && Mathf.Abs(at.y - transform.position.y) < SightHeightM && !InLight(at);
        }

        private void StartWarning()
        {
            _warning = true;
            _warn = WarnS;
            _mark.gameObject.SetActive(true);
            _body.Warn();
            Game.Audio.Play(Cue.MissionStep, transform.position);   // não há som de perigo em Cue: usa o de aviso mais claro
            _voice.Warn();
        }

        private void CancelWarning()
        {
            _warning = false;
            _mark.gameObject.SetActive(false);
        }

        // ---------- Movimento e luz ----------

        private void Walk(Vector3 dir, float speed, float dt)
        {
            var here = transform.position;
            var next = here + dir * (speed * dt);
            // Nunca entra na luz: para na borda. Quem já está dentro pode sair.
            if (InLight(next) && !InLight(here)) { Face(dir, dt); return; }
            // Com o pulo ligado (jump=1), parede baixa ou buraco curto viram um pulinho.
            if (_moves?.Hop != null && BaddieMotion.Blocked(here, dir, speed * dt + 0.4f, Player?.Body, out _))
            {
                _moves.TryHop(dir);
                return;
            }
            if (!VillainMotion.TryStep(transform, next, dir, dt, Player?.Body)) _moves?.TryHop(dir);
        }

        private void Face(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-10f * dt));
        }

        private void RefreshFires(float dt)
        {
            _fireClock -= dt;
            if (_fireClock > 0f || Game.LevelRoot == null) return;
            _fireClock = FireScanS;
            Game.LevelRoot.GetComponentsInChildren(_fires);
        }

        /// <summary>O ponto está no círculo de luz de alguma fogueira? Toda fogueira do nível conta como acesa.</summary>
        private bool InLight(Vector3 point)
        {
            foreach (var fire in _fires)
            {
                if (fire == null) continue;
                if (VillainMotion.Planar(point - fire.transform.position).magnitude <= fire.LightRadius) return true;
            }
            return false;
        }
    }
}
