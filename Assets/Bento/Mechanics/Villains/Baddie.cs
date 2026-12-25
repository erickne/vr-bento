using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum BaddieState { Active, Stunned, Captured }

    /// <summary>
    /// Base dos vilões novos do cartão 61. Cuida do que todos têm igual: chão, visual, "!" de aviso, pisão, barrigada,
    /// bolha, golpes até a mochila, pega (respawn sem machucar) e as regras de justiça (zona segura, 2 s depois do respawn).
    /// Cada tipo só escreve o jeito de andar e de atacar em Think.
    /// </summary>
    public abstract class Baddie : MechanicBehaviour, IBubbleTarget, IToyTarget
    {
        /// <summary>Raio e altura (m) da bola que faz sombra nas luzes de ponto.</summary>
        private const float ShadowRadiusM = 0.5f, ShadowHeightM = 0.55f;

        protected const float BubbleStunS = 3.5f;
        protected const float PoundStunS = 2f;
        protected const float HitStunS = 2f;
        private const float PoundRadiusM = 2.5f;
        private const float StompRadiusM = 0.9f;        // vezes Width
        private const float StompAboveM = 0.55f;
        private const float StompFallMps = 1f;
        private const float StompBounceMps = 9f;
        private const float ShrinkS = 0.6f;
        private const float StunHoverM = 0.3f;
        private const float HoverLerp = 8f;              // por segundo
        protected const float CatchRadiusM = 0.9f;
        protected const float CatchHeightM = 1.5f;
        private const float SightHeightM = 3f;
        private const float MarkAboveM = 0.5f;
        private const float MarkBobM = 0.08f;
        private const float MarkBobHz = 6f;
        private const float TurnLerp = 8f;               // por segundo
        private const string VillainKind = "villain";
        // Armas de brinquedo, rasteira e mergulho (cartão 71)
        public const float ToyDazeS = 1.2f;              // tontura do bumerangue no último ponto e do ímã em quem não tem guarda
        public const float DisarmS = 5f;                 // s sem escudo/casco depois do ímã (forte = x1.6: 8 s); no difícil encurta (DisarmHardScale)
        public const float DisarmHardScale = 0.7f;
        public const float SlideRadiusM = 1.6f;          // a rasteira derruba quem está a essa distância
        public const float SlideHeightM = 1f;            // e quase na mesma altura (voando, não)
        public const float SlideStunS = 1.6f;            // tempo caído
        public const float SlideMaxScale = 1.5f;         // pequeno de tamanho grande ("size=") não cai
        private const float PoundAfterStompS = 0.4f;     // pisão e barrigada juntos valem um golpe só
        private static readonly Color DisarmColor = new Color(0.8f, 0.82f, 0.88f);
        private static readonly Color SlideDust = new Color(0.85f, 0.75f, 0.6f);

        private Transform _mark;
        private GameObject _bubble;
        private float _hover;
        private float _stun;
        private float _shrink;
        private Vector3 _shrinkFrom;
        private Vector3 _lastPosition;
        private IDisposable _poundSub;
        private BaddieVoice _voice;
        private bool _wasWarning;
        private bool _wasWeak;   // som quando o ponto fraco abre e fecha
        private ToyStatus _toy;
        private float _disarm;
        private DisarmFx _disarmFx;
        private bool _toyWindowUsed;
        private float _sinceStomp = 99f;
        private readonly DanceWatch _dance = new DanceWatch();
        // Paredes (cartão 74): travado num caminho fechado, desiste e volta.
        private const float GiveUpS = 1.5f;              // travado este tempo: desiste
        private const float BoredS = 4f;                 // e fica este tempo sem perseguir
        private const float StuckProgress = 0.25f;       // andou menos que isto do passo: conta como travado
        private float _stuckS;
        private float _boredS;
        private WeakSign _weak;
        private bool _groundLater;

        /// <summary>Nome do tipo, como foi registrado (hopper, crab...). Vai para a mochila como "villain:tipo".</summary>
        protected abstract string Type { get; }
        /// <summary>Velocidade de andar padrão, em m/s.</summary>
        protected virtual float DefaultSpeedMps => 2.5f;
        /// <summary>Distância em que vê a criança, em metros.</summary>
        protected virtual float DefaultSightM => 10f;
        /// <summary>Diferença de altura em que ainda vê a criança.</summary>
        protected virtual float SightHeight => SightHeightM;
        /// <summary>Tamanho, para a vida padrão (pequeno 2, normal 3, grande 4, chefão 6, no normal).</summary>
        protected virtual BaddieSize Size => BaddieSize.Normal;
        /// <summary>Largura relativa (o chefão é largo: o pisão vale mais longe do centro).</summary>
        protected virtual float Width => 1f;
        /// <summary>Tamanho padrão (1 = normal; os grandes e os chefões vêm maiores). "size=" na fase manda.</summary>
        protected virtual float DefaultScale => 1f;
        /// <summary>Nome da voz (voice_&lt;nome&gt;_...). Padrão: o tipo.</summary>
        protected virtual string Voice => Type;
        /// <summary>O jeito de vencer está aberto agora e não é óbvio (casco aberto, costas à mostra): acende a seta.</summary>
        protected virtual bool WeakNow => HasWindow && State == BaddieState.Active && BubbleReach && (BubbleWorks || StompWorks)
                                           && PlayerDistance < WeakHintM;
        /// <summary>Só dá para vencer numa janela (cansado, de costas, murcho...): a seta acende quando ela abre.</summary>
        protected virtual bool HasWindow => false;
        /// <summary>Cansado ou tonto agora (só o visual: corpo caído e ofegando). Padrão: a janela dos ataques do kit.</summary>
        protected virtual bool TiredLook => Moves != null && Moves.Weak;
        private const float WeakHintM = 12f;             // a seta só acende com a criança por perto
        /// <summary>Onde a seta do ponto fraco aponta, no espaço do vilão. Padrão: em cima da cabeça.</summary>
        protected virtual Vector3 WeakSpot => Vector3.up * (HeightM + 0.9f);
        /// <summary>A seta do ponto fraco está acesa (para testes).</summary>
        public bool WeakShown => _weak != null && _weak.Shown;
        /// <summary>Teto da vida padrão, em qualquer dificuldade ("hp=" na fase manda). Quem tem casco fica justo com isto.
        /// Fora os chefões, ninguém passa de NonBossMaxHits (o tamanho grande somava vida demais no difícil).</summary>
        protected virtual int MaxHits => Size == BaddieSize.Boss ? int.MaxValue : NonBossMaxHits;
        public const int NonBossMaxHits = 6;
        /// <summary>Altura onde o pisão vale (o chefão cansado se abaixa).</summary>
        protected virtual float StompTopM => HeightM;
        /// <summary>Onde fica a cabeça que o pisão procura (a centopeia: o rabo). Padrão: os pés do vilão.</summary>
        protected virtual Vector3 StompPoint => transform.position;

        public const float MinScale = 0.6f;
        public const float MaxScale = 4f;
        public const float HpPerScale = 2f;       // cada "1" de tamanho a mais: 2 pontos de vida a mais
        public const float BigStepsScale = 1.8f;  // a partir deste tamanho faz passos que se ouvem de longe

        protected Pace Pace { get; private set; }
        protected Fairness Fair { get; private set; }
        /// <summary>Movimentos especiais (pode ser null quando o tipo não usa nenhum).</summary>
        protected MoveKit Moves { get; set; }
        protected BaddieLook Body { get; private set; }
        protected Transform Visual { get; private set; }
        protected Transform Pose { get; private set; }
        protected Transform Model { get; private set; }
        private float _speed;
        private Health _health;
        private HealthView _healthView;
        /// <summary>Velocidade de andar: fica mais bravo (rápido) a cada ponto de vida perdido.</summary>
        protected float Speed => _speed * (_health != null ? _health.Anger : 1f);
        protected float Sight { get; private set; }
        protected Vector3 Home { get; private set; }
        /// <summary>Onde começou, com os pés no chão (voador e quem mergulha: o chão debaixo de casa).</summary>
        public Vector3 StartPoint => Home;
        /// <summary>Liga o "!" por cima da cabeça (além dos avisos dos movimentos).</summary>
        protected bool Alert { get; set; }

        public BaddieState State { get; private set; } = BaddieState.Active;
        /// <summary>Golpes que ainda faltam.</summary>
        public int HitsLeft => _health.Left;
        /// <summary>Vida cheia deste vilão.</summary>
        public int HitsMax => _health.Max;
        /// <summary>Bolinhas de vida, piscar e empurrão do golpe.</summary>
        public HealthView HealthView => _healthView;
        /// <summary>Altura do topo da cabeça, em metros.</summary>
        public float HeightM => (Body != null ? Body.HeightM : 1.5f) * Scale;
        /// <summary>Tamanho (1 = normal). Maior = mais lento, mais vida, mais alcance e pouso mais pesado.</summary>
        public float Scale { get; private set; } = 1f;
        /// <summary>A voz dele (para testes).</summary>
        public BaddieVoice Sounds => _voice;
        /// <summary>Largura vezes tamanho: alcance do pisão e da pega.</summary>
        protected float Reach => Width * Scale;
        /// <summary>Verdadeiro enquanto o "!" está aceso (aviso de ataque).</summary>
        public bool Warning => _mark != null && _mark.gameObject.activeSelf;
        /// <summary>Os movimentos especiais, para testes e para quem precisa saber a fase do ataque.</summary>
        public MoveKit Kit => Moves;

        public virtual Vector3 BubbleCenter => transform.position + Vector3.up * (HeightM * 0.45f + _hover);
        public bool CanBeBubbled => State != BaddieState.Captured && BubbleReach;

        public override bool Answers(string goal) => State != BaddieState.Captured && goal == "collect:" + VillainKind;

        // ---------- Armas de brinquedo (cartão 71) ----------

        public Vector3 ToyCenter => BubbleCenter;
        /// <summary>Debaixo da terra ou já indo para a mochila, as armas passam direto.</summary>
        public bool CanBeHit => State != BaddieState.Captured && BubbleReach;
        /// <summary>Tipo para a tabela de forte e fraco (ToyTargets): o nome registrado.</summary>
        public virtual string ToyKind => Type;
        /// <summary>O ímã arrancou o escudo/casco: a bolha e o pisão contam por um tempo, de qualquer lado.</summary>
        public bool Disarmed => _disarm > 0f;
        /// <summary>Segundos que faltam do casco/escudo fora (para o anel de tempo e o casco voltar).</summary>
        public float DisarmLeft => _disarm;
        /// <summary>Tem guarda e ela ainda está no lugar: o ímã tem o que arrancar aqui.</summary>
        public bool MagnetCanStrip => HasGuard && !Disarmed && State != BaddieState.Captured;
        /// <summary>A peça (casco, escudo) que voa para o ímã; nulo se o tipo não tem uma peça com nome.</summary>
        protected virtual Transform GuardPiece => Body != null ? (Body.Get("Shell") ?? Body.Get("Shield")) : null;
        /// <summary>Vira de barriga para cima quando o casco sai (caranguejo); os outros só balançam tontos.</summary>
        protected virtual bool FlipsWhenDisarmed => false;
        /// <summary>Parado olhando a criança dançar.</summary>
        public bool Distracted => _dance.Watching;
        /// <summary>Gelo, tinta ou sopro de agora (nulo se nunca levou).</summary>
        public ToyStatus Toy => _toy;
        /// <summary>Dentro do gelo agora.</summary>
        public bool Frozen => _toy != null && _toy.Frozen;
        /// <summary>Gelo, tinta ou sopro: não pensa (não anda, não ataca) enquanto dura.</summary>
        protected bool ToyBusy => _toy != null && _toy.Busy;
        /// <summary>Tem escudo ou casco que o ímã arranca (caranguejo, cavaleiro, tatu).</summary>
        protected virtual bool HasGuard => false;
        /// <summary>Chefão: arma só na janela de fraqueza e no máximo um efeito (e 1 de vida) por janela.</summary>
        protected virtual bool BossRules => false;
        /// <summary>A janela de fraqueza do chefão está aberta.</summary>
        protected virtual bool BossWindow => false;
        /// <summary>Voa: o sopro e o andar perdido não procuram chão.</summary>
        protected virtual bool Airborne => false;
        /// <summary>Liga para a dancinha da criança (chefões não ligam).</summary>
        protected virtual bool WatchesDance => !BossRules;
        /// <summary>O ímã arrancou algo que ele levava (a peça roubada, o item da criança). Falso se não tinha nada.</summary>
        protected virtual bool Strip() => false;
        /// <summary>Uma arma acertou de verdade (o efeito já foi aplicado): o tipo reage do jeito dele.</summary>
        protected virtual void ToyStruck(ToyHit hit) { }

        // Fora da janela do chefão, ou bumerangue no escudo de frente: só o efeito fraco, sem nada mais.
        private bool ToyBlocked(string tool)
        {
            if (BossRules) return !BossWindow || _toyWindowUsed;
            return tool == BoomerangTool.Name && !BubbleWorks && !Disarmed;
        }

        public float ToyPower(string tool, float tablePower)
        {
            if (ToyBlocked(tool)) return ToyTargets.Weak;
            return BossRules ? Mathf.Min(tablePower, ToyTargets.Normal) : tablePower;
        }

        public void OnToyHit(ToyHit hit)
        {
            if (!CanBeHit) return;
            if (ToyBlocked(hit.Tool)) { Game.Audio.Play(Cue.ShellBlock, transform.position, 0.6f); Blocked(); return; }
            if (BossRules) _toyWindowUsed = true;
            Alert = false;
            switch (hit.Tool)
            {
                case BoomerangTool.Name:
                    // Tira 1 de vida; no último ponto só atordoa: a mochila é da bolha ou do pisão.
                    if (HitsLeft <= 1) Stun(ToyDazeS * hit.Power, false);
                    else Hit(HitStunS, false);
                    break;
                case IceRayTool.Name:
                    if (!BossRules) Moves?.Cancel();   // o chefão congelado guarda a janela aberta
                    Status().Freeze(ToyStatus.FreezeS * hit.Power);
                    break;
                case PaintTool.Name:
                    if (!BossRules) Moves?.Cancel();
                    Status().Blind(ToyStatus.BlindS * hit.Power);
                    break;
                case BlowerTool.Name:
                    if (!BossRules) Moves?.Cancel();
                    Status().Push(hit.Direction * ToyStatus.PushMps * hit.Power);
                    break;
                case MagnetTool.Name:
                    if (Strip()) break;
                    if (HasGuard)
                    {
                        var seconds = DisarmS * hit.Power * (Health.Level(Game) == DifficultyLevel.Hard ? DisarmHardScale : 1f);
                        _disarm = Mathf.Max(_disarm, seconds);
                        Burst.Play(transform.parent, ToyCenter, DisarmColor, 14, 4f, 0.7f, 0.18f, 6f);
                        Game.Audio.Play(Cue.Clank, transform.position);
                        Stun(seconds, false);   // tonto e parado enquanto o casco está fora: dá para chegar com calma
                        if (_disarmFx == null) _disarmFx = gameObject.AddComponent<DisarmFx>();
                        _disarmFx.Begin(this, Game, Pose, GuardPiece, HeightM, FlipsWhenDisarmed);
                        if (Game.Inventory.Get(MagnetTool.TipUsed) == 0) Game.Inventory.Add(MagnetTool.TipUsed, 1);   // já aprendeu: a lição não volta
                        break;
                    }
                    Stun(ToyDazeS * hit.Power, false);
                    break;
                default: return;
            }
            ToyStruck(hit);
        }

        // Gelo, tinta e sopro moram no ToyStatus, que fica ligado junto (o Baddie só para de pensar).
        private ToyStatus Status()
        {
            if (_toy != null) return _toy;
            _toy = ToyStatus.On(this, Home, HeightM, Reach, Airborne);
            _toy.OnDazed = seconds => Stun(seconds, false);   // caiu da plataforma e voltou para casa: tonto
            return _toy;
        }

        // ---------- O que cada tipo escreve ----------

        /// <summary>Lê os argumentos próprios e liga os movimentos. Chamado depois do visual montado.</summary>
        protected virtual void Setup(Params args) { }
        /// <summary>Um passo de vida enquanto está livre (nem tonto nem preso).</summary>
        protected abstract void Think(float dt);
        /// <summary>O pisão (e a barrigada) contam agora? Senão a criança só quica.</summary>
        protected virtual bool StompWorks => true;
        /// <summary>A bolha conta agora? Senão estoura no casco.</summary>
        protected virtual bool BubbleWorks => true;
        /// <summary>A bolha consegue chegar nele agora? (Debaixo da terra, não.)</summary>
        protected virtual bool BubbleReach => true;
        /// <summary>Levou o último golpe. Padrão: encolhe e vai para a mochila.</summary>
        protected virtual void Beaten() => Capture();
        /// <summary>Acordou do atordoamento.</summary>
        protected virtual void Woke() { }
        /// <summary>Levou um golpe que não bastou (o chefão muda de fase).</summary>
        protected virtual void Hurt() { }
        /// <summary>Some com o que o tipo criou fora de si mesmo.</summary>
        protected virtual void Cleanup() { }

        // ---------- Montagem ----------

        protected override void OnInit(Params args)
        {
            Pace = Pace.From(Game);
            Scale = Mathf.Clamp(args.GetFloat("size", DefaultScale), MinScale, MaxScale);
            // Faz sombra nas tochas e fogueiras por perto (cartão 79), do tamanho do bicho.
            LightBlocker.Attach(transform, ShadowRadiusM * Scale, ShadowHeightM * Scale);
            Fair = new Fairness(Game);
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", DefaultSpeedMps)) * Pace.Speed / Mathf.Sqrt(Scale);
            Sight = Mathf.Max(0.5f, args.GetFloat("sight", DefaultSightM));
            Physics.SyncTransforms();
            if (VillainMotion.TryGround(transform.position, transform.position.y, StartGround.NearUpM, StartGround.NearDownM, null, out var y))
                transform.position = new Vector3(transform.position.x, y, transform.position.z);
            else _groundLater = true;   // sem chão perto: procura no Start, com a fase inteira montada (o deque pode vir depois)
            Home = transform.position;

            Visual = Child("Visual", transform);
            Pose = Child("Pose", Visual);
            Model = Child("Model", Pose);
            Color? color = args.Has("color") ? args.GetColor("color", Color.white) : (Color?)null;
            Body = BuildLook(args, color);
            Model.localScale = Vector3.one * Scale;
            // Depois do visual: o tipo pode decidir o tamanho lendo os argumentos (os gêmeos pequenos).
            _health = args.Has("hp") ? Health.From(args, Size, Game)
                : new Health(Mathf.Min(MaxHits, Health.Default(Size, Health.Level(Game)) + Mathf.Max(0, Mathf.RoundToInt((Scale - 1f) * HpPerScale))));
            _voice = new BaddieVoice(Game, transform, Voice, Scale >= BigStepsScale, Scale);
            _bubble = SoapBubble.Build(Visual, Mathf.Max(1.3f, HeightM * 0.95f), HeightM * 0.45f);
            _bubble.SetActive(false);
            BuildMark();
            _healthView = new HealthView(Game, transform, Pose, _health, HeightM);
            Moves = MoveKit.FromArgs(args, Game, transform, Pose, HeightM, Fair, Type, () => Catch());
            if (Moves != null) Moves.Heft = Scale;
            _poundSub = Game.Events.Subscribe<ActionMove>(OnActionMove);
            Setup(args);
            // Visual: chefão mais pesado; passo medido na escala do visual; olhos na criança; anima menos longe da câmera.
            if (BossRules) Body.Heavy();
            Body.Pace(Speed / Scale);
            Body.Watch(Player.Body, Game.Camera != null && Game.Camera.Camera != null ? Game.Camera.Camera.transform : null);
            _lastPosition = transform.position;
        }

        /// <summary>Monta o visual. Padrão: o tipo registrado.</summary>
        protected virtual BaddieLook BuildLook(Params args, Color? color) => BaddieLook.Build(Model, Type, color);

        /// <summary>Kit de movimentos dos argumentos, ou um vazio para o tipo ligar os seus.</summary>
        protected MoveKit EnsureKit() =>
            Moves ??= new MoveKit(Game, transform, Pose, HeightM, Fair, Type, () => Catch()) { Heft = Scale };

        private static Transform Child(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private void BuildMark()
        {
            _mark = Child("Alert", transform);
            var yellow = new Color(1f, 0.9f, 0.1f);
            Art.Part(PrimitiveType.Capsule, _mark, new Vector3(0f, 0.2f, 0f), new Vector3(0.16f, 0.22f, 0.16f), yellow);
            Art.Part(PrimitiveType.Sphere, _mark, Vector3.zero, Vector3.one * 0.17f, yellow);
            _mark.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _poundSub?.Dispose();
            Fair?.Dispose();
            Moves?.Dispose();
            Cleanup();
        }

        // ---------- Golpes ----------

        /// <summary>A bolha da criança acertou.</summary>
        public void OnBubbleHit()
        {
            if (State == BaddieState.Captured) return;
            if (!BubbleWorks && !Disarmed)
            {
                Game.Audio.Play(Cue.ShellBlock, transform.position);
                Game.Audio.Play(Cue.BubblePop, transform.position, 0.5f);
                Blocked();
                return;
            }
            Game.Audio.Play(Cue.BubbleCatch, transform.position);
            Hit(BubbleStunS, true);
        }

        /// <summary>A bolha ou o pisão bateram e não contaram (casco, bola, chefão sem janela).</summary>
        protected virtual void Blocked() { }

        // Barrigada no chão perto: um golpe (se valer agora). Rasteira: derruba os pequenos, os grandes nem sentem.
        // O mergulho e a barrigada que caem em cima da cabeça já contam como pisão (Stomped, pela queda).
        private void OnActionMove(ActionMove move)
        {
            if (State == BaddieState.Captured) return;
            if (move.Kind == "slide") { Tripped(move.Position); return; }
            if (move.Kind != "pound" || (!StompWorks && !Disarmed) || _sinceStomp < PoundAfterStompS) return;
            if (Vector3.Distance(move.Position, transform.position) <= PoundRadiusM) Hit(PoundStunS, false);
        }

        /// <summary>A rasteira derruba este vilão? Só os pequenos, no chão e perto.</summary>
        protected virtual bool Trippable => Size == BaddieSize.Small && Scale <= SlideMaxScale && !BossRules;

        private void Tripped(Vector3 at)
        {
            if (State != BaddieState.Active || !Trippable || !CanBeHit) return;
            var to = transform.position - at;
            if (MoveMath.Planar(to).magnitude > SlideRadiusM * Mathf.Max(1f, Reach) || Mathf.Abs(to.y) > SlideHeightM) return;
            Alert = false;
            Stun(SlideStunS, false);
            Burst.Play(transform.parent, transform.position + Vector3.up * 0.2f, SlideDust, 10, 3f, 0.5f, 0.14f, 6f, true);
            Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.6f);
        }

        /// <summary>Um golpe: o último manda para a mochila (ou o que o tipo fizer em Beaten); os outros atordoam.</summary>
        protected void Hit(float stunSeconds, bool bubble)
        {
            if (State == BaddieState.Captured) return;
            Moves?.Cancel();
            Alert = false;
            if (!_health.Take())
            {
                Stun(stunSeconds, bubble);
                _healthView.Hurt(Player.Body.position);
                _voice.Hit();
                Body.Flinch();
                Hurt();
                return;
            }
            _healthView.Hide();
            _voice.Defeat();
            Beaten();
        }

        /// <summary>Atordoa por seconds. Com bubble, fica dentro de uma bolha azul.</summary>
        protected void Stun(float seconds, bool bubble)
        {
            if (State == BaddieState.Captured) return;
            if (State == BaddieState.Stunned) { _stun = Mathf.Max(_stun, seconds); return; }
            State = BaddieState.Stunned;
            _stun = seconds;
            Moves?.Cancel();
            Body.SetEyesClosed(true);
            Body.SetBubble(bubble);
            _bubble.SetActive(bubble);
            if (bubble) _voice?.Trapped();
        }

        /// <summary>Encolhe voando até a mochila da criança.</summary>
        protected void Capture()
        {
            if (State == BaddieState.Captured) return;
            State = BaddieState.Captured;
            Moves?.Cancel();
            _shrink = 0f;
            _shrinkFrom = transform.position;
            _mark.gameObject.SetActive(false);
            Body.SetEyesClosed(true);
            Body.SetBubble(true);
            Body.Drive(0f);   // voando para a mochila: as pernas param
            Body.SetCaptured(true);
            _bubble.SetActive(true);
            Game.Audio.Play(Cue.VillainCaptured, transform.position);
        }

        private void UpdateCaptured(float dt)
        {
            _shrink += dt / ShrinkS;
            var t = Mathf.Clamp01(_shrink);
            var pack = Player.Center - Player.Body.forward * 0.3f;
            transform.position = Vector3.Lerp(_shrinkFrom, pack, t * t);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.08f, t);
            if (t < 1f) return;
            Game.Events.Publish(new VillainCaptured { Look = Type, Position = pack });
            Game.Events.Publish(new Collected { Kind = VillainKind, Amount = 1, Position = pack });
            Game.Inventory.Add(VillainKind + ":" + Type, 1);
            Destroy(gameObject);
        }

        // Pisão: a criança caindo em cima da cabeça. Sempre dá o quique; só conta se StompWorks.
        private bool Stomped()
        {
            if (Player.Grounded || Player.Velocity.y > -StompFallMps) return false;
            var feet = Player.Body.position;
            var spot = StompPoint;
            if (MoveMath.Planar(feet - spot).magnitude > StompRadiusM * Reach) return false;
            var top = spot.y + StompTopM + _hover;
            if (feet.y < top - StompAboveM || feet.y > top + StompAboveM) return false;
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, StompBounceMps, v.z));
            _sinceStomp = 0f;
            if (!StompWorks && !Disarmed) { Game.Audio.Play(Cue.ShellBlock, transform.position); Blocked(); return true; }
            Hit(HitStunS, false);
            return true;
        }

        // ---------- Quadro a quadro ----------

        // Posto no ar ou enterrado pela fase (cartão 88): leva casa e corpo juntos para o chão de verdade.
        private void Start()
        {
            if (!_groundLater) return;
            _groundLater = false;
            Physics.SyncTransforms();
            if (!StartGround.Find(Home, transform, out var y) || Mathf.Abs(y - Home.y) < 0.01f) return;
            var lift = Vector3.up * (y - Home.y);
            Home += lift;
            transform.position += lift;
            _lastPosition = transform.position;
        }

        protected virtual void Update()
        {
            if (Player == null) return;
            var dt = Time.deltaTime;
            Fair.Tick(dt);
            if (State == BaddieState.Captured) { UpdateCaptured(dt); return; }
            _healthView.Tick(dt, Player.Body);
            _sinceStomp += dt;
            _boredS = Mathf.Max(0f, _boredS - dt);
            _disarm = Mathf.Max(0f, _disarm - dt);
            if (BossRules && !BossWindow) _toyWindowUsed = false;
            // No gelo, o bloco é degrau: pisar em cima não conta (a bolha e a barrigada continuam valendo).
            if (!Frozen && Stomped()) return;
            if (State == BaddieState.Stunned)
            {
                _stun -= dt;
                if (_stun <= 0f)
                {
                    State = BaddieState.Active;
                    Body.SetEyesClosed(false);
                    _bubble.SetActive(false);
                    Woke();
                }
            }
            else if (WatchDance(dt)) { }
            else if (!ToyBusy) Think(dt);

            var hoverGoal = State == BaddieState.Stunned && _bubble.activeSelf ? StunHoverM : 0f;
            _hover = Mathf.Lerp(_hover, hoverGoal, 1f - Mathf.Exp(-HoverLerp * dt));
            Visual.localPosition = new Vector3(0f, _hover, 0f);
            var alert = State == BaddieState.Active && (Alert || (Moves != null && Moves.Warning));
            if (_mark.gameObject.activeSelf != alert) _mark.gameObject.SetActive(alert);
            if (alert && !_wasWarning) { _voice.Warn(); Body.Warn(); }
            DriveLook(dt, alert);
            _wasWarning = alert;
            _voice.Tick(dt, State == BaddieState.Active);
            // Ponto fraco aberto agora: a seta amarela aponta para ele (um lugar só, fora do visual).
            bool weak = State == BaddieState.Active && WeakNow;
            if (weak != _wasWeak) Game.Audio.Play(weak ? Cue.WeakOpen : Cue.WeakClose, transform.position, BossRules ? 1f : 0.6f);
            _wasWeak = weak;
            if (weak) (_weak ??= new WeakSign(transform)).Show(WeakSpot, dt);
            else _weak?.Hide();
            if (alert) _mark.localPosition = new Vector3(0f, HeightM + MarkAboveM + Mathf.Abs(Mathf.Sin(Time.time * MarkBobHz)) * MarkBobM, 0f);
        }

        // O passo do visual vem do quanto o vilão andou neste quadro, na escala do visual (o pé não escorrega).
        // Chefão: a janela de fraqueza aparece no rosto e no corpo.
        // De costas (o perna-de-pau recua olhando a criança): o passo vai para trás. Avisando: encolhe para o bote.
        private void DriveLook(float dt, bool alert)
        {
            var delta = MoveMath.Planar(transform.position - _lastPosition);
            var moved = delta.magnitude;
            _lastPosition = transform.position;
            var backward = moved > 0f && Vector3.Dot(delta, Visual.forward) < -BackwardShare * moved;
            Body.Drive(dt > 0f ? moved / dt / Mathf.Max(0.01f, Scale) : 0f, backward);
            Body.SetWindup(alert);
            Body.SetWinded(State == BaddieState.Active && TiredLook);
            if (BossRules) Body.SetWeak(State == BaddieState.Active && BossWindow);
        }
        private const float BackwardShare = 0.3f;   // parte do passo para trás que já conta como andar de costas

        // Dancinha perto: para e olha a criança (com teto de tempo). Fica de olhos abertos, sem atacar.
        private bool WatchDance(float dt)
        {
            var to = Player.Body.position - transform.position;
            var dancing = DanceWatch.Dancing(Player);
            if (!_dance.Tick(dancing, MoveMath.Planar(to).magnitude, to.y, dt, WatchesDance && !ToyBusy)) return false;
            Moves?.Cancel();
            Alert = false;
            Face(to, dt);
            return true;
        }

        // ---------- Ajudas para os tipos ----------

        /// <summary>Vê a criança (perto, quase na mesma altura, fora da zona segura)?</summary>
        protected bool Sees()
        {
            if (Bored) return false;
            var at = Player.Body.position;
            return MoveMath.Planar(at - transform.position).magnitude <= Sight && Mathf.Abs(at.y - transform.position.y) < SightHeight
                   && !Fair.InSafeZone(at);
        }

        /// <summary>Distância no plano até a criança.</summary>
        protected float PlayerDistance => MoveMath.Planar(Player.Body.position - transform.position).magnitude;

        /// <summary>Direção no plano até a criança (normalizada).</summary>
        protected Vector3 ToPlayer => MoveMath.Planar(Player.Body.position - transform.position).normalized;

        /// <summary>Encostou na criança?</summary>
        protected bool Touching(float radius = CatchRadiusM)
        {
            var feet = Player.Body.position;
            return MoveMath.Planar(feet - transform.position).magnitude <= radius * Reach && Mathf.Abs(feet.y - transform.position.y) < CatchHeightM;
        }

        /// <summary>Pegou a criança: ela volta ao ponto seguro (sem machucar). Falso se ela estava protegida.</summary>
        protected bool Catch()
        {
            if (Fair.PlayerSafe || Player.Frozen) return false;
            if (ShieldTool.Absorb(Game)) return false;   // a bolha-escudo segurou este encostão
            Game.Events.Publish(new PlayerCaught { By = Type, Position = Player.Body.position });
            Player.Respawn();
            Game.Audio.Play(Cue.Respawn, transform.position);
            return true;
        }

        /// <summary>Empurra a criança (vento, barrigada, confete): sem tirar coração. Falso se ela estava protegida.</summary>
        protected bool Shove(Vector3 dir, float mps, float upMps)
        {
            if (Fair.PlayerSafe || Player.Frozen) return false;
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            Player.Launch(dir.normalized * mps + Vector3.up * upMps);
            Game.Audio.Play(Cue.Whoosh, Player.Body.position, 0.6f);
            return true;
        }

        /// <summary>Muda o tamanho de quem já está montado (o chefão que cresce a cada fase).</summary>
        protected void Grow(float scale)
        {
            Scale = Mathf.Clamp(scale, MinScale, MaxScale);
            Model.localScale = Vector3.one * Scale;
            _healthView.SetHeight(HeightM);
            Moves?.SetHeight(HeightM);
            if (Moves != null) Moves.Heft = Scale;
        }

        /// <summary>Devolve um ponto de vida (o vilão médico). Falso se já estava cheio ou preso.</summary>
        public bool Heal(int amount = 1) => State != BaddieState.Captured && _health.Heal(amount);

        /// <summary>
        /// Anda rente ao chão com o corpo inteiro (cápsula de BodyRadius): parede de frente, tenta o pulo curto (se tiver);
        /// de lado, escorrega ao longo dela; nunca atravessa, nunca sobe degrau alto, nunca entra na zona segura.
        /// Travado por GiveUpS: perde o interesse um tempo (Sees fica falso) e volta para casa.
        /// </summary>
        protected bool Walk(Vector3 dir, float speed, float dt)
        {
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) return false;
            dir.Normalize();
            var here = transform.position;
            var step = speed * dt;
            var next = here + dir * step;
            if (Fair.InSafeZone(next) && !Fair.InSafeZone(here)) { Face(dir, dt); return false; }
            // Parede bem na frente: quem pula, pula por cima (o resto escorrega ou para no TryStep).
            if (Moves?.Hop != null && BaddieMotion.Blocked(here, dir, step + BodyRadius, Player.Body, out _) && Moves.TryHop(dir))
                return false;
            if (!VillainMotion.TryStep(transform, next, dir, dt, Player.Body, BodyRadius, HeightM))
            {
                Face(dir, dt);
                Moves?.TryHop(dir);
                Stuck(dt);
                return false;
            }
            var moved = MoveMath.Planar(transform.position - here).magnitude;
            if (moved < step * StuckProgress) Stuck(dt); else _stuckS = Mathf.Max(0f, _stuckS - dt);
            return true;
        }

        private void Stuck(float dt)
        {
            _stuckS += dt;
            if (_stuckS < GiveUpS) return;
            _stuckS = 0f;
            _boredS = BoredS;
        }

        /// <summary>Meia largura do corpo para a varredura nas paredes (o caranguejo é largo).</summary>
        protected virtual float BodyRadius => VillainMotion.BodyRadiusM * Reach;
        /// <summary>Desistiu de um caminho fechado: não persegue até passar o tédio.</summary>
        public bool Bored => _boredS > 0f;

        /// <summary>Voa em direção a goal no máximo maxStep metros, sem atravessar parede nem teto (escorrega). Falso se travou.</summary>
        protected bool FlyToward(Vector3 goal, float maxStep)
        {
            var to = goal - transform.position;
            if (to.magnitude > maxStep) to = to.normalized * maxStep;
            return VillainMotion.Fly(transform, to, Player != null ? Player.Body : null, VillainMotion.FlyRadiusM * Mathf.Max(1f, Scale * 0.5f));
        }

        /// <summary>Vira para dir aos poucos.</summary>
        protected void Face(Vector3 dir, float dt, float lerp = TurnLerp)
        {
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-lerp * dt));
        }

        /// <summary>Volta andando para casa. Verdadeiro quando chegou.</summary>
        protected bool GoHome(float dt)
        {
            var to = MoveMath.Planar(Home - transform.position);
            if (to.magnitude < 0.4f) return true;
            Walk(to, Speed * 0.6f, dt);
            return false;
        }
    }
}
