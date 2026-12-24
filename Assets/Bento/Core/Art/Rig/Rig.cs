using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O jeito único de animar personagens (cartão 68): juntas com pose de repouso, clipes por código
    /// misturados suavemente, movimentos de uma vez por cima, olhos que piscam e seguem um alvo, caras,
    /// peças moles com atraso, e nada de Animator. Longe da câmera anima menos vezes, e muito longe para.
    /// </summary>
    public sealed class Rig : MonoBehaviour
    {
        // Mistura e passo
        private const float BlendSeconds = 0.18f;         // troca de clipe repetido
        private const float SpeedSmoothRate = 10f;        // por segundo, suavização da velocidade medida
        private const float TeleportSpeedMps = 40f;       // acima disso foi teleporte
        private const float MaxSwingDegrees = 38f;        // passada mais aberta (correndo)
        private const float WalkStride = 0.62f;           // seno da passada andando
        private const float RunStride = 0.7f;             // seno da passada correndo
        private const float StrideCheat = 1.2f;           // passo um tico mais longo que a perna (desliza 20%)
        // Ar
        private const float AirSpeedMps = 0.8f;           // velocidade vertical que conta como "no ar"
        private const float AirSeconds = 0.1f;
        // Olhos
        private const float BlinkMinS = 2.2f;
        private const float BlinkMaxS = 5f;
        private const float BlinkSeconds = 0.13f;
        private const float ClosedEyeY = 0.1f;
        private const float ScaredEyeFactor = 1.28f;
        private const float LookMaxYawDegrees = 65f;
        private const float LookMaxPitchDegrees = 25f;
        private const float LookRate = 6f;                // por segundo
        private const float LookHeadShare = 0.6f;         // a cabeça vira 60% do caminho; os olhos fazem o resto
        private const float EyeRangeDegrees = 30f;        // ângulo que leva a pupila até a borda do olho
        private const float PupilTravel = 0.22f;          // deslocamento máximo da pupila, em unidades locais do olho
        private const float PupilWander = 0.15f;          // passeio da pupila sem alvo, em unidades locais do olho
        // Peças moles
        private const float SpringStiffness = 90f;
        private const float SpringDamping = 9f;
        private const float SpringGainDegPerMps = 14f;
        private const float SpringMaxDegrees = 40f;
        // Distância da câmera
        private const float HalfRateM = 14f;              // daqui em diante anima um quadro sim, outro não
        private const float QuarterRateM = 24f;           // daqui em diante, um em quatro

        private struct JointRest { public Transform T; public Vector3 Pos; public Quaternion Rot; }
        private struct Eye { public Transform T; public Vector3 Scale; public Transform Pupil; public Vector3 PupilAt; }
        private struct Soft { public Transform T; public Quaternion Rest; public Vector2 Angle; public Vector2 Speed; public float Gain; }

        private readonly JointRest[] _joints = new JointRest[(int)RigJoint.Count];
        private readonly List<Eye> _eyes = new List<Eye>();
        private readonly List<Soft> _softs = new List<Soft>();
        private readonly List<GameObject>[] _faces = new List<GameObject>[(int)RigFace.Count];
        private readonly float[] _weights = new float[(int)RigMode.Count];
        private readonly float[] _shotTime = new float[(int)RigShot.Count];
        private readonly RigPose _pose = new RigPose();
        private readonly RigPose _scratch = new RigPose();

        private Transform _squash;
        private RigMode _mode = RigMode.Normal;
        private RigFace _shownFace = RigFace.Count;
        private float _time;
        private float _phase;
        private float _move, _run, _swing;
        private Vector3 _lastPosition;
        private bool _hasLast;
        private Vector3 _velocity;
        private float _driven = -1f;
        private float _airClock;
        private bool _autoAir;
        private bool _manualAir;
        private float _seed;
        private System.Random _random;
        private float _nextBlink;
        private float _blinkLeft;
        private float _lookWeight;
        private Quaternion _lookOffset = Quaternion.identity;
        private int _frame;
        private float _pendingDt;

        /// <summary>Jeito de andar.</summary>
        public RigGait Gait;
        /// <summary>Altura do boneco em metros (escala os pulinhos e balanços).</summary>
        public float Size = 1f;
        /// <summary>Comprimento da perna (do quadril à sola), em metros: decide o tamanho do passo.</summary>
        public float LegLength = 0.4f;
        /// <summary>Velocidade (m/s) em que a passada fica inteira.</summary>
        public float WalkSpeed = 1.2f;
        /// <summary>Velocidade (m/s) em que já está correndo de vez.</summary>
        public float RunSpeed = 4f;
        /// <summary>Liga a detecção do ar pela velocidade vertical (o robô); bichos e vilões deixam desligado.</summary>
        public bool AutoAir;
        /// <summary>Cara de sempre (vilões ficam bravos).</summary>
        public RigFace DefaultFace = RigFace.Neutral;
        /// <summary>Se não for nulo, manda na cara (vence a escolha automática).</summary>
        public RigFace? FaceOverride;
        /// <summary>Olhos fechados (dormindo, preso dormindo).</summary>
        public bool EyesClosed;
        /// <summary>Tamanho extra dos olhos (1 = normal).</summary>
        public float EyeScale = 1f;
        /// <summary>Ponto que a cabeça e as pupilas seguem; null = olha para a frente e em volta.</summary>
        public Transform LookTarget;
        /// <summary>Câmera (ou quem olha): longe dela o boneco anima menos ou para. Null = anima sempre.</summary>
        public Transform Viewer;
        /// <summary>Daqui em diante (m) o boneco para de animar.</summary>
        public float CullDistanceM = 40f;
        /// <summary>Quanto a cabeça pode virar de lado para olhar o alvo, em graus (pescoço curto: menos).</summary>
        public float LookYawLimit = LookMaxYawDegrees;
        /// <summary>Quanto a cabeça pode erguer ou baixar para olhar o alvo, em graus.</summary>
        public float LookPitchLimit = LookMaxPitchDegrees;
        /// <summary>Camada de quem usa o boneco (cartão 81): mexe na pose já misturada antes de aplicar. Null = nada.</summary>
        public RigLayer Layer;

        /// <summary>Raiz que amassa e estica (pés no chão): as peças e juntas ficam aqui dentro.</summary>
        public Transform Root => _squash;
        /// <summary>Modo repetido pedido agora.</summary>
        public RigMode Mode => _mode;
        /// <summary>Velocidade no chão medida (ou mandada), em m/s.</summary>
        public float Speed { get; private set; }
        /// <summary>Abertura da passada agora, em graus.</summary>
        public float StepDegrees => _swing;
        /// <summary>Verdadeiro no ar.</summary>
        public bool Airborne => _manualAir || _autoAir;
        /// <summary>Verdadeiro quando o último quadro não animou por estar longe da câmera.</summary>
        public bool Culled { get; private set; }
        /// <summary>Quantas piscadas já houve.</summary>
        public int Blinks { get; private set; }
        /// <summary>Cara mostrada agora.</summary>
        public RigFace Face { get; private set; } = RigFace.Neutral;
        /// <summary>Quantos quadros o boneco já animou de fato.</summary>
        public int Animated { get; private set; }

        /// <summary>Cria um boneco vazio como filho de parent, com os pés em y = 0 olhando para +Z.</summary>
        public static Rig Create(Transform parent, RigGait gait, float size, float legLength)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<Rig>();
            rig.Gait = gait;
            rig.Size = size;
            rig.LegLength = Mathf.Max(0.02f, legLength);
            rig._squash = new GameObject("Squash").transform;
            rig._squash.SetParent(go.transform, false);
            rig._seed = (go.GetInstanceID() & 1023) * 0.173f;
            return rig;
        }

        // ---------- Montagem ----------

        /// <summary>Cria (ou devolve) a junta j como um pivô vazio em localPosition dentro de parent (null = raiz).</summary>
        public Transform AddJoint(RigJoint j, Transform parent, Vector3 localPosition, Vector3 restEuler = default)
        {
            var pivot = new GameObject(j.ToString()).transform;
            pivot.SetParent(parent != null ? parent : _squash, false);
            pivot.localPosition = localPosition;
            pivot.localRotation = Quaternion.Euler(restEuler);
            return Adopt(j, pivot);
        }

        /// <summary>Usa um Transform que já existe como a junta j (a pose atual dele vira o repouso).</summary>
        public Transform Adopt(RigJoint j, Transform t)
        {
            _joints[(int)j] = new JointRest { T = t, Pos = t.localPosition, Rot = t.localRotation };
            return t;
        }

        /// <summary>A junta j, ou null se o boneco não tem.</summary>
        public Transform Joint(RigJoint j) => _joints[(int)j].T;

        /// <summary>Olho que pisca (escala em Y); a pupila, se houver, anda para o lado do alvo.</summary>
        public void AddEye(Transform eye, Transform pupil = null)
        {
            _eyes.Add(new Eye { T = eye, Scale = eye.localScale, Pupil = pupil, PupilAt = pupil != null ? pupil.localPosition : Vector3.zero });
        }

        /// <summary>Peça que só aparece com essa cara (boca, sobrancelha, estrelinhas).</summary>
        public void AddFace(RigFace face, GameObject piece)
        {
            var list = _faces[(int)face] ?? (_faces[(int)face] = new List<GameObject>());
            list.Add(piece);
            piece.SetActive(false);
            _shownFace = RigFace.Count;   // força mostrar de novo
        }

        /// <summary>Peça mole (antena, orelha, rabo): balança com atraso quando o corpo acelera e sobra ao parar.</summary>
        public void AddSoft(Transform t, float gain = 1f)
        {
            _softs.Add(new Soft { T = t, Rest = t.localRotation, Gain = gain });
        }

        // ---------- Comandos ----------

        /// <summary>Troca o clipe repetido (mistura suave).</summary>
        public void SetMode(RigMode mode) => _mode = mode;

        /// <summary>Começa um movimento de uma vez (do começo, se já estava tocando).</summary>
        public void Play(RigShot shot)
        {
            if (shot == RigShot.None) return;
            _shotTime[(int)shot] = 0.0001f;
            if (shot == RigShot.Jump) { _manualAir = true; }
            if (shot == RigShot.Land) { _manualAir = false; _autoAir = false; _airClock = 0f; }
        }

        /// <summary>Verdadeiro enquanto o movimento de uma vez estiver tocando.</summary>
        public bool Playing(RigShot shot) => _shotTime[(int)shot] > 0f;

        /// <summary>Manda a velocidade no chão (m/s) em vez de medir pela posição; negativo volta a medir.</summary>
        public void DriveSpeed(float metersPerSecond) => _driven = metersPerSecond;

        /// <summary>Peso atual do modo na mistura (0 a 1).</summary>
        public float Weight(RigMode mode) => _weights[(int)mode];

        private void OnEnable() { _hasLast = false; }

        // ---------- Quadro a quadro ----------

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || _squash == null) return;
            _frame++;
            _pendingDt += dt;
            if (Viewer != null)
            {
                var d = Vector3.Distance(Viewer.position, transform.position);
                Culled = d > CullDistanceM;
                if (Culled) { _hasLast = false; _pendingDt = 0f; return; }
                var every = d > QuarterRateM ? 4 : d > HalfRateM ? 2 : 1;
                if (every > 1 && (_frame + (int)_seed) % every != 0) return;
            }
            else Culled = false;
            Step(_pendingDt);
            _pendingDt = 0f;
        }

        /// <summary>Anima um passo de dt segundos (os testes podem chamar direto).</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            Animated++;
            _time += dt;
            Measure(dt);
            Gaits(dt);

            var target = Airborne && _mode == RigMode.Normal ? RigMode.Air : _mode;
            var blend = Mathf.Clamp01(dt / BlendSeconds);
            for (var i = 0; i < _weights.Length; i++)
                _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)target ? 1f : 0f, blend);

            var frame = new RigFrame
            {
                Time = _time, Phase = _phase, Move = _move, Run = _run, Swing = _swing,
                Leg = LegLength, Size = Size, Vertical = _velocity.y, Seed = _seed, Gait = Gait
            };
            _pose.Clear();
            var total = 0f;
            for (var i = 0; i < _weights.Length; i++)
            {
                var w = _weights[i];
                if (w <= 0f) continue;
                _scratch.Clear();
                RigClips.Sample((RigMode)i, frame, _scratch);
                _pose.Add(_scratch, w);
                total += w;
            }
            if (total > 0f && total != 1f) _pose.Scale(1f / total);

            var faceFromShot = RigFace.Count;
            for (var s = 1; s < _shotTime.Length; s++)
            {
                if (_shotTime[s] <= 0f) continue;
                var shot = (RigShot)s;
                var t = _shotTime[s];
                var duration = RigClips.Duration(shot);
                if (t > duration) { _shotTime[s] = 0f; continue; }
                _scratch.Clear();
                RigClips.Shot(shot, t, frame, _scratch);
                _pose.Add(_scratch, Ease.Envelope(t, duration, 0.04f, 0.12f));
                _shotTime[s] = t + dt;
                if (shot == RigShot.Scared) faceFromShot = RigFace.Scared;
                else if (shot == RigShot.Attack) faceFromShot = RigFace.Angry;
                else if (shot == RigShot.Hit) faceFromShot = RigFace.Dizzy;
            }

            Layer?.Invoke(frame, _pose);
            Apply();
            Soften(dt);
            Look(dt);
            ChooseFace(faceFromShot);
            Blink(dt);
        }

        private void Measure(float dt)
        {
            var position = transform.position;
            var velocity = Vector3.zero;
            if (_hasLast)
            {
                velocity = (position - _lastPosition) / dt;
                if (velocity.magnitude > TeleportSpeedMps) velocity = Vector3.zero;
            }
            _lastPosition = position;
            _hasLast = true;
            var planar = new Vector2(velocity.x, velocity.z).magnitude;
            var speed = _driven >= 0f ? _driven : planar;
            Speed = Mathf.Lerp(Speed, speed, 1f - Mathf.Exp(-SpeedSmoothRate * dt));
            _velocity = Vector3.Lerp(_velocity, velocity, 1f - Mathf.Exp(-SpeedSmoothRate * dt));

            if (!AutoAir) { _autoAir = false; return; }
            if (Mathf.Abs(velocity.y) > AirSpeedMps)
            {
                _airClock += dt;
                if (_airClock > AirSeconds) _autoAir = true;
            }
            else { _airClock = 0f; _autoAir = false; }
        }

        // Passada sem patinar: o pé de apoio volta tanto quanto o corpo anda.
        private void Gaits(float dt)
        {
            _move = Mathf.Clamp01(Speed / Mathf.Max(0.05f, WalkSpeed));
            _run = Mathf.Clamp01((Speed - WalkSpeed) / Mathf.Max(0.05f, RunSpeed - WalkSpeed));
            var stride = Mathf.Lerp(WalkStride, RunStride, _run);
            var full = Mathf.Min(MaxSwingDegrees, Mathf.Asin(stride) * Mathf.Rad2Deg);
            if (Gait == RigGait.Waddle) full *= 0.6f;
            _swing = full * _move;
            // Meio ciclo (meio pi) anda o que o pé de apoio varre: 2 * perna * seno(abertura).
            var halfStep = 2f * LegLength * Mathf.Sin(Mathf.Max(_swing, 4f) * Mathf.Deg2Rad) * StrideCheat;
            if (Gait == RigGait.Hopper) halfStep = LegLength * 2.2f;
            if (Airborne) return;
            _phase += Speed * Mathf.PI / Mathf.Max(0.01f, halfStep) * dt;
        }

        private void Apply()
        {
            for (var i = 0; i < _joints.Length; i++)
            {
                var j = _joints[i];
                if (j.T == null) continue;
                j.T.localRotation = j.Rot * Quaternion.Euler(_pose.Rot[i]);
                j.T.localPosition = j.Pos + _pose.Pos[i];
            }
            var y = Mathf.Max(0.4f, 1f + _pose.Stretch);
            var xz = 1f / Mathf.Sqrt(y);
            _squash.localScale = new Vector3(xz, y, xz);
        }

        // Peças moles: viram para trás quando o corpo anda e sobram quando ele para.
        private void Soften(float dt)
        {
            if (_softs.Count == 0) return;
            var local = transform.InverseTransformDirection(_velocity);
            for (var i = 0; i < _softs.Count; i++)
            {
                var s = _softs[i];
                if (s.T == null) continue;
                var goal = new Vector2(-local.z, local.x) * SpringGainDegPerMps * s.Gain;
                goal.x = Mathf.Clamp(goal.x - _velocity.y * SpringGainDegPerMps * 0.5f * s.Gain, -SpringMaxDegrees, SpringMaxDegrees);
                goal.y = Mathf.Clamp(goal.y, -SpringMaxDegrees, SpringMaxDegrees);
                s.Speed += (goal - s.Angle) * (SpringStiffness * dt) - s.Speed * Mathf.Min(1f, SpringDamping * dt);
                s.Angle += s.Speed * dt;
                // Junta: o Apply já pôs a pose deste quadro. Peça solta: parte sempre do repouso.
                var from = IsJoint(s.T) ? s.T.localRotation : s.Rest;
                s.T.localRotation = from * Quaternion.Euler(s.Angle.x, 0f, s.Angle.y);
                _softs[i] = s;
            }
        }

        private bool IsJoint(Transform t)
        {
            for (var i = 0; i < _joints.Length; i++) if (_joints[i].T == t) return true;
            return false;
        }

        // Cabeça vira para o alvo (até um limite) e as pupilas acompanham.
        private void Look(float dt)
        {
            var head = Joint(RigJoint.Head);
            _lookWeight = Mathf.MoveTowards(_lookWeight, LookTarget != null && head != null ? 1f : 0f, LookRate * dt);
            Vector3 dirWorld = Vector3.zero;
            if (head != null && LookTarget != null)
            {
                dirWorld = LookTarget.position - head.position;
                var parent = head.parent != null ? head.parent : transform;
                var local = Quaternion.Inverse(parent.rotation) * dirWorld;
                // Os olhos vão na frente: a cabeça só acompanha parte do giro, senão a pupila fica sempre no meio.
                var yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg * LookHeadShare, -LookYawLimit, LookYawLimit);
                var flat = new Vector2(local.x, local.z).magnitude;
                var pitch = Mathf.Clamp(-Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg * LookHeadShare, -LookPitchLimit, LookPitchLimit);
                var goal = Quaternion.Euler(pitch, yaw, 0f);
                _lookOffset = Quaternion.Slerp(_lookOffset, goal, 1f - Mathf.Exp(-LookRate * dt));
            }
            if (head != null && _lookWeight > 0f)
                head.localRotation = Quaternion.Slerp(Quaternion.identity, _lookOffset, _lookWeight) * head.localRotation;

            for (var i = 0; i < _eyes.Count; i++)
            {
                var e = _eyes[i];
                if (e.Pupil == null || e.T == null) continue;
                Vector3 offset;
                if (LookTarget != null)
                {
                    // Ângulo que falta até o alvo, visto do olho já com a cabeça virada, levado linear até a borda.
                    var d = e.T.InverseTransformDirection(LookTarget.position - e.T.position);
                    var side = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    var up = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                    offset = new Vector3(Mathf.Clamp(side / EyeRangeDegrees, -1f, 1f), Mathf.Clamp(up / EyeRangeDegrees, -1f, 1f), 0f) * PupilTravel;
                }
                else offset = new Vector3(Ease.Wobble(_time * 0.4f, _seed + 5f), Ease.Wobble(_time * 0.35f, _seed + 9f) * 0.6f, 0f) * PupilWander;
                e.Pupil.localPosition = e.PupilAt + offset;
            }
        }

        private void ChooseFace(RigFace fromShot)
        {
            var face = DefaultFace;
            if (_mode == RigMode.Cheer) face = RigFace.Happy;
            else if (_mode == RigMode.Dizzy) face = RigFace.Dizzy;
            else if (_mode == RigMode.Trapped || _mode == RigMode.Flee) face = RigFace.Scared;
            if (fromShot != RigFace.Count) face = fromShot;
            if (EyesClosed) face = RigFace.Asleep;
            if (FaceOverride.HasValue) face = FaceOverride.Value;
            Face = face;
            var show = _faces[(int)face] != null && _faces[(int)face].Count > 0 ? face : RigFace.Neutral;
            if (show == _shownFace) return;
            _shownFace = show;
            for (var f = 0; f < _faces.Length; f++)
            {
                if (_faces[f] == null) continue;
                foreach (var piece in _faces[f]) if (piece != null) piece.SetActive(f == (int)show);
            }
        }

        private void Blink(float dt)
        {
            if (_random == null)
            {
                _random = new System.Random(17 + (int)(_seed * 100f));
                _nextBlink = NextBlink();
            }
            var open = 1f;
            if (_blinkLeft > 0f)
            {
                _blinkLeft -= dt;
                open = ClosedEyeY;
            }
            else
            {
                _nextBlink -= dt;
                if (_nextBlink <= 0f)
                {
                    _blinkLeft = BlinkSeconds;
                    _nextBlink = NextBlink();
                    Blinks++;
                    open = ClosedEyeY;
                }
            }
            if (EyesClosed || Face == RigFace.Asleep) open = ClosedEyeY;
            var big = EyeScale * (Face == RigFace.Scared ? ScaredEyeFactor : 1f);
            if (Face == RigFace.Happy) open = Mathf.Min(open, 0.55f);
            for (var i = 0; i < _eyes.Count; i++)
            {
                var e = _eyes[i];
                if (e.T == null) continue;
                e.T.localScale = new Vector3(e.Scale.x * big, e.Scale.y * big * open, e.Scale.z * big);
            }
        }

        private float NextBlink() => BlinkMinS + (float)_random.NextDouble() * (BlinkMaxS - BlinkMinS);
    }
}
