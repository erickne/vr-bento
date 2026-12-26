using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum CreatureState { Free, Bubbled, Delivered }

    /// <summary>
    /// Bicho do nível. Passeia livre, vira passageiro de uma bolha e termina feliz no cercadinho.
    /// Nunca se machuca nem some: se a bolha estoura, volta para casa.
    /// </summary>
    public sealed class Creature : MechanicBehaviour, INetPiece
    {
        /// <summary>Raio e altura (m) da bola que faz sombra nas luzes de ponto.</summary>
        private const float ShadowRadiusM = 0.45f, ShadowHeightM = 0.45f;

        // Andar livre
        private const float WanderSpeedMps = 1.2f;
        private const float FleeSpeedMps = 3.2f;
        private const float FleeRadiusM = 5f;
        private const float LookRadiusM = 6f;          // de perto assim o bicho olha para a criança
        private const float FleeLeashFactor = 3f;      // foge até 3 * roam de casa
        private const float WaitMinS = 1f;
        private const float WaitMaxS = 2f;
        private const float TurnRateLerp = 8f;          // por segundo
        // Sombra tímida ("shadow", cartão 104): vem atrás da criança só quando ela não está olhando.
        private const float ShadowSightM = 16f;         // m: mais longe que isto ela não vem
        private const float ShadowKeepM = 2.4f;         // m: chega até aqui e para (nunca encosta)
        private const float ShadowSpeedMps = 2.6f;
        private const float ShadowLookHalfDeg = 55f;    // dentro deste ângulo da frente da câmera conta como "olhando"
        private const float ShadowBodyM = 0.3f;         // m de raio do corpo, para não atravessar parede
        private const float ShadowDuck = 0.7f;          // olhada, ela se encolhe para esta fração da altura
        private const float ShadowDuckPerS = 8f;
        // Chão
        private const float GroundProbeUpM = 3f;
        private const float GroundProbeDownM = 1f;
        // Pulinhos
        private const float JumperHopM = 0.6f;
        private const float JumperHopPeriodS = 0.5f;
        private const float HappyHopM = 0.3f;
        private const float HappyHopPeriodS = 0.7f;
        // Dancinha da criança por perto: o bicho para, olha e pula junto (cartão 65).
        private const float DanceWatchRadiusM = 6f;
        private const float DanceHopM = 0.25f;
        private const float DanceHopPeriodS = 0.4f;
        // Amassa e estica no pulinho (cartão 101), só no desenho: achata perto do chão, estica no alto.
        private const float HopSquashBelow = 0.3f;      // fração da altura do pulo em que ainda está amassado
        private const float HopSquash = 0.16f;          // quanto achata ao tocar o chão
        private const float HopStretch = 0.09f;         // quanto estica no alto
        // Bolha
        private const float BubbleHeightM = 1.2f;
        private const float BubbleFollowM = 1.6f;
        private const float BubbleQueueStepM = 0.8f;
        private const float BubbleSmoothPerS = 5f;
        private const float BubbleLifeS = 50f;   // s na bolha até escapar (pedido do pai: eram 25)
        private const float BubbleRingRadiusM = 0.55f;
        private const float BubbleRingSpinDegPerS = 90f;
        private const int BubbleRingBeads = 10;
        // Cercadinho
        private const float PenWalkSpeedMps = 4f;
        private const float PenSpotFraction = 0.7f;

        // Voz (cartão 103): chama de vez em quando com a criança por perto; baixinho, para não cansar.
        private const float CallMinS = 6f;              // no mínimo a cada 6 s...
        private const float CallMaxS = 14f;             // ...no máximo a cada 14 s
        private const float CallHearM = 12f;            // só chama com a criança a esta distância
        private const float CallVolume = 0.45f;         // 0 a 1
        private const float CaughtVolume = 0.6f;        // 0 a 1

        private float _call;
        private Transform _visual;
        private Transform _ring;
        private CreatureLook _look;
        private Vector3 _home;
        private float _roam;
        private string _behavior;
        private Vector3 _target;
        private bool _hasTarget;
        private float _wait;
        private float _hopPhase;
        private float _bubbleClock;
        private Transform _follow;
        private Vector3 _penSpot;
        private CreatureIndex _index;

        public CreatureState State { get; private set; } = CreatureState.Free;
        public string Species { get; private set; }
        /// <summary>Lugar na fila de bichos na bolha (0 = o mais perto da criança). O BubblerTool atualiza.</summary>
        public int QueueSlot { get; set; }
        /// <summary>Onde o bicho mora (e para onde volta se a bolha estoura).</summary>
        public Vector3 Home => _home;
        /// <summary>Está olhando a criança dançar (e pulando junto).</summary>
        public bool WatchingDance { get; private set; }
        /// <summary>Sombra tímida: a criança está olhando para ela agora (e ela fica parada, encolhida).</summary>
        public bool Watched { get; private set; }
        /// <summary>Meio do corpo, usado para mirar.</summary>
        public Vector3 Center => transform.position + Vector3.up * 0.35f;

        protected override void OnInit(Params args)
        {
            Species = args.GetString("species", "fox").ToLowerInvariant();
            _behavior = args.GetString("behavior", "wander").ToLowerInvariant();
            _roam = Mathf.Max(0.1f, args.GetFloat("roam", 4f));
            _home = transform.position;
            _wait = Random.Range(0f, WaitMinS);
            // Faz sombra nas tochas e fogueiras por perto (cartão 79).
            LightBlocker.Attach(transform, ShadowRadiusM, ShadowHeightM);
            _hopPhase = Random.value;
            _call = Random.Range(CallMinS * 0.3f, CallMaxS);

            // Antes de montar o visual: os colisores das peças só somem no fim do quadro e
            // o raycast acertaria o próprio bicho. Também força a pose atual do chão recém-criado.
            Physics.SyncTransforms();
            if (TryGround(transform.position, out var y)) { transform.position = new Vector3(_home.x, y, _home.z); _home = transform.position; }

            BuildVisual(args.GetColor("color", DefaultColor(Species)));

            _index = CreatureIndex.For(Game);
            if (_index != null) _index.Add(this);
        }

        private void OnDestroy()
        {
            if (_index != null) _index.Remove(this);
        }

        // ---------- Ações públicas ----------

        /// <summary>Envolve o bicho numa bolha que segue a criança.</summary>
        public override bool Answers(string goal) => State == CreatureState.Free &&
            (GoalKey.Matches(goal, "deliver:" + Species) || GoalKey.Matches(goal, "bubble:" + Species));

        public void Bubble(Transform follow)
        {
            if (State != CreatureState.Free || follow == null) return;
            State = CreatureState.Bubbled;
            _follow = follow;
            _bubbleClock = 0f;
            if (Vida.On) _visual.localScale = Vector3.one;   // pego no meio do pulinho: desamassa
            _hasTarget = false;
            BuildRing();
            _look.SetScared(true);
            _look.SetTrapped(true);
            Game.Audio.Play(Cue.CreatureVoice(Species, "caught"), transform.position, CaughtVolume);
            Game.Events.Publish(new CreatureBubbled { Species = Species, Creature = gameObject });
        }

        /// <summary>A bolha estoura: o bicho volta para casa inteiro, sem susto.</summary>
        public void Escape()
        {
            if (State == CreatureState.Delivered) return;
            Game.Events.Publish(new CreatureEscaped { Species = Species, Creature = gameObject });
            Game.Audio.Play(Cue.BubblePop, transform.position);
            ClearRing();
            _look.SetTrapped(false);
            _look.SetScared(false);
            _follow = null;
            State = CreatureState.Free;
            transform.position = _home;
            Lift(0f, 0f);
            _hasTarget = false;
            _wait = Random.Range(WaitMinS, WaitMaxS);
        }

        /// <summary>Entrega no cercadinho: o bicho fica ali, pulando de alegria.</summary>
        public void Deliver(Vector3 penCenter, float penRadius)
        {
            if (State != CreatureState.Bubbled) return;
            var spot = Random.insideUnitCircle * (penRadius * PenSpotFraction);
            _penSpot = new Vector3(penCenter.x + spot.x, penCenter.y, penCenter.z + spot.y);
            if (TryGround(_penSpot, out var y)) _penSpot.y = y;
            ClearRing();
            _look.SetTrapped(false);
            _look.SetScared(false);
            _look.SetHappy(true);
            _follow = null;
            State = CreatureState.Delivered;
            Game.Audio.Play(Cue.CreatureVoice(Species, "happy"), transform.position, CaughtVolume);
            Game.Events.Publish(new CreatureDelivered { Species = Species, Position = _penSpot });
        }

        // ---------- Jogo a dois ----------

        /// <summary>Repete aqui o que o amigo fez com este bicho: bolha (segue o robô dele), estouro ou entrega no ponto dado.</summary>
        public bool ApplyRemote(NetAction action)
        {
            switch (action.Action)
            {
                case "bubble":
                    if (State != CreatureState.Free || action.Friend == null) return false;
                    Bubble(action.Friend);
                    return State == CreatureState.Bubbled;
                case "escape":
                    if (State != CreatureState.Bubbled) return false;
                    Escape();
                    return true;
                case "deliver":
                    if (State == CreatureState.Delivered) return false;
                    // A bolha do amigo pode não ter chegado aqui: entrega mesmo assim, sem contar bolha de novo.
                    if (State == CreatureState.Free) { State = CreatureState.Bubbled; BuildRing(); }
                    // Chega ao ponto exato que o amigo usou (raio quase zero).
                    Deliver(action.At, 0.01f);
                    return true;
            }
            return false;
        }

        public bool Owns(string action, string arg) => false;

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            var dt = Time.deltaTime;
            switch (State)
            {
                case CreatureState.Free: UpdateFree(dt); break;
                case CreatureState.Bubbled: UpdateBubbled(dt); break;
                default: UpdateDelivered(dt); break;
            }
        }

        private void UpdateFree(float dt)
        {
            _call -= dt;
            if (_call <= 0f)
            {
                _call = Random.Range(CallMinS, CallMaxS);
                if (PlayerWithin(CallHearM)) Game.Audio.Play(Cue.CreatureVoice(Species, "call"), transform.position, CallVolume);
            }
            WatchingDance = Player is PlayerMotor dancer && dancer.Dancing
                            && Planar(dancer.Body.position - transform.position).sqrMagnitude < DanceWatchRadiusM * DanceWatchRadiusM;
            if (WatchingDance)
            {
                var to = Planar(Player.Body.position - transform.position);
                if (to.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-TurnRateLerp * dt));
                _look.SetScared(false);
                _hopPhase += dt / DanceHopPeriodS;
                Lift(Parabola(_hopPhase), DanceHopM);
                return;
            }
            var moving = false;
            var flee = false;
            if (_behavior == "shy" && Player != null)
            {
                var away = Planar(transform.position - Player.Body.position);
                if (away.sqrMagnitude < FleeRadiusM * FleeRadiusM)
                {
                    flee = true;
                    if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
                    moving = Step(away.normalized, FleeSpeedMps, dt, FleeLeashFactor * _roam);
                    _hasTarget = false;
                    _wait = 0.3f;
                }
            }

            _look.SetScared(flee);
            // Olha para a criança quando ela chega perto (a cabeça vira, as pupilas acompanham).
            var near = Player != null && Planar(Player.Body.position - transform.position).sqrMagnitude < LookRadiusM * LookRadiusM;
            _look.LookTarget = near ? Player.Body : null;
            if (_look.Viewer == null && Game != null && Game.Camera != null && Game.Camera.Camera != null)
                _look.Viewer = Game.Camera.Camera.transform;
            if (_behavior == "shadow") { Shadow(dt); return; }
            if (!flee && _behavior != "sleepy") moving = Wander(dt);

            // Pulinhos do "jumper" só enquanto anda; os outros ficam rente ao chão.
            if (_behavior == "jumper" && moving)
            {
                _hopPhase += dt / JumperHopPeriodS;
                Lift(Parabola(_hopPhase), JumperHopM);
            }
            else Lift(0f, 0f);
        }

        // Parada e encolhida enquanto é olhada; fora da vista, vem de mansinho até perto da criança.
        private void Shadow(float dt)
        {
            Watched = false;
            var scale = 1f;
            if (Player != null)
            {
                var to = Planar(Player.Body.position - transform.position);
                var forward = Game.Camera != null ? Game.Camera.PlanarForward : Player.Body.forward;
                var seen = to.sqrMagnitude < ShadowSightM * ShadowSightM;
                // "Olhando" é estar na frente da câmera (quem está atrás da criança mas na tela também conta).
                var eye = Game.Camera != null && Game.Camera.Camera != null ? Game.Camera.Camera.transform.position : Player.Body.position;
                Watched = seen && MoveMath.Looking(eye, forward, transform.position, ShadowLookHalfDeg);
                if (Watched) scale = ShadowDuck;
                else if (seen && to.magnitude > ShadowKeepM) Creep(to.normalized, dt);
            }
            _visual.localPosition = Vector3.zero;
            var y = Mathf.Lerp(_visual.localScale.y, scale, 1f - Mathf.Exp(-ShadowDuckPerS * dt));
            _visual.localScale = new Vector3(1f, y, 1f);
        }

        // Um passo que respeita parede: tenta reto, depois escorrega por x ou por z.
        private void Creep(Vector3 dir, float dt)
        {
            if (CreepStep(dir, dt)) return;
            var x = new Vector3(Mathf.Sign(dir.x), 0f, 0f);
            var z = new Vector3(0f, 0f, Mathf.Sign(dir.z));
            if (Mathf.Abs(dir.x) > 0.2f && CreepStep(x, dt)) return;
            if (Mathf.Abs(dir.z) > 0.2f) CreepStep(z, dt);
        }

        private bool CreepStep(Vector3 dir, float dt)
        {
            var from = transform.position + Vector3.up * (ShadowBodyM + 0.15f);
            var count = Physics.SphereCastNonAlloc(from, ShadowBodyM, dir, HitBuffer, ShadowSpeedMps * dt + 0.05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var other = HitBuffer[i].collider;
                if (other.GetComponentInParent<Creature>() != null || (Player != null && other.transform.IsChildOf(Player.Body))) continue;
                return false;
            }
            return Step(dir, ShadowSpeedMps, dt, float.MaxValue);
        }

        private bool Wander(float dt)
        {
            if (!_hasTarget)
            {
                _wait -= dt;
                if (_wait > 0f) return false;
                var p = Random.insideUnitCircle * _roam;
                _target = new Vector3(_home.x + p.x, _home.y, _home.z + p.y);
                _hasTarget = true;
            }
            var to = Planar(_target - transform.position);
            if (to.magnitude < 0.1f) return StopAndWait();
            if (!Step(to.normalized, WanderSpeedMps, dt, float.MaxValue)) return StopAndWait();
            return true;
        }

        private bool StopAndWait()
        {
            _hasTarget = false;
            _wait = Random.Range(WaitMinS, WaitMaxS);
            return false;
        }

        /// <summary>Dá um passo rente ao chão. Sem chão logo abaixo, ou longe demais de casa, fica onde está.</summary>
        private bool Step(Vector3 dir, float speed, float dt, float leash)
        {
            var next = transform.position + dir * (speed * dt);
            if (Planar(next - _home).sqrMagnitude > leash * leash) return false;
            if (!TryGround(next, out var y)) return false;
            next.y = y;
            transform.position = next;
            var look = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-TurnRateLerp * dt));
            return true;
        }

        private void UpdateBubbled(float dt)
        {
            _bubbleClock += dt;
            if (_follow == null || _bubbleClock >= BubbleLifeS) { Escape(); return; }

            // Fica do lado de onde veio, à distância da fila, para não cruzar a frente da criança.
            var from = Planar(transform.position - _follow.position);
            if (from.sqrMagnitude < 0.0001f) from = -Planar(_follow.forward);
            if (from.sqrMagnitude < 0.0001f) from = Vector3.back;
            var distance = BubbleFollowM + BubbleQueueStepM * QueueSlot;
            var goal = _follow.position + from.normalized * distance;
            goal.y = (TryGround(goal, out var groundY) ? groundY : _follow.position.y) + BubbleHeightM;
            goal.y += Mathf.Sin(_bubbleClock * 3f) * 0.08f;

            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-BubbleSmoothPerS * dt));
            if (_ring != null) _ring.Rotate(0f, BubbleRingSpinDegPerS * dt, 0f);
        }

        private void UpdateDelivered(float dt)
        {
            var to = _penSpot - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.05f)
            {
                var step = Mathf.Min(PenWalkSpeedMps * dt, to.magnitude);
                var next = transform.position + to.normalized * step;
                if (TryGround(next, out var y)) next.y = y;
                transform.position = next;
                transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            }
            _hopPhase += dt / HappyHopPeriodS;
            Lift(Parabola(_hopPhase), HappyHopM);
        }

        // ---------- Chão ----------

        // Área de trabalho do raycast (não é estado de jogo).
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[16];

        /// <summary>
        /// Chão logo abaixo de p. Ignora gatilhos e as peças de outros bichos e bolhas:
        /// os colisores de Art.Part só são destruídos no fim do quadro.
        /// </summary>
        private static bool TryGround(Vector3 p, out float y)
        {
            var from = new Vector3(p.x, p.y + GroundProbeUpM, p.z);
            var count = Physics.RaycastNonAlloc(from, Vector3.down, HitBuffer, GroundProbeUpM + GroundProbeDownM,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var bestY = p.y;
            for (var i = 0; i < count; i++)
            {
                var hit = HitBuffer[i];
                if (hit.distance >= best) continue;
                if (hit.collider.GetComponentInParent<Creature>() != null || hit.collider.GetComponentInParent<BubbleProjectile>() != null) continue;
                best = hit.distance;
                bestY = hit.point.y;
            }
            y = bestY;
            return best < float.MaxValue;
        }

        private static Vector3 Planar(Vector3 v) { v.y = 0f; return v; }

        // Sobe o desenho h01 (0..1) de um pulo de heightM metros; com a vida ligada, amassa na batida e estica no alto.
        private void Lift(float h01, float heightM)
        {
            _visual.localPosition = new Vector3(0f, h01 * heightM, 0f);
            if (!Vida.On) return;
            if (heightM <= 0f) { _visual.localScale = Vector3.one; return; }
            var y = 1f + (h01 < HopSquashBelow ? -HopSquash * (1f - h01 / HopSquashBelow) : HopStretch * (h01 - HopSquashBelow) / (1f - HopSquashBelow));
            var xz = 1f / Mathf.Sqrt(y);
            _visual.localScale = new Vector3(xz, y, xz);
        }

        /// <summary>0..1 de altura de um pulinho a cada volta inteira da fase.</summary>
        private static float Parabola(float phase)
        {
            var t = phase - Mathf.Floor(phase);
            return 4f * t * (1f - t);
        }

        // ---------- Visual ----------

        private static Color DefaultColor(string species)
        {
            switch (species)
            {
                case "fox": return new Color(0.95f, 0.5f, 0.12f);
                case "bunny": return new Color(0.96f, 0.96f, 0.96f);
                case "bird": return new Color(0.25f, 0.55f, 0.95f);
                case "frog": return new Color(0.3f, 0.75f, 0.3f);
                default: return new Color(0.8f, 0.6f, 0.9f);
            }
        }

        private void BuildVisual(Color color)
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _look = CreatureLook.Build(_visual, Species, color);
        }

        private void BuildRing()
        {
            ClearRing();
            _ring = new GameObject("BubbleRing").transform;
            _ring.SetParent(transform, false);
            _ring.localPosition = new Vector3(0f, 0.35f, 0f);
            var blue = new Color(0.65f, 0.88f, 1f);
            for (var i = 0; i < BubbleRingBeads; i++)
            {
                var angle = i * Mathf.PI * 2f / BubbleRingBeads;
                var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * BubbleRingRadiusM;
                Art.Part(PrimitiveType.Sphere, _ring, at, Vector3.one * 0.12f, blue);
            }
        }

        private void ClearRing()
        {
            if (_ring == null) return;
            Destroy(_ring.gameObject);
            _ring = null;
        }
    }
}
