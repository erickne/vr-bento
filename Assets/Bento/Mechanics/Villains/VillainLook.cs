using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Visual dos vilões do pega-pega: cervo, vulto de capuz, alienígena e robô rival, num Rig (cartão 68).
    /// Cara de malvado de desenho (sobrancelhas bravas, olhos que brilham), cores vivas para ler bem de longe, nunca terror.
    /// </summary>
    public sealed class VillainLook
    {
        private static readonly Color EyeGlow = new Color(1f, 0.95f, 0.4f);
        private static readonly Color BubbleColor = new Color(0.65f, 0.88f, 1f, 0.35f);
        private static readonly Color Ink = new Color(0.14f, 0.1f, 0.18f);
        private const float WalkSpeedMps = 1.2f;   // patrulha
        private const float RunSpeedMps = 3.6f;    // perseguição
        // Cartão 101 (só com a vida ligada)
        private const float EyeGrow = 1.18f;       // olho maior
        private const float BootGrow = 1.25f;      // pé mais largo que o alto da perna
        private const float BreatheFraction = 0.035f;
        private const float BreatheHz = 0.33f;
        private const float IdleHeadDegrees = 3f;  // cabeça pende de um lado para o outro
        private const float IdleHeadHz = 0.17f;
        private const float TailWagDegrees = 14f;
        private const float TailWagHz = 1.5f;
        private const float ArmSwayDegrees = 5f;   // braços soltos balançam
        private const float ArmSwayHz = 0.4f;

        private readonly List<Transform> _eyes = new List<Transform>();
        private Rig _rig;
        private Transform _hips;
        private Transform _head;
        private RigMode _base = RigMode.Normal;
        private bool _closed, _fleeing, _watching;
        private Transform _body;
        private Vector3 _bodyRest;

        /// <summary>Quantas peças visuais foram criadas.</summary>
        public int PartCount { get; private set; }
        /// <summary>Altura do topo da cabeça, em metros, para pôr o "!" por cima.</summary>
        public float HeightM { get; private set; }
        /// <summary>O esqueleto que anima o vilão.</summary>
        public Rig Rig => _rig;

        /// <summary>Monta o vilão de aparência look ("deer", "hooded", "alien", "rival") sob parent, virado para +Z.</summary>
        public static VillainLook Build(Transform parent, string look)
        {
            var v = new VillainLook();
            switch ((look ?? string.Empty).ToLowerInvariant())
            {
                case "hooded": v.BuildHooded(parent); break;
                case "alien": v.BuildAlien(parent); break;
                case "rival": v.BuildRival(parent); break;
                default: v.BuildDeer(parent); break;
            }
            v._rig.DefaultFace = RigFace.Angry;
            if (Vida.On) v.Enliven();
            return v;
        }

        /// <summary>Fecha ou abre os olhos: preso na bolha, o vilão fica tonto de olhos fechados.</summary>
        public void SetEyesClosed(bool closed)
        {
            _closed = closed;
            _rig.EyesClosed = closed;
            _rig.SetMode(closed ? RigMode.Dizzy : _base);
        }

        /// <summary>O aviso antes de correr atrás: recua e avança de uma vez (antecipação e sobra).</summary>
        public void Warn() => _rig.Play(RigShot.Attack);

        /// <summary>Fugindo (o ladrão): corre baixinho olhando para trás.</summary>
        public void SetFleeing(bool fleeing)
        {
            _fleeing = fleeing;
            ApplyBase();
        }

        /// <summary>Assistindo a dancinha da criança (parado): bate palminha e balança. Correndo, a fuga manda.</summary>
        public void SetDanceWatch(bool watching)
        {
            if (_watching == watching) return;
            _watching = watching;
            ApplyBase();
        }

        private void ApplyBase()
        {
            _base = _fleeing ? RigMode.Flee : _watching ? RigMode.Cheer : RigMode.Normal;
            if (!_closed) _rig.SetMode(_base);
        }

        /// <summary>Quem o vilão encara (a criança quando a vê); null = olha em volta.</summary>
        public void LookAt(Transform target) => _rig.LookTarget = target;

        /// <summary>Bolha azul clara em volta do vilão atordoado, centrada na altura centerY.</summary>
        public static GameObject BuildBubble(Transform parent, float diameterM, float centerY) =>
            Art.Part(PrimitiveType.Sphere, parent, new Vector3(0f, centerY, 0f), Vector3.one * diameterM, BubbleColor);

        // ---------- Vida parada (cartão 101) ----------

        // A primeira peça do quadril é o corpo: respira. O resto vai pela camada do Rig.
        private void Enliven()
        {
            for (var i = 0; i < _hips.childCount && _body == null; i++)
                if (_hips.GetChild(i).GetComponent<MeshFilter>() != null) _body = _hips.GetChild(i);
            if (_body != null) _bodyRest = _body.localScale;
            _rig.Layer = Life;
        }

        // Some andando e quando está tonto na bolha, para não brigar com o passo nem com a pose de preso.
        private void Life(in RigFrame f, RigPose p)
        {
            var calm = _closed ? 0f : 1f - f.Move;
            var t = f.Time + f.Seed * 5f;
            var tau = Mathf.PI * 2f;
            if (_body != null)
            {
                var b = Mathf.Sin(t * BreatheHz * tau) * BreatheFraction * calm;
                _body.localScale = new Vector3(_bodyRest.x * (1f + b), _bodyRest.y * (1f - 0.6f * b), _bodyRest.z * (1f + b));
            }
            p.Rot[(int)RigJoint.Head].z += IdleHeadDegrees * Mathf.Sin(t * IdleHeadHz * tau + 1.3f) * calm;
            p.Rot[(int)RigJoint.Tail].y += TailWagDegrees * Mathf.Sin(t * TailWagHz * tau) * calm;
            var sway = ArmSwayDegrees * Mathf.Sin(t * ArmSwayHz * tau) * calm;
            p.Rot[(int)RigJoint.ArmL].x += sway;
            p.Rot[(int)RigJoint.ArmR].x -= sway;
        }

        // ---------- Ajudantes ----------

        private void Start(Transform parent, RigGait gait, float height, float leg)
        {
            _rig = Rig.Create(parent, gait, height, leg);
            _rig.WalkSpeed = WalkSpeedMps;
            _rig.RunSpeed = RunSpeedMps;
            _hips = _rig.AddJoint(RigJoint.Hips, null, Vector3.zero);
            HeightM = height;
        }

        private Transform J(RigJoint j, Transform parent, Vector3 at, Vector3 rest = default) => _rig.AddJoint(j, parent, at, rest);

        private Transform Count(GameObject go) { PartCount++; return go.transform; }
        private Transform Ball(Transform p, Vector3 at, Vector3 size, Color c, bool gloss = false) => Count(Shapes.Ball(p, at, size, c, gloss));
        private Transform Egg(Transform p, Vector3 at, Vector3 size, float taper, Color c, bool gloss = false) => Count(Shapes.Egg(p, at, size, taper, c, gloss));
        private Transform Box(Transform p, Vector3 at, Vector3 size, float round, Color c, bool gloss = false) => Count(Shapes.Box(p, at, size, round, c, gloss));
        private Transform Limb(Transform p, Vector3 top, float length, float r0, float r1, Color c) => Count(Shapes.Limb(p, top, length, r0, r1, c));
        // Perna: com vida, mais grossa e alargando no pé (bota de brinquedo), do mesmo comprimento.
        private Transform Boot(Transform p, float length, float r0, float r1, Color c) =>
            Vida.On ? Limb(p, Vector3.zero, length, Mathf.Max(r0, r1), Mathf.Max(r0, r1) * BootGrow, c) : Limb(p, Vector3.zero, length, r0, r1, c);

        private Transform Spike(Transform p, Vector3 at, float h, float r, Color c, Vector3 euler)
        {
            var t = Count(Shapes.Spike(p, at, h, r, c));
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        /// <summary>Olho que brilha e pisca, com uma sobrancelha brava (o lado de dentro mais baixo).</summary>
        private void EyeAndBrow(float side, Vector3 at, float size, Color brow, bool withBrow = true)
        {
            if (Vida.On) size *= EyeGrow;
            var eye = Vida.On
                ? Count(SoftBits.Ball(_head, new Vector3(side * at.x, at.y, at.z), Vector3.one * size, EyeGlow))
                : Ball(_head, new Vector3(side * at.x, at.y, at.z), Vector3.one * size, EyeGlow);
            _rig.AddEye(eye);
            _eyes.Add(eye);
            if (!withBrow) return;
            var b = Box(_head, new Vector3(side * at.x, at.y + size * 0.85f, at.z + 0.01f), new Vector3(size * 1.5f, size * 0.32f, size * 0.4f), size * 0.12f, brow);
            b.localRotation = Quaternion.Euler(0f, 0f, side * 22f);
        }

        // ---------- Aparências ----------

        // Cervo: vinho e creme com chifres dourados (o antigo era quase preto e sumia no escuro).
        private void BuildDeer(Transform p)
        {
            var coat = new Color(0.66f, 0.3f, 0.36f);
            var cream = new Color(0.98f, 0.86f, 0.7f);
            var gold = new Color(1f, 0.78f, 0.3f);
            Start(p, RigGait.Quadruped, 2.1f, 0.62f);
            // Com vida o cervo é mais gordinho (corpo e cabeça maiores), do mesmo comprimento e da mesma altura.
            var plump = Vida.On ? 1.16f : 1f;
            Egg(_hips, new Vector3(0f, 0.88f, 0f), new Vector3(0.58f * plump, 0.56f * plump, 0.96f), 0.1f, coat, true);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 1.12f, 0.42f));
            Egg(_head, new Vector3(0f, 0.12f, 0.06f), new Vector3(0.24f, 0.5f, 0.26f), 0.1f, coat, true);
            Ball(_head, new Vector3(0f, 0.42f, 0.18f), new Vector3(0.4f * plump, 0.37f * plump, 0.42f), coat, true);
            Egg(_head, new Vector3(0f, 0.33f, 0.38f), new Vector3(0.22f, 0.18f, 0.26f), 0f, cream);
            Ball(_head, new Vector3(0f, 0.37f, 0.5f), new Vector3(0.09f, 0.07f, 0.07f), Ink, true);
            Boca.Criar(_head, new Vector3(0f, 0.28f, 0.5f), 0.13f, Ink);
            foreach (var side in new[] { -1f, 1f })
            {
                EyeAndBrow(side, new Vector3(0.11f, 0.48f, 0.34f), 0.1f, Ink);
                Spike(_head, new Vector3(side * 0.1f, 0.58f, 0.1f), 0.5f, 0.05f, gold, new Vector3(-10f, 0f, side * -25f));
                Spike(_head, new Vector3(side * 0.2f, 0.78f, 0.08f), 0.25f, 0.035f, gold, new Vector3(-20f, 0f, side * -65f));
            }
            Spike(J(RigJoint.Tail, _hips, new Vector3(0f, 1.05f, -0.46f)), Vector3.zero, 0.16f, 0.07f, cream, new Vector3(-60f, 0f, 0f));
            foreach (var (j, x, z) in new[] { (RigJoint.LegL, -0.18f, -0.3f), (RigJoint.LegR, 0.18f, -0.3f), (RigJoint.FrontL, -0.18f, 0.3f), (RigJoint.FrontR, 0.18f, 0.3f) })
                Boot(J(j, _hips, new Vector3(x, 0.62f, z)), 0.58f, 0.07f, 0.045f, coat * 0.8f);
        }

        // Vulto de capuz: um manto roxo vivo que flutua, mãos que espreitam e um sorriso de dentinhos.
        private void BuildHooded(Transform p)
        {
            var purple = new Color(0.52f, 0.26f, 0.78f);
            var deep = new Color(0.34f, 0.16f, 0.55f);
            var face = new Color(0.12f, 0.1f, 0.24f);
            Start(p, RigGait.Float, 2.05f, 0.3f);
            Count(Shapes.Spike(_hips, Vector3.zero, 1.5f, 0.56f, purple));
            Box(_hips, new Vector3(0f, 0.72f, -0.3f), new Vector3(0.72f, 1.1f, 0.08f), 0.04f, deep).localRotation = Quaternion.Euler(-10f, 0f, 0f);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 1.2f, 0.03f));
            Ball(_head, new Vector3(0f, 0.16f, 0.02f), Vector3.one * 0.52f, purple, true);
            Spike(_head, new Vector3(0f, 0.34f, -0.08f), 0.5f, 0.17f, purple, new Vector3(-35f, 0f, 0f));
            Egg(_head, new Vector3(0f, 0.13f, 0.15f), new Vector3(0.34f, 0.3f, 0.22f), 0f, face);
            foreach (var side in new[] { -1f, 1f })
            {
                EyeAndBrow(side, new Vector3(0.08f, 0.17f, 0.26f), 0.09f, purple * 0.6f);
                var arm = J(side < 0 ? RigJoint.ArmL : RigJoint.ArmR, _hips, new Vector3(side * 0.3f, 1.05f, 0.1f), new Vector3(-20f, 0f, side * 15f));
                Limb(arm, Vector3.zero, 0.28f, 0.09f, 0.11f, purple);
                Ball(arm, new Vector3(0f, -0.4f, 0.02f), Vector3.one * 0.15f, face, true);
            }
            var sorriso = Box(_head, new Vector3(0f, 0.06f, 0.255f), new Vector3(0.14f, 0.04f, 0.02f), 0.01f, Color.white);
            Boca.Criar(_head, new Vector3(0f, 0.055f, 0.268f), 0.14f, Ink, sorriso.gameObject);
        }

        // Alienígena: verde-limão de três olhos, cabeçona, antenas com bolinhas que balançam.
        private void BuildAlien(Transform p)
        {
            var green = new Color(0.45f, 0.85f, 0.35f);
            var dark = new Color(0.12f, 0.35f, 0.14f);
            var glow = new Color(1f, 0.55f, 0.9f);
            Start(p, RigGait.Biped, 2.2f, 0.42f);
            Egg(_hips, new Vector3(0f, 0.76f, 0f), new Vector3(0.55f, 0.7f, 0.45f), 0.25f, green, true);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 1.08f, 0f));
            Egg(_head, new Vector3(0f, 0.34f, 0f), new Vector3(0.82f, 0.66f, 0.66f), -0.15f, green, true);
            EyeAndBrow(-1f, new Vector3(0.22f, 0.36f, 0.27f), 0.15f, dark);
            EyeAndBrow(1f, new Vector3(0.22f, 0.36f, 0.27f), 0.15f, dark);
            EyeAndBrow(1f, new Vector3(0f, 0.46f, 0.31f), 0.15f, dark, false);
            var risco = Box(_head, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.28f, 0.04f, 0.04f), 0.015f, dark);
            Boca.Criar(_head, new Vector3(0f, 0.14f, 0.335f), 0.24f, Ink, risco.gameObject);
            var antenna = J(RigJoint.Antenna, _head, new Vector3(0f, 0.62f, 0f));
            foreach (var side in new[] { -1f, 1f })
            {
                Limb(antenna, Vector3.zero, 0.22f, 0.025f, 0.025f, green).localRotation = Quaternion.Euler(0f, 0f, 180f + side * 28f);
                Ball(antenna, new Vector3(side * 0.12f, 0.24f, 0f), Vector3.one * 0.11f, glow, true);
                var arm = J(side < 0 ? RigJoint.ArmL : RigJoint.ArmR, _hips, new Vector3(side * 0.3f, 0.98f, 0.04f), new Vector3(0f, 0f, side * 18f));
                Limb(arm, Vector3.zero, 0.45f, 0.06f, 0.08f, green);
                Boot(J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.15f, 0.42f, 0f)), 0.34f, 0.075f, 0.08f, green * 0.85f);
            }
            _rig.AddSoft(antenna, 1.5f);
        }

        // Robô rival: vermelho brilhante de cantos redondos, viseira escura e punhos grandes.
        private void BuildRival(Transform p)
        {
            var red = new Color(0.92f, 0.2f, 0.18f);
            var steel = new Color(0.55f, 0.57f, 0.64f);
            Start(p, RigGait.Biped, 2.25f, 0.5f);
            Box(_hips, new Vector3(0f, 0.92f, 0f), new Vector3(0.72f, 0.8f, 0.48f), Vida.On ? 0.23f : 0.16f, red, true);
            _head = J(RigJoint.Head, _hips, new Vector3(0f, 1.32f, 0f));
            Box(_head, new Vector3(0f, 0.24f, 0f), new Vector3(0.52f, 0.42f, 0.42f), Vida.On ? 0.2f : 0.14f, red, true);
            Box(_head, new Vector3(0f, 0.25f, 0.19f), new Vector3(0.42f, 0.24f, 0.08f), 0.06f, Ink);
            EyeAndBrow(-1f, new Vector3(0.1f, 0.25f, 0.235f), 0.09f, red * 0.6f);
            EyeAndBrow(1f, new Vector3(0.1f, 0.25f, 0.235f), 0.09f, red * 0.6f);
            Boca.Criar(_head, new Vector3(0f, 0.11f, 0.222f), 0.2f, Ink);
            var antenna = J(RigJoint.Antenna, _head, new Vector3(0f, 0.45f, 0f));
            Limb(antenna, new Vector3(0f, 0.3f, 0f), 0.28f, 0.03f, 0.03f, steel);
            Ball(antenna, new Vector3(0f, 0.36f, 0f), Vector3.one * 0.12f, EyeGlow, true);
            _rig.AddSoft(antenna, 1.2f);
            foreach (var side in new[] { -1f, 1f })
            {
                var arm = J(side < 0 ? RigJoint.ArmL : RigJoint.ArmR, _hips, new Vector3(side * 0.45f, 1.18f, 0f), new Vector3(0f, 0f, side * 8f));
                Limb(arm, Vector3.zero, 0.42f, 0.08f, 0.07f, steel);
                Ball(arm, new Vector3(0f, -0.56f, 0.02f), Vector3.one * 0.2f, red, true);
                var leg = J(side < 0 ? RigJoint.LegL : RigJoint.LegR, _hips, new Vector3(side * 0.18f, 0.5f, 0f));
                Limb(leg, Vector3.zero, 0.36f, 0.1f, 0.09f, steel);
                Box(leg, new Vector3(0f, -0.44f, 0.06f), new Vector3(0.22f, 0.12f, 0.32f), 0.05f, red * 0.8f);
            }
        }
    }
}
