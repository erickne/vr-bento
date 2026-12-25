using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    // Animação do robô (cartão 80). A cada quadro: mede o movimento, escolhe o jeito (chão, ar, movimento
    // especial, dança, pendurado, subindo), escreve alvos de giro por junta (FK), suaviza, e por cima resolve
    // pés no chão e mãos na alça por IK de dois ossos. Depois cabeça e olhos, antena e mochila com mola.
    public sealed partial class PlayerAvatar
    {
        // Esticões de pulo e pouso
        private const float JumpStretchY = 1.15f;
        private const float JumpStretchXz = 0.93f;
        private const float JumpStretchSeconds = 0.45f;   // s, se o pouso não chegar antes
        private const float LandSquash = 0.24f;           // fração da altura
        private const float LandSpringHz = 2.6f;
        private const float LandSpringDamping = 7f;
        private const float LandSeconds = 0.6f;
        private const float LandDipM = 0.075f;            // o quadril afunda no pouso (os joelhos dobram de verdade)
        private const float ReturnRate = 12f;             // por segundo, a forma volta ao normal
        private const float AppearSeconds = 0.35f;        // voltando ao ponto seguro: cresce do pequeno

        // Andar (medido pela posição no mundo)
        private const float WalkSpeed = 3f;               // m/s
        private const float RunSpeed = 6f;                // m/s
        private const float WalkSwingDegrees = 35f;       // abertura do braço andando
        private const float RunSwingDegrees = 55f;
        private const float MaxLeanDegrees = 10f;
        private const float AccelLeanDegPerMps2 = 1.2f;   // inclina para a frente ao acelerar
        private const float MaxAccelLeanDegrees = 8f;
        private const float BankDegPerTurn = 0.0045f;     // graus de deitar na curva por (grau/s · m/s)
        private const float MaxBankDegrees = 12f;
        private const float HalfStrideM = 0.16f;          // meio passo mais longo (a perna é curta)
        private const float MaxStepRate = 20f;            // rad/s de fase: acima disso o passo desliza um pouco
        private const float WalkLiftM = 0.065f;           // altura do pé no meio do passo
        private const float RunLiftM = 0.13f;
        private const float RunBounceM = 0.035f;          // correndo, o corpo sobe no voo da passada
        private const float StepSmoothRate = 14f;         // por segundo
        private const float PoseRate = 14f;               // por segundo, suavização das poses
        private const float MoveRate = 22f;               // poses e danças são mais secas que andar
        private const float IkRate = 12f;                 // por segundo, entrada e saída do IK
        private const float AirSpeedThreshold = 0.5f;     // m/s vertical para contar como "no ar"
        private const float AirSeconds = 0.08f;
        private const float TeleportSpeed = 40f;          // m/s: acima disso foi teleporte
        private const float GroundProbeUpM = 0.5f;        // o raio do pé sai daqui de cima
        private const float GroundProbeM = 1.0f;
        private const float MaxStepUpM = 0.38f;           // degrau mais alto que um pé alcança
        private const float MaxStepDownM = 0.3f;
        private const float MaxFootPitchDegrees = 28f;
        private const float RestCrouchM = 0.012f;         // joelhos nunca travados retos
        private const float BreathAmplitude = 0.01f;      // m
        private const float BreathHz = 0.4f;

        // Movimentos especiais e dancinhas (cartão 65)
        private const float DiveTiltDegrees = 72f;
        private const float SlideTiltDegrees = -55f;
        private const float SlideDropM = 0.3f;
        private const float DashTiltDegrees = 30f;
        private const float PoundTiltDegrees = 80f;
        private const float RollSeconds = 0.4f;
        private const float RollDropM = 0.25f;
        private const float SpinSeconds = 0.45f;
        private const float TwistSeconds = 0.35f;
        private const float TuckSeconds = 0.35f;          // pulo duplo: encolhe as pernas
        private const float SquatDropM = 0.15f;           // agachadinho com pés no chão

        // Pendurado e subindo
        private const float GripSpreadM = 0.07f;          // meia distância entre as mãos na alça
        private const float RungM = 0.28f;                // distância entre degraus da escada
        private const float MaxHangLiftM = 0.45f;        // m que o boneco sobe para alcançar a alça (só visual)
        private const int HoldGraceFrames = 2;            // quadros sem HoldAt até soltar
        // Cabeça, olhos, braço que aponta, golpe
        private const float HeadRate = 7f;
        private const float EyeRate = 22f;
        private const float EyeLeadDegrees = 22f;         // ângulo que leva o olho até a borda do visor
        private static readonly Vector2 EyeTravel = new Vector2(0.035f, 0.02f);
        private const float MaxHeadYaw = 65f, MaxHeadPitch = 30f;
        private const float SteerLookDegPerTurn = 0.16f;  // olha para dentro da curva
        private const float AimSeconds = 0.45f;
        private const float HitSeconds = 0.6f;
        private const float GlanceSeconds = 1.2f;
        // Peças com mola
        private const float AntennaStiffness = 160f, AntennaDamping = 9f, AntennaGain = 420f, AntennaMax = 45f;
        private const float PackStiffness = 120f, PackDamping = 10f, PackGain = 140f, PackMax = 18f;
        private const float PackBounceM = 0.03f;
        private const float MaxAccel = 40f;               // m/s², acima disso foi pulo de posição
        // Parado: mexidas de vez em quando
        private const float FidgetAfterS = 2.5f;
        private const float FidgetMinS = 4f, FidgetMaxS = 8f;
        private const float FidgetSeconds = 1.8f;
        // Piscar
        private const float BlinkSeconds = 0.1f;
        private const float BlinkMinInterval = 3f;
        private const float BlinkMaxInterval = 5f;
        private const float BlinkScaleY = 0.1f;
        private const int BlinkSeed = 18;

        // ---------- estado ----------
        private float _stretchLeft, _landT = -1f, _appearT = -1f;
        private Vector3 _lastPosition;
        private bool _hasLast;
        private float _speed, _vertical, _accelFwd, _yawRate, _lastYaw;
        private Vector3 _velocity;
        private float _airTimer;
        private bool _autoAir, _manualAir;
        private float _phase, _halfStride, _bank, _reachDrop, _legIk, _time;
        private readonly float[] _armIk = new float[2];
        private readonly float[] _groundY = new float[2];
        private readonly float[] _groundPitch = new float[2];
        private float _groundBelow = 99f;

        // Alvos (FK) e o que já está suavizado. Membros: [0..3]; raiz em graus Euler, meio só em X, ponta Euler.
        private readonly Vector3[] _tRoot = new Vector3[4], _fkRoot = new Vector3[4];
        private readonly float[] _tMid = new float[4], _fkMid = new float[4];
        private readonly Vector3[] _tEnd = new Vector3[4], _fkEnd = new Vector3[4];
        private readonly float[] _tGrip = new float[2], _gripNow = new float[2];
        private readonly bool[] _tPoint = new bool[2];
        private Vector3 _tWaist, _fkWaist, _tHips, _fkHips, _tHead, _fkHead, _tHipShift, _fkHipShift;
        private Vector3 _poseEuler;
        private float _poseDrop, _antennaBase;
        // Pés por IK: alvo do tornozelo no espaço do boneco e giro do pé.
        private readonly Vector3[] _footAt = new Vector3[2];
        private readonly float[] _footPitch = new float[2];
        private readonly Vector3[] _handAt = new Vector3[2];
        private bool _wantLegIk, _wantSquatPole;
        private readonly float[] _lastU = new float[2];
        private readonly bool[] _contact = new bool[2];
        private readonly bool[] _wantArmIk = new bool[2];
        private float _climbYaw;

        // Movimentos
        private string _move = "";
        private float _moveTime, _spinLeft, _twistLeft, _tuckLeft, _danceTime;
        // De fora do motor
        private bool _holding, _climb;
        private Vector3 _holdAt;
        private int _holdFrame;
        private float _climbPhase, _lastBodyY;
        private float _aimLeft, _hitT = -1f, _glanceLeft;
        private Vector3 _aimDir, _glanceAt;
        // Parado
        private float _stillTime, _fidgetT = -1f, _nextFidget;
        private int _fidget;
        private System.Random _random;
        private float _nextBlink, _blinkLeft;
        // Cabeça e olhos
        private Vector2 _look, _lookGoal, _eyeLook;
        private float _torsoYaw;
        // Molas
        private Vector2 _antAngle, _antSpeed;
        private Vector3 _antLastPos, _antLastVel;
        private float _packAngle, _packSpeed, _packY, _packYSpeed;
        private Vector3 _packLastPos, _packLastVel;
        private bool _springsReady;
        // Botas que seguem os pés
        private readonly List<Transform> _feetKids = new List<Transform>();
        private readonly List<Transform> _boots = new List<Transform>();
        private readonly List<Vector3> _bootOffset = new List<Vector3>();
        private readonly List<Quaternion> _bootRot = new List<Quaternion>();
        private readonly List<int> _bootSide = new List<int>();
        private readonly RaycastHit[] _hits = new RaycastHit[6];

        /// <summary>Amplitude atual do balanço de pernas e braços, em graus.</summary>
        public float SwingDegrees;
        /// <summary>Verdadeiro no ar: velocidade vertical alta ou entre OnJump e OnLand.</summary>
        public bool Airborne => _manualAir || _autoAir;
        /// <summary>Inclinação atual do tronco para a frente, em graus.</summary>
        public float LeanDegrees;
        /// <summary>Quantas piscadas já aconteceram.</summary>
        public int Blinks;
        /// <summary>Movimento atual (para testes e fotos).</summary>
        public string Move => _move;
        /// <summary>Dancinha atual: 0 nenhuma, 1 a 4.</summary>
        public int DanceIndex { get; private set; }
        /// <summary>O rastro está saindo agora.</summary>
        public bool TrailOn => _trail != null ? _trail.emitting : TrailWanted;
        /// <summary>O movimento atual pede rastro (vale mesmo sem placa de vídeo, para os testes).</summary>
        public bool TrailWanted { get; private set; }
        /// <summary>A cambalhota do ar está acontecendo.</summary>
        public bool Spinning => _spinLeft > 0f;
        /// <summary>Quanto as pernas seguem o IK agora (0 a 1).</summary>
        public float LegIkWeight => _legIk;
        /// <summary>Quanto o braço side (0 esquerdo, 1 direito) segue o IK agora (0 a 1).</summary>
        public float ArmIkWeight(int side) => _armIk[side];
        /// <summary>Segurando uma alça (tirolesa, corda) ou subindo (escada).</summary>
        public bool Gripping => _holding;
        /// <summary>Levando bichos na bolha atrás de si: olha para trás de vez em quando e puxa com uma mão.</summary>
        public bool Carrying { get; set; }
        /// <summary>Mexida de parado tocando agora (-1 nenhuma).</summary>
        public int Fidget => _fidgetT >= 0f ? _fidget : -1;
        /// <summary>A mão side está apontando (dedo para fora).</summary>
        public bool Pointing(int side) => _fingers[side] != null && _fingers[side].enabled;

        private void ResetMotion()
        {
            for (var i = 0; i < 2; i++) { _gripNow[i] = 0.25f; _footAt[i] = new Vector3((i == 0 ? -1f : 1f) * HipX, AnkleM, 0f); }
        }

        // ---------- comandos ----------

        /// <summary>Pose do movimento atual: "dive", "slide", "roll", "dash", "pound" ou vazio. O motor chama a cada quadro.</summary>
        public void SetMove(string move)
        {
            move ??= "";
            if (move == _move) return;
            _move = move;
            _moveTime = 0f;
        }

        /// <summary>Dança a dancinha index (0 para) no tempo dado em segundos, para o corpo bater com o som.</summary>
        public void SetDance(int index, float time)
        {
            DanceIndex = Mathf.Clamp(index, 0, 4);
            _danceTime = time;
        }

        /// <summary>Cambalhota para a frente (corrida + pulo no ar).</summary>
        public void Spin() => _spinLeft = SpinSeconds;

        /// <summary>Giro em pé do pulo de parede.</summary>
        public void Twist() => _twistLeft = TwistSeconds;

        /// <summary>Estica na subida do pulo; no ar de novo (pulo duplo), encolhe as pernas.</summary>
        public void OnJump()
        {
            if (Airborne) _tuckLeft = TuckSeconds;
            _stretchLeft = JumpStretchSeconds;
            _landT = -1f;
            _manualAir = true;
        }

        /// <summary>Achata um instante ao pousar, e os joelhos dobram.</summary>
        public void OnLand()
        {
            _stretchLeft = 0f;
            _landT = 0f;
            _manualAir = false;
            _autoAir = false;
            _airTimer = 0f;
            _tuckLeft = 0f;
        }

        /// <summary>
        /// Segura com as duas mãos o ponto do mundo (tirolesa, corda, balão); climb = sobe a escada mão a mão, de frente.
        /// Quem segura chama a cada quadro; dois quadros sem chamada, solta sozinho.
        /// </summary>
        public void HoldAt(Vector3 worldPoint, bool climb = false)
        {
            if (!_holding || climb != _climb) _lastBodyY = transform.position.y;
            _holding = true;
            _climb = climb;
            _holdAt = worldPoint;
            _holdFrame = Time.frameCount;
        }

        /// <summary>Solta a alça ou a escada.</summary>
        public void Release() => _holding = false;

        /// <summary>Aponta o braço direito e a mão na direção (mundo) por um instante: a bolha saiu dali.</summary>
        public void Aim(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < 1e-6f) return;
            _aimDir = worldDirection.normalized;
            _aimLeft = AimSeconds;
        }

        /// <summary>Levou um susto ou foi pego: encolhe, protege o rosto e chacoalha a cabeça.</summary>
        public void Hit() => _hitT = 0f;

        /// <summary>Voltou ao ponto seguro: cresce do pequeno com sobra e olha em volta.</summary>
        public void Appear()
        {
            _appearT = 0f;
            _hasLast = false;
        }

        /// <summary>Olha para um ponto do mundo por um tempo (bicho que entrou na bolha, peça pega, vilão).</summary>
        public void Glance(Vector3 worldPoint, float seconds = GlanceSeconds)
        {
            _glanceAt = worldPoint;
            _glanceLeft = seconds;
        }

        private void OnEnable()
        {
            // Depois de ficar escondido a posição mudou sem a gente ver: não conta como velocidade.
            _hasLast = false;
            _springsReady = false;
        }

        // ---------- quadro a quadro ----------

        private void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || _limbs[0] == null) return;
            Squash(dt);
            Measure(dt);
            Animate(dt);
            Blink(dt);
        }

        // Pouso: achata e volta passando do ponto (mola), mantendo o volume; pulo: estica; reaparecer: cresce.
        private void Squash(float dt)
        {
            _stretchLeft = Mathf.Max(0f, _stretchLeft - dt);
            if (_landT >= 0f) { _landT += dt; if (_landT > LandSeconds) _landT = -1f; }
            Vector3 scale;
            if (_landT >= 0f)
            {
                var y = 1f - LandSquash * Ease.Spring(_landT, LandSpringHz, LandSpringDamping);
                var xz = 1f / Mathf.Sqrt(y);
                scale = new Vector3(xz, y, xz);
            }
            else
            {
                var target = _stretchLeft > 0f ? new Vector3(JumpStretchXz, JumpStretchY, JumpStretchXz) : Vector3.one;
                scale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(ReturnRate * dt));
            }
            if (_appearT >= 0f)
            {
                _appearT += dt;
                scale *= Mathf.Lerp(0.4f, 1f, Ease.BackOut(Mathf.Clamp01(_appearT / AppearSeconds), 2.4f));
                if (_appearT > AppearSeconds) _appearT = -1f;
            }
            transform.localScale = scale;
        }

        /// <summary>Descobre velocidades, aceleração e giro pela diferença de posição e de rumo no mundo.</summary>
        private void Measure(float dt)
        {
            var position = transform.position;
            var yaw = transform.eulerAngles.y;
            var velocity = Vector3.zero;
            if (_hasLast)
            {
                velocity = (position - _lastPosition) / dt;
                if (velocity.magnitude > TeleportSpeed) velocity = Vector3.zero;   // teleporte ou respawn
            }
            var planarBefore = new Vector3(_velocity.x, 0f, _velocity.z);
            var k = 1f - Mathf.Exp(-StepSmoothRate * dt);
            var smooth = _hasLast ? Vector3.Lerp(_velocity, velocity, k) : Vector3.zero;
            var fwd = transform.forward; fwd.y = 0f;
            var accel = _hasLast ? Vector3.Dot(new Vector3(smooth.x, 0f, smooth.z) - planarBefore, fwd.normalized) / dt : 0f;
            _accelFwd = Mathf.Lerp(_accelFwd, Mathf.Clamp(accel, -MaxAccel, MaxAccel), k);
            var turn = _hasLast ? Mathf.DeltaAngle(_lastYaw, yaw) / dt : 0f;
            _yawRate = Mathf.Lerp(_yawRate, Mathf.Clamp(turn, -720f, 720f), k);
            _velocity = smooth;
            _lastYaw = yaw;
            _lastPosition = position;
            _hasLast = true;
            _speed = new Vector2(velocity.x, velocity.z).magnitude;
            _vertical = velocity.y;
            if (Mathf.Abs(velocity.y) > AirSpeedThreshold)
            {
                _airTimer += dt;
                if (_airTimer > AirSeconds) _autoAir = true;
            }
            else
            {
                _airTimer = 0f;
                _autoAir = false;
            }
        }

        private void Animate(float dt)
        {
            _time += dt;
            var airborne = Airborne;
            var s = CharacterScale;
            var run = Mathf.Clamp01((_speed - WalkSpeed) / (RunSpeed - WalkSpeed));
            var rate = Mathf.Clamp01(PoseRate * dt);

            // Abertura do passo e inclinação (os números que os testes e o HUD leem).
            var swingTarget = 0f;
            var leanTarget = 0f;
            if (!airborne && !_holding)
            {
                swingTarget = _speed <= WalkSpeed ? WalkSwingDegrees * _speed / WalkSpeed : Mathf.Lerp(WalkSwingDegrees, RunSwingDegrees, run);
                leanTarget = MaxLeanDegrees * Mathf.Clamp01(_speed / RunSpeed)
                           + Mathf.Clamp(_accelFwd * AccelLeanDegPerMps2, -MaxAccelLeanDegrees * 0.6f, MaxAccelLeanDegrees);
                Stride(dt, s);
            }
            SwingDegrees = Mathf.Lerp(SwingDegrees, swingTarget, rate);
            LeanDegrees = Mathf.Lerp(LeanDegrees, leanTarget, rate);
            var bankGoal = airborne ? 0f : Mathf.Clamp(-_yawRate * _speed * BankDegPerTurn, -MaxBankDegrees, MaxBankDegrees);
            _bank = Mathf.Lerp(_bank, bankGoal, rate);

            var still = Mathf.Clamp01(1f - _speed / 0.6f);
            _stillTime = still > 0.95f && !airborne && DanceIndex == 0 && _move.Length == 0 && !_holding ? _stillTime + dt : 0f;
            _moveTime += dt;
            if (_holding && Time.frameCount - _holdFrame > HoldGraceFrames) _holding = false;
            _aimLeft = Mathf.Max(0f, _aimLeft - dt);
            _glanceLeft = Mathf.Max(0f, _glanceLeft - dt);
            _tuckLeft = Mathf.Max(0f, _tuckLeft - dt);
            if (_hitT >= 0f) { _hitT += dt; if (_hitT > HitSeconds) _hitT = -1f; }

            ClearTargets(s);
            var special = DanceIndex > 0 || _move.Length > 0;
            if (DanceIndex > 0) { DancePose(DanceIndex, _danceTime, s); rate = Mathf.Clamp01(MoveRate * dt); }
            else if (_move.Length > 0) { MovePose(_move, s); rate = Mathf.Clamp01(MoveRate * dt); }
            else if (_holding) { if (_climb) ClimbPose(dt, s); else HangPose(); }
            else if (airborne) AirPose(s);
            else GroundPose(run, still, s, dt);
            if (special) LeanDegrees = Mathf.Lerp(LeanDegrees, 0f, rate);
            if (_spinLeft > 0f) SpinPose();
            if (_twistLeft > 0f) TwistPose();
            if (_hitT >= 0f) HitPose(s);
            if (Carrying && !special && !_holding) CarryPose();

            if (_aimLeft > 0f) { _tPoint[1] = true; _tGrip[1] = 1f; }
            Smooth(rate, dt);
            HeadAndEyes(dt);
            ApplyBody(dt, s);
            ApplyLimbs();
            if (_aimLeft > 0f) AimArm();
            LegIk(dt, s);
            RaiseContacts(s);
            ArmIk(dt);
            Hands(dt);
            Springs(dt);
            FollowBoots();
            Face(airborne);
            TrailWanted = _spinLeft > 0f || _twistLeft > 0f || _move == "dive" || _move == "slide" || _move == "dash";
            if (_trail != null) _trail.emitting = TrailWanted;
        }

        /// <summary>Um pé encostou no chão na caminhada ou corrida: lado (0 esquerdo, 1 direito), tornozelo no mundo,
        /// para onde o pé aponta, escala do boneco e velocidade.</summary>
        public struct FootContact { public int Side; public Vector3 Ankle; public Vector3 Forward; public float Scale; public float Speed; }

        /// <summary>Disparado no quadro em que cada pé encosta (mesma fase da animação das pernas).</summary>
        public event System.Action<FootContact> FootDown;

        private void RaiseContacts(float s)
        {
            for (var f = 0; f < 2; f++)
            {
                if (!_contact[f]) continue;
                _contact[f] = false;
                if (FootDown == null || _legIk < 0.5f) continue;
                var fwd = transform.forward; fwd.y = 0f;
                FootDown(new FootContact { Side = f, Ankle = transform.TransformPoint(_footAt[f]), Forward = fwd.normalized, Scale = s, Speed = _speed });
            }
        }

        // Passo de pé plantado: o pé de apoio volta tanto quanto o corpo anda, até um ritmo máximo.
        private void Stride(float dt, float s)
        {
            var stance = StanceFraction();
            var want = HalfStrideM * s * Mathf.Clamp01(0.35f + _speed / 1.5f);
            var omega = want > 1e-3f ? Mathf.Min(MaxStepRate, _speed * stance * Mathf.PI / want) : 0f;
            _halfStride = Mathf.Lerp(_halfStride, _speed > 0.05f ? want : 0f, Mathf.Clamp01(StepSmoothRate * dt));
            _phase += omega * dt;
        }

        // Andando devagar o pé fica mais no chão; correndo, os dois pés voam um pouco.
        private float StanceFraction() => Mathf.Lerp(0.6f, 0.35f, Mathf.Clamp01((_speed - 1f) / 4f));

        private void ClearTargets(float s)
        {
            for (var i = 0; i < 4; i++) { _tRoot[i] = Vector3.zero; _tMid[i] = 0f; _tEnd[i] = Vector3.zero; }
            for (var i = 0; i < 2; i++)
            {
                _tGrip[i] = 0.25f; _tPoint[i] = false; _wantArmIk[i] = false;
                _footPitch[i] = 0f;
                _footAt[i] = new Vector3((i == 0 ? -1f : 1f) * (HipX + 0.01f) * s, AnkleM * s, 0f);
            }
            _tWaist = _tHips = _tHead = _tHipShift = Vector3.zero;
            _poseEuler = Vector3.zero;
            _poseDrop = 0f;
            _antennaBase = 0f;
            _wantLegIk = false;
            _wantSquatPole = false;
            _lookGoal = Vector2.zero;
        }

        private static float Side(int i) => i % 2 == 0 ? -1f : 1f;

        // ---------- jeitos ----------

        private void GroundPose(float run, float still, float s, float dt)
        {
            var move = Mathf.Clamp01(_speed / 1.2f);
            var stance = StanceFraction();
            var lift = Mathf.Lerp(WalkLiftM, RunLiftM, run) * s * Mathf.Clamp01(_speed / 0.8f);
            var breath = Mathf.Sin(_time * BreathHz * Mathf.PI * 2f);
            var twist = 0f;
            for (var f = 0; f < 2; f++)
            {
                var u = Mathf.Repeat((_phase + f * Mathf.PI) / (Mathf.PI * 2f), 1f);
                float z, y, pitch;
                // O pé encosta quando a fase dele volta ao zero (começo do apoio), andando de verdade.
                if (_lastU[f] > 0.5f && u < 0.5f && move > 0.3f && still < 0.5f) _contact[f] = true;
                _lastU[f] = u;
                if (u < stance)
                {
                    var su = u / stance;
                    z = _halfStride * (1f - 2f * su);
                    y = 0f;
                    pitch = 0f;
                }
                else
                {
                    var wu = (u - stance) / (1f - stance);
                    var e = wu * wu * (3f - 2f * wu);
                    z = -_halfStride + 2f * _halfStride * e;
                    // Correndo o calcanhar sobe cedo (o joelho sobe), andando o pé faz um arco baixo.
                    y = lift * Mathf.Sin(Mathf.PI * Mathf.Pow(wu, Mathf.Lerp(1f, 0.65f, run)));
                    pitch = (25f - 45f * wu) * Mathf.Sin(Mathf.PI * wu);
                }
                // Parado: um pé um tico à frente do outro.
                z = Mathf.Lerp(z, f == 0 ? 0.025f * s : -0.02f * s, still);
                _footAt[f] = new Vector3(Side(f) * (HipX + 0.012f) * s, AnkleM * s + y, z);
                _footPitch[f] = pitch * (1f - still);
                twist += (f == 0 ? 1f : -1f) * z;
                // Braço oposto à perna: perna esquerda na frente leva o braço esquerdo para trás.
                var arm = f;
                var swing = SwingDegrees * 0.9f * (_halfStride > 1e-4f ? z / _halfStride : 0f);
                _tRoot[arm] = new Vector3(swing + 2f * breath * still, 0f, Side(arm) * (6f + 5f * run + (5f + 3f * breath) * still));
                _tMid[arm] = -(14f + 60f * run) * (1f - still) - 12f * still;
                _tGrip[arm] = Mathf.Lerp(0.3f, 0.85f, run);
            }
            twist = _halfStride > 1e-4f ? twist / (2f * _halfStride) : 0f;
            _wantLegIk = true;
            // Quadril vai com a perna da frente, o tronco torce ao contrário; o peso passa de um pé para o outro.
            var c = Mathf.Cos(_phase);
            _tHips = new Vector3(0f, 8f * twist * move, 3f * c * move + 2.5f * Mathf.Sin(_time * 0.33f * Mathf.PI * 2f) * still);
            _tHipShift = new Vector3((-0.012f * c * move + 0.02f * Mathf.Sin(_time * 0.33f * Mathf.PI * 2f) * still) * s, 0f, 0f);
            _tWaist = new Vector3(1.5f * breath * still + 4f * run, -11f * twist * move, -1.5f * c * move);
            _poseDrop = run * RunBounceM * s * Mathf.Abs(Mathf.Cos(_phase)) - RestCrouchM * s;
            _tHead = new Vector3(-LeanDegrees * 0.5f + 3f * Mathf.Cos(_phase * 2f) * move, 4f * twist * move, 0f);
            _antennaBase = 5f * Mathf.Sin(_time * 2.1f) * still;
            if (_landT >= 0f) LandPose(s);
            if (_stillTime > FidgetAfterS) Fidgets(dt, s); else _fidgetT = -1f;
            // Olha em volta devagar quando parado; andando, para onde vai virar.
            _lookGoal = new Vector2(18f * Ease.Wobble(_time * 0.22f, 7f) * still, 4f * Ease.Wobble(_time * 0.3f, 3f) * still);
        }

        // Pouso: os joelhos dobram de verdade (o quadril afunda com mola), braços vão para baixo e para a frente.
        private void LandPose(float s)
        {
            var k = Mathf.Max(0f, Ease.Spring(_landT, LandSpringHz, LandSpringDamping));
            _poseDrop -= LandDipM * s * k;
            for (var a = 0; a < 2; a++)
            {
                _tRoot[a] += new Vector3(-25f * k, 0f, Side(a) * 25f * k);
                _tMid[a] += -30f * k;
                _tGrip[a] = Mathf.Lerp(_tGrip[a], 0f, k);
            }
            _tWaist.x += 14f * k;
            _tHead.x -= 10f * k;
        }

        // Mexidas de parado: olha a mão, bate o pé, espreguiça, olha a antena.
        private void Fidgets(float dt, float s)
        {
            if (_random == null) InitRandom();
            if (_fidgetT < 0f)
            {
                _nextFidget -= dt;
                if (_nextFidget > 0f) return;
                _fidget = _random.Next(4);
                _fidgetT = 0f;
                _nextFidget = FidgetMinS + (float)_random.NextDouble() * (FidgetMaxS - FidgetMinS);
                if (_fidget == 3) _antSpeed += new Vector2(220f, 160f);   // a antena faz boing
            }
            _fidgetT += dt;
            var t = _fidgetT;
            if (t > FidgetSeconds) { _fidgetT = -1f; return; }
            var w = Ease.Envelope(t, FidgetSeconds, 0.3f, 0.4f);
            switch (_fidget)
            {
                case 0: // olha a mão direita, abre e fecha
                    _tRoot[1] = Vector3.Lerp(_tRoot[1], new Vector3(-75f, 10f, 12f), w);
                    _tMid[1] = Mathf.Lerp(_tMid[1], -95f, w);
                    _tGrip[1] = Mathf.Lerp(_tGrip[1], 0.5f + 0.5f * Mathf.Sin(t * 9f), w);
                    _lookGoal = Vector2.Lerp(_lookGoal, new Vector2(22f, 24f), w);
                    break;
                case 1: // bate o pé direito
                    _footPitch[1] = -24f * Mathf.Max(0f, Mathf.Sin(t * 13f)) * w;
                    _tRoot[0] = Vector3.Lerp(_tRoot[0], new Vector3(8f, 0f, -38f), w);
                    _tMid[0] = Mathf.Lerp(_tMid[0], -110f, w);
                    _tHips.z += 3f * w;
                    break;
                case 2: // espreguiça: braços para cima, tronco para trás
                    for (var a = 0; a < 2; a++)
                    {
                        _tRoot[a] = Vector3.Lerp(_tRoot[a], new Vector3(-165f, 0f, Side(a) * 22f), w);
                        _tMid[a] = Mathf.Lerp(_tMid[a], -8f, w);
                        _tGrip[a] = Mathf.Lerp(_tGrip[a], 0f, w);
                    }
                    _tWaist.x -= 12f * w;
                    _lookGoal = Vector2.Lerp(_lookGoal, new Vector2(0f, -22f), w);
                    _poseDrop += 0.012f * s * w;
                    break;
                default: // olha para cima, para a antena
                    _lookGoal = Vector2.Lerp(_lookGoal, new Vector2(8f * Mathf.Sin(t * 5f), -30f), w);
                    _tWaist.x -= 5f * w;
                    break;
            }
        }

        // No ar: subindo, braços para cima e um joelho alto; caindo, braços abertos que giram e pernas soltas,
        // que esticam para o chão quando ele chega perto.
        private void AirPose(float s)
        {
            var up = Mathf.Clamp01(_vertical / 3f);
            var down = Mathf.Clamp01(-_vertical / 4f);
            var mill = _time * 11f;
            for (var a = 0; a < 2; a++)
            {
                var sd = Side(a);
                _tRoot[a] = new Vector3(-150f * up - 25f * down + 18f * Mathf.Sin(mill + a * 2f) * down, 0f, sd * (15f * up + 72f * down));
                _tMid[a] = -22f * up - 35f * down;
                _tGrip[a] = 0.1f;
            }
            var near = down > 0.1f ? Mathf.Clamp01(1f - (_groundBelow - 0.2f) / 0.8f) : 0f;
            _tRoot[2] = new Vector3(-60f * up - 12f * down + 8f * Mathf.Sin(_time * 8f) * down, 0f, -10f * down);
            _tMid[2] = 95f * up + 40f * down;
            _tEnd[2] = new Vector3(20f * up, 0f, 0f);
            _tRoot[3] = new Vector3(14f * up + 6f * down - 8f * Mathf.Sin(_time * 8f) * down, 0f, 10f * down);
            _tMid[3] = 30f * up + 28f * down;
            _tEnd[3] = new Vector3(30f * up, 0f, 0f);
            // Chão chegando: pernas descem esticadas, prontas para o pouso.
            for (var l = 2; l < 4; l++)
            {
                _tRoot[l] = Vector3.Lerp(_tRoot[l], new Vector3(-12f, 0f, Side(l) * 6f), near);
                _tMid[l] = Mathf.Lerp(_tMid[l], 18f, near);
                _tEnd[l] = Vector3.Lerp(_tEnd[l], new Vector3(-8f, 0f, 0f), near);
            }
            if (_tuckLeft > 0f)
            {
                // Pulo duplo: bolinha, joelhos no peito.
                var k = Mathf.Sin(Mathf.Clamp01(_tuckLeft / TuckSeconds) * Mathf.PI);
                for (var l = 2; l < 4; l++) { _tRoot[l] = Vector3.Lerp(_tRoot[l], new Vector3(-95f, 0f, Side(l) * 8f), k); _tMid[l] = Mathf.Lerp(_tMid[l], 120f, k); }
                for (var a = 0; a < 2; a++) { _tRoot[a] = Vector3.Lerp(_tRoot[a], new Vector3(-55f, 0f, Side(a) * 30f), k); _tMid[a] = Mathf.Lerp(_tMid[a], -95f, k); _tGrip[a] = Mathf.Lerp(_tGrip[a], 1f, k); }
            }
            _tWaist = new Vector3(-6f * up + 8f * down, 0f, 0f);
            _tHead = new Vector3(-8f * up + 12f * down, 0f, 0f);
            _lookGoal = new Vector2(0f, 14f * down);
        }

        private void HangPose()
        {
            var local = transform.InverseTransformDirection(_velocity);
            var t = _time;
            for (var l = 2; l < 4; l++)
            {
                var f = l - 2;
                _tRoot[l] = new Vector3(Mathf.Clamp(-local.z * 7f, -40f, 40f) + 8f + 7f * Mathf.Sin(t * 2.3f + f * 1.7f), 0f, Side(l) * 5f);
                _tMid[l] = 28f + 12f * Mathf.Sin(t * 2.3f + 1f + f);
                _tEnd[l] = new Vector3(25f, 0f, 0f);
            }
            for (var a = 0; a < 2; a++)
            {
                _tRoot[a] = new Vector3(-165f, 0f, Side(a) * 12f);
                _tMid[a] = -15f;
                _tGrip[a] = 1f;
                _wantArmIk[a] = true;
                var at = _holdAt + transform.right * (Side(a) * GripSpreadM);
                _handAt[a] = transform.InverseTransformPoint(at);
            }
            _tWaist = new Vector3(-4f, 0f, Mathf.Clamp(local.x * 4f, -10f, 10f));
            _lookGoal = new Vector2(0f, -6f);
            // Alça mais alta que o braço alcança (a tirolesa pendura o corpo bem embaixo): o boneco sobe até ela.
            var s = CharacterScale;
            var handleY = transform.InverseTransformPoint(_holdAt).y;
            var reach = ShoulderAt.y * s + (UpperArmM + ForearmM + HandM) * s * 0.95f;
            _poseDrop = Mathf.Clamp(handleY - reach, 0f, MaxHangLiftM);
        }

        // Escada: mão a mão e pé a pé, de frente para a escada; a fase anda com o tanto que o corpo subiu.
        private void ClimbPose(float dt, float s)
        {
            var y = transform.position.y;
            _climbPhase += (y - _lastBodyY) / RungM * Mathf.PI;
            _lastBodyY = y;
            // A escada vira o corpo de frente para ela; os degraus ficam à frente.
            _climbYaw = 0f;
            var turn = Quaternion.identity;
            for (var a = 0; a < 2; a++)
            {
                var c = Mathf.Sin(_climbPhase + a * Mathf.PI);
                _handAt[a] = turn * new Vector3(Side(a) * 0.14f * s, (1.0f + 0.1f * c) * s, 0.24f * s);
                _wantArmIk[a] = true;
                _tRoot[a] = new Vector3(-120f, 0f, Side(a) * 15f);
                _tMid[a] = -60f;
                _tGrip[a] = c > -0.3f ? 1f : 0.2f;   // a mão que desce abre para pegar o degrau de baixo
                _footAt[a] = turn * new Vector3(Side(a) * HipX * s, (0.2f - 0.1f * c) * s, 0.17f * s);
                _footPitch[a] = 0f;
            }
            _wantLegIk = true;
            _tWaist = new Vector3(8f, 0f, 3f * Mathf.Sin(_climbPhase));
            _lookGoal = new Vector2(0f, -18f);
        }

        // Levando a bolha: a mão esquerda puxa para trás, a cabeça olha para trás de vez em quando.
        private void CarryPose()
        {
            _tRoot[0] = Vector3.Lerp(_tRoot[0], new Vector3(55f, 0f, -16f), 0.9f);
            _tMid[0] = -18f;
            _tGrip[0] = 1f;
            var peek = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_time * 0.9f)), 6f);
            _lookGoal = Vector2.Lerp(_lookGoal, new Vector2(-95f, 6f), peek);
        }

        private void HitPose(float s)
        {
            var t = _hitT;
            var k = Ease.Envelope(t, HitSeconds, 0.05f, 0.25f);
            var shake = Mathf.Sin(t * 42f) * Mathf.Exp(-4f * t);
            for (var a = 0; a < 2; a++)
            {
                _tRoot[a] = Vector3.Lerp(_tRoot[a], new Vector3(-125f, Side(a) * -20f, Side(a) * 18f), k);
                _tMid[a] = Mathf.Lerp(_tMid[a], -95f, k);
                _tGrip[a] = Mathf.Lerp(_tGrip[a], 0f, k);
            }
            _tWaist.x -= 16f * k;
            _tHead += new Vector3(-8f * k, 0f, 18f * shake);
            _poseDrop -= 0.04f * s * k;
        }

        // Poses fixas de cada movimento, em graus, e inclinação do corpo.
        private void MovePose(string move, float s)
        {
            switch (move)
            {
                case "dive": // super-herói: deitado, braços esticados para a frente com mãos abertas, pernas para trás
                    _poseEuler.x = DiveTiltDegrees;
                    for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(-170f, 0f, Side(a) * 12f); _tMid[a] = -4f; _tGrip[a] = 0f; }
                    for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(12f, 0f, Side(l) * 6f); _tMid[l] = 18f; _tEnd[l] = new Vector3(35f, 0f, 0f); }
                    _tHead.x = -25f;
                    break;
                case "slide": // carrinho: deitado para trás, pernas na frente, braços abertos
                    _poseEuler.x = SlideTiltDegrees;
                    _poseDrop = -SlideDropM * s;
                    for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(20f, 0f, Side(a) * 70f); _tMid[a] = -25f; _tGrip[a] = 0f; }
                    for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(-50f, 0f, Side(l) * 6f); _tMid[l] = 8f; _tEnd[l] = new Vector3(-15f, 0f, 0f); }
                    _tHead.x = 25f;
                    break;
                case "dash": // arrancada: inclinado, braços para trás, pernas girando rápido
                    _poseEuler.x = DashTiltDegrees;
                    for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(65f, 0f, Side(a) * 15f); _tMid[a] = -55f; _tGrip[a] = 1f; }
                    for (var l = 2; l < 4; l++)
                    {
                        var ph = _phase * 1.5f + (l - 2) * Mathf.PI;
                        _tRoot[l] = new Vector3(-45f * Mathf.Sin(ph), 0f, 0f);
                        _tMid[l] = 15f + 85f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ph)), 2f);
                        _tEnd[l] = new Vector3(20f * Mathf.Sin(ph), 0f, 0f);
                    }
                    _tHead.x = -18f;
                    break;
                case "roll": // bolinha que dá uma volta inteira
                    _poseEuler.x = 360f * (_moveTime / RollSeconds);
                    _poseDrop = -RollDropM * s;
                    for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(-70f, 0f, Side(a) * 25f); _tMid[a] = -100f; _tGrip[a] = 1f; }
                    for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(-110f, 0f, 0f); _tMid[l] = 130f; }
                    _tHead.x = 20f;
                    break;
                case "pound": // barrigada: deitado de barriga para baixo, braços e pernas abertos como estrela
                    _poseEuler.x = PoundTiltDegrees;
                    for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(-90f, 0f, Side(a) * 75f); _tMid[a] = -12f; _tGrip[a] = 0f; }
                    for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(10f, 0f, Side(l) * 35f); _tMid[l] = 20f; _tEnd[l] = new Vector3(20f, 0f, 0f); }
                    _tHead.x = -30f;
                    break;
            }
        }

        private void SpinPose()
        {
            for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(-60f, 0f, Side(a) * 20f); _tMid[a] = -95f; _tGrip[a] = 1f; }
            for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(-110f, 0f, 0f); _tMid[l] = 125f; }
            _wantLegIk = false;
        }

        private void TwistPose()
        {
            for (var a = 0; a < 2; a++) { _tRoot[a] = new Vector3(0f, 0f, Side(a) * 85f); _tMid[a] = -8f; _tGrip[a] = 0f; }
            for (var l = 2; l < 4; l++) { _tRoot[l] = new Vector3(0f, 0f, Side(l) * 4f); _tMid[l] = 15f; }
            _wantLegIk = false;
        }

        // As quatro dancinhas: cada uma é um laço de 4 batidas. t em segundos desde o começo.
        private void DancePose(int index, float t, float s)
        {
            var beat = t / DanceBeatSeconds;
            var wave = Mathf.Sin(beat * Mathf.PI);       // vai e volta uma vez a cada 2 batidas
            var step = Mathf.Sign(Mathf.Sin(beat * Mathf.PI + 0.001f)); // quadrado: robô
            var bounce = Mathf.Abs(Mathf.Sin(beat * Mathf.PI));          // pulinho a cada batida
            switch (index)
            {
                case 1: // Robô: braços em L aos trancos, cintura e cabeça em tique, dedos apontando
                    _tRoot[0] = new Vector3(-90f + 45f * step, 0f, -20f);
                    _tRoot[1] = new Vector3(-90f - 45f * step, 0f, 20f);
                    _tMid[0] = _tMid[1] = -90f;
                    _tPoint[0] = step > 0f; _tPoint[1] = step < 0f;
                    _tGrip[0] = _tGrip[1] = 1f;
                    _tWaist = new Vector3(0f, 18f * step, 0f);
                    _tHead = new Vector3(0f, 22f * step, 14f * step);
                    _poseDrop = -0.03f * s * bounce;
                    Planted(s, 0.02f, 0f, 0f);
                    _antennaBase = 30f * Mathf.Sin(beat * Mathf.PI * 4f);
                    break;
                case 2: // Pião: gira no lugar com os braços abertos e as mãos abanando, pulando
                    _poseEuler.y = 360f * (beat / 4f);
                    for (var a = 0; a < 2; a++)
                    {
                        _tRoot[a] = new Vector3(Side(a) * 20f * wave, 0f, Side(a) * 95f);
                        _tMid[a] = -20f - 15f * Mathf.Sin(beat * Mathf.PI * 2f);
                        _tEnd[a] = new Vector3(0f, 0f, Side(a) * 30f * Mathf.Sin(beat * Mathf.PI * 4f));
                        _tGrip[a] = 0f;
                    }
                    _tRoot[2] = new Vector3(25f * wave, 0f, -5f); _tRoot[3] = new Vector3(-25f * wave, 0f, 5f);
                    _tMid[2] = _tMid[3] = 25f + 35f * bounce;
                    _poseDrop = 0.14f * s * bounce;
                    _tHead = new Vector3(-10f, 0f, 0f);
                    _antennaBase = -40f * wave;
                    break;
                case 3: // Agachadinho: desce fundo com os pés no chão e os joelhos para fora, braços empurrando
                    _poseDrop = -SquatDropM * s * bounce;
                    Planted(s, 0.06f, 0f, 0f);
                    _wantSquatPole = true;
                    for (var a = 0; a < 2; a++)
                    {
                        _tRoot[a] = new Vector3(-35f - 55f * bounce, 0f, Side(a) * 15f);
                        _tMid[a] = -(75f - 65f * bounce);
                        _tGrip[a] = 1f - bounce;
                    }
                    _tWaist = new Vector3(18f * bounce, 0f, 0f);
                    _tHead = new Vector3(-10f * bounce + 18f * Mathf.Sin(beat * Mathf.PI * 2f) * 0.5f, 0f, 0f);
                    _antennaBase = 25f * Mathf.Sin(beat * Mathf.PI * 2f);
                    break;
                default: // Tchauzinho: rebola de lado, mão direita acenando com o cotovelo e o pulso, a esquerda na cintura
                    _tHipShift = new Vector3(0.035f * s * wave, 0f, 0f);
                    _tHips = new Vector3(0f, 0f, -6f * wave);
                    _tWaist = new Vector3(0f, 0f, 14f * wave);
                    _tRoot[1] = new Vector3(-150f, 0f, 30f);
                    _tMid[1] = -35f + 30f * Mathf.Sin(beat * Mathf.PI * 2f);
                    _tEnd[1] = new Vector3(0f, 0f, 25f * Mathf.Sin(beat * Mathf.PI * 2f + 0.8f));
                    _tGrip[1] = 0f;
                    _tRoot[0] = new Vector3(15f, 0f, -48f);
                    _tMid[0] = -105f;
                    _tGrip[0] = 1f;
                    _tHead = new Vector3(0f, 0f, -16f * wave);
                    _poseDrop = 0.02f * s * bounce;
                    Planted(s, 0.03f, Mathf.Max(0f, wave) * 0.03f * s, Mathf.Max(0f, -wave) * 0.03f * s);
                    _antennaBase = -35f * wave;
                    break;
            }
        }

        // Pés parados no chão (dança): abertos de spread, cada um podendo erguer um pouco.
        private void Planted(float s, float spread, float liftL, float liftR)
        {
            _wantLegIk = true;
            _footAt[0] = new Vector3(-(HipX + spread) * s, AnkleM * s + liftL, 0.01f * s);
            _footAt[1] = new Vector3((HipX + spread) * s, AnkleM * s + liftR, 0.01f * s);
        }

        // ---------- aplicar ----------

        private void Smooth(float rate, float dt)
        {
            for (var i = 0; i < 4; i++)
            {
                _fkRoot[i] = LerpEuler(_fkRoot[i], _tRoot[i], rate);
                _fkMid[i] = Mathf.LerpAngle(_fkMid[i], _tMid[i], rate);
                _fkEnd[i] = LerpEuler(_fkEnd[i], _tEnd[i], rate);
            }
            _fkWaist = LerpEuler(_fkWaist, _tWaist, rate);
            _fkHips = LerpEuler(_fkHips, _tHips, rate);
            _fkHead = LerpEuler(_fkHead, _tHead, rate);
            _fkHipShift = Vector3.Lerp(_fkHipShift, _tHipShift, rate);
            var grip = Mathf.Clamp01(20f * dt);
            for (var a = 0; a < 2; a++) _gripNow[a] = Mathf.Lerp(_gripNow[a], _tPoint[a] ? 1f : _tGrip[a], grip);
        }

        private static Vector3 LerpEuler(Vector3 a, Vector3 b, float t) =>
            new Vector3(Mathf.LerpAngle(a.x, b.x, t), Mathf.LerpAngle(a.y, b.y, t), Mathf.LerpAngle(a.z, b.z, t));

        private void ApplyBody(float dt, float s)
        {
            _lean.localRotation = Quaternion.Euler(LeanDegrees, 0f, _bank);
            var poseRotation = Quaternion.Euler(_poseEuler);
            if (_spinLeft > 0f)
            {
                _spinLeft = Mathf.Max(0f, _spinLeft - dt);
                poseRotation = Quaternion.Euler(360f * (1f - _spinLeft / SpinSeconds), 0f, 0f) * poseRotation;
            }
            if (_twistLeft > 0f)
            {
                _twistLeft = Mathf.Max(0f, _twistLeft - dt);
                poseRotation = Quaternion.Euler(0f, 360f * (1f - _twistLeft / TwistSeconds), 0f) * poseRotation;
            }
            _pose.localRotation = poseRotation;
            _pose.localPosition = new Vector3(0f, PoseCenterY + _poseDrop, 0f);
            _waist.localRotation = Quaternion.Euler(_fkWaist) * Quaternion.Euler(0f, _torsoYaw, 0f);
            _hips.localRotation = Quaternion.Euler(_fkHips);
            _hips.localPosition = new Vector3(0f, HipY, 0f) + _fkHipShift;
            // Respiração: o tronco sobe e desce um tico.
            var still = Mathf.Clamp01(1f - _speed / WalkSpeed);
            var bob = BreathAmplitude * Mathf.Sin(_time * BreathHz * Mathf.PI * 2f) * still;
            _upper.localPosition = new Vector3(0f, -WaistY + bob, 0f);
        }

        private void ApplyLimbs()
        {
            for (var i = 0; i < 4; i++)
            {
                _limbs[i].localRotation = Quaternion.Euler(_fkRoot[i]);
                _mids[i].localRotation = Quaternion.Euler(_fkMid[i], 0f, 0f);
                _ends[i].localRotation = Quaternion.Euler(_fkEnd[i]);
            }
        }

        // O braço direito aponta para onde a bolha foi, reto, com um tranco no começo.
        private void AimArm()
        {
            var w = Ease.Envelope(AimSeconds - _aimLeft, AimSeconds, 0.04f, 0.15f);
            ToAvatar(_upper, out _, out var upperRot);
            var dir = Quaternion.Inverse(upperRot) * transform.InverseTransformDirection(_aimDir);
            var aim = Quaternion.FromToRotation(Vector3.down, dir);
            _limbs[1].localRotation = Quaternion.Slerp(_limbs[1].localRotation, aim, w);
            var kick = Mathf.Max(0f, 1f - (AimSeconds - _aimLeft) / 0.12f);
            _mids[1].localRotation = Quaternion.Slerp(_mids[1].localRotation, Quaternion.Euler(-25f * kick, 0f, 0f), w);
        }

        // Pés no chão: cada tornozelo vai para o alvo, em cima do que houver embaixo (degrau, rampa); o quadril
        // desce o bastante para os dois alcançarem.
        private void LegIk(float dt, float s)
        {
            var want = _wantLegIk && _spinLeft <= 0f && _twistLeft <= 0f;
            _legIk = Mathf.MoveTowards(_legIk, want ? 1f : 0f, IkRate * dt);
            if (_legIk <= 0f) { _reachDrop = 0f; return; }

            var probe = want && !_holding;
            var reach = (ThighM + ShinM) * s * 0.995f;
            var needDrop = 0f;
            for (var f = 0; f < 2; f++)
            {
                if (probe) Ground(f, dt);
                else { _groundY[f] = Mathf.Lerp(_groundY[f], 0f, Mathf.Clamp01(10f * dt)); _groundPitch[f] = 0f; }
                var target = _footAt[f] + Vector3.up * _groundY[f];
                _footAt[f] = target;
                ToAvatar(_limbs[2 + f], out var hip, out _);
                var flat = new Vector2(target.x - hip.x, target.z - hip.z).magnitude;
                var top = target.y + Mathf.Sqrt(Mathf.Max(0f, reach * reach - flat * flat));
                needDrop = Mathf.Min(needDrop, top - hip.y);
            }
            needDrop = Mathf.Max(needDrop, -(HipY - AnkleM - 0.06f) * s);   // nunca senta no chão
            _reachDrop = needDrop < _reachDrop ? needDrop : Mathf.Lerp(_reachDrop, needDrop, Mathf.Clamp01(25f * dt));
            var p = _pose.localPosition;
            _pose.localPosition = new Vector3(p.x, PoseCenterY + _poseDrop + _reachDrop * _legIk, p.z);

            for (var f = 0; f < 2; f++)
            {
                var i = 2 + f;
                ToAvatar(_limbs[i], out var hip, out _);
                ToAvatar(_limbs[i].parent, out _, out var parentRot);
                var pole = _wantSquatPole ? new Vector3(Side(f) * 0.9f, 0f, 1f) : new Vector3(Side(f) * 0.12f, 0f, 1f);
                if (_holding) pole = Quaternion.Euler(0f, _climbYaw, 0f) * pole;
                LimbIK.Solve(hip, _footAt[f], pole, ThighM * s, ShinM * s, 1f, out var rootRot, out var bend);
                var ikRoot = Quaternion.Inverse(parentRot) * rootRot;
                var ikMid = Quaternion.Euler(bend, 0f, 0f);
                var yaw = _holding ? _climbYaw : 0f;
                var footRot = Quaternion.Euler(Mathf.Clamp(_footPitch[f] + _groundPitch[f], -45f, 45f), yaw, 0f);
                var ikEnd = Quaternion.Inverse(rootRot * ikMid) * footRot;
                _limbs[i].localRotation = Quaternion.Slerp(_limbs[i].localRotation, ikRoot, _legIk);
                _mids[i].localRotation = Quaternion.Slerp(_mids[i].localRotation, ikMid, _legIk);
                _ends[i].localRotation = Quaternion.Slerp(_ends[i].localRotation, ikEnd, _legIk);
            }
        }

        // Altura e inclinação do chão embaixo do pé f, no espaço do boneco; sem nada embaixo vale y = 0.
        private void Ground(int f, float dt)
        {
            var at = _footAt[f];
            var origin = transform.TransformPoint(new Vector3(at.x, GroundProbeUpM, at.z));
            var count = Physics.RaycastNonAlloc(origin, Vector3.down, _hits, GroundProbeM + MaxStepDownM, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var y = 0f;
            var pitch = 0f;
            var body = transform.parent;
            for (var h = 0; h < count; h++)
            {
                var hit = _hits[h];
                if (body != null && (hit.collider.transform == body || hit.collider.transform.IsChildOf(body))) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                var local = transform.InverseTransformPoint(hit.point);
                y = Mathf.Clamp(local.y, -MaxStepDownM, MaxStepUpM);
                var n = transform.InverseTransformDirection(hit.normal);
                pitch = Mathf.Clamp(Mathf.Atan2(n.z, n.y) * Mathf.Rad2Deg, -MaxFootPitchDegrees, MaxFootPitchDegrees);
            }
            var k = Mathf.Clamp01(30f * dt);
            _groundY[f] = Mathf.Lerp(_groundY[f], y, k);
            _groundPitch[f] = Mathf.Lerp(_groundPitch[f], pitch, k);
            if (f == 0) _groundBelow = best < float.MaxValue ? best - GroundProbeUpM : 99f;
        }

        // Mãos na alça ou no degrau: braço de dois ossos com o cotovelo para fora e para trás.
        private void ArmIk(float dt)
        {
            for (var a = 0; a < 2; a++)
            {
                _armIk[a] = Mathf.MoveTowards(_armIk[a], _wantArmIk[a] ? 1f : 0f, IkRate * dt);
                if (_armIk[a] <= 0f) continue;
                var s = CharacterScale;
                ToAvatar(_limbs[a], out var shoulder, out _);
                ToAvatar(_limbs[a].parent, out _, out var parentRot);
                var pole = new Vector3(Side(a) * 1f, -0.2f, -0.6f);
                // O pulso fica um pouco antes do ponto: o meio da luva é que encosta.
                var wrist = _handAt[a] + (shoulder - _handAt[a]).normalized * (HandM * s);
                LimbIK.Solve(shoulder, wrist, pole, UpperArmM * s, ForearmM * s, -1f, out var rootRot, out var bend);
                _limbs[a].localRotation = Quaternion.Slerp(_limbs[a].localRotation, Quaternion.Inverse(parentRot) * rootRot, _armIk[a]);
                _mids[a].localRotation = Quaternion.Slerp(_mids[a].localRotation, Quaternion.Euler(bend, 0f, 0f), _armIk[a]);
                _ends[a].localRotation = Quaternion.Slerp(_ends[a].localRotation, Quaternion.identity, _armIk[a]);
            }
            if (!_holding) _climbYaw = 0f;
        }

        // Luva: aberta (chata), fechada (redonda, polegar dobrado) ou apontando (dedo para fora).
        private void Hands(float dt)
        {
            for (var a = 0; a < 2; a++)
            {
                var g = _gripNow[a];
                _mittens[a].localScale = Vector3.Lerp(MittenOpen, MittenFist, g);
                _thumbs[a].localPosition = Vector3.Lerp(new Vector3(0f, -0.035f, 0.052f), new Vector3(0f, -0.06f, 0.05f), g);
                var point = _tPoint[a];
                if (_fingers[a].enabled != point) _fingers[a].enabled = point;
            }
        }

        // Cabeça e olhos: os olhos vão primeiro (rápidos), a cabeça vai atrás; o tronco ajuda nos giros grandes.
        private void HeadAndEyes(float dt)
        {
            var goal = _lookGoal;
            if (_aimLeft > 0f)
            {
                var l = transform.InverseTransformDirection(_aimDir);
                goal = new Vector2(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg);
            }
            if (_glanceLeft > 0f && _aimLeft <= 0f)
            {
                ToAvatar(_headPivot, out var neck, out _);
                var d = transform.InverseTransformPoint(_glanceAt) - neck;
                goal = new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            }
            // Andando, olha para dentro da curva.
            if (!Airborne && !_holding) goal.x += Mathf.Clamp(_yawRate * SteerLookDegPerTurn, -30f, 30f);
            if (Mathf.Abs(goal.x) > 120f) goal.x = 0f;   // atrás de tudo: não torce o pescoço
            goal = new Vector2(Mathf.Clamp(goal.x, -MaxHeadYaw - 25f, MaxHeadYaw + 25f), Mathf.Clamp(goal.y, -MaxHeadPitch - 10f, MaxHeadPitch));
            _eyeLook = Vector2.Lerp(_eyeLook, goal, Mathf.Clamp01(EyeRate * dt));
            _look = Vector2.Lerp(_look, goal, Mathf.Clamp01(HeadRate * dt));
            var torso = Mathf.Clamp(_look.x * 0.3f, -25f, 25f);   // giro grande: o tronco ajuda
            var headYaw = Mathf.Clamp(_look.x - torso, -MaxHeadYaw, MaxHeadYaw);
            _torsoYaw = torso;
            _headPivot.localRotation = Quaternion.Euler(_fkHead) * Quaternion.Euler(Mathf.Clamp(_look.y, -MaxHeadPitch, MaxHeadPitch), headYaw, 0f);
            // O que a cabeça ainda não virou, o olho mostra (até a borda do visor).
            var lead = (_eyeLook - _look) / EyeLeadDegrees;
            var wander = new Vector2(Ease.Wobble(_time * 0.4f, 5f), Ease.Wobble(_time * 0.35f, 9f)) * 0.15f;
            var ex = Mathf.Clamp(lead.x + wander.x, -1f, 1f) * EyeTravel.x;
            var ey = Mathf.Clamp(-lead.y + wander.y, -1f, 1f) * EyeTravel.y;
            for (var e = 0; e < _eyes.Length; e++) _eyes[e].localPosition = _eyeRest[e] + new Vector3(ex, ey, 0f);
        }

        // Antena e mochila: molas puxadas pela aceleração da cabeça e das costas (sobram ao parar e no pouso).
        private void Springs(float dt)
        {
            var ap = _antenna.position;
            var pp = _pack.position;
            if (!_springsReady)
            {
                _antLastPos = ap; _antLastVel = Vector3.zero; _packLastPos = pp; _packLastVel = Vector3.zero;
                _springsReady = true;
            }
            var av = (ap - _antLastPos) / dt;
            var pv = (pp - _packLastPos) / dt;
            var jumped = av.magnitude > TeleportSpeed || pv.magnitude > TeleportSpeed;
            var aa = jumped ? Vector3.zero : Vector3.ClampMagnitude((av - _antLastVel) / dt, MaxAccel);
            var pa = jumped ? Vector3.zero : Vector3.ClampMagnitude((pv - _packLastVel) / dt, MaxAccel);
            _antLastPos = ap; _antLastVel = jumped ? Vector3.zero : av;
            _packLastPos = pp; _packLastVel = jumped ? Vector3.zero : pv;

            var ah = _headPivot.InverseTransformDirection(aa);
            var push = new Vector2(-ah.z, ah.x) * (AntennaGain / AntennaStiffness);
            _antSpeed += ((push - _antAngle) * AntennaStiffness - _antSpeed * AntennaDamping) * dt;
            _antAngle += _antSpeed * dt;
            _antAngle = Vector2.ClampMagnitude(_antAngle, AntennaMax);
            _antenna.localRotation = Quaternion.Euler(_antAngle.x, 0f, _antAngle.y + _antennaBase);

            var au = _upper.InverseTransformDirection(pa);
            _packSpeed += ((au.z * PackGain / PackStiffness - _packAngle) * PackStiffness - _packSpeed * PackDamping) * dt;
            _packAngle = Mathf.Clamp(_packAngle + _packSpeed * dt, -PackMax, PackMax);
            _packYSpeed += ((-au.y * 0.0015f - _packY) * PackStiffness - _packYSpeed * PackDamping) * dt;
            _packY = Mathf.Clamp(_packY + _packYSpeed * dt, -PackBounceM, PackBounceM);
            _pack.localRotation = Quaternion.Euler(_packAngle, 0f, 0f);
            _pack.localPosition = PackHingeAt + new Vector3(0f, _packY, 0f);
        }

        // As peças de bota do guarda-roupa ficam no encaixe dos pés; aqui cada uma segue o seu pé.
        private void FollowBoots()
        {
            var anchor = FeetAnchor;
            if (anchor == null) return;
            var changed = anchor.childCount != _feetKids.Count;
            for (var i = 0; !changed && i < _feetKids.Count; i++) changed = anchor.GetChild(i) != _feetKids[i];
            if (changed) FindBoots();
            if (_boots.Count == 0) return;
            for (var b = 0; b < _boots.Count; b++)
            {
                var part = _boots[b];
                if (part == null) continue;
                var foot = _ends[2 + _bootSide[b]];
                ToAvatar(foot, out var footPos, out var footRot);
                // No espaço do Lean (o pai do encaixe): tira o caminho do Lean até o boneco.
                ToAvatar(_lean, out var leanPos, out var leanRot);
                var inv = Quaternion.Inverse(leanRot);
                var scale = Mathf.Max(0.01f, _lean.localScale.x);
                var sole = footPos + footRot * (Vector3.down * AnkleM * CharacterScale);
                part.localPosition = inv * (sole + footRot * (_bootOffset[b] * CharacterScale) - leanPos) / scale;
                part.localRotation = inv * footRot * _bootRot[b];
            }
        }

        private void FindBoots()
        {
            _feetKids.Clear(); _boots.Clear(); _bootOffset.Clear(); _bootRot.Clear(); _bootSide.Clear();
            var anchor = FeetAnchor;
            for (var i = 0; i < anchor.childCount; i++)
            {
                var c = anchor.GetChild(i);
                _feetKids.Add(c);
                var p = c.localPosition;
                // Bota: perto de um pé e do chão. Rastro (atrás, alto) fica onde está.
                if (Mathf.Abs(p.x) < 0.05f || p.z < -0.22f || p.y > 0.3f) continue;
                var side = p.x < 0f ? 0 : 1;
                _boots.Add(c);
                _bootSide.Add(side);
                _bootOffset.Add(new Vector3(p.x - Side(side) * HipX, p.y, p.z));
                _bootRot.Add(c.localRotation);
            }
        }

        // Posição e giro de t no espaço do boneco (sem o amassar da raiz): sobe pelos pais somando.
        private void ToAvatar(Transform t, out Vector3 position, out Quaternion rotation)
        {
            var p = Vector3.zero;
            var r = Quaternion.identity;
            for (var c = t; c != null && c != transform; c = c.parent)
            {
                p = c.localPosition + c.localRotation * (p * c.localScale.x);
                r = c.localRotation * r;
            }
            position = p;
            rotation = r;
        }

        // Boca da tela: sorriso de sempre, sorrisão dançando, "ó" no ar e no susto.
        private void Face(bool airborne)
        {
            if (_smile == null) return;
            var o = (airborne && _move.Length == 0 && DanceIndex == 0 && !_holding) || _hitT >= 0f;
            var grin = DanceIndex > 0 || (_holding && !_climb);
            if (_mouthO.activeSelf != o) _mouthO.SetActive(o);
            var g = grin && !o;
            if (_grin.activeSelf != g) _grin.SetActive(g);
            var sm = !o && !grin;
            if (_smile.activeSelf != sm) _smile.SetActive(sm);
        }

        private void InitRandom()
        {
            _random = new System.Random(BlinkSeed);
            _nextBlink = NextBlinkInterval();
            _nextFidget = FidgetMinS;
        }

        private void Blink(float dt)
        {
            if (_random == null) InitRandom();
            if (_blinkLeft > 0f)
            {
                _blinkLeft -= dt;
                if (_blinkLeft <= 0f) SetEyes(1f);
                return;
            }
            _nextBlink -= dt;
            if (_nextBlink > 0f) return;
            _blinkLeft = BlinkSeconds;
            _nextBlink = NextBlinkInterval();
            Blinks++;
            SetEyes(BlinkScaleY);
        }

        private float NextBlinkInterval() =>
            BlinkMinInterval + (float)_random.NextDouble() * (BlinkMaxInterval - BlinkMinInterval);

        private void SetEyes(float scaleY)
        {
            foreach (var eye in _eyes) eye.localScale = new Vector3(EyeSize.x, EyeSize.y * scaleY, EyeSize.z);
        }
    }
}
