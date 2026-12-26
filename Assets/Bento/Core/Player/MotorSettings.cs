namespace Bento.Core
{
    /// <summary>Números de ajuste do jeito de andar e pular. Os padrões foram pensados para uma criança de 6 anos.</summary>
    public sealed class MotorSettings
    {
        /// <summary>Velocidade andando, em m/s. 4,1 (pedido do pai: andar um pouco mais rápido; eram 3,5).</summary>
        public float WalkSpeed = 4.1f;
        /// <summary>Velocidade correndo, em m/s.</summary>
        public float RunSpeed = 5.5f;
        /// <summary>Quão rápido chega na velocidade alvo, em m/s².</summary>
        public float Acceleration = 30f;
        /// <summary>Fração da aceleração que vale no ar (0..1).</summary>
        public float AirControl = 0.6f;
        /// <summary>Altura do pulo, em metros.</summary>
        public float JumpHeight = 2.2f;
        /// <summary>Altura do segundo pulo, em metros.</summary>
        public float DoubleJumpHeight = 1.7f;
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

        /// <summary>Barrigada: tempo parado no ar antes de descer, em segundos.</summary>
        public float PoundHoldSeconds = 0.12f;
        /// <summary>Barrigada: velocidade de descida, em m/s.</summary>
        public float PoundSpeed = 22f;
        /// <summary>Quique: tempo depois de a barrigada pousar em que o pulo ainda vira quique, em segundos.</summary>
        public float PoundBounceWindow = 0.25f;
        /// <summary>Quique: altura do pulo, em metros.</summary>
        public float PoundBounceHeight = 2.6f;
        /// <summary>Arrancada: velocidade, em m/s.</summary>
        public float DashSpeed = 11f;
        /// <summary>Arrancada: duração, em segundos.</summary>
        public float DashSeconds = 0.5f;
        /// <summary>Arrancada: espera para repetir, contada a partir do fim, em segundos.</summary>
        public float DashCooldown = 0.6f;
        /// <summary>Tamanho mínimo do direcional para a ação virar arrancada em vez de rolar (0..1).</summary>
        public float DashMinInput = 0.3f;
        /// <summary>Pulo longo: altura do pulo dado durante a arrancada, em metros.</summary>
        public float LongJumpHeight = 1.3f;
        /// <summary>Vento para cima: quão rápido a subida chega à velocidade da coluna, em m/s².</summary>
        public float RiseAcceleration = 30f;
        /// <summary>Jato: velocidade de subida máxima que o jato alcança, em m/s.</summary>
        public float ThrustMaxRiseSpeed = 4f;
        /// <summary>Rolar: distância andada, em metros.</summary>
        public float RollDistance = 2.5f;
        /// <summary>Rolar: duração, em segundos.</summary>
        public float RollSeconds = 0.4f;
        /// <summary>
        /// Corrida: segundos de corrida com o fôlego cheio. 24 s (cartão 119, pedido do pai: o fôlego dobrou): eram 12 s.
        /// O fôlego vai de 0 a 1, então dobrar a capacidade com o mesmo gasto por segundo é dobrar este tempo e o de encher,
        /// e metade dos custos e da fração de reinício (o gasto e a recarga reais por segundo não mudam).
        /// </summary>
        public float RunStaminaSeconds = 24f;
        /// <summary>Corrida: segundos para o fôlego encher do zero. 4 s: a mesma recarga por segundo de antes (2 s para metade da capacidade).</summary>
        public float RunRefillSeconds = 4f;
        /// <summary>Corrida: segundos parado de correr antes de o fôlego começar a voltar.</summary>
        public float RunRefillDelay = 0.3f;
        /// <summary>Corrida: parte do fôlego (0..1) que precisa voltar para ligar de novo depois de acabar.</summary>
        public float RunRestartFraction = 0.125f;

        // --- Combinações com a corrida (cartão 65). Pensadas para não alcançar mais longe que o pulo longo da arrancada. ---
        /// <summary>Combinação: quanto um botão pode vir antes ou depois do outro e ainda valer "junto", em segundos.</summary>
        public float ComboWindow = 0.35f;
        /// <summary>Mergulho (corrida + pulo no chão): altura, em metros. Mais baixo que o pulo normal.</summary>
        public float DiveHeight = 1.2f;
        /// <summary>Mergulho: velocidade para a frente, em m/s. Mais comprido que o pulo correndo.</summary>
        public float DiveSpeed = 8f;
        /// <summary>Mergulho: parte do fôlego (0..1) que ele gasta.</summary>
        public float DiveStaminaCost = 0.075f;
        /// <summary>Cambalhota (corrida + pulo de novo no ar, uma vez): altura do impulso, em metros.</summary>
        public float SpinHeight = 0.35f;
        /// <summary>Cambalhota: empurrão extra para a frente, em m/s.</summary>
        public float SpinBoost = 0.3f;
        /// <summary>Cambalhota: duração da pirueta do boneco, em segundos.</summary>
        public float SpinSeconds = 0.45f;
        /// <summary>Escorregão (corrida + ação andando): velocidade, em m/s.</summary>
        public float SlideSpeed = 9f;
        /// <summary>Escorregão: duração, em segundos.</summary>
        public float SlideSeconds = 0.6f;
        /// <summary>Escorregão: parte do fôlego (0..1) que ele gasta.</summary>
        public float SlideStaminaCost = 0.075f;
        /// <summary>Pulo de parede (correndo, no ar, encostado numa parede): altura, em metros.</summary>
        public float WallJumpHeight = 1.2f;
        /// <summary>Pulo de parede: velocidade para longe da parede, em m/s.</summary>
        public float WallKickSpeed = 5f;
        /// <summary>Pulo de parede: tempo em que o empurrão manda no lado, em segundos.</summary>
        public float WallKickSeconds = 0.25f;
        /// <summary>Dancinha: tamanho do comando de andar que interrompe a dança (0..1).</summary>
        public float DanceStopInput = 0.2f;
    }
}
