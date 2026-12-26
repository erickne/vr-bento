using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Visual do Zuca, o guaxinim rival: de pé, cinza, com máscara preta nos olhos, rabo de quatro anéis
    /// e lenço vermelho. Tem cara de brincalhão, nunca de bravo. Sem colisores; vira para +Z.
    /// </summary>
    public sealed class ZucaLook
    {
        private static readonly Color Fur = new Color(0.58f, 0.6f, 0.65f);
        private static readonly Color FurLight = new Color(0.82f, 0.84f, 0.88f);
        private static readonly Color Dark = new Color(0.1f, 0.1f, 0.13f);
        private static readonly Color Scarf = new Color(0.9f, 0.15f, 0.15f);
        private static readonly Color EyeWhite = new Color(0.98f, 0.98f, 0.95f);
        private static readonly Color Pink = new Color(0.95f, 0.6f, 0.65f);

        private const float ShoulderXM = 0.3f;
        private const float ShoulderYM = 0.85f;
        private const float WaveRaiseDeg = 150f;         // braço para cima
        private const float WaveSwingDeg = 28f;
        private const float WaveHz = 2.2f;
        private const float RunSwingDeg = 40f;
        private const float RunHz = 4.5f;
        private const float TailSwayDeg = 6f;
        private const int TailRings = 4;
        // Vida (cartão 101): respira, mexe a cabeça, as orelhas e a ponta do lenço.
        private const float BigPartM = 0.3f;             // bola a partir deste tamanho leva brilho; menor é bola leve
        private const float BreatheFraction = 0.035f;    // quanto o peito enche (fração do tamanho)
        private const float BreatheHz = 0.4f;
        private const float HeadTiltDeg = 4f;
        private const float HeadTiltHz = 0.23f;
        private const float EarFlickDeg = 14f;
        private const float EarFlickEveryS = 2.6f;       // uma orelhada a cada tanto
        private const float EarFlickS = 0.3f;
        private const float ScarfSwingDeg = 12f;
        private const float ScarfHz = 0.9f;
        private const float PearTaper = 0.22f;           // barriga mais larga embaixo

        private Transform _armLeft;
        private Transform _armRight;
        private Transform _tail;
        private bool _alive;
        private Transform _body, _belly, _head, _scarfTip;
        private Vector3 _bodyRest, _bellyRest;
        private Quaternion _scarfRest;
        private readonly Transform[] _ears = new Transform[2];
        private readonly Quaternion[] _earRest = new Quaternion[2];

        /// <summary>Quantas peças visuais foram criadas.</summary>
        public int PartCount { get; private set; }
        /// <summary>Altura do topo das orelhas, em metros.</summary>
        public float HeightM { get; private set; }

        /// <summary>Monta o Zuca sob parent, com os pés na origem.</summary>
        public static ZucaLook Build(Transform parent)
        {
            var look = new ZucaLook();
            look.BuildAll(parent);
            return look;
        }

        /// <summary>Braços para baixo, parados.</summary>
        public void Rest()
        {
            _armLeft.localRotation = Quaternion.identity;
            _armRight.localRotation = Quaternion.identity;
        }

        /// <summary>Parado mas vivo: braços para baixo, respira e mexe o rabo. time em segundos.</summary>
        public void Idle(float time)
        {
            Rest();
            SwayTail(time);
        }

        /// <summary>Um braço sobe e desce acenando; o outro fica quieto. time em segundos.</summary>
        public void Wave(float time)
        {
            _armLeft.localRotation = Quaternion.identity;
            var angle = WaveRaiseDeg + Mathf.Sin(time * WaveHz * Mathf.PI * 2f) * WaveSwingDeg;
            _armRight.localRotation = Quaternion.Euler(0f, 0f, angle);
            SwayTail(time);
        }

        /// <summary>Os dois braços para cima, batendo palmas ou comemorando.</summary>
        public void Cheer(float time)
        {
            var angle = WaveRaiseDeg + Mathf.Sin(time * WaveHz * 2f * Mathf.PI * 2f) * WaveSwingDeg * 0.5f;
            _armLeft.localRotation = Quaternion.Euler(0f, 0f, -angle);
            _armRight.localRotation = Quaternion.Euler(0f, 0f, angle);
            SwayTail(time);
        }

        /// <summary>Braços balançando de corrida.</summary>
        public void Run(float time)
        {
            var swing = Mathf.Sin(time * RunHz * Mathf.PI * 2f) * RunSwingDeg;
            _armLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _armRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            SwayTail(time);
        }

        private void SwayTail(float time)
        {
            _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 3f) * TailSwayDeg, 0f);
            if (_alive) Life(time);
        }

        // Só contas e transforms guardados: nada é criado por quadro.
        private void Life(float time)
        {
            var b = Mathf.Sin(time * BreatheHz * Mathf.PI * 2f) * BreatheFraction;
            _body.localScale = new Vector3(_bodyRest.x * (1f + b), _bodyRest.y * (1f - b * 0.5f), _bodyRest.z * (1f + b));
            _belly.localScale = new Vector3(_bellyRest.x * (1f + b), _bellyRest.y * (1f - b * 0.5f), _bellyRest.z * (1f + b * 1.5f));
            var tilt = Mathf.Sin(time * HeadTiltHz * Mathf.PI * 2f);
            _head.localRotation = Quaternion.Euler(tilt * HeadTiltDeg * 0.5f, 0f, tilt * HeadTiltDeg);
            // Orelhada curta, uma orelha de cada vez.
            var beat = time / EarFlickEveryS;
            var which = Mathf.FloorToInt(beat) & 1;
            var into = (beat - Mathf.Floor(beat)) * EarFlickEveryS;
            var flick = into < EarFlickS ? Mathf.Sin(into / EarFlickS * Mathf.PI) * EarFlickDeg : 0f;
            for (var i = 0; i < 2; i++)
                _ears[i].localRotation = _earRest[i] * Quaternion.Euler(i == which ? flick : 0f, 0f, 0f);
            _scarfTip.localRotation = _scarfRest * Quaternion.Euler(Mathf.Sin(time * ScarfHz * Mathf.PI * 2f) * ScarfSwingDeg, 0f, 0f);
        }

        // ---------- Montagem ----------

        private Transform Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 scale, Color color, bool pear = false)
        {
            PartCount++;
            if (!Vida.On) return Art.Part(type, parent, at, scale, color).transform;
            // Com vida: mesmas peças, mesmos lugares e tamanhos, em malha macia e mais leve.
            switch (type)
            {
                case PrimitiveType.Capsule:
                    // A cápsula antiga tem raio x/2 e meia altura y: vira membro que alarga um pouco embaixo.
                    return Shapes.Limb(parent, at + Vector3.up * scale.y, scale.y * 2f, scale.x * 0.5f, scale.x * 0.58f, color).transform;
                case PrimitiveType.Cube:
                    return Shapes.Box(parent, at, scale, Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z)) * 0.45f, color).transform;
                case PrimitiveType.Cylinder:
                    return SoftBits.Ball(parent, at, new Vector3(scale.x, scale.y * 2.4f, scale.z), color).transform;
                default:
                    if (pear) return Shapes.Egg(parent, at, scale, PearTaper, color, true).transform;
                    return Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) >= BigPartM
                        ? Shapes.Ball(parent, at, scale, color, true).transform
                        : SoftBits.Ball(parent, at, scale, color).transform;
            }
        }

        private void BuildAll(Transform p)
        {
            // Corpo e barriga clara.
            _body = Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.62f, 0.42f), Fur, true);
            _belly = Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.58f, 0.1f), new Vector3(0.34f, 0.46f, 0.26f), FurLight, true);
            _bodyRest = _body.localScale;
            _bellyRest = _belly.localScale;
            // Pernas e pés. Com vida, o que não se mexe (pernas, lenço, cara, anéis do rabo) vira uma malha por cor.
            var still = Vida.On ? Group("Still", p) : p;
            foreach (var side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Capsule, still, new Vector3(side * 0.13f, 0.2f, 0f), new Vector3(0.15f, 0.2f, 0.15f), Dark);
                Part(PrimitiveType.Sphere, still, new Vector3(side * 0.13f, 0.05f, 0.06f), new Vector3(0.18f, 0.1f, 0.26f), Dark);
            }
            BuildArms(p);
            BuildHead(p);
            BuildScarf(p, still);
            BuildTail(p);
            _alive = Vida.On;
            if (!_alive) return;
            Art.Merge(still, "zuca-still");
            Art.Merge(_tail, "zuca-tail");
        }

        private static Transform Group(string name, Transform parent)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        private void BuildArms(Transform p)
        {
            _armLeft = Arm(p, -1f);
            _armRight = Arm(p, 1f);
        }

        // Pivô no ombro; o braço pende para baixo, então girar em Z o levanta.
        private Transform Arm(Transform p, float side)
        {
            var pivot = new GameObject(side < 0 ? "ArmLeft" : "ArmRight").transform;
            pivot.SetParent(p, false);
            pivot.localPosition = new Vector3(side * ShoulderXM, ShoulderYM, 0f);
            Part(PrimitiveType.Capsule, pivot, new Vector3(0f, -0.2f, 0f), new Vector3(0.13f, 0.22f, 0.13f), Fur);
            Part(PrimitiveType.Sphere, pivot, new Vector3(0f, -0.42f, 0f), Vector3.one * 0.14f, Dark);
            return pivot;
        }

        private void BuildHead(Transform p)
        {
            var head = new GameObject("Head").transform;
            head.SetParent(p, false);
            head.localPosition = new Vector3(0f, 1.12f, 0.03f);
            _head = head;
            var ears = head;
            if (Vida.On) head = Group("Face", head);   // daqui para baixo é a cara parada; as orelhas ficam no pivô
            Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.52f, 0.44f, 0.46f), Fur);
            // Focinho claro e nariz.
            Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.07f, 0.2f), new Vector3(0.24f, 0.17f, 0.2f), FurLight);
            Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.02f, 0.3f), new Vector3(0.09f, 0.07f, 0.07f), Dark);
            // Máscara preta atravessando os olhos.
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.04f, 0.17f), new Vector3(0.5f, 0.15f, 0.2f), Dark);
            // Olhos grandes e simpáticos, com brilho.
            foreach (var side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.1f, 0.05f, 0.25f), Vector3.one * 0.15f, EyeWhite);
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.1f, 0.05f, 0.32f), Vector3.one * 0.085f, Dark);
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.085f, 0.085f, 0.36f), Vector3.one * 0.03f, EyeWhite);
                // Bochecha rosada: dá cara de amigo.
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.18f, -0.08f, 0.17f), new Vector3(0.08f, 0.05f, 0.04f), Pink);
                // Orelha: cone cinza com miolo escuro.
                var ear = Vida.On
                    ? Shapes.Spike(ears, new Vector3(side * 0.18f, 0.17f, -0.02f), 1f, 0.5f, Fur)
                    : Art.Cone(head, new Vector3(side * 0.18f, 0.17f, -0.02f), new Vector3(0.17f, 0.2f, 0.12f), Fur);
                if (Vida.On) ear.transform.localScale = new Vector3(0.17f, 0.2f, 0.12f);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 15f);
                _ears[side < 0 ? 0 : 1] = ear.transform;
                _earRest[side < 0 ? 0 : 1] = ear.transform.localRotation;
                PartCount++;
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.18f, 0.2f, 0.03f), new Vector3(0.08f, 0.1f, 0.04f), Dark);
            }
            HeightM = 1.12f + 0.17f + 0.2f;
            if (Vida.On) Art.Merge(head, "zuca-face");
            Boca.Criar(ears, new Vector3(0f, -0.118f, 0.312f), 0.13f, Dark);
        }

        private void BuildScarf(Transform p, Transform still)
        {
            Part(PrimitiveType.Cylinder, still, new Vector3(0f, 0.93f, 0.02f), new Vector3(0.4f, 0.04f, 0.34f), Scarf);
            // Nó e ponta pendurada, de lado.
            Part(PrimitiveType.Sphere, still, new Vector3(0.12f, 0.9f, 0.2f), Vector3.one * 0.11f, Scarf);
            var tip = Part(PrimitiveType.Cube, p, new Vector3(0.14f, 0.78f, 0.22f), new Vector3(0.08f, 0.2f, 0.03f), Scarf);
            tip.localRotation = Quaternion.Euler(0f, 0f, 10f);
            _scarfTip = tip;
            _scarfRest = tip.localRotation;
        }

        // Rabo grosso para trás e para cima, com anéis escuros e claros alternados.
        private void BuildTail(Transform p)
        {
            _tail = new GameObject("Tail").transform;
            _tail.SetParent(p, false);
            _tail.localPosition = new Vector3(0f, 0.35f, -0.18f);
            for (var i = 0; i < TailRings; i++)
            {
                var along = (i + 0.5f) / TailRings;
                var at = new Vector3(0f, along * 0.45f, -along * 0.55f);
                var width = Mathf.Lerp(0.2f, 0.15f, along);
                var ring = Part(PrimitiveType.Sphere, _tail, at, new Vector3(width, width, 0.17f), i % 2 == 0 ? Fur : Dark);
                ring.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            }
        }
    }
}
