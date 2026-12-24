using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum MolePhase { Under, Warn, Up, Down }

    /// <summary>
    /// "mole": toupeira mineira que anda debaixo da terra (um monte de terra que se mexe). Chegando perto da criança,
    /// para, a terra treme e pula (aviso) e ela sai do chão; quem ainda estiver em cima volta ao ponto seguro. Fica de fora
    /// um tempo (a janela para pisar ou prender) e some de novo. Debaixo da terra, nada a pega.
    /// </summary>
    public sealed class Mole : Baddie
    {
        private const float UnderSpeedMps = 3f;
        private const float PopNearM = 0.5f;      // chegou debaixo da criança: a terra treme ali
        private const float WarnS = 1.0f;         // terra tremendo antes de sair
        private const float UpS = 2.6f;           // fora do chão: janela
        private const float DownS = 0.4f;
        private const float RestS = 1.2f;         // debaixo da terra, antes de seguir de novo
        private const float PopHitM = 1.0f;
        private const float RiseS = 0.25f;
        private const float HiddenDepthM = 1.4f;

        private Transform _mound;
        private float _clock;
        private float _rest;

        public MolePhase Phase { get; private set; } = MolePhase.Under;

        protected override string Type => "mole";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultSightM => 12f;
        protected override bool BubbleReach => Phase == MolePhase.Up;
        protected override bool StompWorks => Phase == MolePhase.Up;

        protected override void Setup(Params args)
        {
            _mound = BaddieLook.BuildMound(transform).transform;
            EnsureKit();
            SetDepth(1f);
        }

        protected override void Think(float dt)
        {
            _clock += dt;
            switch (Phase)
            {
                case MolePhase.Under: Under(dt); break;
                case MolePhase.Warn:
                    _mound.localPosition = new Vector3(Mathf.Sin(Time.time * 60f) * 0.08f, Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.12f, 0f);
                    if (_clock >= WarnS * Pace.Warn) Pop();
                    break;
                case MolePhase.Up:
                    SetDepth(1f - Mathf.Clamp01(_clock / RiseS));
                    if (Sees()) Face(ToPlayer, dt);
                    if (_clock >= UpS * Pace.Weak) Enter(MolePhase.Down);
                    break;
                default:
                    SetDepth(Mathf.Clamp01(_clock / DownS));
                    if (_clock >= DownS) { Enter(MolePhase.Under); _rest = RestS * Pace.Rest; }
                    break;
            }
        }

        private void Under(float dt)
        {
            _mound.localPosition = Vector3.zero;
            _rest -= dt;
            if (_rest > 0f) return;
            if (!Sees()) { GoHome(dt); return; }
            if (PlayerDistance <= PopNearM && !Fair.PlayerSafe)
            {
                Enter(MolePhase.Warn);
                Game.Audio.Play(Cue.MoleDig, transform.position);
                Game.Events.Publish(new VillainWarned { Look = Type, Move = "pop", Position = transform.position });
                return;
            }
            Walk(ToPlayer, UnderSpeedMps * Pace.Speed, dt);
        }

        private void Pop()
        {
            Enter(MolePhase.Up);
            Alert = false;
            _mound.localPosition = Vector3.zero;
            Game.Audio.Play(Cue.VillainLand, transform.position, 0.6f);
            if (Touching(PopHitM)) Catch();
        }

        private void Enter(MolePhase phase)
        {
            Phase = phase;
            _clock = 0f;
            Alert = phase == MolePhase.Warn;
        }

        // 0: de fora; 1: escondida debaixo da terra.
        private void SetDepth(float k)
        {
            Model.localPosition = new Vector3(0f, -HiddenDepthM * k, 0f);
            Model.gameObject.SetActive(k < 0.99f);
        }

        // Acordou do susto: volta para debaixo da terra.
        protected override void Woke() => Enter(MolePhase.Down);
    }
}
