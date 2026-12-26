using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Visual dos vilões novos (cartões 61 e 66) no esqueleto Rig, e os avisos deles (alvo no chão, estrelas, fumaça, faixa da corrida).
    /// Cada um tem silhueta e cor próprias que se leem de longe; todos com olhos amarelos que piscam e seguem a criança.
    /// </summary>
    public sealed partial class BaddieLook
    {
        private static readonly Color EyeGlow = new Color(1f, 0.95f, 0.4f);
        private static readonly Color Pupil = new Color(0.08f, 0.06f, 0.1f);
        private static readonly Color MarkOuter = new Color(1f, 0.3f, 0.15f);
        private static readonly Color MarkInner = new Color(1f, 0.92f, 0.55f);

        /// <summary>Teto de peças de um vilão (o cartão 68 pede um limite para não pesar no tablet).</summary>
        public const int PartLimit = 80;
        private const float CornerFraction = 0.28f;    // canto arredondado da caixa: fração do lado menor
        private const float LegFraction = 0.18f;       // sem pernas: o "passo" do Rig é esta fração da altura
        private const float WalkFraction = 0.8f;       // passo inteiro a 80% da velocidade do tipo
        private const float RunFactor = 2.2f;          // correndo: 2,2 vezes o andar
        private const float MinWalkMps = 0.4f;
        private const float BossSize = 1.35f;          // chefão: balanço maior (o Rig mede tudo pelo tamanho)
        private const float BossCadence = 0.7f;        // chefão: passada mais lenta
        private const float WeakEyeScale = 1.35f;      // janela de fraqueza: olhos arregalados
        private const float MaxDrivenMps = 15f;        // acima disto foi teletransporte, não passo
        // Cartão 101 (só com a vida ligada): formas mais de brinquedo e peças miúdas mais leves.
        private const float SoftCornerFraction = 0.46f; // caixa quase pílula
        private const float EyeGrow = 1.18f;            // olho maior, que se lê de longe
        private const float PupilSize = 0.5f;           // fração do olho (antes 0,45)
        private const float ShineSize = 0.36f;          // brilho branco na pupila, fração dela
        private const float SmallBallM = 0.32f;         // bola até este tamanho vira bola leve (120 triângulos)
        private const float PearMinM = 0.5f;            // bola a partir deste tamanho vira pera com brilho
        private const float PearTaper = 0.24f;          // quanto a pera alarga embaixo
        private const float PearFlat = 0.5f;            // mais achatada que isto (asa, disco) fica bola
        private const float BootMaxM = 0.4f;            // cápsula em pé até esta grossura ganha pé largo
        private const float BootGrow = 1.3f;            // raio do pé sobre o raio do alto
        private const float BarrelMinM = 0.5f;          // cilindro grosso e comprido (barril do javali) vira barril abaulado
        private const float BarrelLong = 0.6f;          // altura a partir desta fração do diâmetro
        private const float BarrelBulge = 1.12f;        // o abaulado estica um pouco para cobrir as pontas do cilindro
        private const float MachineCornerFraction = 0.16f; // caixa de máquina (robô): canto mole, mas a tela continua encostada
        private const int CrownSides = 12;              // lados da coroa torneada
        private static readonly Color Blush = new Color(1f, 0.55f, 0.6f);

        private readonly Dictionary<string, Transform> _named = new Dictionary<string, Transform>();
        private Rig _rig;
        private Transform _hips, _torso;
        private float _leg;
        private bool _closed, _bubble, _weak, _heavy, _asleep;
        private RigMode _base = RigMode.Normal;

        /// <summary>Altura do topo da cabeça, em metros (antes da escala de quem usa).</summary>
        public float HeightM { get; private set; } = 1.5f;
        /// <summary>Quantas peças visuais foram criadas.</summary>
        public int PartCount { get; private set; }
        private readonly Dictionary<Transform, (Vector3 soma, int n, float tamanho, float min, float max)> _caras =
            new Dictionary<Transform, (Vector3, int, float, float, float)>();
        /// <summary>O esqueleto que anima este vilão.</summary>
        public Rig Rig => _rig;

        /// <summary>Peça com nome (Head, Arm, Shell, Wing...), para animar. Null se este tipo não tem.</summary>
        public Transform Get(string name) => _named.TryGetValue(name, out var t) ? t : null;

        /// <summary>Monta o vilão do tipo pedido sob parent, virado para +Z. color troca a cor principal (variação de bioma).</summary>
        public static BaddieLook Build(Transform parent, string type, Color? color = null)
        {
            var v = new BaddieLook();
            v._rig = Rig.Create(parent, GaitFor(type), 1f, 0.3f);
            v._hips = v._rig.AddJoint(RigJoint.Hips, null, Vector3.zero);
            // Tronco no pé, junto com o quadril: o corpo inteiro inclina no aviso, as pernas ficam no quadril.
            v._torso = v._rig.AddJoint(RigJoint.Torso, v._hips, Vector3.zero);
            var p = v._torso;
            switch (type)
            {
                case "hopper": v.Hopper(p, color ?? new Color(0.45f, 0.85f, 0.2f)); break;
                case "charger": v.Charger(p, color ?? new Color(0.5f, 0.62f, 0.8f)); break;
                case "cannon": v.Cannon(p, color ?? new Color(0.85f, 0.2f, 0.65f)); break;
                case "monkey": v.Monkey(p, color ?? new Color(0.65f, 0.38f, 0.15f)); break;
                case "bomber": v.Bomber(p, color ?? new Color(1f, 0.72f, 0.1f)); break;
                case "crab": v.Crab(p, color ?? new Color(0.95f, 0.32f, 0.2f)); break;
                case "mole": v.Mole(p, color ?? new Color(0.42f, 0.3f, 0.24f)); break;
                case "ghost": v.Ghost(p, color ?? new Color(0.92f, 0.9f, 1f)); break;
                case "twins": v.Twins(p, color ?? new Color(0.8f, 0.3f, 0.75f), false); break;
                case "twin": v.Twins(p, color ?? new Color(0.8f, 0.3f, 0.75f), true); break;
                case "roller": v.Roller(p, color ?? new Color(0.85f, 0.68f, 0.42f)); break;
                case "snowman": v.Snowman(p, color ?? new Color(0.96f, 0.97f, 1f)); break;
                case "giant": v.Giant(p, color ?? new Color(0.55f, 0.6f, 0.5f)); break;
                case "tower": v.Tower(p, color ?? new Color(0.25f, 0.75f, 0.75f)); break;
                default: if (!v.Wave2(p, type, color)) v.Boss(p, color ?? ThemeColor("forest")); break;
            }
            v.MakeHead();
            v._parts.Clear();
            v.Enliven();
            v.Bocas(type == "robot" ? new Color(1f, 0.75f, 0.4f) : new Color(0.12f, 0.03f, 0.04f));
            v._rig.Layer = v.Layer;
            v._rig.Size = v.HeightM;
            v._rig.LegLength = v._leg > 0f ? v._leg : v.HeightM * LegFraction;
            v._rig.DefaultFace = RigFace.Angry;
            v.Pace(1.5f);
            return v;
        }

        // Jeito de andar de cada tipo: quem tem perna anda, quem pula pula, quem voa ou desliza flutua.
        private static RigGait GaitFor(string type)
        {
            switch (type)
            {
                case "charger": case "roller": return RigGait.Quadruped;
                case "hopper": case "slime": case "magma": case "snowman": case "mole": case "mimic": return RigGait.Hopper;
                case "penguin": case "crab": return RigGait.Waddle;
                case "ghost": case "bomber": case "diver": case "flock": case "owl": case "bat": case "bee": case "dragonfly":
                case "gull": case "vulture": case "balloonist": case "flyfish": case "stormcloud": case "cloudwhale":
                case "firefly": case "popper": case "puffer": case "octopus": case "sandshark": case "sandworm": case "shadowking":
                case "centipede": case "segment": case "spider":
                    return RigGait.Float;
                default: return RigGait.Biped;
            }
        }

        /// <summary>Cor do chefão por bioma.</summary>
        public static Color ThemeColor(string theme)
        {
            switch ((theme ?? "").ToLowerInvariant())
            {
                case "cave": case "caverna": return new Color(0.45f, 0.35f, 0.75f);
                case "lake": case "lago": return new Color(0.2f, 0.6f, 0.85f);
                case "mountain": case "montanha": case "ice": return new Color(0.55f, 0.8f, 0.95f);
                case "desert": return new Color(0.9f, 0.7f, 0.3f);
                case "volcano": return new Color(0.9f, 0.3f, 0.15f);
                case "swamp": return new Color(0.4f, 0.55f, 0.2f);
                case "clouds": return new Color(0.95f, 0.75f, 0.9f);
                case "space": case "espaco": return new Color(0.35f, 0.3f, 0.55f);
                default: return new Color(0.3f, 0.65f, 0.25f);
            }
        }

        // ---------- Estados (Baddie e os tipos chamam) ----------

        /// <summary>Fecha ou abre os olhos: atordoado fica tonto; na bolha, nada no ar assustado.</summary>
        public void SetEyesClosed(bool closed)
        {
            _closed = closed;
            if (!closed) _bubble = false;
            Refresh();
        }

        /// <summary>Atordoado dentro da bolha (true) ou no chão (false). Só vale com os olhos fechados.</summary>
        public void SetBubble(bool inBubble)
        {
            _bubble = inBubble;
            Refresh();
        }

        /// <summary>Dormindo (a coruja de dia): olhos fechados, sem ficar tonto.</summary>
        public void SetAsleep(bool asleep)
        {
            if (_asleep == asleep) return;
            _asleep = asleep;
            Refresh();
        }

        /// <summary>O aviso antes do ataque: recua devagar (antecipação), avança de uma vez e volta.</summary>
        public void Warn() => _rig.Play(RigShot.Attack);

        /// <summary>Levou um golpe que não acabou com ele: encolhe e treme.</summary>
        public void Flinch() => _rig.Play(RigShot.Hit);

        /// <summary>Quem o vilão encara (a criança); os olhos seguem. viewer é a câmera, para animar menos de longe.</summary>
        public void Watch(Transform target, Transform viewer)
        {
            _rig.LookTarget = target;
            if (viewer != null) _rig.Viewer = viewer;
        }

        /// <summary>Velocidade do tipo em m/s no tamanho do visual: decide quando o passo é andar e quando é correr.</summary>
        public void Pace(float walkMps)
        {
            var walk = Mathf.Max(MinWalkMps, walkMps * WalkFraction) * (_heavy ? BossCadence : 1f);
            _rig.WalkSpeed = walk;
            _rig.RunSpeed = walk * RunFactor;
        }

        /// <summary>Velocidade no chão já na escala do visual (m/s): o passo acompanha e o pé não escorrega.</summary>
        public void Drive(float mps) => _rig.DriveSpeed(mps > MaxDrivenMps ? 0f : Mathf.Max(0f, mps));

        /// <summary>Chefão: balanço maior e passada mais lenta.</summary>
        public void Heavy()
        {
            if (_heavy) return;
            _heavy = true;
            _rig.Size = HeightM * BossSize;
            _rig.WalkSpeed *= BossCadence;
            _rig.RunSpeed *= BossCadence;
        }

        /// <summary>Janela de fraqueza do chefão: olhos arregalados, cara tonta e corpo bambo, bem visível.</summary>
        public void SetWeak(bool weak)
        {
            if (_weak == weak) return;
            _weak = weak;
            _rig.EyeScale = weak ? WeakEyeScale : 1f;
            Refresh();
        }

        private void Refresh()
        {
            _rig.EyesClosed = _closed || _asleep;
            _rig.FaceOverride = _weak && !_closed ? RigFace.Dizzy : (RigFace?)null;
            _rig.SetMode(_closed ? (_bubble ? RigMode.Trapped : RigMode.Dizzy) : _weak ? RigMode.Dizzy : _base);
        }

        // ---------- Ajudantes ----------

        // Peça arredondada no lugar da primitiva antiga, do mesmo tamanho: bola, caixa de canto mole, cápsula e cilindro moles.
        private Transform P(PrimitiveType type, Transform parent, Vector3 at, Vector3 scale, Color color, float rx = 0f, float ry = 0f, float rz = 0f, float corner = SoftCornerFraction)
        {
            Transform t;
            var upright = rx == 0f && rz == 0f;
            switch (type)
            {
                case PrimitiveType.Sphere:
                    t = SoftBall(parent, at, scale, color, upright).transform;
                    break;
                case PrimitiveType.Cube:
                    var side = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z));
                    t = Shapes.Box(parent, at, scale, side * (Vida.On ? corner : CornerFraction), color, Vida.On && side >= SmallBallM).transform;
                    break;
                case PrimitiveType.Cylinder when Vida.On && scale.x >= BarrelMinM && scale.y * 2f >= BarrelLong * scale.x:
                    t = Shapes.Ball(parent, at, new Vector3(scale.x, scale.y * 2f * BarrelBulge, scale.z), color, true).transform;
                    break;
                default:
                    // Cápsula e cilindro: membro de raio 0,5 e 2 de altura (como a primitiva), esticado por um suporte.
                    t = new GameObject(type.ToString()).transform;
                    t.SetParent(parent, false);
                    t.localPosition = at;
                    t.localScale = scale;
                    // Com vida, a cápsula fina em pé (perna, braço, talo) alarga embaixo como bota de brinquedo.
                    var boot = Vida.On && upright && type == PrimitiveType.Capsule && Mathf.Max(scale.x, scale.z) <= BootMaxM;
                    Shapes.Limb(t, new Vector3(0f, 0.5f, 0f), 1f, 0.5f, boot ? 0.5f * BootGrow : 0.5f, color);
                    break;
            }
            if (rx != 0f || ry != 0f || rz != 0f) t.localRotation = Quaternion.Euler(rx, ry, rz);
            var round = type == PrimitiveType.Sphere || type == PrimitiveType.Cube;
            Remember(t, at, round ? scale * 0.5f : new Vector3(scale.x * 0.5f, scale.y, scale.z * 0.5f), t.localRotation);
            if (round) Body(t, scale);
            else if (t.GetComponent<MeshFilter>() != null) Body(t, new Vector3(scale.x, scale.y * 2f, scale.z));   // barril abaulado
            PartCount++;
            return t;
        }

        // Bola do vilão. Com vida: a miúda é leve, a grande em pé vira pera com brilho (corpo e cabeça de brinquedo).
        private static GameObject SoftBall(Transform parent, Vector3 at, Vector3 scale, Color color, bool upright)
        {
            if (!Vida.On) return Shapes.Ball(parent, at, scale, color);
            var big = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            if (big <= SmallBallM) return SoftBits.Ball(parent, at, scale, color);
            var pear = upright && big >= PearMinM && scale.y >= PearFlat * Mathf.Max(scale.x, scale.z);
            return pear ? Shapes.Egg(parent, at, scale, PearTaper, color, true) : Shapes.Ball(parent, at, scale, color, true);
        }

        // Cone de base em at, altura scale.y e diâmetro scale.x (como o Art.Cone), em ponta arredondada.
        private Transform Cone(Transform parent, Vector3 at, Vector3 scale, Color color, float rx = 0f, float rz = 0f)
        {
            var t = Shapes.Spike(parent, at, 1f, 0.5f, color).transform;
            t.localScale = scale;
            if (rx != 0f || rz != 0f) t.localRotation = Quaternion.Euler(rx, 0f, rz);
            Remember(t, at + t.localRotation * new Vector3(0f, scale.y * 0.5f, 0f), scale * 0.5f, t.localRotation);
            if (Mathf.Max(scale.x, scale.z) <= WobbleMaxM) Wobbler(t);
            PartCount++;
            return t;
        }

        // Pivô com nome para o tipo animar à mão. Nunca é junta do Rig (o Rig sobrescreveria o que o tipo faz).
        private Transform Pivot(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            _named[name] = t;
            return t;
        }

        // Junta de perna j no quadril, na altura hip. As peças da perna vão nela em (posição antiga + at).
        // inside: a junta fica dentro de p (um pivô na origem que o tipo liga e desliga, como o "Walk" do tatu).
        // Se a junta já existe ou p não é o tronco (gêmeos, duplas), devolve p e at zero: a peça fica onde estava.
        private Transform Leg(RigJoint j, Transform p, Vector3 hip, out Vector3 at, bool inside = false)
        {
            if ((p != _torso && !inside) || _rig.Joint(j) != null) { at = Vector3.zero; return p; }
            at = -hip;
            _leg = Mathf.Max(_leg, hip.y);
            return _rig.AddJoint(j, inside ? p : _hips, hip);
        }

        // Olho amarelo com pupila que segue a criança, e sobrancelhas: brava (o normal) e assustada (na bolha).
        private void Eye(Transform parent, Vector3 at, float size, Color brow, float side)
        {
            Transform eye, pupil;
            if (Vida.On)
            {
                // Olho maior e leve, com um brilho branco na pupila (lê de longe e custa um terço).
                size *= EyeGrow;
                eye = SoftBits.Ball(parent, at, Vector3.one * size, EyeGlow).transform;
                pupil = SoftBits.Ball(eye, new Vector3(-side * 0.1f, -0.05f, 0.38f), Vector3.one * PupilSize, Pupil).transform;
                SoftBits.Ball(pupil, new Vector3(0.2f, 0.26f, 0.36f), Vector3.one * ShineSize, Color.white, SoftBits.TinySides).name = "Shine";
                PartCount++;
            }
            else
            {
                eye = Shapes.Ball(parent, at, Vector3.one * size, EyeGlow, true).transform;
                pupil = Shapes.Ball(eye, new Vector3(-side * 0.1f, -0.05f, 0.4f), Vector3.one * 0.45f, Pupil, true).transform;
            }
            _rig.AddEye(eye, pupil);
            if (!_caras.TryGetValue(parent, out var cara)) cara = (Vector3.zero, 0, 0f, at.x, at.x);
            _caras[parent] = (cara.soma + at, cara.n + 1, Mathf.Max(cara.tamanho, size), Mathf.Min(cara.min, at.x), Mathf.Max(cara.max, at.x));
            Remember(eye, at, Vector3.one * (size * 0.5f), Quaternion.identity, true);
            var browAt = at + new Vector3(0f, size * 0.62f, 0.02f);
            var browSize = new Vector3(size * 1.25f, size * 0.28f, size * 0.3f);
            var angry = P(PrimitiveType.Cube, parent, browAt, browSize, brow, rz: side * 25f);
            _rig.AddFace(RigFace.Angry, angry.gameObject);
            var scared = P(PrimitiveType.Cube, parent, browAt + new Vector3(0f, size * 0.12f, 0f), browSize, brow, rz: -side * 20f);
            _rig.AddFace(RigFace.Scared, scared.gameObject);
            PartCount += 2;
        }

        // Bochechas rosadas (só com vida): duas bolinhas leves que andam com a cara.
        private void Cheeks(Transform parent, float y, float z, float apart, float size)
        {
            if (!Vida.On) return;
            foreach (var s in new[] { -1f, 1f })
                P(PrimitiveType.Sphere, parent, new Vector3(s * apart, y, z), new Vector3(size, size * 0.6f, size * 0.5f), Blush);
        }

        // Uma boca por cara (cada pivô com olhos), logo abaixo dos olhos.
        private void Bocas(Color cor)
        {
            foreach (var cara in _caras)
            {
                var c = cara.Value;
                var meio = c.soma / c.n;
                var largura = Mathf.Max(c.tamanho * 1.3f, c.max - c.min);
                Boca.Criar(cara.Key, new Vector3(meio.x, meio.y - c.tamanho * 1.15f, meio.z + c.tamanho * 0.25f), largura, cor);
            }
            _caras.Clear();
        }

        private void Eyes(Transform parent, float y, float z, float apart, float size, Color brow)
        {
            Eye(parent, new Vector3(-apart, y, z), size, brow, -1f);
            Eye(parent, new Vector3(apart, y, z), size, brow, 1f);
        }

        private static Color Dark(Color c, float k = 0.55f) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        private static Color Light(Color c, float k = 0.45f) => Color.Lerp(c, Color.white, k);

        // ---------- Tipos ----------

        // Gigante de pedra com musgo: bloco largo, braços compridos, pés enormes (pivôs FootL/FootR) e uma flor na cabeça.
        private void Giant(Transform p, Color c)
        {
            var moss = new Color(0.35f, 0.7f, 0.3f);
            var dark = Dark(c, 0.6f);
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 0.9f, 0.8f), c);
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.42f, 0f), new Vector3(1.25f, 0.12f, 0.85f), moss);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.8f, 0.36f), new Vector3(0.6f, 0.45f, 0.2f), Light(c, 0.35f));
            Eyes(p, 1.15f, 0.41f, 0.26f, 0.22f, dark);
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.92f, 0.42f), new Vector3(0.4f, 0.07f, 0.04f), Dark(c, 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.78f, 0.75f, 0.05f), new Vector3(0.32f, 0.5f, 0.32f), c, rz: s * 10f);
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.85f, 0.25f, 0.1f), Vector3.one * 0.38f, dark);
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.32f, 0.45f, 0f), out var o);
                var foot = Pivot(s < 0 ? "FootL" : "FootR", leg, new Vector3(s * 0.32f, 0f, 0f) + o);
                P(PrimitiveType.Cube, foot, new Vector3(0f, 0.2f, 0.08f), new Vector3(0.45f, 0.4f, 0.65f), dark);
            }
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.55f, 0f), new Vector3(0.04f, 0.1f, 0.04f), moss);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.68f, 0f), Vector3.one * 0.16f, new Color(1f, 0.85f, 0.2f));
            if (Vida.On)
            {
                // Tufos de musgo fofos em cima da laje (antes era só a tábua verde).
                foreach (var (x, z, d) in new[] { (-0.38f, 0.1f, 0.5f), (0.36f, -0.12f, 0.56f), (0.05f, 0.22f, 0.4f) })
                    P(PrimitiveType.Sphere, p, new Vector3(x, 1.47f, z), new Vector3(d, 0.22f, d * 0.85f), Light(moss, 0.12f));
            }
            HeightM = 1.5f;
        }

        // Pernas-de-pau: corpinho redondo com chapéu listrado lá no alto, em duas pernas finas e compridas (LegL/LegR).
        private void Tower(Transform p, Color c)
        {
            var wood = new Color(0.6f, 0.42f, 0.22f);
            var hat = new Color(1f, 0.85f, 0.2f);
            foreach (var s in new[] { -1f, 1f })
            {
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.2f, 1.3f, 0f), out _);
                _named[s < 0 ? "LegL" : "LegR"] = leg;
                // Perna de pau em duas partes com joelho no meio: dobra para trás e o pé de apoio planta no chão.
                P(PrimitiveType.Cylinder, leg, new Vector3(0f, -0.33f, 0f), new Vector3(0.1f, 0.33f, 0.1f), wood);
                var knee = _rig.Joint(s < 0 ? RigJoint.KneeL : RigJoint.KneeR) == null && leg != p
                    ? _rig.AddJoint(s < 0 ? RigJoint.KneeL : RigJoint.KneeR, leg, new Vector3(0f, -0.65f, 0f)) : leg;
                var shin = knee == leg ? new Vector3(0f, -0.65f, 0f) : Vector3.zero;
                P(PrimitiveType.Sphere, knee, shin, Vector3.one * 0.13f, Dark(wood));
                P(PrimitiveType.Cylinder, knee, shin + new Vector3(0f, -0.32f, 0f), new Vector3(0.09f, 0.32f, 0.09f), wood);
                P(PrimitiveType.Sphere, knee, shin + new Vector3(0f, -0.63f, 0.05f), new Vector3(0.22f, 0.1f, 0.3f), Dark(wood));
            }
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.6f, 0f), new Vector3(0.75f, 0.7f, 0.65f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.5f, 0.2f), new Vector3(0.45f, 0.35f, 0.35f), Light(c));
            Eyes(p, 1.75f, 0.27f, 0.14f, 0.16f, Dark(c, 0.3f));
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 2.0f, 0f), new Vector3(0.5f, 0.04f, 0.5f), hat);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 2.15f, 0f), new Vector3(0.32f, 0.15f, 0.32f), new Color(0.9f, 0.25f, 0.3f));
            var arm = Pivot("Arm", p, new Vector3(0.38f, 1.65f, 0f));
            P(PrimitiveType.Capsule, arm, new Vector3(0f, 0.25f, 0f), new Vector3(0.12f, 0.28f, 0.12f), c);
            var held = Pivot("Held", arm, new Vector3(0f, 0.55f, 0f));
            P(PrimitiveType.Sphere, held, Vector3.zero, Vector3.one * 0.3f, new Color(0.55f, 0.35f, 0.18f));
            HeightM = 2.3f;
        }

        /// <summary>Coroa dourada de chefão, no alto da cabeça (altura y, sem escala).</summary>
        public static Transform BuildCrown(Transform parent, float y, float width)
        {
            var gold = new Color(1f, 0.82f, 0.15f);
            var crown = new GameObject("Crown").transform;
            crown.SetParent(parent, false);
            crown.localPosition = new Vector3(0f, y, 0f);
            if (Vida.On) { SoftCrown(crown, width, gold); return crown; }
            Art.Part(PrimitiveType.Cylinder, crown, Vector3.zero, new Vector3(width, 0.08f, width), gold);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f;
                Art.Cone(crown, new Vector3(Mathf.Sin(a) * width * 0.4f, 0.15f, Mathf.Cos(a) * width * 0.4f), new Vector3(0.12f, 0.22f, 0.12f), gold);
            }
            Art.Part(PrimitiveType.Sphere, crown, new Vector3(0f, 0.05f, width * 0.5f), Vector3.one * 0.12f, new Color(0.9f, 0.15f, 0.3f));
            return crown;
        }

        // Coroa torneada: aro que abre em cima, cinco pontas com bolinha e a pedra vermelha na frente.
        private static void SoftCrown(Transform crown, float width, Color gold)
        {
            var r = width * 0.5f;
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, -0.08f), new Vector2(r * 0.9f, -0.08f), new Vector2(r, -0.05f), new Vector2(r * 0.93f, 0.02f),
                new Vector2(r * 1.06f, 0.08f), new Vector2(r * 0.98f, 0.1f), new Vector2(0f, 0.08f),
            }, CrownSides), crown, Vector3.zero, gold);
            var point = RoundMesh.Lathe(new[]
            {
                new Vector2(0.06f, 0f), new Vector2(0.045f, 0.1f), new Vector2(0.022f, 0.18f), new Vector2(0.04f, 0.215f),
                new Vector2(0.04f, 0.245f), new Vector2(0f, 0.27f),
            }, SoftBits.TinySides);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f;
                var spike = Art.Soft(point, crown, new Vector3(Mathf.Sin(a) * width * 0.4f, 0.04f, Mathf.Cos(a) * width * 0.4f), gold);
                // Pontas abrem um pouco para fora, como coroa de desenho.
                spike.transform.localRotation = Quaternion.Euler(Mathf.Cos(a) * 14f, 0f, -Mathf.Sin(a) * 14f);
            }
            SoftBits.Ball(crown, new Vector3(0f, 0.02f, r * 0.98f), new Vector3(0.14f, 0.16f, 0.1f), new Color(0.9f, 0.15f, 0.3f));
            SoftBits.Ball(crown, new Vector3(-0.02f, 0.05f, r * 0.98f + 0.04f), Vector3.one * 0.04f, Color.white, SoftBits.TinySides);
            // Uma malha por cor (ouro, pedra, brilho): a coroa é uma peça só, que anda com a cabeça.
            Art.Merge(crown, "crown-" + Mathf.RoundToInt(width * 100f));
        }

        // Sapo-robô: corpo largo e baixo, olhos saltados no alto, pernas de trás grandes, mola na barriga.
        private void Hopper(Transform p, Color c)
        {
            var steel = new Color(0.6f, 0.62f, 0.68f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 0.65f, 1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.42f, 0.25f), new Vector3(0.75f, 0.45f, 0.6f), Light(c, 0.55f));
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.55f, 0.5f), new Vector3(0.6f, 0.06f, 0.05f), Dark(c, 0.35f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.3f, 0.88f, 0.18f), Vector3.one * 0.38f, c);
                Eye(p, new Vector3(s * 0.3f, 0.92f, 0.33f), 0.24f, Dark(c, 0.3f), s);
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.55f, 0.35f, -0.3f), new Vector3(0.28f, 0.4f, 0.5f), Dark(c, 0.8f), rx: 60f);
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.62f, 0.12f, 0.05f), new Vector3(0.18f, 0.22f, 0.45f), Dark(c, 0.8f), rx: 90f);
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.35f, 0.15f, 0.45f), new Vector3(0.12f, 0.18f, 0.12f), c);
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.56f, 0.55f, 0.05f), Vector3.one * 0.1f, steel);
                // Pé de pato chato na frente (só com vida): o sapo deixa de acabar em palito.
                if (Vida.On) P(PrimitiveType.Sphere, p, new Vector3(s * 0.36f, 0.05f, 0.55f), new Vector3(0.3f, 0.1f, 0.36f), Dark(c, 0.8f));
            }
            Cheeks(p, 0.56f, 0.5f, 0.36f, 0.16f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.1f, -0.1f), new Vector3(0.04f, 0.12f, 0.04f), steel);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.26f, -0.1f), Vector3.one * 0.12f, new Color(1f, 0.3f, 0.2f));
            HeightM = 1.3f;
        }

        // Javali de lata: barril de metal com focinho, presas brancas e crista vermelha nas costas.
        private void Charger(Transform p, Color c)
        {
            var dark = Dark(c, 0.45f);
            var red = new Color(0.95f, 0.2f, 0.15f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.75f, 0f), new Vector3(0.9f, 0.6f, 0.9f), c, rx: 90f);
            foreach (var z in new[] { -0.35f, 0f, 0.35f })
                P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.75f, z), new Vector3(0.95f, 0.03f, 0.95f), dark, rx: 90f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.85f, 0.65f), new Vector3(0.7f, 0.65f, 0.55f), c);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.72f, 0.95f), new Vector3(0.34f, 0.08f, 0.28f), new Color(0.95f, 0.6f, 0.65f), rx: 90f);
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.07f, 0.72f, 1.03f), Vector3.one * 0.07f, dark);
                Cone(p, new Vector3(s * 0.2f, 0.62f, 0.9f), new Vector3(0.09f, 0.32f, 0.09f), Color.white, rx: -20f, rz: -s * 25f);
                Eye(p, new Vector3(s * 0.17f, 1.02f, 0.88f), 0.15f, dark, s);
                Cone(p, new Vector3(s * 0.25f, 1.12f, 0.6f), new Vector3(0.16f, 0.25f, 0.1f), c, rz: -s * 25f);
                foreach (var z in new[] { -0.35f, 0.35f })
                {
                    var j = z < 0f ? (s < 0 ? RigJoint.LegL : RigJoint.LegR) : (s < 0 ? RigJoint.FrontL : RigJoint.FrontR);
                    var leg = Leg(j, p, new Vector3(s * 0.28f, 0.44f, z), out var o);
                    P(PrimitiveType.Cylinder, leg, new Vector3(s * 0.28f, 0.22f, z) + o, new Vector3(0.16f, 0.22f, 0.16f), dark);
                    // Casco redondo (só com vida).
                    if (Vida.On) P(PrimitiveType.Sphere, leg, new Vector3(s * 0.28f, 0.07f, z + 0.03f) + o, new Vector3(0.25f, 0.14f, 0.3f), Dark(c, 0.3f));
                }
            }
            // Rabinho enrolado (só com vida).
            if (Vida.On)
            {
                P(PrimitiveType.Sphere, p, new Vector3(0f, 0.95f, -0.72f), Vector3.one * 0.16f, new Color(0.95f, 0.6f, 0.65f));
                P(PrimitiveType.Sphere, p, new Vector3(0.07f, 1.05f, -0.8f), Vector3.one * 0.11f, new Color(0.95f, 0.6f, 0.65f));
            }
            for (var i = 0; i < 4; i++)
                Cone(p, new Vector3(0f, 1.15f, 0.35f - i * 0.25f), new Vector3(0.12f, 0.35f - i * 0.04f, 0.2f), red, rx: -25f);
            HeightM = 1.5f;
        }

        // Planta-canhão: caule grosso, folhas no pé, flor grande com boca de canhão virada para a frente.
        private void Cannon(Transform p, Color c)
        {
            var green = new Color(0.25f, 0.7f, 0.25f);
            var petal = new Color(1f, 0.6f, 0.1f);
            // Com vida o pé é um montinho de terra abaulado no lugar do disco.
            if (Vida.On) P(PrimitiveType.Sphere, p, new Vector3(0f, 0.12f, 0f), new Vector3(1f, 0.42f, 1f), new Color(0.55f, 0.35f, 0.2f));
            else P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.15f, 0.9f), new Color(0.55f, 0.35f, 0.2f));
            P(PrimitiveType.Capsule, p, new Vector3(0f, 0.7f, 0f), new Vector3(0.28f, 0.6f, 0.28f), green);
            foreach (var a in new[] { 0f, 120f, 240f })
            {
                var leaf = Pivot("Leaf" + a, p, new Vector3(0f, 0.3f, 0f));
                leaf.localRotation = Quaternion.Euler(0f, a, 0f);
                P(PrimitiveType.Sphere, leaf, new Vector3(0f, 0f, 0.45f), new Vector3(0.35f, 0.08f, 0.7f), green, rx: -15f);
            }
            var head = Pivot("Head", p, new Vector3(0f, 1.35f, 0f));
            P(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.75f, 0.7f, 0.7f), c);
            var petals = Pivot("Petals", head, Vector3.zero);
            for (var i = 0; i < 6; i++)
            {
                var a = i * 60f;
                var holder = new GameObject("Petal").transform;
                holder.SetParent(petals, false);
                holder.localRotation = Quaternion.Euler(0f, 0f, a);
                P(PrimitiveType.Sphere, holder, new Vector3(0f, 0.42f, 0.12f), new Vector3(0.28f, 0.38f, 0.1f), petal);
            }
            P(PrimitiveType.Cylinder, head, new Vector3(0f, 0f, 0.38f), new Vector3(0.34f, 0.12f, 0.34f), Dark(c, 0.5f), rx: 90f);
            P(PrimitiveType.Cylinder, head, new Vector3(0f, 0f, 0.47f), new Vector3(0.22f, 0.03f, 0.22f), Pupil, rx: 90f);
            Eye(head, new Vector3(-0.17f, 0.2f, 0.28f), 0.15f, Dark(c, 0.4f), -1f);
            Eye(head, new Vector3(0.17f, 0.2f, 0.28f), 0.15f, Dark(c, 0.4f), 1f);
            HeightM = 1.8f;
        }

        // Macaco: corpo marrom, cara clara, orelhas redondas, rabo enrolado e um braço erguido com o coco.
        private void Monkey(Transform p, Color c)
        {
            var face = new Color(0.98f, 0.82f, 0.62f);
            var dark = Dark(c, 0.6f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.65f, 0.75f, 0.55f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0.18f), new Vector3(0.42f, 0.5f, 0.3f), face);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.15f, 0f), Vector3.one * 0.6f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.1f, 0.2f), new Vector3(0.45f, 0.38f, 0.3f), face);
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.98f, 0.36f), new Vector3(0.18f, 0.03f, 0.03f), dark);
            Eyes(p, 1.2f, 0.33f, 0.1f, 0.12f, dark);
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.34f, 1.22f, 0f), new Vector3(0.22f, 0.22f, 0.08f), face);
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.18f, 0.3f, 0.05f), out var o);
                P(PrimitiveType.Capsule, leg, new Vector3(s * 0.18f, 0.15f, 0.05f) + o, new Vector3(0.15f, 0.2f, 0.15f), c);
            }
            P(PrimitiveType.Capsule, p, new Vector3(-0.4f, 0.55f, 0.05f), new Vector3(0.12f, 0.32f, 0.12f), c, rz: -20f);
            var arm = Pivot("Arm", p, new Vector3(0.35f, 0.8f, 0f));
            P(PrimitiveType.Capsule, arm, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.32f, 0.12f), c);
            var coco = Pivot("Held", arm, new Vector3(0f, 0.7f, 0f));
            BuildShot(coco, "coconut");
            for (var i = 0; i < 5; i++)
            {
                var a = i * 0.7f;
                P(PrimitiveType.Sphere, p, new Vector3(Mathf.Sin(a) * 0.2f, 0.3f + i * 0.14f, -0.35f - Mathf.Cos(a) * 0.15f), Vector3.one * 0.13f, c);
            }
            HeightM = 1.5f;
        }

        // Pássaro-drone: bola amarela com bico, asas que batem e hélice vermelha em cima. Escotilha escura embaixo.
        private void Bomber(Transform p, Color c)
        {
            var orange = new Color(1f, 0.45f, 0.1f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.75f, 0.9f), c);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.14f, 0f), new Vector3(0.35f, 0.04f, 0.35f), Pupil);
            Cone(p, new Vector3(0f, 0.48f, 0.42f), new Vector3(0.22f, 0.32f, 0.16f), orange, rx: 90f);
            Eyes(p, 0.65f, 0.36f, 0.16f, 0.17f, Dark(c, 0.35f));
            if (Vida.On) P(PrimitiveType.Sphere, p, new Vector3(0f, 0.36f, 0.16f), new Vector3(0.62f, 0.42f, 0.56f), Light(c, 0.6f));
            Cheeks(p, 0.5f, 0.4f, 0.27f, 0.14f);
            foreach (var s in new[] { -1f, 1f })
            {
                var wing = Pivot(s < 0 ? "WingL" : "WingR", p, new Vector3(s * 0.4f, 0.55f, 0f));
                P(PrimitiveType.Sphere, wing, new Vector3(s * 0.35f, 0f, 0f), new Vector3(0.7f, 0.08f, 0.4f), Dark(c, 0.85f));
            }
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 0.95f, 0f), new Vector3(0.05f, 0.08f, 0.05f), new Color(0.4f, 0.4f, 0.45f));
            var prop = Pivot("Prop", p, new Vector3(0f, 1.05f, 0f));
            P(PrimitiveType.Cube, prop, Vector3.zero, new Vector3(0.9f, 0.03f, 0.12f), new Color(0.95f, 0.2f, 0.2f));
            P(PrimitiveType.Cube, prop, Vector3.zero, new Vector3(0.12f, 0.03f, 0.9f), new Color(0.95f, 0.2f, 0.2f));
            foreach (var s in new[] { -1f, 1f })
                Cone(p, new Vector3(s * 0.08f, 0.35f, -0.4f), new Vector3(0.12f, 0.3f, 0.08f), orange, rx: -110f);
            HeightM = 1.1f;
        }

        // Caranguejo: corpo vermelho com um casco listrado grosso NA FRENTE (escudo) e costas claras e macias.
        private void Crab(Transform p, Color c)
        {
            var shell = new Color(0.55f, 0.35f, 0.2f);
            var soft = new Color(1f, 0.82f, 0.78f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.6f, 0.85f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.52f, -0.3f), new Vector3(0.85f, 0.45f, 0.35f), soft);
            var front = Pivot("Shell", p, new Vector3(0f, 0.55f, 0.42f));
            P(PrimitiveType.Sphere, front, Vector3.zero, new Vector3(1.25f, 0.8f, 0.3f), shell);
            foreach (var y in new[] { -0.18f, 0.05f, 0.25f })
                P(PrimitiveType.Cube, front, new Vector3(0f, y, 0.12f), new Vector3(1.05f - Mathf.Abs(y) * 1.2f, 0.06f, 0.1f), new Color(0.95f, 0.8f, 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Capsule, p, new Vector3(s * 0.2f, 1.0f, 0.3f), new Vector3(0.06f, 0.18f, 0.06f), c);
                Eye(p, new Vector3(s * 0.2f, 1.22f, 0.32f), 0.16f, Dark(c, 0.4f), s);
                var claw = Pivot(s < 0 ? "ClawL" : "ClawR", p, new Vector3(s * 0.78f, 0.6f, 0.35f));
                P(PrimitiveType.Sphere, claw, Vector3.zero, new Vector3(0.38f, 0.32f, 0.45f), c);
                P(PrimitiveType.Sphere, claw, new Vector3(0f, 0.12f, 0.22f), new Vector3(0.18f, 0.12f, 0.3f), Dark(c, 0.8f));
                for (var i = 0; i < 3; i++)
                    P(PrimitiveType.Capsule, p, new Vector3(s * 0.6f, 0.2f, -0.25f + i * 0.2f), new Vector3(0.07f, 0.22f, 0.07f), Dark(c, 0.8f), rz: s * 50f);
            }
            HeightM = 1.4f;
        }

        // Toupeira mineira: corpo marrom, nariz rosa grande, capacete amarelo com lanterna, mãos de pá.
        private void Mole(Transform p, Color c)
        {
            var pink = new Color(1f, 0.55f, 0.65f);
            var helmet = new Color(1f, 0.82f, 0.1f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.9f, 0.7f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.5f, 0.2f), new Vector3(0.5f, 0.6f, 0.4f), Light(c, 0.35f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.85f, 0.38f), Vector3.one * 0.22f, pink);
            Eyes(p, 1.0f, 0.3f, 0.13f, 0.12f, Dark(c, 0.5f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.1f, 0f), new Vector3(0.62f, 0.32f, 0.62f), helmet);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.15f, 0.3f), new Vector3(0.16f, 0.05f, 0.16f), Color.white, rx: 90f);
            foreach (var s in new[] { -1f, 1f })
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.42f, 0.55f, 0.2f), new Vector3(0.28f, 0.1f, 0.3f), pink, rz: s * 40f);
            HeightM = 1.3f;
        }

        // Fantasma de lençol: lençol lilás-branco com barra ondulada, mãos para tapar a cara quando é olhado.
        private void Ghost(Transform p, Color c)
        {
            // Com vida o lençol é um sino macio (pera) no lugar do cone reto.
            if (Vida.On) P(PrimitiveType.Sphere, p, new Vector3(0f, 0.64f, 0f), new Vector3(0.98f, 1.12f, 0.92f), c);
            else Cone(p, new Vector3(0f, 0.15f, 0f), new Vector3(1f, 1.3f, 1f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.15f, 0f), new Vector3(0.75f, 0.7f, 0.72f), c);
            Cheeks(p, 1.08f, 0.34f, 0.22f, 0.13f);
            for (var i = 0; i < 7; i++)
            {
                var a = i * Mathf.PI * 2f / 7f;
                P(PrimitiveType.Sphere, p, new Vector3(Mathf.Sin(a) * 0.45f, 0.15f, Mathf.Cos(a) * 0.45f), Vector3.one * 0.28f, c);
            }
            Eyes(p, 1.2f, 0.3f, 0.14f, 0.16f, new Color(0.35f, 0.25f, 0.5f));
            // A boca vai um pouco à frente com vida, para não sumir dentro do sino.
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.98f, Vida.On ? 0.39f : 0.33f), new Vector3(0.18f, 0.12f, 0.08f), new Color(0.35f, 0.25f, 0.5f));
            foreach (var s in new[] { -1f, 1f })
            {
                var hand = Pivot(s < 0 ? "HandL" : "HandR", p, new Vector3(s * 0.5f, 0.75f, 0.2f));
                P(PrimitiveType.Sphere, hand, Vector3.zero, Vector3.one * 0.22f, c);
            }
            HeightM = 1.6f;
        }

        // Gêmeos: o grande tem duas caras lado a lado e uma costura no meio (vai se dividir); o pequeno, uma cara.
        private void Twins(Transform p, Color c, bool small)
        {
            var stripe = new Color(1f, 0.85f, 0.2f);
            if (small)
            {
                P(PrimitiveType.Sphere, p, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 0.95f, 0.75f), c);
                P(PrimitiveType.Cube, p, new Vector3(0f, 0.6f, 0f), new Vector3(0.82f, 0.08f, 0.77f), stripe);
                Eyes(p, 0.8f, 0.3f, 0.14f, 0.16f, Dark(c, 0.4f));
                P(PrimitiveType.Sphere, p, new Vector3(0f, 1.1f, 0f), Vector3.one * 0.15f, stripe);
                HeightM = 1.15f;
                return;
            }
            foreach (var s in new[] { -1f, 1f })
            {
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.38f, 0.8f, 0f), new Vector3(0.95f, 1.4f, 0.9f), c);
                P(PrimitiveType.Cube, p, new Vector3(s * 0.38f, 0.9f, 0f), new Vector3(0.95f, 0.08f, 0.92f), stripe);
                Eye(p, new Vector3(s * 0.38f - 0.13f, 1.15f, 0.4f), 0.16f, Dark(c, 0.4f), -1f);
                Eye(p, new Vector3(s * 0.38f + 0.13f, 1.15f, 0.4f), 0.16f, Dark(c, 0.4f), 1f);
                P(PrimitiveType.Sphere, p, new Vector3(s * 0.38f, 1.62f, 0f), Vector3.one * 0.18f, stripe);
            }
            P(PrimitiveType.Cube, p, new Vector3(0f, 0.8f, 0.3f), new Vector3(0.05f, 1.1f, 0.05f), Dark(c, 0.5f));
            HeightM = 1.7f;
        }

        // Tatu: casco de faixas cor de areia, focinho comprido e orelhas. "Ball" é a bola que aparece rolando.
        private void Roller(Transform p, Color c)
        {
            var band = Dark(c, 0.7f);
            var walk = Pivot("Walk", p, Vector3.zero);
            P(PrimitiveType.Sphere, walk, new Vector3(0f, 0.55f, 0f), new Vector3(0.85f, 0.75f, 1.2f), c);
            foreach (var z in new[] { -0.3f, 0f, 0.3f })
                P(PrimitiveType.Cylinder, walk, new Vector3(0f, 0.6f, z), new Vector3(0.88f, 0.04f, 0.78f), band, rx: 90f);
            P(PrimitiveType.Sphere, walk, new Vector3(0f, 0.55f, 0.65f), new Vector3(0.4f, 0.38f, 0.45f), Light(c, 0.3f));
            P(PrimitiveType.Capsule, walk, new Vector3(0f, 0.48f, 0.92f), new Vector3(0.14f, 0.18f, 0.14f), Light(c, 0.3f), rx: 90f);
            P(PrimitiveType.Sphere, walk, new Vector3(0f, 0.48f, 1.1f), Vector3.one * 0.09f, Pupil);
            Eye(walk, new Vector3(-0.12f, 0.68f, 0.8f), 0.12f, band, -1f);
            Eye(walk, new Vector3(0.12f, 0.68f, 0.8f), 0.12f, band, 1f);
            foreach (var s in new[] { -1f, 1f })
            {
                Cone(walk, new Vector3(s * 0.14f, 0.78f, 0.62f), new Vector3(0.1f, 0.22f, 0.07f), Light(c, 0.3f), rz: -s * 20f);
                foreach (var z in new[] { -0.35f, 0.35f })
                {
                    var j = z < 0f ? (s < 0 ? RigJoint.LegL : RigJoint.LegR) : (s < 0 ? RigJoint.FrontL : RigJoint.FrontR);
                    var leg = Leg(j, walk, new Vector3(s * 0.3f, 0.3f, z), out var o, true);
                    P(PrimitiveType.Capsule, leg, new Vector3(s * 0.3f, 0.15f, z) + o, new Vector3(0.13f, 0.16f, 0.13f), band);
                }
            }
            P(PrimitiveType.Capsule, walk, new Vector3(0f, 0.35f, -0.65f), new Vector3(0.1f, 0.25f, 0.1f), band, rx: 60f);
            var ball = Pivot("Ball", p, new Vector3(0f, 0.55f, 0f));
            P(PrimitiveType.Sphere, ball, Vector3.zero, Vector3.one * 1.1f, c);
            foreach (var a in new[] { 0f, 45f, 90f, 135f })
                P(PrimitiveType.Cylinder, ball, Vector3.zero, new Vector3(1.12f, 0.03f, 1.12f), band, rx: a);
            ball.gameObject.SetActive(false);
            HeightM = 1.1f;
        }

        // Boneco de neve: três bolas, chapéu preto, cachecol vermelho, nariz de cenoura e braços de galho.
        private void Snowman(Transform p, Color c)
        {
            var hat = new Color(0.1f, 0.1f, 0.14f);
            var scarf = new Color(0.9f, 0.15f, 0.2f);
            var wood = new Color(0.45f, 0.28f, 0.12f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.45f, 0f), Vector3.one * 0.9f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.1f, 0f), Vector3.one * 0.68f, c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.5f, c);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.38f, 0f), new Vector3(0.52f, 0.07f, 0.52f), scarf);
            P(PrimitiveType.Cube, p, new Vector3(0.18f, 1.2f, 0.25f), new Vector3(0.12f, 0.3f, 0.05f), scarf, rz: 10f);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 1.86f, 0f), new Vector3(0.48f, 0.03f, 0.48f), hat);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 2.02f, 0f), new Vector3(0.32f, 0.16f, 0.32f), hat);
            Cone(p, new Vector3(0f, 1.6f, 0.22f), new Vector3(0.09f, 0.3f, 0.09f), new Color(1f, 0.5f, 0.1f), rx: 90f);
            Eyes(p, 1.72f, 0.2f, 0.1f, 0.1f, hat);
            Cheeks(p, 1.6f, 0.2f, 0.15f, 0.09f);
            foreach (var y in new[] { 0.95f, 1.1f, 1.25f })
                P(PrimitiveType.Sphere, p, new Vector3(0f, y, 0.33f), Vector3.one * 0.07f, hat);
            P(PrimitiveType.Capsule, p, new Vector3(-0.5f, 1.15f, 0f), new Vector3(0.05f, 0.3f, 0.05f), wood, rz: 60f);
            var arm = Pivot("Arm", p, new Vector3(0.3f, 1.15f, 0f));
            P(PrimitiveType.Capsule, arm, new Vector3(0.2f, 0.2f, 0f), new Vector3(0.05f, 0.3f, 0.05f), wood, rz: -40f);
            var held = Pivot("Held", arm, new Vector3(0.4f, 0.48f, 0f));
            BuildShot(held, "snow");
            HeightM = 2.15f;
        }

        // Chefão: grandalhão da cor do bioma, barriga clara, chifres, coroa dourada e punhos grandes.
        private void Boss(Transform p, Color c)
        {
            var gold = new Color(1f, 0.82f, 0.15f);
            var dark = Dark(c, 0.45f);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 1f, 0f), new Vector3(1.5f, 1.6f, 1.2f), c);
            P(PrimitiveType.Sphere, p, new Vector3(0f, 0.9f, 0.35f), new Vector3(1f, 1.1f, 0.6f), Light(c, 0.5f));
            P(PrimitiveType.Sphere, p, new Vector3(0f, 2f, 0.05f), new Vector3(0.95f, 0.8f, 0.85f), c);
            P(PrimitiveType.Cube, p, new Vector3(0f, 1.78f, 0.45f), new Vector3(0.45f, 0.07f, 0.05f), dark);
            Eyes(p, 2.1f, 0.38f, 0.2f, 0.2f, dark);
            P(PrimitiveType.Cylinder, p, new Vector3(0f, 2.42f, 0f), new Vector3(0.6f, 0.1f, 0.6f), gold);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f;
                Cone(p, new Vector3(Mathf.Sin(a) * 0.25f, 2.48f, Mathf.Cos(a) * 0.25f), new Vector3(0.14f, 0.28f, 0.14f), gold);
            }
            foreach (var s in new[] { -1f, 1f })
            {
                Cone(p, new Vector3(s * 0.42f, 2.2f, 0f), new Vector3(0.16f, 0.45f, 0.16f), Light(c, 0.7f), rz: -s * 35f);
                var fist = Pivot(s < 0 ? "FistL" : "FistR", p, new Vector3(s * 0.95f, 0.9f, 0.2f));
                P(PrimitiveType.Capsule, fist, new Vector3(0f, 0.25f, 0f), new Vector3(0.3f, 0.4f, 0.3f), c);
                P(PrimitiveType.Sphere, fist, new Vector3(0f, -0.15f, 0.05f), Vector3.one * 0.5f, dark);
                var leg = Leg(s < 0 ? RigJoint.LegL : RigJoint.LegR, p, new Vector3(s * 0.4f, 0.45f, 0f), out var o);
                P(PrimitiveType.Capsule, leg, new Vector3(s * 0.4f, 0.2f, 0f) + o, new Vector3(0.38f, 0.3f, 0.38f), dark);
            }
            HeightM = 2.7f;
        }

        // ---------- Projéteis e avisos ----------

        /// <summary>Visual do projétil: lama, noz, gosma, coco ou neve. Grande e de cor forte.</summary>
        public static void BuildShot(Transform parent, string kind)
        {
            switch (kind)
            {
                case "nut":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.5f, 0.6f, 0.5f), new Color(0.85f, 0.5f, 0.15f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.25f, 0.55f), new Color(0.45f, 0.25f, 0.1f));
                    break;
                case "goo":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.65f, new Color(0.55f, 1f, 0.15f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0.12f, 0.15f, 0.15f), Vector3.one * 0.2f, new Color(0.85f, 1f, 0.6f));
                    break;
                case "coconut":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.55f, new Color(0.5f, 0.3f, 0.15f));
                    foreach (var x in new[] { -0.08f, 0.08f })
                        Art.Part(PrimitiveType.Sphere, parent, new Vector3(x, 0.1f, 0.24f), Vector3.one * 0.08f, new Color(0.2f, 0.12f, 0.06f));
                    break;
                case "snow":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.55f, Color.white);
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0.1f, 0.12f, 0.12f), Vector3.one * 0.22f, new Color(0.75f, 0.9f, 1f));
                    break;
                case "rock":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.75f, 0.6f, 0.7f), new Color(0.55f, 0.52f, 0.5f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0.18f, 0.15f, 0.1f), Vector3.one * 0.3f, new Color(0.4f, 0.65f, 0.3f));
                    break;
                case "fire":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.6f, new Color(1f, 0.45f, 0.1f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0f, 0.1f, 0.1f), Vector3.one * 0.35f, new Color(1f, 0.9f, 0.3f));
                    break;
                case "egg":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.5f, 0.65f, 0.5f), new Color(0.98f, 0.95f, 0.85f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0.12f, 0.1f, 0.2f), Vector3.one * 0.12f, new Color(0.5f, 0.75f, 0.95f));
                    break;
                case "web":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.55f, new Color(0.95f, 0.95f, 1f, 1f));
                    Art.Part(PrimitiveType.Cube, parent, Vector3.zero, new Vector3(0.75f, 0.05f, 0.05f), new Color(0.8f, 0.8f, 0.9f));
                    Art.Part(PrimitiveType.Cube, parent, Vector3.zero, new Vector3(0.05f, 0.75f, 0.05f), new Color(0.8f, 0.8f, 0.9f));
                    break;
                case "spark":
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.5f, new Color(1f, 0.95f, 0.3f));
                    Art.Part(PrimitiveType.Cube, parent, Vector3.zero, new Vector3(0.12f, 0.8f, 0.12f), new Color(1f, 1f, 0.7f));
                    break;
                default:
                    Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.65f, new Color(0.62f, 0.36f, 0.12f));
                    Art.Part(PrimitiveType.Sphere, parent, new Vector3(0.15f, 0.12f, 0.1f), Vector3.one * 0.3f, new Color(0.45f, 0.25f, 0.08f));
                    break;
            }
        }

        /// <summary>Alvo no chão (onde vai cair algo): anéis laranja e creme, deitados. diameterM é o tamanho de fora.</summary>
        public static GameObject BuildTargetMark(Transform parent, Vector3 at, float diameterM)
        {
            var mark = new GameObject("TargetMark");
            if (parent != null) mark.transform.SetParent(parent, false);
            mark.transform.position = at + Vector3.up * 0.04f;
            Art.Part(PrimitiveType.Cylinder, mark.transform, Vector3.zero, new Vector3(diameterM, 0.01f, diameterM), MarkOuter);
            Art.Part(PrimitiveType.Cylinder, mark.transform, new Vector3(0f, 0.005f, 0f), new Vector3(diameterM * 0.72f, 0.01f, diameterM * 0.72f), MarkInner);
            Art.Part(PrimitiveType.Cylinder, mark.transform, new Vector3(0f, 0.01f, 0f), new Vector3(diameterM * 0.3f, 0.01f, diameterM * 0.3f), MarkOuter);
            return mark;
        }

        /// <summary>Estrelas de tonto girando sobre a cabeça.</summary>
        public static GameObject BuildStars(Transform parent, float heightM)
        {
            var stars = new GameObject("Stars");
            stars.transform.SetParent(parent, false);
            stars.transform.localPosition = new Vector3(0f, heightM, 0f);
            for (var i = 0; i < 3; i++)
            {
                var a = i * Mathf.PI * 2f / 3f;
                var at = new Vector3(Mathf.Sin(a) * 0.4f, 0f, Mathf.Cos(a) * 0.4f);
                Art.Part(PrimitiveType.Sphere, stars.transform, at, Vector3.one * 0.18f, new Color(1f, 0.95f, 0.2f));
                Art.Part(PrimitiveType.Cube, stars.transform, at, new Vector3(0.28f, 0.06f, 0.06f), new Color(1f, 0.85f, 0.1f))
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            return stars;
        }

        /// <summary>Gotas de suor azuis de quem está cansado.</summary>
        public static GameObject BuildSweat(Transform parent, float heightM)
        {
            var sweat = new GameObject("Sweat");
            sweat.transform.SetParent(parent, false);
            sweat.transform.localPosition = new Vector3(0f, heightM, 0f);
            foreach (var x in new[] { -0.35f, 0.35f })
                Art.Part(PrimitiveType.Sphere, sweat.transform, new Vector3(x, 0f, 0.1f), new Vector3(0.12f, 0.18f, 0.12f), new Color(0.4f, 0.75f, 1f));
            return sweat;
        }

        /// <summary>Disco amarelo brilhando no pé de quem vai dar o super salto.</summary>
        public static GameObject BuildGlow(Transform parent)
        {
            var glow = new GameObject("Glow");
            glow.transform.SetParent(parent, false);
            Art.Part(PrimitiveType.Cylinder, glow.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.01f, 1.4f), new Color(1f, 0.9f, 0.2f));
            return glow;
        }

        /// <summary>Faixa tracejada no chão mostrando por onde a corrida vai passar.</summary>
        public static GameObject BuildLane(Transform parent, float lengthM)
        {
            var lane = new GameObject("SprintLane");
            if (parent != null) lane.transform.SetParent(parent, false);
            var n = Mathf.Max(2, Mathf.RoundToInt(lengthM / 0.9f));
            for (var i = 0; i < n; i++)
                Art.Part(PrimitiveType.Cube, lane.transform, new Vector3(0f, 0f, 0.8f + i * 0.9f), new Vector3(0.7f, 0.02f, 0.5f), MarkOuter);
            return lane;
        }

        /// <summary>Uma nuvenzinha de poeira.</summary>
        public static GameObject BuildPuff(Transform parent)
        {
            var puff = Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.4f, new Color(0.82f, 0.78f, 0.72f));
            puff.name = "Puff";
            return puff;
        }

        /// <summary>Monte de terra que anda (a toupeira por baixo do chão).</summary>
        public static GameObject BuildMound(Transform parent)
        {
            var mound = new GameObject("Mound");
            mound.transform.SetParent(parent, false);
            var dirt = new Color(0.5f, 0.33f, 0.18f);
            Art.Part(PrimitiveType.Sphere, mound.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.4f, 1.1f), dirt);
            for (var i = 0; i < 4; i++)
            {
                var a = i * Mathf.PI * 0.5f + 0.4f;
                Art.Part(PrimitiveType.Sphere, mound.transform, new Vector3(Mathf.Sin(a) * 0.45f, 0.08f, Mathf.Cos(a) * 0.45f), Vector3.one * 0.25f,
                    new Color(0.4f, 0.26f, 0.14f));
            }
            return mound;
        }
    }
}
