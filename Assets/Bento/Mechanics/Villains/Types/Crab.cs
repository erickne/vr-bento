using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "crab": caranguejo com um casco grosso na frente. A bolha estoura no casco: pega por trás (a seta amarela aponta
    /// as costas) ou pisando. De tempos em tempos ele cansa, para e abre o casco (a seta pula para cima): aí a bolha pega
    /// de qualquer lado. Três golpes no máximo, em qualquer dificuldade. Encostar nas garras: volta ao ponto seguro.
    /// </summary>
    public sealed class Crab : Baddie
    {
        private const float TurnDegPerS = 55f;    // vira devagar: dá para dar a volta
        private const float ClawHz = 4f;
        private const float BlockFlashS = 0.3f;
        public const float ClosedS = 3f;          // anda fechado este tempo...
        public const float OpenS = 2.5f;          // ...e para com o casco aberto este (não muda com a dificuldade)
        public const int CrabHits = 3;            // no máximo 3 golpes, mesmo no difícil
        private const float OpenShellDeg = -75f;  // o casco levanta como uma tampa
        private const float HintM = 7f;           // perto assim, a seta mostra as costas

        private Transform _shell, _clawL, _clawR;
        private float _flash;
        private float _clock;

        /// <summary>O casco está aberto agora: a bolha pega de qualquer lado.</summary>
        public bool Open { get; private set; }

        protected override string Type => "crab";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override int MaxHits => CrabHits;
        protected override float DefaultSpeedMps => 2f;
        protected override float DefaultSightM => 9f;
        protected override float BodyRadius => 0.6f * Reach;   // largo de garra a garra
        protected override bool BubbleWorks => Open || MoveMath.Behind(transform.position, transform.forward, Player.Body.position);
        protected override bool HasGuard => true;   // o ímã arranca o casco por uns segundos
        protected override bool FlipsWhenDisarmed => true;   // sem casco, cai de costas com as perninhas para cima
        protected override bool WeakNow => Open || PlayerDistance < HintM;
        protected override Vector3 WeakSpot => Open ? Vector3.up * (HeightM + 0.9f) : new Vector3(0f, HeightM + 0.5f, -0.9f);

        protected override void Setup(Params args)
        {
            _shell = Body.Get("Shell");
            _clawL = Body.Get("ClawL");
            _clawR = Body.Get("ClawR");
            _clock = ClosedS;
            EnsureKit();
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            if (_clock <= 0f) SetOpen(!Open);
            _flash -= dt;
            if (Open)
            {
                // Cansado: parado, casco levantado, garras para baixo. Não pega ninguém.
                Moves.Cancel();
                _clawL.localRotation = _clawR.localRotation = Quaternion.Euler(30f, 0f, 0f);
                return;
            }
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            _shell.localScale = Vector3.one * (_flash > 0f ? 1.15f : 1f);
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            // Vira devagar para a criança e anda para ela.
            var want = Quaternion.LookRotation(ToPlayer, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, TurnDegPerS * Pace.Speed * dt);
            var near = PlayerDistance < 3f;
            var snap = near ? Mathf.Sin(Time.time * ClawHz * Mathf.PI * 2f) * 20f : 0f;
            _clawL.localRotation = Quaternion.Euler(snap, 0f, 0f);
            _clawR.localRotation = Quaternion.Euler(-snap, 0f, 0f);
            if (Vector3.Angle(transform.forward, ToPlayer) < 60f)
            {
                var here = transform.rotation;
                Walk(ToPlayer, Speed, dt);
                transform.rotation = here;   // anda sem virar mais rápido que o casco
            }
        }

        private void SetOpen(bool open)
        {
            Open = open;
            _clock = open ? OpenS : ClosedS;
            _shell.localRotation = open ? Quaternion.Euler(OpenShellDeg, 0f, 0f) : Quaternion.identity;
            _shell.localScale = Vector3.one;
            if (open) Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.7f);
        }

        // Levou golpe: fecha e recomeça a conta (abre de novo logo depois de acordar).
        protected override void Hurt() { SetOpen(false); _clock = ClosedS * 0.5f; }

        protected override void Blocked() => _flash = BlockFlashS;
    }
}
