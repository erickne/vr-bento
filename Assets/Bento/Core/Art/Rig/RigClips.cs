using UnityEngine;

namespace Bento.Core
{
    /// <summary>O que um clipe precisa saber num quadro: relógio, passo, velocidade e o tamanho do boneco.</summary>
    public struct RigFrame
    {
        /// <summary>Relógio do boneco, em segundos.</summary>
        public float Time;
        /// <summary>Fase do passo, em radianos (anda com a distância percorrida).</summary>
        public float Phase;
        /// <summary>Quanto está andando: 0 parado, 1 passo inteiro.</summary>
        public float Move;
        /// <summary>Quanto está correndo: 0 andando, 1 correndo.</summary>
        public float Run;
        /// <summary>Abertura da passada de cada perna agora, em graus.</summary>
        public float Swing;
        /// <summary>Comprimento da perna (quadril até a sola), em metros.</summary>
        public float Leg;
        /// <summary>Altura do boneco, em metros.</summary>
        public float Size;
        /// <summary>Velocidade vertical, em m/s (positiva subindo).</summary>
        public float Vertical;
        /// <summary>Número próprio de cada boneco, para dois iguais não mexerem igualzinho.</summary>
        public float Seed;
        public RigGait Gait;
    }

    /// <summary>
    /// Os clipes por código. Cada um escreve numa pose vazia o quanto cada junta sai do repouso.
    /// Convenção (Unity): braço e perna pendurados vão para a frente com X negativo e para fora com Z
    /// (esquerdo negativo, direito positivo); tronco inclina para a frente com X positivo; cabeça vira com Y.
    /// </summary>
    public static class RigClips
    {
        private const float TwoPi = Mathf.PI * 2f;
        private const float BreathHz = 0.45f;
        private const float BreathStretch = 0.018f;
        private const float ArmSwingFactor = 0.9f;      // braço balança 90% da perna
        private const float KneeLiftDegrees = 55f;      // dobra do joelho na perna que vai para a frente
        private const float WalkLeanDegrees = 5f;
        private const float RunLeanDegrees = 12f;
        private const float WaddleRollDegrees = 9f;
        private const float HopHeightLegs = 0.55f;      // altura do pulinho do coelho, em pernas

        // ---------- Clipes que repetem ----------

        /// <summary>Parado respirando, andar e correr, juntos e misturados por Move e Run.</summary>
        public static void Normal(in RigFrame f, RigPose p)
        {
            var still = 1f - f.Move;
            var t = f.Time;
            var breath = Mathf.Sin(t * BreathHz * TwoPi);

            // Parado: respira, troca o peso de pé, olha em volta devagar.
            p.Stretch += BreathStretch * breath * still;
            p.R(RigJoint.Torso, 1.5f * breath * still, 0f, 0f);
            p.R(RigJoint.Head, (-2f * breath + 4f * Ease.Wobble(t * 0.3f, f.Seed)) * still,
                16f * Ease.Wobble(t * 0.22f, f.Seed + 1f) * still, 4f * Ease.Wobble(t * 0.2f, f.Seed + 2f) * still);
            p.P(RigJoint.Hips, 0.025f * f.Size * Mathf.Sin(t * 0.33f * TwoPi) * still, 0f, 0f);
            p.R(RigJoint.Hips, 0f, 0f, 2.5f * Mathf.Sin(t * 0.33f * TwoPi) * still);
            p.R(RigJoint.ArmL, 2f * breath * still, 0f, -(5f + 3f * breath) * still);
            p.R(RigJoint.ArmR, 2f * breath * still, 0f, (5f + 3f * breath) * still);
            p.R(RigJoint.ElbowL, -10f * still, 0f, 0f);
            p.R(RigJoint.ElbowR, -10f * still, 0f, 0f);
            Twitch(t, f.Seed, still, p);

            var wag = Mathf.Sin(t * (0.8f + 2.5f * f.Move) * TwoPi);
            p.R(RigJoint.Tail, 0f, (14f + 22f * f.Move) * wag, 0f);
            p.R(RigJoint.Tail2, 0f, (10f + 18f * f.Move) * Mathf.Sin(t * (0.8f + 2.5f * f.Move) * TwoPi - 0.9f), 0f);

            if (f.Move <= 0.001f && f.Gait != RigGait.Float) return;
            switch (f.Gait)
            {
                case RigGait.Biped: Biped(f, p); break;
                case RigGait.Quadruped: Quadruped(f, p); break;
                case RigGait.Hopper: Hopper(f, p); break;
                case RigGait.Waddle: Waddle(f, p); break;
                default: Float(f, p); break;
            }
        }

        // Orelhas que mexem sozinhas de vez em quando.
        private static void Twitch(float t, float seed, float still, RigPose p)
        {
            var k = Mathf.Max(0f, Mathf.Sin(t * 0.37f * TwoPi + seed));
            var flick = Mathf.Pow(k, 24f) * 18f;
            p.R(RigJoint.EarL, -flick, 0f, -flick * 0.5f);
            p.R(RigJoint.EarR, -Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.29f * TwoPi + seed + 2f)), 24f) * 18f, 0f, 0f);
            p.R(RigJoint.Antenna, 6f * Mathf.Sin(t * 0.7f * TwoPi) * still, 0f, 4f * Mathf.Sin(t * 0.5f * TwoPi));
        }

        // Uma perna (quadril, joelho, pé): pitch para a frente negativo; o joelho dobra quando a perna vem para a frente.
        private static void Leg(RigPose p, RigJoint hip, RigJoint knee, RigJoint foot, float phase, float swing, float lift)
        {
            var pitch = -swing * Mathf.Sin(phase);
            var coming = Mathf.Max(0f, Mathf.Cos(phase));       // a perna está indo para a frente (no ar)
            var bend = lift * coming * coming;
            p.R(hip, pitch - bend * 0.35f, 0f, 0f);
            p.R(knee, bend, 0f, 0f);
            p.R(foot, -(pitch - bend * 0.35f + bend) * 0.85f, 0f, 0f);
        }

        // Quanto o quadril desce para os pés não saírem do chão com as pernas abertas.
        private static float Drop(in RigFrame f, float phase) =>
            -f.Leg * (1f - Mathf.Cos(f.Swing * Mathf.Deg2Rad * Mathf.Sin(phase)));

        private static void Biped(in RigFrame f, RigPose p)
        {
            var phi = f.Phase;
            var lift = KneeLiftDegrees * (0.7f + 0.6f * f.Run) * f.Move;
            Leg(p, RigJoint.LegL, RigJoint.KneeL, RigJoint.FootL, phi, f.Swing, lift);
            Leg(p, RigJoint.LegR, RigJoint.KneeR, RigJoint.FootR, phi + Mathf.PI, f.Swing, lift);
            var arm = f.Swing * ArmSwingFactor * Mathf.Sin(phi);
            p.R(RigJoint.ArmL, arm, 0f, -4f * f.Move);
            p.R(RigJoint.ArmR, -arm, 0f, 4f * f.Move);
            p.R(RigJoint.ElbowL, -(20f + 45f * f.Run) * f.Move, 0f, 0f);
            p.R(RigJoint.ElbowR, -(20f + 45f * f.Run) * f.Move, 0f, 0f);
            // Quadril desce com as pernas abertas; correndo, sobe no meio do passo (o voo da corrida).
            var bounce = Drop(f, phi) + f.Run * f.Leg * 0.07f * Mathf.Abs(Mathf.Cos(phi));
            p.P(RigJoint.Hips, 0f, bounce, 0f);
            p.R(RigJoint.Hips, 0f, 7f * Mathf.Sin(phi) * f.Move, 3f * Mathf.Cos(phi) * f.Move);
            var lean = Mathf.Lerp(WalkLeanDegrees, RunLeanDegrees, f.Run) * f.Move;
            p.R(RigJoint.Torso, lean, -10f * Mathf.Sin(phi) * f.Move, 0f);
            p.R(RigJoint.Head, -lean * 0.6f + 3f * Mathf.Cos(phi * 2f) * f.Move, 3f * Mathf.Sin(phi) * f.Move, 0f);
            p.Stretch += 0.03f * f.Run * Mathf.Cos(phi * 2f);
        }

        private static void Quadruped(in RigFrame f, RigPose p)
        {
            var phi = f.Phase;
            var lift = KneeLiftDegrees * 0.7f * f.Move;
            // Trote: traseira esquerda junto com a dianteira direita.
            Leg(p, RigJoint.LegL, RigJoint.KneeL, RigJoint.FootL, phi, f.Swing, lift);
            Leg(p, RigJoint.LegR, RigJoint.KneeR, RigJoint.FootR, phi + Mathf.PI, f.Swing, lift);
            p.R(RigJoint.FrontR, -f.Swing * Mathf.Sin(phi), 0f, 0f);
            p.R(RigJoint.FrontL, -f.Swing * Mathf.Sin(phi + Mathf.PI), 0f, 0f);
            p.P(RigJoint.Hips, 0f, Drop(f, phi) + f.Run * f.Leg * 0.12f * Mathf.Abs(Mathf.Cos(phi)), 0f);
            p.R(RigJoint.Hips, 3f * Mathf.Sin(phi * 2f) * f.Move, 0f, 2f * Mathf.Sin(phi) * f.Move);
            p.R(RigJoint.Head, -4f * Mathf.Sin(phi * 2f) * f.Move, 0f, 0f);
            p.R(RigJoint.EarL, -12f * f.Run, 0f, 0f);
            p.R(RigJoint.EarR, -12f * f.Run, 0f, 0f);
        }

        // Pula com as duas patas juntas: agacha, voa e pousa a cada ciclo do passo.
        private static void Hopper(in RigFrame f, RigPose p)
        {
            var c = Mathf.Repeat(f.Phase, TwoPi) / TwoPi;       // 0..1 em cada pulo
            var air = Mathf.Sin(Mathf.Clamp01((c - 0.2f) / 0.8f) * Mathf.PI);   // 0 no chão, 1 no alto
            var crouch = c < 0.2f ? Mathf.Sin(c / 0.2f * Mathf.PI) : 0f;
            p.P(RigJoint.Hips, 0f, (air * HopHeightLegs - crouch * 0.15f) * f.Leg * 2f * f.Move, 0f);
            p.Stretch += (air * 0.12f - crouch * 0.18f) * f.Move;
            var push = (air * 45f - crouch * 20f) * f.Move;
            p.R(RigJoint.LegL, push, 0f, 0f);
            p.R(RigJoint.LegR, push, 0f, 0f);
            p.R(RigJoint.FrontL, -air * 35f * f.Move, 0f, 0f);
            p.R(RigJoint.FrontR, -air * 35f * f.Move, 0f, 0f);
            p.R(RigJoint.Hips, (-air * 12f + crouch * 8f) * f.Move, 0f, 0f);
            p.R(RigJoint.EarL, -air * 25f * f.Move, 0f, 0f);
            p.R(RigJoint.EarR, -air * 25f * f.Move, 0f, 0f);
        }

        // Pato e pinguim: passinho curto e o corpo rebolando de um lado para o outro.
        private static void Waddle(in RigFrame f, RigPose p)
        {
            var phi = f.Phase;
            Leg(p, RigJoint.LegL, RigJoint.KneeL, RigJoint.FootL, phi, f.Swing, 20f * f.Move);
            Leg(p, RigJoint.LegR, RigJoint.KneeR, RigJoint.FootR, phi + Mathf.PI, f.Swing, 20f * f.Move);
            p.R(RigJoint.Hips, 0f, 6f * Mathf.Sin(phi) * f.Move, WaddleRollDegrees * Mathf.Sin(phi) * f.Move);
            p.P(RigJoint.Hips, 0f, 0.03f * f.Size * Mathf.Abs(Mathf.Cos(phi)) * f.Move, 0f);
            p.R(RigJoint.Head, 0f, 0f, -WaddleRollDegrees * 0.6f * Mathf.Sin(phi) * f.Move);
            p.R(RigJoint.WingL, 0f, 0f, -(15f + 10f * Mathf.Sin(phi)) * f.Move);
            p.R(RigJoint.WingR, 0f, 0f, (15f - 10f * Mathf.Sin(phi)) * f.Move);
        }

        private static void Float(in RigFrame f, RigPose p)
        {
            var t = f.Time;
            p.P(RigJoint.Hips, 0f, 0.04f * f.Size * Mathf.Sin(t * 1.3f * TwoPi), 0f);
            p.R(RigJoint.Hips, 14f * f.Move, 0f, 3f * Mathf.Sin(t * 0.9f * TwoPi));
            var dangle = 10f * Mathf.Sin(t * 1.3f * TwoPi - 1f);
            p.R(RigJoint.LegL, 12f * f.Move + dangle, 0f, -4f);
            p.R(RigJoint.LegR, 12f * f.Move + dangle * 0.8f, 0f, 4f);
            p.R(RigJoint.ArmL, 18f * f.Move + dangle * 0.6f, 0f, -12f);
            p.R(RigJoint.ArmR, 18f * f.Move + dangle * 0.6f, 0f, 12f);
        }

        /// <summary>No ar: subindo, braços para cima e um joelho alto; caindo, braços abertos e pernas soltas.</summary>
        public static void Air(in RigFrame f, RigPose p)
        {
            var up = Mathf.Clamp01(f.Vertical / 3f);
            var down = Mathf.Clamp01(-f.Vertical / 4f);
            var flail = Mathf.Sin(f.Time * 9f);
            p.R(RigJoint.ArmL, -130f * up - 25f * down + 8f * flail * down, 0f, -25f * up - 70f * down);
            p.R(RigJoint.ArmR, -130f * up - 25f * down - 8f * flail * down, 0f, 25f * up + 70f * down);
            p.R(RigJoint.ElbowL, -25f, 0f, 0f);
            p.R(RigJoint.ElbowR, -25f, 0f, 0f);
            p.R(RigJoint.LegL, -40f * up - 10f * down, 0f, -12f * down);
            p.R(RigJoint.KneeL, 70f * up + 25f * down, 0f, 0f);
            p.R(RigJoint.LegR, 12f * up + 8f * down, 0f, 12f * down);
            p.R(RigJoint.KneeR, 25f * up + 35f * down, 0f, 0f);
            p.R(RigJoint.FrontL, -35f * up + 20f * down, 0f, 0f);
            p.R(RigJoint.FrontR, -35f * up + 20f * down, 0f, 0f);
            p.R(RigJoint.Torso, -6f * up + 6f * down, 0f, 0f);
            p.R(RigJoint.Head, -8f * up + 10f * down, 0f, 0f);
            p.R(RigJoint.EarL, 20f * down - 20f * up, 0f, 0f);
            p.R(RigJoint.EarR, 20f * down - 20f * up, 0f, 0f);
            p.Stretch += 0.08f * up - 0.03f * down;
            Flap(f.Time, 5f, 1f, p);
        }

        /// <summary>Comemorar: pulinhos, braços para cima acenando, cabeça de um lado para o outro.</summary>
        public static void Cheer(in RigFrame f, RigPose p)
        {
            var t = f.Time;
            var h = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.2f));
            p.P(RigJoint.Hips, 0f, 0.13f * f.Size * h, 0f);
            p.Stretch += h > 0.25f ? 0.1f * h : -0.14f * (1f - h / 0.25f);
            p.R(RigJoint.ArmL, -160f, 0f, -25f - 20f * Mathf.Sin(t * 7f));
            p.R(RigJoint.ArmR, -160f, 0f, 25f - 20f * Mathf.Sin(t * 7f + 1.3f));
            p.R(RigJoint.FrontL, -50f * h, 0f, 0f);
            p.R(RigJoint.FrontR, -50f * h, 0f, 0f);
            p.R(RigJoint.KneeL, 40f * h, 0f, 0f);
            p.R(RigJoint.KneeR, 40f * h, 0f, 0f);
            p.R(RigJoint.LegL, -15f * h, 0f, -6f);
            p.R(RigJoint.LegR, -15f * h, 0f, 6f);
            p.R(RigJoint.Torso, -8f, 0f, 0f);
            p.R(RigJoint.Head, -12f, 0f, 12f * Mathf.Sin(t * 3.3f));
            p.R(RigJoint.EarL, -10f * h, 0f, -15f * h);
            p.R(RigJoint.EarR, -10f * h, 0f, 15f * h);
            p.R(RigJoint.Tail, 0f, 35f * Mathf.Sin(t * 9f), 0f);
            Flap(t, 6f, 1f, p);
        }

        /// <summary>Tonto: cabeça e tronco rodando, braços moles, joelhos bambos.</summary>
        public static void Dizzy(in RigFrame f, RigPose p)
        {
            var a = f.Time * 0.9f * TwoPi;
            p.R(RigJoint.Head, 12f * Mathf.Sin(a), 0f, 14f * Mathf.Cos(a));
            p.R(RigJoint.Torso, 6f * Mathf.Cos(a), 0f, 7f * Mathf.Sin(a));
            p.P(RigJoint.Hips, 0.04f * f.Size * Mathf.Sin(a), -0.03f * f.Size, 0f);
            p.R(RigJoint.ArmL, 10f * Mathf.Cos(a), 0f, -18f - 12f * Mathf.Sin(a));
            p.R(RigJoint.ArmR, 10f * Mathf.Cos(a + 1f), 0f, 18f - 12f * Mathf.Sin(a));
            p.R(RigJoint.KneeL, 18f + 10f * Mathf.Sin(a), 0f, 0f);
            p.R(RigJoint.KneeR, 18f - 10f * Mathf.Sin(a), 0f, 0f);
            p.R(RigJoint.LegL, -9f, 0f, -6f);
            p.R(RigJoint.LegR, -9f, 0f, 6f);
            p.R(RigJoint.EarL, 35f, 0f, -20f);
            p.R(RigJoint.EarR, 35f, 0f, 20f);
            p.R(RigJoint.Antenna, 20f * Mathf.Sin(a * 2f), 0f, 20f * Mathf.Cos(a * 2f));
            p.Stretch += -0.04f + 0.03f * Mathf.Sin(a * 2f);
        }

        /// <summary>Preso na bolha: sobe e desce devagar, gira um pouco e nada no ar com braços e pernas.</summary>
        public static void Trapped(in RigFrame f, RigPose p)
        {
            var t = f.Time;
            var swim = Mathf.Sin(t * 2.4f * TwoPi);
            p.P(RigJoint.Hips, 0f, 0.05f * f.Size * Mathf.Sin(t * 1.1f * TwoPi), 0f);
            p.R(RigJoint.Hips, 8f * Mathf.Cos(t * 0.6f * TwoPi), 0f, 12f * Mathf.Sin(t * 0.7f * TwoPi));
            p.R(RigJoint.ArmL, -70f + 40f * swim, 0f, -35f);
            p.R(RigJoint.ArmR, -70f - 40f * swim, 0f, 35f);
            p.R(RigJoint.FrontL, -30f + 35f * swim, 0f, 0f);
            p.R(RigJoint.FrontR, -30f - 35f * swim, 0f, 0f);
            p.R(RigJoint.LegL, 25f * swim, 0f, -8f);
            p.R(RigJoint.LegR, -25f * swim, 0f, 8f);
            p.R(RigJoint.KneeL, 30f + 15f * swim, 0f, 0f);
            p.R(RigJoint.KneeR, 30f - 15f * swim, 0f, 0f);
            p.R(RigJoint.Head, -6f, 40f * Ease.Wobble(t * 0.5f, f.Seed), 0f);
            p.R(RigJoint.EarL, 25f, 0f, -10f);
            p.R(RigJoint.EarR, 25f, 0f, 10f);
            p.R(RigJoint.Tail, 0f, 25f * swim, 0f);
            Flap(t, 2.4f, 0.7f, p);
        }

        /// <summary>Fugindo: corre baixinho, orelhas para trás, rabo para cima e uma olhada para trás.</summary>
        public static void Flee(in RigFrame f, RigPose p)
        {
            var t = f.Time;
            p.P(RigJoint.Hips, 0f, -0.04f * f.Size, 0f);
            p.R(RigJoint.EarL, -55f, 0f, -10f);
            p.R(RigJoint.EarR, -55f, 0f, 10f);
            p.R(RigJoint.Tail, -35f, 0f, 0f);
            p.R(RigJoint.Head, -8f, 35f * Mathf.Max(0f, Ease.Wobble(t * 0.6f, f.Seed)), 0f);
            p.R(RigJoint.ArmL, -120f + 25f * Mathf.Sin(t * 14f), 0f, -20f);
            p.R(RigJoint.ArmR, -120f + 25f * Mathf.Sin(t * 14f + 2f), 0f, 20f);
            Flap(t, 7f, 1f, p);
        }

        /// <summary>Voando parado: asas batendo e o corpo subindo a cada batida.</summary>
        public static void Fly(in RigFrame f, RigPose p)
        {
            var t = f.Time;
            Flap(t, 4f, 1.2f, p);
            p.P(RigJoint.Hips, 0f, 0.05f * f.Size * Mathf.Sin(t * 4f * TwoPi - 1.2f), 0f);
            p.R(RigJoint.Hips, 12f * f.Move, 0f, 0f);
            p.R(RigJoint.LegL, 25f, 0f, 0f);
            p.R(RigJoint.LegR, 25f, 0f, 0f);
        }

        // Asas: para cima e para baixo; WingL sobe com Z negativo, WingR com Z positivo.
        private static void Flap(float t, float hz, float k, RigPose p)
        {
            var a = (15f + 45f * Mathf.Sin(t * hz * TwoPi)) * k;
            p.R(RigJoint.WingL, 0f, 0f, -a);
            p.R(RigJoint.WingR, 0f, 0f, a);
        }

        /// <summary>Toca o clipe repetido do modo pedido.</summary>
        public static void Sample(RigMode mode, in RigFrame f, RigPose p)
        {
            switch (mode)
            {
                case RigMode.Normal: Normal(f, p); break;
                case RigMode.Air: Air(f, p); break;
                case RigMode.Cheer: Cheer(f, p); break;
                case RigMode.Dizzy: Dizzy(f, p); break;
                case RigMode.Trapped: Trapped(f, p); break;
                case RigMode.Flee: Normal(f, p); Flee(f, p); break;
                case RigMode.Fly: Fly(f, p); break;
            }
        }

        // ---------- Movimentos de uma vez só ----------

        /// <summary>Quanto cada movimento de uma vez dura, em segundos.</summary>
        public static float Duration(RigShot shot)
        {
            switch (shot)
            {
                case RigShot.Jump: return 0.45f;
                case RigShot.Land: return 0.45f;
                case RigShot.Scared: return 0.8f;
                case RigShot.Attack: return 1.0f;
                case RigShot.Look: return 1.9f;
                case RigShot.Hop: return 0.6f;
                case RigShot.Hit: return 0.55f;
                default: return 0f;
            }
        }

        /// <summary>Escreve em p o movimento de uma vez no instante t (segundos desde o começo).</summary>
        public static void Shot(RigShot shot, float t, in RigFrame f, RigPose p)
        {
            switch (shot)
            {
                case RigShot.Jump:
                    p.Stretch += 0.2f * Ease.Spring(t, 2f, 5f);
                    p.R(RigJoint.LegL, 10f, 0f, 0f);
                    p.R(RigJoint.LegR, 10f, 0f, 0f);
                    break;
                case RigShot.Land:
                {
                    var k = Ease.Spring(t, 2.6f, 7f);
                    p.Stretch += -0.26f * k;
                    var sink = Mathf.Max(0f, k);
                    p.P(RigJoint.Hips, 0f, -0.12f * f.Leg * sink, 0f);
                    p.R(RigJoint.LegL, -30f * sink, 0f, 0f);
                    p.R(RigJoint.LegR, -30f * sink, 0f, 0f);
                    p.R(RigJoint.KneeL, 60f * sink, 0f, 0f);
                    p.R(RigJoint.KneeR, 60f * sink, 0f, 0f);
                    p.R(RigJoint.FootL, -30f * sink, 0f, 0f);
                    p.R(RigJoint.FootR, -30f * sink, 0f, 0f);
                    p.R(RigJoint.ArmL, 0f, 0f, -30f * sink);
                    p.R(RigJoint.ArmR, 0f, 0f, 30f * sink);
                    p.R(RigJoint.Torso, 10f * sink, 0f, 0f);
                    p.R(RigJoint.EarL, 30f * k, 0f, 0f);
                    p.R(RigJoint.EarR, 30f * k, 0f, 0f);
                    break;
                }
                case RigShot.Scared:
                {
                    // Antecipação (encolhe), pulinho para trás com os braços para cima, e treme.
                    var crouch = t < 0.12f ? Mathf.Sin(t / 0.12f * Mathf.PI * 0.5f) : Mathf.Max(0f, 1f - (t - 0.12f) / 0.1f);
                    var jump = t > 0.12f && t < 0.52f ? Mathf.Sin((t - 0.12f) / 0.4f * Mathf.PI) : 0f;
                    var shake = Mathf.Sin(t * 60f) * Mathf.Clamp01(t / 0.3f);
                    p.Stretch += -0.16f * crouch + 0.18f * jump;
                    p.P(RigJoint.Hips, 0f, 0.22f * f.Size * jump, -0.12f * f.Size * Ease.Out(t / 0.5f));
                    p.R(RigJoint.ArmL, -150f + 6f * shake, 0f, -30f);
                    p.R(RigJoint.ArmR, -150f - 6f * shake, 0f, 30f);
                    p.R(RigJoint.ElbowL, -50f, 0f, 0f);
                    p.R(RigJoint.ElbowR, -50f, 0f, 0f);
                    p.R(RigJoint.Torso, -14f, 0f, 2f * shake);
                    p.R(RigJoint.Head, -16f, 0f, 3f * shake);
                    p.R(RigJoint.EarL, 0f, 0f, -20f);
                    p.R(RigJoint.EarR, 0f, 0f, 20f);
                    p.R(RigJoint.Tail, -50f, 0f, 0f);
                    p.R(RigJoint.KneeL, 30f * crouch, 0f, 0f);
                    p.R(RigJoint.KneeR, 30f * crouch, 0f, 0f);
                    p.R(RigJoint.FrontL, -40f * jump, 0f, 0f);
                    p.R(RigJoint.FrontR, -40f * jump, 0f, 0f);
                    break;
                }
                case RigShot.Attack:
                {
                    // Recua devagar (antecipação), avança de uma vez e volta com sobra.
                    float k;
                    if (t < 0.4f) k = -Ease.InOut(t / 0.4f);
                    else if (t < 0.52f) k = Mathf.Lerp(-1f, 1.1f, Ease.Out((t - 0.4f) / 0.12f));
                    else k = 1.1f * (1f - Ease.BackOut((t - 0.52f) / 0.48f, 2.2f));
                    var fwd = Mathf.Max(0f, k);
                    p.R(RigJoint.Torso, 22f * k, 0f, 0f);
                    p.R(RigJoint.Head, -12f * k, 0f, 0f);
                    p.R(RigJoint.ArmL, -95f * fwd + 45f * Mathf.Max(0f, -k), 0f, -12f);
                    p.R(RigJoint.ArmR, -95f * fwd + 45f * Mathf.Max(0f, -k), 0f, 12f);
                    p.R(RigJoint.FrontL, -30f * fwd, 0f, 0f);
                    p.R(RigJoint.FrontR, -30f * fwd, 0f, 0f);
                    p.P(RigJoint.Hips, 0f, -0.04f * f.Size * Mathf.Max(0f, -k), 0.16f * f.Size * k);
                    p.R(RigJoint.KneeL, 25f * Mathf.Abs(k), 0f, 0f);
                    p.R(RigJoint.KneeR, 25f * Mathf.Abs(k), 0f, 0f);
                    p.R(RigJoint.EarL, -40f * fwd, 0f, 0f);
                    p.R(RigJoint.EarR, -40f * fwd, 0f, 0f);
                    p.Stretch += -0.12f * Mathf.Max(0f, -k) + 0.06f * fwd;
                    break;
                }
                case RigShot.Look:
                {
                    float k;
                    if (t < 0.35f) k = Ease.BackOut(t / 0.35f);
                    else if (t < 0.8f) k = 1f;
                    else if (t < 1.2f) k = Mathf.Lerp(1f, -1f, Ease.InOut((t - 0.8f) / 0.4f));
                    else if (t < 1.55f) k = -1f;
                    else k = -1f + Ease.InOut((t - 1.55f) / 0.35f);
                    p.R(RigJoint.Head, 4f * Mathf.Abs(k), 50f * k, -5f * k);
                    p.R(RigJoint.Torso, 0f, 14f * k, 0f);
                    p.R(RigJoint.EarL, -10f * Mathf.Abs(k), 0f, 0f);
                    p.R(RigJoint.EarR, -10f * Mathf.Abs(k), 0f, 0f);
                    break;
                }
                case RigShot.Hop:
                {
                    var crouch = t < 0.15f ? Mathf.Sin(t / 0.15f * Mathf.PI * 0.5f) : Mathf.Max(0f, 1f - (t - 0.15f) / 0.06f);
                    var air = t > 0.15f && t < 0.5f ? Mathf.Sin((t - 0.15f) / 0.35f * Mathf.PI) : 0f;
                    var land = t >= 0.5f ? Mathf.Sin((t - 0.5f) / 0.1f * Mathf.PI) : 0f;
                    p.Stretch += -0.2f * crouch + 0.14f * air - 0.14f * land;
                    p.P(RigJoint.Hips, 0f, -0.06f * f.Size * crouch + 0.25f * f.Size * air, 0f);
                    p.R(RigJoint.KneeL, 45f * crouch + 30f * air, 0f, 0f);
                    p.R(RigJoint.KneeR, 45f * crouch + 30f * air, 0f, 0f);
                    p.R(RigJoint.ArmL, 30f * crouch - 70f * air, 0f, -20f * air);
                    p.R(RigJoint.ArmR, 30f * crouch - 70f * air, 0f, 20f * air);
                    p.R(RigJoint.FrontL, -40f * air, 0f, 0f);
                    p.R(RigJoint.FrontR, -40f * air, 0f, 0f);
                    break;
                }
                case RigShot.Hit:
                {
                    var k = Ease.Spring(t, 2.5f, 6f);
                    var shake = Mathf.Sin(t * 45f) * Mathf.Exp(-5f * t);
                    p.Stretch += -0.22f * k;
                    p.R(RigJoint.Torso, -18f * k, 0f, 8f * shake);
                    p.R(RigJoint.Head, -10f * k, 0f, 18f * shake);
                    p.R(RigJoint.ArmL, -40f * Mathf.Max(0f, k), 0f, -40f * Mathf.Max(0f, k));
                    p.R(RigJoint.ArmR, -40f * Mathf.Max(0f, k), 0f, 40f * Mathf.Max(0f, k));
                    break;
                }
            }
        }
    }
}
