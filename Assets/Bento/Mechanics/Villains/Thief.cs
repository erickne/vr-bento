using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum ThiefState { Guard, Flee, Stunned, Camp }

    /// <summary>
    /// Encapuzado pequeno que guarda uma peça na cabeça e foge com ela quando a criança chega.
    /// Bolha ou barrigada o atordoam: ele larga a peça, e a criança a recupera encostando.
    /// </summary>
    public sealed class Thief : MechanicBehaviour, IBubbleTarget, IToyTarget
    {
        private const float DefaultSpeedMps = 4.1f;
        private const float AlarmRadiusM = 6f;           // a criança chegou perto: foge
        private const float RunLegM = 8f;                // corre isto e para
        private const float RestS = 2f;                  // parada para a criança alcançar
        private const float CampArriveM = 0.3f;
        private const float BubbleStunS = 4f;
        private const float PoundStunS = 4f;
        private const float PoundRadiusM = 2.5f;
        private const float StunHoverM = 0.3f;
        private const float HoverLerp = 8f;              // por segundo
        private const float BodyScale = 0.7f;            // é pequeno
        private const float LootOnHeadM = 0.25f;         // folga da peça acima da cabeça
        private const float LootDropM = 0.7f;            // onde cai, à frente dele
        private const float LootHeightM = 0.35f;
        private const float LootSpinDegPerS = 90f;
        private const float LootBobM = 0.08f;
        private const float LootBobHz = 2f;
        private const float PickupRadiusM = 1.2f;
        private const float SitScaleY = 0.75f;
        private const float BubbleDiameterM = 1.3f;
        private const float BubbleCenterM = 0.6f;
        private const float BubbleHitCenterM = 0.5f;

        private string _kind;
        private float _speed;
        private Vector3 _camp;
        private Transform _visual;
        private Transform _loot;
        private Vector3 _lootBase;
        private VillainLook _body;
        private GameObject _bubble;
        private float _stun;
        private float _rest;
        private float _run;
        private float _hover;
        private IDisposable _poundSub;

        public ThiefState State { get; private set; } = ThiefState.Guard;
        /// <summary>Verdadeiro depois que a criança pegou a peça de volta.</summary>
        public bool Recovered { get; private set; }
        /// <summary>Verdadeiro quando a peça já caiu no chão.</summary>
        public bool Dropped { get; private set; }
        /// <summary>Onde a peça está agora, no mundo (na cabeça dele ou no chão).</summary>
        public Vector3 LootPosition => _loot != null ? _loot.position : transform.position;
        /// <summary>Para onde ele leva a peça.</summary>
        public Vector3 Camp => _camp;

        public Vector3 BubbleCenter => transform.position + Vector3.up * BubbleHitCenterM;
        public bool CanBeBubbled => State != ThiefState.Stunned;

        // Armas de brinquedo: o efeito mora no ToyStatus (o ímã puxa a peça roubada; ele desliga o ladrão enquanto dura).
        public Vector3 ToyCenter => BubbleCenter;
        public bool CanBeHit => true;
        public string ToyKind => "thief";
        public float ToyPower(string tool, float tablePower) => tablePower;
        public void OnToyHit(ToyHit hit) => ToyStatus.On(this).Apply(hit);

        protected override void OnInit(Params args)
        {
            _kind = args.GetString("steal", "gear").ToLowerInvariant();
            _speed = Mathf.Max(0.1f, args.GetFloat("speed", DefaultSpeedMps));
            Physics.SyncTransforms();
            if (VillainMotion.TryGround(transform.position, transform.position.y, 3f, 1f, null, out var y))
                transform.position = new Vector3(transform.position.x, y, transform.position.z);
            if (!VillainMotion.TryParsePoint(args.GetString("camp"), out var offset)) offset = new Vector3(0f, 0f, 12f);
            _camp = transform.position + offset;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            var model = new GameObject("Model").transform;
            model.SetParent(_visual, false);
            model.localScale = Vector3.one * BodyScale;
            _body = VillainLook.Build(model, "hooded");
            _bubble = VillainLook.BuildBubble(_visual, BubbleDiameterM, BubbleCenterM);
            _bubble.SetActive(false);
            BuildLoot(_body.HeightM * BodyScale + LootOnHeadM);
            _poundSub = Game.Events.Subscribe<ActionMove>(OnActionMove);
        }

        private void OnDestroy()
        {
            _poundSub?.Dispose();
            // A peça solta fica filha do nível, não do ladrão: some junto com ele.
            if (_loot != null && !_loot.IsChildOf(transform)) Destroy(_loot.gameObject);
        }

        public override bool Answers(string goal) => !Recovered && GoalKey.Matches(goal, "collect:" + _kind);

        private void BuildLoot(float height)
        {
            _loot = new GameObject("Loot").transform;
            _loot.SetParent(_visual, false);
            _loot.localPosition = new Vector3(0f, height, 0f);
            var gold = _kind == "gear" ? new Color(1f, 0.8f, 0.2f) : new Color(0.4f, 0.8f, 1f);
            var disc = Art.Part(PrimitiveType.Cylinder, _loot, Vector3.zero, new Vector3(0.35f, 0.05f, 0.35f), gold);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Sphere, _loot, Vector3.zero, Vector3.one * 0.14f, new Color(0.6f, 0.45f, 0.1f));
            foreach (var angle in new[] { 0f, 90f })
            {
                var tooth = Art.Part(PrimitiveType.Cube, _loot, Vector3.zero, new Vector3(0.5f, 0.1f, 0.08f), gold);
                tooth.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        // ---------- Bolha e barrigada ----------

        /// <summary>A bolha da criança acertou: ele fica preso e larga a peça.</summary>
        public void OnBubbleHit()
        {
            Game.Audio.Play(Cue.BubbleCatch, transform.position);
            Stun(BubbleStunS);
        }

        private void OnActionMove(ActionMove move)
        {
            if (move.Kind != "pound") return;
            if (Vector3.Distance(move.Position, transform.position) <= PoundRadiusM) Stun(PoundStunS);
        }

        private void Stun(float seconds)
        {
            if (State == ThiefState.Stunned) { _stun = Mathf.Max(_stun, seconds); return; }
            State = ThiefState.Stunned;
            Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.7f);
            _stun = seconds;
            _body.SetEyesClosed(true);
            _bubble.SetActive(true);
            Drop();
        }

        private void Drop()
        {
            if (Dropped || Recovered) return;
            Dropped = true;
            var at = transform.position + transform.forward * LootDropM;
            if (VillainMotion.TryGround(at, transform.position.y, 2f, 2f, null, out var y)) at.y = y;
            _loot.SetParent(transform.parent, true);
            _loot.rotation = Quaternion.identity;
            _lootBase = at + Vector3.up * LootHeightM;
            _loot.position = _lootBase;
            Game.Audio.Play(Cue.Deliver, at);
        }

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            if (Player == null) return;
            var dt = Time.deltaTime;
            switch (State)
            {
                case ThiefState.Guard: if (PlayerWithin(AlarmRadiusM)) StartFleeing(); break;
                case ThiefState.Flee: UpdateFlee(dt); break;
                case ThiefState.Stunned: UpdateStunned(dt); break;
            }
            Watch();
            var hoverGoal = State == ThiefState.Stunned ? StunHoverM : 0f;
            _hover = Mathf.Lerp(_hover, hoverGoal, 1f - Mathf.Exp(-HoverLerp * dt));
            _visual.localPosition = new Vector3(0f, _hover, 0f);
            _visual.localScale = new Vector3(1f, State == ThiefState.Camp ? SitScaleY : 1f, 1f);
            UpdateLoot(dt);
        }

        // Só o visual (o ladrão não muda o que faz): parado (descanso ou no esconderijo) e com a criança dançando perto,
        // assiste batendo palminha como os outros vilões; correndo, olha para trás; perto, encara a criança.
        private void Watch()
        {
            var still = State == ThiefState.Camp || (State == ThiefState.Flee && _rest > 0f);
            var to = Player.Body.position - transform.position;
            var dancing = still && DanceWatch.Dancing(Player) && PlayerWithin(DanceWatch.RadiusM)
                          && Mathf.Abs(to.y) < DanceWatch.HeightM;
            _body.SetDanceWatch(dancing);
            var looks = State != ThiefState.Stunned && (State == ThiefState.Flee || dancing || PlayerWithin(AlarmRadiusM));
            _body.LookAt(looks ? Player.Body : null);
        }

        private void StartFleeing()
        {
            State = ThiefState.Flee;
            // "Hã?!" e sai correndo: a mesma voz do macaco ladrão, curta.
            Game.Audio.Play(Cue.VoiceMonkeyWarn, transform.position, 0.6f);
            Boca.Grito(transform, (Game.Audio as SynthAudio)?.LastClip);
            _body.SetFleeing(true);
            _run = 0f;
            _rest = 0f;
        }

        private void UpdateFlee(float dt)
        {
            if (_rest > 0f) { _rest -= dt; return; }
            var to = VillainMotion.Planar(_camp - transform.position);
            if (to.magnitude < CampArriveM) { State = ThiefState.Camp; _body.SetFleeing(false); return; }
            var dir = to.normalized;
            var before = transform.position;
            var next = before + dir * Mathf.Min(_speed * dt, to.magnitude);
            if (!VillainMotion.TryStep(transform, next, dir, dt, Player.Body)) return;
            _run += (transform.position - before).magnitude;
            // Para a cada trecho para dar chance à criança. Sem a peça não há o que proteger.
            if (_run >= RunLegM && !Dropped) { _run = 0f; _rest = RestS; }
        }

        private void UpdateStunned(float dt)
        {
            _stun -= dt;
            if (_stun > 0f) return;
            _body.SetEyesClosed(false);
            _bubble.SetActive(false);
            var atCamp = VillainMotion.Planar(_camp - transform.position).magnitude < CampArriveM;
            State = atCamp ? ThiefState.Camp : ThiefState.Flee;
            _rest = 0f;
        }

        private void UpdateLoot(float dt)
        {
            if (_loot == null) return;
            _loot.Rotate(0f, LootSpinDegPerS * dt, 0f, Space.World);
            if (!Dropped) return;
            _loot.position = _lootBase + Vector3.up * (Mathf.Sin(Time.time * LootBobHz * Mathf.PI * 2f) * LootBobM);
            if (Recovered || !PlayerWithin(_lootBase, PickupRadiusM)) return;

            Recovered = true;
            Game.Audio.Play(Cue.Collect, _lootBase);
            Game.Events.Publish(new Collected { Kind = _kind, Amount = 1, Position = _lootBase });
            Destroy(_loot.gameObject);
            _loot = null;
        }
    }
}
