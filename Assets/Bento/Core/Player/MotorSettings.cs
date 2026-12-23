namespace Bento.Core
{
    /// <summary>Números de ajuste do jeito de andar e pular. Os padrões foram pensados para uma criança de 6 anos.</summary>
    public sealed class MotorSettings
    {
        /// <summary>Velocidade andando, em m/s.</summary>
        public float WalkSpeed = 3.5f;
        /// <summary>Velocidade correndo, em m/s.</summary>
        public float RunSpeed = 5.5f;
        /// <summary>Quão rápido chega na velocidade alvo, em m/s².</summary>
        public float Acceleration = 30f;
        /// <summary>Fração da aceleração que vale no ar (0..1).</summary>
        public float AirControl = 0.6f;
        /// <summary>Altura do pulo, em metros.</summary>
        public float JumpHeight = 1.7f;
        /// <summary>Altura do segundo pulo, em metros.</summary>
        public float DoubleJumpHeight = 1.4f;
        /// <summary>Gravidade, em m/s².</summary>
        public float Gravity = 25f;
        /// <summary>Gravidade extra ao cair: queda mais firme que a subida.</summary>
        public float FallGravityMultiplier = 1.6f;
        /// <summary>Soltar o botão cedo multiplica a velocidade de subida por isto.</summary>
        public float JumpCutMultiplier = 0.5f;
        /// <summary>Tempo depois de sair do chão em que ainda pode pular, em segundos.</summary>
        public float CoyoteTime = 0.15f;
        /// <summary>Tempo antes de tocar o chão em que o aperto de pulo fica guardado, em segundos.</summary>
        public float JumpBuffer = 0.15f;
        /// <summary>Velocidade máxima de queda ao planar, em m/s.</summary>
        public float GlideFallSpeed = 2f;
        /// <summary>Velocidade máxima de queda, em m/s.</summary>
        public float MaxFallSpeed = 20f;
        /// <summary>Giro do corpo, em graus por segundo.</summary>
        public float TurnSpeed = 720f;
    }
}
