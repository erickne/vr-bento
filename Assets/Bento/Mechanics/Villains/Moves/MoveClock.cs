using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>As fases de todo ataque: pronto, aviso, ação, fraqueza (tonto ou cansado).</summary>
    public enum MovePhase { Ready, Warn, Act, Weak }

    /// <summary>
    /// Relógio de um ataque, sem Unity por trás: aviso, ação, janela de fraqueza e pausa até o próximo.
    /// Lógica pura para testar em EditMode; quem mexe no corpo é o MoveKit.
    /// </summary>
    public sealed class MoveClock
    {
        private readonly float _warnS, _actS, _weakS, _restS;
        private float _weakScale = 1f;

        /// <summary>Monta o relógio. firstS é a espera antes do primeiro ataque.</summary>
        public MoveClock(float warnS, float actS, float weakS, float restS, float firstS)
        {
            _warnS = Mathf.Max(0f, warnS);
            _actS = Mathf.Max(0f, actS);
            _weakS = Mathf.Max(0f, weakS);
            _restS = Mathf.Max(0f, restS);
            Cooldown = Mathf.Max(0f, firstS);
        }

        public MovePhase Phase { get; private set; } = MovePhase.Ready;
        /// <summary>Segundos desde que a fase atual começou.</summary>
        public float Elapsed { get; private set; }
        /// <summary>Duração da fase atual.</summary>
        public float Length { get; private set; }
        /// <summary>Segundos até poder começar de novo (só conta em Ready).</summary>
        public float Cooldown { get; private set; }
        /// <summary>De 0 a 1 dentro da fase atual.</summary>
        public float Progress => Length > 0f ? Mathf.Clamp01(Elapsed / Length) : 1f;
        /// <summary>Fora de Ready: o ataque está em andamento.</summary>
        public bool Busy => Phase != MovePhase.Ready;
        public bool CanStart => Phase == MovePhase.Ready && Cooldown <= 0f;
        /// <summary>Duração escrita do aviso, da ação, da fraqueza e da pausa.</summary>
        public float WarnS => _warnS;
        public float ActS => _actS;
        public float WeakS => _weakS;
        public float RestS => _restS;

        /// <summary>Começa o aviso. Falso se não estava pronto.</summary>
        public bool Start()
        {
            if (!CanStart) return false;
            _weakScale = 1f;
            Enter(MovePhase.Warn, _warnS);
            Settle();
            return true;
        }

        /// <summary>Avança o tempo. Verdadeiro se a fase mudou neste passo.</summary>
        public bool Tick(float dt)
        {
            if (Phase == MovePhase.Ready) { Cooldown -= dt; return false; }
            Elapsed += dt;
            if (Elapsed < Length) return false;
            Advance();
            Settle();
            return true;
        }

        /// <summary>Termina a ação antes da hora (bateu na parede, pousou). weakScale estica a fraqueza.</summary>
        public void EndAct(float weakScale = 1f)
        {
            if (Phase != MovePhase.Act) return;
            _weakScale = Mathf.Max(0f, weakScale);
            Advance();
            Settle();
        }

        /// <summary>Interrompe tudo (levou golpe): volta a Ready com a pausa inteira.</summary>
        public void Cancel()
        {
            Enter(MovePhase.Ready, 0f);
            Cooldown = _restS;
        }

        private void Advance()
        {
            switch (Phase)
            {
                case MovePhase.Warn: Enter(MovePhase.Act, _actS); break;
                case MovePhase.Act: Enter(MovePhase.Weak, _weakS * _weakScale); break;
                default: Enter(MovePhase.Ready, 0f); Cooldown = _restS; break;
            }
        }

        // Pula fases de duração zero (o tiro não tem ação demorada nem fraqueza).
        private void Settle()
        {
            for (var i = 0; i < 3 && Phase != MovePhase.Ready && Length <= 0f; i++) Advance();
        }

        private void Enter(MovePhase phase, float length)
        {
            Phase = phase;
            Length = length;
            Elapsed = 0f;
        }
    }
}
