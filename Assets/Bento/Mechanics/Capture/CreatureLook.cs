using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Visual vivo de um bicho: monta o corpo macio da espécie num Rig e escolhe o clipe (andar, fugir, festa, bolha).</summary>
    public sealed class CreatureLook : MonoBehaviour
    {
        private const int MaxParts = 22;
        private const float WalkSpeedMps = 0.9f;     // passada inteira a partir daqui
        private const float RunSpeedMps = 2.8f;      // corrida de vez (a fuga é 3,2 m/s)
        private const float SlowWalkSpeedMps = 0.5f; // tartaruga: passos curtos e lentos já contam como andar inteiro

        // Vida (cartão 101): só com Vida.On; sem ela o bicho é montado e animado como antes.
        private const float EyeGrow = 1.2f;          // olhos maiores, para ler de longe
        private const float PupilGrow = 1.08f;
        private const float SmallPartM = 0.08f;      // bola até este tamanho vira bola leve
        private const float LegGrow = 1.3f;          // patas mais grossas e com pé redondo
        private const float BreatheHz = 0.33f;       // respiros por segundo
        private const float ShineGrow = 1.25f;       // brilho branco da pupila maior (lê de longe)
        private const float BreatheFraction = 0.035f; // o corpo incha e desincha, parado
        private const float TailWagDeg = 16f;        // rabo abanando parado
        private const float TailWagHz = 1.7f;
        private const float EarFlickDeg = 22f;       // orelha dá uma tremidinha de vez em quando
        private const float EarFlickEveryS = 3.4f;
        private const float EarFlickS = 0.28f;
        private const float CrestNodDeg = 7f;

        private static readonly Color Dark = new Color(0.12f, 0.1f, 0.14f);
        private static readonly Color White = new Color(0.97f, 0.97f, 0.96f);
        private static readonly Color Pink = new Color(1f, 0.62f, 0.72f);
        private static readonly Color Blush = new Color(1f, 0.55f, 0.6f);
        private static readonly Color Orange = new Color(1f, 0.6f, 0.15f);

        private Rig _rig;
        private Transform _hips;
        private Transform _head;
        private RigMode _idle = RigMode.Normal;
        private readonly Transform[] _lung = new Transform[2];
        private readonly Vector3[] _lungRest = new Vector3[2];
        private int _lungs;
        private readonly System.Collections.Generic.List<Transform> _eyes = new System.Collections.Generic.List<Transform>();

        /// <summary>Corpo (o quadril do rig): sobe nos pulinhos e respira.</summary>
        public Transform Body => _hips;
        /// <summary>Olhos, para os testes.</summary>
        public Transform[] Eyes => _eyes.ToArray();
        /// <summary>Abertura atual da passada, em graus.</summary>
        public float StepDegrees => _rig != null ? _rig.StepDegrees : 0f;
        /// <summary>Quantas piscadas já aconteceram.</summary>
        public int Blinks => _rig != null ? _rig.Blinks : 0;
        /// <summary>Verdadeiro enquanto está assustado.</summary>
        public bool Scared { get; private set; }
        /// <summary>Verdadeiro enquanto está feliz.</summary>
        public bool Happy { get; private set; }
        /// <summary>Verdadeiro enquanto está preso numa bolha.</summary>
        public bool Trapped { get; private set; }
        /// <summary>Quantas peças visuais o bicho tem.</summary>
        public int PartCount { get; private set; }
        /// <summary>O esqueleto que anima o bicho.</summary>
        public Rig Rig => _rig;
        /// <summary>Quem o bicho olha (a criança, quando chega perto); null = olha em volta.</summary>
        public Transform LookTarget { get => _rig.LookTarget; set => _rig.LookTarget = value; }
        /// <summary>Câmera: longe dela o bicho anima menos.</summary>
        public Transform Viewer { get => _rig.Viewer; set => _rig.Viewer = value; }

        /// <summary>Monta o bicho como filho de visualRoot (cerca de 0,8 m, pés em y = 0, olhando para +Z) e o devolve.</summary>
        public static CreatureLook Build(Transform visualRoot, string species, Color color)
        {
            var look = visualRoot.gameObject.AddComponent<CreatureLook>();
            look.Assemble(species, color);
            return look;
        }

        /// <summary>Assustado: dá um pulo para trás, olhos grandes, orelhas para trás e foge correndo.</summary>
        public void SetScared(bool scared)
        {
            if (Scared == scared) return;
            Scared = scared;
            if (scared && !Trapped) _rig.Play(RigShot.Scared);
            Refresh();
        }

        /// <summary>Feliz: comemora pulando com as patinhas para cima.</summary>
        public void SetHappy(bool happy)
        {
            if (Happy == happy) return;
            Happy = happy;
            Refresh();
        }

        /// <summary>Preso na bolha: flutua devagar nadando no ar.</summary>
        public void SetTrapped(bool trapped)
        {
            if (Trapped == trapped) return;
            Trapped = trapped;
            Refresh();
        }

        private void Refresh()
        {
            if (Trapped) _rig.SetMode(RigMode.Trapped);
            else if (Happy) _rig.SetMode(RigMode.Cheer);
            else if (Scared) _rig.SetMode(RigMode.Flee);
            else _rig.SetMode(_idle);
        }

        // ---------- Peças ----------

        private GameObject Ball(Transform p, Vector3 at, Vector3 size, Color c, bool gloss = false)
        {
            PartCount++;
            // Nariz e pompom miúdos: bola leve (de longe é igual e custa um quarto).
            if (Vida.On && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= SmallPartM) return SoftBits.Ball(p, at, size, c);
            return Shapes.Ball(p, at, size, c, gloss);
        }

        // Peça miúda (olho, pupila, brilho, bochecha): com a vida ligada é uma bola leve.
        private GameObject Bit(Transform p, Vector3 at, Vector3 size, Color c, bool gloss, int sides)
        {
            if (!Vida.On) return Ball(p, at, size, c, gloss);
            PartCount++;
            return SoftBits.Ball(p, at, size, c, sides);
        }
        private GameObject Ball(Transform p, Vector3 at, float size, Color c, bool gloss = false) => Ball(p, at, Vector3.one * size, c, gloss);
        private GameObject Egg(Transform p, Vector3 at, Vector3 size, float taper, Color c, bool gloss = false) { PartCount++; return Shapes.Egg(p, at, size, taper, c, gloss); }
        private GameObject Limb(Transform p, Vector3 top, float length, float r0, float r1, Color c) { PartCount++; return Shapes.Limb(p, top, length, r0, r1, c); }
        private GameObject Box(Transform p, Vector3 at, Vector3 size, float round, Color c) { PartCount++; return Shapes.Box(p, at, size, round, c); }

        private GameObject Spike(Transform p, Vector3 at, float h, float r, Color c, Vector3 euler = default)
        {
            PartCount++;
            var go = Shapes.Spike(p, at, h, r, c);
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        private Transform J(RigJoint j, Transform parent, Vector3 at, Vector3 rest = default) => _rig.AddJoint(j, parent, at, rest);

        /// <summary>Dois olhos na cabeça: branco, pupila grande e um brilho; catch = false economiza o brilho.</summary>
        private void Eyes2(Vector3 at, float size, Color pupil, bool catchlight = true)
        {
            var pupilSize = 0.66f;
            if (Vida.On) { size *= EyeGrow; pupilSize *= PupilGrow; }
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = Bit(_head, new Vector3(side * at.x, at.y, at.z), Vector3.one * size, White, false, SoftBits.SmallSides).transform;
                eye.localRotation = Quaternion.Euler(0f, side * 12f, 0f);
                var p = Bit(eye, new Vector3(0f, 0.04f, 0.3f), Vector3.one * pupilSize, pupil, true, SoftBits.SmallSides).transform;
                p.name = "Pupil";
                if (catchlight) Bit(p, new Vector3(0.2f, 0.26f, 0.38f), Vector3.one * (Vida.On ? 0.34f * ShineGrow : 0.34f), White, false, SoftBits.TinySides).name = "Shine";
                _rig.AddEye(eye, p);
                _eyes.Add(eye);
            }
        }

        /// <summary>Olhos de conta (sem branco), para bichos de olho miúdo como a toupeira.</summary>
        private void BeadEyes(Vector3 at, float size)
        {
            if (Vida.On) size *= EyeGrow;
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = Bit(_head, new Vector3(side * at.x, at.y, at.z), Vector3.one * size, Dark, true, SoftBits.SmallSides).transform;
                Bit(eye, new Vector3(0.22f, 0.25f, 0.35f), Vector3.one * (Vida.On ? 0.4f * ShineGrow : 0.4f), White, false, SoftBits.TinySides).name = "Shine";
                _rig.AddEye(eye);
                _eyes.Add(eye);
            }
        }

        private void Cheeks(Vector3 at, float size)
        {
            foreach (var side in new[] { -1f, 1f })
                Bit(_head, new Vector3(side * at.x, at.y, at.z), new Vector3(size, size * 0.6f, size * 0.5f), Blush, false, SoftBits.TinySides);
        }

        private void FourLegs(float hipY, float x, float zFront, float zBack, float r, Color c)
        {
            if (Vida.On)
            {
                // Pata grossa que alarga no pé (bota de brinquedo), no mesmo lugar e com o pé no mesmo chão.
                var thick = r * LegGrow;
                var foot = thick * 1.2f;
                foreach (var (j, lx, lz) in new[] { (RigJoint.LegL, -x, zBack), (RigJoint.LegR, x, zBack), (RigJoint.FrontL, -x, zFront), (RigJoint.FrontR, x, zFront) })
                    Limb(J(j, _hips, new Vector3(lx, hipY, lz)), Vector3.zero, hipY - foot, thick, foot, c);
                return;
            }
            var length = hipY - r;
            Limb(J(RigJoint.LegL, _hips, new Vector3(-x, hipY, zBack)), Vector3.zero, length, r * 1.2f, r, c);
            Limb(J(RigJoint.LegR, _hips, new Vector3(x, hipY, zBack)), Vector3.zero, length, r * 1.2f, r, c);
            Limb(J(RigJoint.FrontL, _hips, new Vector3(-x, hipY, zFront)), Vector3.zero, length, r * 1.2f, r, c);
            Limb(J(RigJoint.FrontR, _hips, new Vector3(x, hipY, zFront)), Vector3.zero, length, r * 1.2f, r, c);
        }

        private void Ears(Vector3 at, Vector3 rest, System.Action<Transform> build)
        {
            build(J(RigJoint.EarL, _head, new Vector3(-at.x, at.y, at.z), new Vector3(rest.x, -rest.y, -rest.z)));
            build(J(RigJoint.EarR, _head, at, rest));
        }

        // ---------- Montagem ----------

        private void Assemble(string species, Color color)
        {
            var (gait, height, leg) = Proportions(species);
            _rig = Rig.Create(transform, gait, height, leg);
            _rig.WalkSpeed = species == "turtle" ? SlowWalkSpeedMps : WalkSpeedMps;
            _rig.RunSpeed = RunSpeedMps;
            _hips = J(RigJoint.Hips, null, Vector3.zero);
            switch (species)
            {
                case "fox": BuildFox(color); break;
                case "bunny": BuildBunny(color); break;
                case "bird": BuildBird(color); break;
                case "frog": BuildFrog(color); break;
                case "squirrel": BuildSquirrel(); break;
                case "hedgehog": BuildHedgehog(); break;
                case "bat": BuildBat(); break;
                case "mole": BuildMole(); break;
                case "duck": BuildDuck(); break;
                case "turtle": BuildTurtle(); break;
                case "goat": BuildGoat(); break;
                case "penguin": BuildPenguin(); break;
                case "sombra": BuildShadow(); break;
                default: BuildOther(color); break;
            }
            foreach (var j in new[] { RigJoint.EarL, RigJoint.EarR, RigJoint.Tail, RigJoint.Antenna })
                if (_rig.Joint(j) != null) _rig.AddSoft(_rig.Joint(j), j == RigJoint.Tail ? 1.2f : 0.7f);
            if (Vida.On) Enliven();
            _idle = species == "bat" ? RigMode.Fly : RigMode.Normal;
            Refresh();
            if (PartCount > MaxParts) Debug.LogWarning($"Bento: bicho '{species}' com {PartCount} peças (máx. {MaxParts}).");
        }

        // Vida: o corpo e a barriga (as duas primeiras peças do quadril) respiram no shader, e uma camada do Rig
        // abana o rabo e treme as orelhas. Nenhuma peça nova, nenhum script novo, nenhuma conta com alocação.
        private void Enliven()
        {
            // Corpo e barriga (as duas primeiras peças do quadril) respiram. Pelo transform e não pelo shader: a fase
            // do shader vem do lugar no mundo e tremia com o bicho andando; aqui o respiro some com a velocidade.
            for (var i = 0; i < _hips.childCount && _lungs < _lung.Length; i++)
            {
                var part = _hips.GetChild(i);
                if (part.GetComponent<MeshFilter>() == null) continue;
                _lung[_lungs] = part;
                _lungRest[_lungs++] = part.localScale;
            }
            _rig.Layer = Life;
        }

        // Camada somada em cima de qualquer clipe; parada pesa inteiro, andando quase nada (o Rig já balança as moles).
        private void Life(in RigFrame f, RigPose p)
        {
            var still = 1f - 0.75f * f.Move;
            var t = f.Time + f.Seed * 7f;
            var breath = Mathf.Sin(t * BreatheHz * Mathf.PI * 2f) * BreatheFraction * (1f - f.Move);
            for (var i = 0; i < _lungs; i++)
            {
                var rest = _lungRest[i];
                _lung[i].localScale = new Vector3(rest.x * (1f + breath), rest.y * (1f - 0.6f * breath), rest.z * (1f + breath));
            }
            var wag = Mathf.Sin(t * TailWagHz * Mathf.PI * 2f) * (0.65f + 0.35f * Mathf.Sin(t * 0.6f));
            p.Rot[(int)RigJoint.Tail] += new Vector3(0f, TailWagDeg * wag * still, 0f);
            var a = t / EarFlickEveryS;
            p.Rot[(int)RigJoint.EarL] += new Vector3(0f, 0f, -EarFlickDeg * Flick(a) * still);
            p.Rot[(int)RigJoint.EarR] += new Vector3(0f, 0f, EarFlickDeg * Flick(a + 0.37f) * still);
            p.Rot[(int)RigJoint.Antenna] += new Vector3(CrestNodDeg * Mathf.Sin(t * 2.3f) * still, 0f, 0f);
        }

        // 0 quase sempre; um vai-e-volta rápido (duas tremidas) no começo de cada volta de phase.
        private static float Flick(float phase)
        {
            var u = (phase - Mathf.Floor(phase)) * EarFlickEveryS / EarFlickS;
            return u >= 1f ? 0f : Mathf.Sin(u * Mathf.PI * 2f) * (1f - u);
        }

        // Jeito de andar, altura e comprimento da perna de cada espécie.
        private static (RigGait, float, float) Proportions(string species)
        {
            switch (species)
            {
                case "fox": return (RigGait.Quadruped, 0.75f, 0.3f);
                case "bunny": return (RigGait.Hopper, 0.95f, 0.16f);
                case "bird": return (RigGait.Biped, 0.9f, 0.2f);
                case "frog": return (RigGait.Hopper, 0.5f, 0.14f);
                case "squirrel": return (RigGait.Quadruped, 0.85f, 0.2f);
                case "hedgehog": return (RigGait.Quadruped, 0.45f, 0.1f);
                case "bat": return (RigGait.Float, 1.1f, 0.08f);
                case "mole": return (RigGait.Quadruped, 0.5f, 0.16f);
                case "duck": return (RigGait.Waddle, 0.75f, 0.14f);
                case "turtle": return (RigGait.Quadruped, 0.45f, 0.14f);
                case "goat": return (RigGait.Quadruped, 1.1f, 0.42f);
                case "penguin": return (RigGait.Waddle, 1f, 0.1f);
                case "sombra": return (RigGait.Waddle, 0.8f, 0.08f);
                default: return (RigGait.Hopper, 0.8f, 0.08f);
            }
        }

        private void BuildFox(Color color)
        {
            var sock = new Color(0.4f, 0.2f, 0.08f);
            Egg(_hips, new Vector3(0f, 0.37f, -0.02f), new Vector3(0.3f, 0.3f, 0.5f), 0.1f, color, true);
            Ball(_hips, new Vector3(0f, 0.34f, 0.15f), new Vector3(0.2f, 0.22f, 0.16f), White);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.5f, 0.2f));
            Ball(_head, new Vector3(0f, 0.06f, 0.06f), new Vector3(0.32f, 0.29f, 0.29f), color, true);
            Egg(_head, new Vector3(0f, 0f, 0.19f), new Vector3(0.14f, 0.11f, 0.2f), 0f, White);
            Ball(_head, new Vector3(0f, 0.02f, 0.3f), 0.055f, Dark, true);
            Ears(new Vector3(0.09f, 0.16f, 0.03f), new Vector3(-8f, 0f, 14f), ear =>
            {
                Spike(ear, Vector3.zero, 0.2f, 0.07f, color);
                Spike(ear, new Vector3(0f, 0.01f, 0.03f), 0.13f, 0.035f, Dark);
            });
            Eyes2(new Vector3(0.075f, 0.1f, 0.17f), 0.075f, Dark);
            var tail = J(RigJoint.Tail, _hips, new Vector3(0f, 0.4f, -0.24f), new Vector3(30f, 0f, 0f));
            Egg(tail, new Vector3(0f, 0f, -0.2f), new Vector3(0.17f, 0.17f, 0.4f), 0f, color, true);
            Ball(tail, new Vector3(0f, 0f, -0.38f), 0.14f, White);
            FourLegs(0.3f, 0.09f, 0.15f, -0.16f, 0.042f, sock);
        }

        private void BuildBunny(Color color)
        {
            Egg(_hips, new Vector3(0f, 0.25f, -0.03f), new Vector3(0.4f, 0.4f, 0.42f), 0.25f, color, true);
            Ball(_hips, new Vector3(0f, 0.22f, 0.1f), new Vector3(0.26f, 0.26f, 0.22f), White);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.44f, 0.1f));
            Ball(_head, new Vector3(0f, 0.08f, 0.05f), 0.33f, color, true);
            foreach (var side in new[] { -1f, 1f })
                Ball(_head, new Vector3(side * 0.06f, 0.01f, 0.19f), 0.1f, White);
            Ball(_head, new Vector3(0f, 0.05f, 0.22f), 0.045f, Pink);
            Boca.Criar(_head, new Vector3(0f, -0.048f, 0.248f), 0.09f, Dark);
            Ears(new Vector3(0.07f, 0.2f, 0.02f), new Vector3(-6f, 0f, 10f), ear =>
            {
                Egg(ear, new Vector3(0f, 0.15f, 0f), new Vector3(0.1f, 0.36f, 0.06f), -0.15f, color);
                Egg(ear, new Vector3(0f, 0.15f, 0.022f), new Vector3(0.055f, 0.27f, 0.03f), -0.15f, Pink);
            });
            Eyes2(new Vector3(0.08f, 0.12f, 0.17f), 0.075f, Dark);
            Ball(J(RigJoint.Tail, _hips, new Vector3(0f, 0.24f, -0.24f)), Vector3.zero, 0.14f, White);
            foreach (var side in new[] { -1f, 1f })
            {
                var back = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.12f, 0.12f, -0.08f));
                Egg(back, new Vector3(0f, -0.08f, 0.06f), new Vector3(0.11f, 0.08f, 0.22f), 0f, White);
                var front = J(side < 0 ? RigJoint.FrontL : RigJoint.FrontR, _hips, new Vector3(side * 0.08f, 0.16f, 0.13f));
                Limb(front, Vector3.zero, 0.125f, 0.042f, 0.036f, White);
            }
        }

        private void BuildBird(Color color)
        {
            var belly = Color.Lerp(color, White, 0.7f);
            Egg(_hips, new Vector3(0f, 0.4f, 0f), new Vector3(0.38f, 0.44f, 0.42f), 0.2f, color, true);
            Egg(_hips, new Vector3(0f, 0.36f, 0.1f), new Vector3(0.26f, 0.3f, 0.26f), 0.2f, belly);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.62f, 0.06f));
            Ball(_head, new Vector3(0f, 0.1f, 0.03f), 0.3f, color, true);
            Spike(_head, new Vector3(0f, 0.07f, 0.16f), 0.13f, 0.05f, Orange, new Vector3(90f, 0f, 0f));
            var crest = J(RigJoint.Antenna, _head, new Vector3(0f, 0.24f, 0f));
            Spike(crest, Vector3.zero, 0.12f, 0.03f, Orange, new Vector3(-20f, 0f, 0f));
            Spike(crest, new Vector3(0f, -0.01f, -0.04f), 0.09f, 0.025f, Orange, new Vector3(-45f, 0f, 0f));
            Eyes2(new Vector3(0.08f, 0.13f, 0.14f), 0.075f, Dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = J(side < 0 ? RigJoint.WingL : RigJoint.WingR, _hips, new Vector3(side * 0.18f, 0.48f, 0f));
                Egg(wing, new Vector3(side * 0.03f, -0.08f, -0.02f), new Vector3(0.07f, 0.26f, 0.24f), 0.2f, color * 0.85f);
            }
            var tail = J(RigJoint.Tail, _hips, new Vector3(0f, 0.32f, -0.19f), new Vector3(25f, 0f, 0f));
            Egg(tail, new Vector3(0f, 0f, -0.08f), new Vector3(0.16f, 0.05f, 0.2f), 0f, color * 0.85f);
            foreach (var side in new[] { -1f, 1f })
            {
                var leg = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.07f, 0.2f, 0.02f));
                Limb(leg, Vector3.zero, 0.17f, 0.022f, 0.02f, Orange);
                var foot = J(side < 0 ? RigJoint.FootL : RigJoint.FootR, leg, new Vector3(0f, -0.175f, 0f));
                Egg(foot, new Vector3(0f, -0.005f, 0.035f), new Vector3(0.07f, 0.03f, 0.1f), 0f, Orange);
            }
        }

        private void BuildFrog(Color color)
        {
            var belly = Color.Lerp(color, new Color(0.95f, 1f, 0.7f), 0.6f);
            Egg(_hips, new Vector3(0f, 0.2f, 0f), new Vector3(0.52f, 0.34f, 0.5f), 0.3f, color, true);
            Egg(_hips, new Vector3(0f, 0.16f, 0.1f), new Vector3(0.4f, 0.22f, 0.36f), 0.3f, belly);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.26f, 0.12f));
            Eyes2(new Vector3(0.12f, 0.12f, 0.03f), 0.16f, Dark);
            Box(_head, new Vector3(0f, -0.035f, 0.115f), new Vector3(0.16f, 0.018f, 0.02f), 0.009f, Dark);
            Cheeks(new Vector3(0.15f, -0.02f, 0.09f), 0.07f);
            foreach (var side in new[] { -1f, 1f })
            {
                var back = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.2f, 0.11f, -0.1f));
                Egg(back, new Vector3(side * 0.03f, -0.02f, 0.02f), new Vector3(0.14f, 0.12f, 0.24f), 0f, color * 0.9f);
                Egg(back, new Vector3(side * 0.03f, -0.09f, 0.11f), new Vector3(0.13f, 0.04f, 0.17f), 0f, color * 0.85f);
                var front = J(side < 0 ? RigJoint.FrontL : RigJoint.FrontR, _hips, new Vector3(side * 0.14f, 0.13f, 0.16f));
                Limb(front, Vector3.zero, 0.095f, 0.04f, 0.035f, color * 0.9f);
            }
        }

        // ---------- Espécies com cor própria (o parâmetro color é ignorado) ----------

        private void BuildSquirrel()
        {
            var fur = new Color(0.78f, 0.38f, 0.14f);
            var cream = new Color(0.98f, 0.88f, 0.68f);
            Egg(_hips, new Vector3(0f, 0.33f, 0f), new Vector3(0.28f, 0.32f, 0.34f), 0.2f, fur, true);
            Ball(_hips, new Vector3(0f, 0.31f, 0.125f), new Vector3(0.17f, 0.22f, 0.12f), cream);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.48f, 0.13f));
            Ball(_head, new Vector3(0f, 0.08f, 0.03f), 0.28f, fur, true);
            Ball(_head, new Vector3(0f, 0.03f, 0.14f), new Vector3(0.13f, 0.1f, 0.1f), cream);
            Ball(_head, new Vector3(0f, 0.06f, 0.19f), 0.04f, Dark, true);
            Ears(new Vector3(0.08f, 0.2f, 0f), new Vector3(-10f, 0f, 15f), ear => Spike(ear, Vector3.zero, 0.11f, 0.045f, fur));
            Eyes2(new Vector3(0.07f, 0.11f, 0.13f), 0.07f, Dark);
            // Rabo enorme enrolado para cima, a marca do esquilo
            var tail = J(RigJoint.Tail, _hips, new Vector3(0f, 0.27f, -0.15f));
            Egg(tail, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.2f, 0.36f, 0.22f), 0f, fur, true);
            Egg(tail, new Vector3(0f, 0.42f, -0.05f), new Vector3(0.27f, 0.32f, 0.25f), -0.2f, fur, true);
            Ball(tail, new Vector3(0f, 0.55f, 0.01f), 0.14f, cream);
            FourLegs(0.2f, 0.09f, 0.11f, -0.11f, 0.038f, fur * 0.8f);
        }

        private void BuildHedgehog()
        {
            var cream = new Color(0.97f, 0.86f, 0.64f);
            var brown = new Color(0.45f, 0.27f, 0.12f);
            Egg(_hips, new Vector3(0f, 0.21f, -0.04f), new Vector3(0.46f, 0.34f, 0.5f), 0.1f, brown);
            Egg(_hips, new Vector3(0f, 0.16f, 0.12f), new Vector3(0.3f, 0.22f, 0.28f), 0.1f, cream);
            var spikes = new[]
            {
                new Vector3(-0.12f, 0.33f, 0.04f), new Vector3(0.12f, 0.33f, 0.04f), new Vector3(0f, 0.37f, -0.06f),
                new Vector3(-0.14f, 0.3f, -0.16f), new Vector3(0.14f, 0.3f, -0.16f),
            };
            foreach (var at in spikes) Spike(_hips, at, 0.2f, 0.07f, brown * 0.85f, new Vector3(-50f, 0f, at.x * -150f));
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.18f, 0.2f));
            Spike(_head, new Vector3(0f, 0f, 0.03f), 0.2f, 0.08f, cream, new Vector3(90f, 0f, 0f));
            Ball(_head, new Vector3(0f, 0f, 0.235f), 0.05f, Dark, true);
            Ears(new Vector3(0.08f, 0.09f, 0f), new Vector3(0f, 0f, 25f), ear => Spike(ear, Vector3.zero, 0.07f, 0.03f, brown));
            Eyes2(new Vector3(0.065f, 0.06f, 0.08f), 0.06f, Dark);
            FourLegs(0.1f, 0.12f, 0.12f, -0.12f, 0.03f, brown);
        }

        private void BuildBat()
        {
            var purple = new Color(0.42f, 0.24f, 0.6f);
            var belly = new Color(0.62f, 0.46f, 0.78f);
            Egg(_hips, new Vector3(0f, 0.7f, 0f), new Vector3(0.28f, 0.32f, 0.28f), 0.15f, purple, true);
            Egg(_hips, new Vector3(0f, 0.68f, 0.08f), new Vector3(0.18f, 0.22f, 0.14f), 0.15f, belly);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.86f, 0.04f));
            Ball(_head, new Vector3(0f, 0.06f, 0.02f), 0.27f, purple, true);
            Ball(_head, new Vector3(0f, 0.03f, 0.15f), 0.045f, Pink);
            Ears(new Vector3(0.07f, 0.17f, 0f), new Vector3(-6f, 0f, 14f), ear =>
            {
                Spike(ear, Vector3.zero, 0.2f, 0.065f, purple);
                Spike(ear, new Vector3(0f, 0.01f, 0.025f), 0.14f, 0.035f, Pink);
            });
            Eyes2(new Vector3(0.065f, 0.08f, 0.12f), 0.075f, Dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = J(side < 0 ? RigJoint.WingL : RigJoint.WingR, _hips, new Vector3(side * 0.12f, 0.74f, 0f));
                Egg(wing, new Vector3(side * 0.2f, 0f, -0.02f), new Vector3(0.4f, 0.04f, 0.24f), 0f, purple * 0.8f);
                Egg(wing, new Vector3(side * 0.4f, -0.02f, -0.05f), new Vector3(0.26f, 0.035f, 0.16f), 0f, purple * 0.7f);
                Limb(J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.06f, 0.56f, 0f)), Vector3.zero, 0.06f, 0.022f, 0.02f, Dark);
            }
        }

        private void BuildMole()
        {
            var gray = new Color(0.4f, 0.38f, 0.46f);
            Egg(_hips, new Vector3(0f, 0.25f, -0.03f), new Vector3(0.48f, 0.42f, 0.52f), 0.2f, gray, true);
            Egg(_hips, new Vector3(0f, 0.21f, 0.1f), new Vector3(0.32f, 0.26f, 0.3f), 0.2f, gray * 1.3f);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.32f, 0.22f));
            Ball(_head, new Vector3(0f, 0f, 0.04f), 0.3f, gray, true);
            Egg(_head, new Vector3(0f, -0.03f, 0.2f), new Vector3(0.15f, 0.12f, 0.16f), 0f, Pink, true);
            BeadEyes(new Vector3(0.08f, 0.06f, 0.15f), 0.045f);
            Cheeks(new Vector3(0.11f, -0.02f, 0.13f), 0.06f);
            Ball(J(RigJoint.Tail, _hips, new Vector3(0f, 0.32f, -0.28f)), Vector3.zero, 0.07f, Pink);
            // Patas da frente largas e rosadas (as pás de cavar); as de trás finas
            foreach (var side in new[] { -1f, 1f })
            {
                var front = J(side < 0 ? RigJoint.FrontL : RigJoint.FrontR, _hips, new Vector3(side * 0.24f, 0.16f, 0.14f));
                Limb(front, Vector3.zero, 0.08f, 0.05f, 0.045f, gray);
                Egg(front, new Vector3(side * 0.02f, -0.12f, 0.04f), new Vector3(0.16f, 0.05f, 0.14f), 0f, Pink);
                var back = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.15f, 0.1f, -0.2f));
                Limb(back, Vector3.zero, 0.065f, 0.04f, 0.035f, gray);
            }
        }

        private void BuildDuck()
        {
            var yellow = new Color(1f, 0.86f, 0.25f);
            Egg(_hips, new Vector3(0f, 0.29f, -0.02f), new Vector3(0.4f, 0.36f, 0.52f), 0.15f, yellow, true);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.48f, 0.14f));
            Ball(_head, new Vector3(0f, 0.09f, 0.03f), 0.27f, yellow, true);
            Egg(_head, new Vector3(0f, 0.04f, 0.18f), new Vector3(0.17f, 0.05f, 0.16f), 0f, Orange, true);
            Spike(J(RigJoint.Antenna, _head, new Vector3(0f, 0.21f, 0.02f)), Vector3.zero, 0.09f, 0.03f, yellow, new Vector3(-25f, 0f, 0f));
            Eyes2(new Vector3(0.075f, 0.13f, 0.12f), 0.07f, Dark);
            Spike(J(RigJoint.Tail, _hips, new Vector3(0f, 0.34f, -0.26f)), Vector3.zero, 0.14f, 0.05f, yellow, new Vector3(-115f, 0f, 0f));
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = J(side < 0 ? RigJoint.WingL : RigJoint.WingR, _hips, new Vector3(side * 0.19f, 0.35f, -0.02f));
                Egg(wing, new Vector3(side * 0.02f, -0.04f, -0.03f), new Vector3(0.07f, 0.18f, 0.28f), 0f, yellow * 0.9f);
                var leg = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.09f, 0.14f, 0.02f));
                Limb(leg, Vector3.zero, 0.115f, 0.022f, 0.02f, Orange);
                var foot = J(side < 0 ? RigJoint.FootL : RigJoint.FootR, leg, new Vector3(0f, -0.12f, 0f));
                Egg(foot, new Vector3(0f, -0.005f, 0.05f), new Vector3(0.11f, 0.03f, 0.15f), 0f, Orange);
            }
        }

        private void BuildTurtle()
        {
            var shell = new Color(0.16f, 0.48f, 0.26f);
            var plate = new Color(0.45f, 0.72f, 0.36f);
            var skin = new Color(0.6f, 0.86f, 0.46f);
            Egg(_hips, new Vector3(0f, 0.22f, -0.02f), new Vector3(0.58f, 0.36f, 0.68f), 0f, shell, true);
            Ball(_hips, new Vector3(0f, 0.12f, -0.02f), new Vector3(0.64f, 0.08f, 0.74f), plate);
            foreach (var z in new[] { 0.16f, -0.02f, -0.2f })
                Ball(_hips, new Vector3(0f, 0.36f - Mathf.Abs(z) * 0.3f, z), new Vector3(0.18f, 0.06f, 0.16f), plate);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.22f, 0.36f));
            Egg(_head, new Vector3(0f, 0.03f, 0.06f), new Vector3(0.19f, 0.18f, 0.22f), 0f, skin, true);
            Eyes2(new Vector3(0.055f, 0.07f, 0.13f), 0.06f, Dark);
            Spike(J(RigJoint.Tail, _hips, new Vector3(0f, 0.13f, -0.36f)), Vector3.zero, 0.1f, 0.035f, skin, new Vector3(-100f, 0f, 0f));
            FourLegs(0.14f, 0.22f, 0.2f, -0.2f, 0.055f, skin);
        }

        private void BuildGoat()
        {
            var white = new Color(0.98f, 0.97f, 0.94f);
            var horn = new Color(0.62f, 0.58f, 0.6f);
            Egg(_hips, new Vector3(0f, 0.56f, -0.03f), new Vector3(0.34f, 0.34f, 0.58f), 0.05f, white, true);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.72f, 0.25f));
            Egg(_head, new Vector3(0f, 0.06f, 0.07f), new Vector3(0.2f, 0.22f, 0.28f), 0.15f, white, true);
            Ball(_head, new Vector3(0f, 0.03f, 0.21f), 0.055f, Pink * 0.9f);
            Spike(_head, new Vector3(0f, -0.05f, 0.15f), 0.13f, 0.035f, white * 0.9f, new Vector3(180f, 0f, 0f));
            foreach (var side in new[] { -1f, 1f })
            {
                Spike(_head, new Vector3(side * 0.05f, 0.15f, 0.03f), 0.17f, 0.035f, horn, new Vector3(-30f, 0f, side * -12f));
                Spike(_head, new Vector3(side * 0.07f, 0.29f, -0.05f), 0.12f, 0.025f, horn, new Vector3(-80f, 0f, side * -20f));
            }
            Ears(new Vector3(0.11f, 0.08f, 0.04f), new Vector3(0f, 0f, 70f), ear =>
                Egg(ear, new Vector3(0f, 0.05f, 0f), new Vector3(0.05f, 0.12f, 0.03f), 0f, white));
            Eyes2(new Vector3(0.075f, 0.1f, 0.15f), 0.065f, Dark);
            Spike(J(RigJoint.Tail, _hips, new Vector3(0f, 0.6f, -0.3f)), Vector3.zero, 0.1f, 0.035f, white, new Vector3(-60f, 0f, 0f));
            FourLegs(0.42f, 0.1f, 0.18f, -0.2f, 0.035f, white * 0.93f);
        }

        private void BuildPenguin()
        {
            var black = new Color(0.16f, 0.18f, 0.28f);
            Egg(_hips, new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.64f, 0.38f), 0.25f, black, true);
            Egg(_hips, new Vector3(0f, 0.37f, 0.08f), new Vector3(0.3f, 0.48f, 0.26f), 0.25f, White);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.68f, 0.02f));
            Ball(_head, new Vector3(0f, 0.1f, 0.01f), 0.3f, black, true);
            Egg(_head, new Vector3(0f, 0.08f, 0.06f), new Vector3(0.22f, 0.18f, 0.2f), 0f, White);
            Spike(_head, new Vector3(0f, 0.06f, 0.16f), 0.1f, 0.045f, Orange, new Vector3(90f, 0f, 0f));
            Cheeks(new Vector3(0.08f, 0.04f, 0.13f), 0.05f);
            Eyes2(new Vector3(0.055f, 0.12f, 0.13f), 0.06f, Dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var flipper = J(side < 0 ? RigJoint.WingL : RigJoint.WingR, _hips, new Vector3(side * 0.19f, 0.56f, 0f));
                Egg(flipper, new Vector3(side * 0.02f, -0.12f, 0f), new Vector3(0.06f, 0.3f, 0.14f), 0.2f, black);
                var foot = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.09f, 0.08f, 0.03f));
                Egg(foot, new Vector3(0f, -0.06f, 0.05f), new Vector3(0.12f, 0.04f, 0.16f), 0f, Orange);
            }
        }

        // Sombra tímida das salas amarelas: gota azul-noite de olhos grandes, orelhinhas redondas e um rabinho de fumaça.
        private void BuildShadow()
        {
            var night = new Color(0.16f, 0.15f, 0.30f);
            var mist = new Color(0.34f, 0.33f, 0.56f);
            Egg(_hips, new Vector3(0f, 0.3f, 0f), new Vector3(0.56f, 0.6f, 0.52f), 0.35f, night, true);
            Egg(_hips, new Vector3(0f, 0.22f, 0.1f), new Vector3(0.36f, 0.3f, 0.3f), 0.2f, mist);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.4f, 0.1f));
            Ears(new Vector3(0.14f, 0.2f, -0.04f), new Vector3(0f, 0f, -18f), ear =>
            {
                Ball(ear, new Vector3(0f, 0.05f, 0f), 0.15f, night, true);
                Ball(ear, new Vector3(0f, 0.05f, 0.04f), 0.08f, mist);
            });
            Eyes2(new Vector3(0.1f, 0.05f, 0.15f), 0.15f, Dark);
            Cheeks(new Vector3(0.19f, -0.05f, 0.1f), 0.07f);
            var tail = J(RigJoint.Tail, _hips, new Vector3(0f, 0.16f, -0.24f));
            Ball(tail, new Vector3(0f, 0.04f, -0.06f), 0.16f, mist);
            Ball(tail, new Vector3(0f, 0.12f, -0.16f), 0.1f, mist);
            foreach (var side in new[] { -1f, 1f })
            {
                var foot = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.13f, 0.06f, 0.04f));
                Egg(foot, new Vector3(0f, -0.025f, 0.04f), new Vector3(0.14f, 0.07f, 0.18f), 0f, night * 0.8f);
            }
        }

        private void BuildOther(Color color)
        {
            Egg(_hips, new Vector3(0f, 0.3f, 0f), new Vector3(0.55f, 0.55f, 0.55f), 0.2f, color, true);
            Egg(_hips, new Vector3(0f, 0.24f, 0.12f), new Vector3(0.36f, 0.32f, 0.32f), 0.2f, Color.Lerp(color, White, 0.6f));
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 0.36f, 0.12f));
            Ears(new Vector3(0.1f, 0.18f, -0.06f), new Vector3(0f, 0f, -25f), antenna =>
            {
                Limb(antenna, new Vector3(0f, 0.18f, 0f), 0.18f, 0.016f, 0.016f, Dark);
                Ball(antenna, new Vector3(0f, 0.2f, 0f), 0.08f, color * 0.75f, true);
            });
            Eyes2(new Vector3(0.09f, 0.06f, 0.14f), 0.12f, Dark);
            Cheeks(new Vector3(0.17f, -0.03f, 0.1f), 0.07f);
            foreach (var side in new[] { -1f, 1f })
            {
                var foot = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.13f, 0.06f, 0.04f));
                Egg(foot, new Vector3(0f, -0.025f, 0.04f), new Vector3(0.14f, 0.07f, 0.18f), 0f, color * 0.8f);
            }
        }
    }
}
