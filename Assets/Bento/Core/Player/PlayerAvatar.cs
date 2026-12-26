using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O robô da criança (formas macias, tela de rosto, antena). Cartão 80: corpo articulado (cintura, quadril,
    /// pescoço, ombro, cotovelo, mão que abre, fecha e aponta, joelho, tornozelo), pés que pisam no chão e nos
    /// degraus por IK, mãos que seguram alças, antena e mochila com mola. A animação fica em PlayerAvatar.Motion.cs.
    /// </summary>
    public sealed partial class PlayerAvatar : MonoBehaviour
    {
        /// <summary>Uma batida da dancinha, em segundos. O laço tem 4 batidas.</summary>
        public const float DanceBeatSeconds = 0.4f;

        // --- medidas do corpo (m, a partir dos pés em y = 0) ---
        private const float PoseCenterY = 0.6f;          // o corpo gira em volta da barriga, não dos pés
        private const float WaistY = 0.42f;              // cintura: o tronco torce e dobra daqui
        private const float HipY = 0.34f;                // quadril: as pernas penduram daqui
        private const float HipX = 0.11f;
        /// <summary>Do quadril ao joelho, em metros.</summary>
        public const float ThighM = 0.15f;
        /// <summary>Do joelho ao tornozelo, em metros.</summary>
        public const float ShinM = 0.1f;
        /// <summary>Do tornozelo à sola da bota, em metros.</summary>
        public const float AnkleM = 0.09f;
        private static readonly Vector3 ShoulderAt = new Vector3(0.29f, 0.68f, 0f);
        /// <summary>Do ombro ao cotovelo, em metros.</summary>
        public const float UpperArmM = 0.115f;
        /// <summary>Do cotovelo ao pulso, em metros.</summary>
        public const float ForearmM = 0.095f;
        private const float HandM = 0.05f;               // do pulso ao meio da luva
        private static readonly Vector3 NeckAt = new Vector3(0f, 0.76f, 0f);
        private static readonly Vector3 AntennaAt = new Vector3(0f, 1.14f, 0f);
        private static readonly Vector3 PackHingeAt = new Vector3(0f, 0.72f, -0.2f);   // a mochila balança daqui
        private static readonly Vector3 HeadAt = new Vector3(0f, 0.92f, 0f);
        private static readonly Vector3 HeadSize = new Vector3(0.48f, 0.48f, 0.48f);
        // Macacão inteiro (personagens de historinha): barriga, quadril e quanto as mangas engrossam.
        // A barriga é uma pílula só (caixa toda arredondada) que desce até o quadril; o ovo do quadril fica quase todo
        // dentro dela, só gira junto das pernas. Assim não há duas curvas sobrepostas com sombreado diferente.
        private static readonly Vector3 BellyAt = new Vector3(0f, 0.44f, 0.01f);
        private static readonly Vector3 BellySize = new Vector3(0.5f, 0.34f, 0.42f);
        private const float BellyRound = 0.17f;
        private static readonly Vector3 HipsAt = new Vector3(0f, 0.375f, 0f);
        private static readonly Vector3 HipsSize = new Vector3(0.36f, 0.15f, 0.3f);
        private const float ArmRadiusM = 0.05f;
        private const float ThighLengthM = 0.1f, ThighRadiusM = 0.062f;
        private const float SleeveThicken = 1.35f;
        // Luva: aberta é chata, fechada é redonda.
        private static readonly Vector3 MittenOpen = new Vector3(0.115f, 0.135f, 0.07f);
        private static readonly Vector3 MittenFist = new Vector3(0.12f, 0.11f, 0.11f);
        private static readonly Vector3 EyeSize = new Vector3(0.065f, 0.1f, 0.02f);

        private const float TrailSeconds = 0.35f;
        private const float TrailWidthM = 0.45f;
        private static Material _trailMaterial;

        private static readonly Color Suit = new Color(0.25f, 0.5f, 0.95f);
        private static readonly Color FaceGlow = new Color(0.55f, 0.95f, 1f);
        private static readonly Color CheekPink = new Color(1f, 0.5f, 0.68f);
        private static readonly Color AccentOrange = new Color(1f, 0.6f, 0.15f);
        private static readonly Color Light = new Color(0.85f, 0.85f, 0.9f);
        /// <summary>Cor do visor do capacete de sempre.</summary>
        public static readonly Color DefaultVisor = new Color(0.1f, 0.12f, 0.2f);
        private static readonly Color HeadWhite = new Color(0.93f, 0.93f, 0.97f);

        // Cores e forma do personagem atual (o macacão clássico até alguém pedir outro).
        private Color _main = Suit, _accent = AccentOrange;
        private GameObject _head;
        private Renderer _visor;
        private string _headShape = HeadShape.Round;
        // Peças do macacão inteiro (barriga, quadril e mangas grossas): só os personagens de historinha usam.
        private readonly List<Renderer> _overalls = new List<Renderer>();
        private readonly List<Renderer> _suitParts = new List<Renderer>();
        private readonly List<Renderer> _accentParts = new List<Renderer>();
        private bool _visible = true;

        // Juntas. Índices dos membros: 0 braço E, 1 braço D, 2 perna E, 3 perna D.
        private Transform _pose, _lean, _waist, _upper, _hips, _headPivot, _antenna, _pack;
        private readonly Transform[] _limbs = new Transform[4];   // ombro ou quadril
        private readonly Transform[] _mids = new Transform[4];    // cotovelo ou joelho
        private readonly Transform[] _ends = new Transform[4];    // pulso ou tornozelo
        private readonly Transform[] _mittens = new Transform[2];
        private readonly Transform[] _thumbs = new Transform[2];
        private readonly Renderer[] _fingers = new Renderer[2];
        private Transform[] _eyes;
        private Vector3[] _eyeRest;
        private GameObject _smile, _mouthO, _grin;
        private TrailRenderer _trail;

        /// <summary>Encaixe no centro da cabeça (chapéus).</summary>
        public Transform HeadAnchor { get; private set; }
        /// <summary>Encaixe nas costas (capas, mochilas).</summary>
        public Transform BackAnchor { get; private set; }
        /// <summary>Encaixe nos pés, no chão (botas e rastros). As peças de bota passam a seguir cada pé.</summary>
        public Transform FeetAnchor { get; private set; }

        /// <summary>Troca o azul e o laranja do macacão.</summary>
        public void SetBodyColors(Color main, Color accent)
        {
            Paint(_suitParts, main);
            Paint(_accentParts, accent);
        }

        /// <summary>
        /// Pose de retrato (imagem da loja): sorriso curvo e olhos felizes em arco no lugar do rosto de sempre, e para de animar.
        /// </summary>
        public void Portrait()
        {
            enabled = false;
            _smile.SetActive(false); _grin.SetActive(false); _mouthO.SetActive(false);
            foreach (var e in _eyes) e.gameObject.SetActive(false);
            const int dots = 31;
            for (var i = 0; i < dots; i++)
            {
                var t = i / (dots - 1f) * 2f - 1f;
                Shapes.Ball(_headPivot, new Vector3(t * 0.07f, 0.852f + 0.034f * t * t, 0.232f) - NeckAt, new Vector3(0.026f, 0.026f, 0.012f), FaceGlow);
                for (var s = -1; s <= 1; s += 2)
                    Shapes.Ball(_headPivot, new Vector3(s * 0.075f + t * 0.048f, 0.935f + 0.038f * (1f - t * t), 0.232f) - NeckAt, new Vector3(0.028f, 0.028f, 0.012f), FaceGlow);
            }
        }

        /// <summary>Volta às cores do personagem (o macacão azul e laranja, se nenhum foi pedido).</summary>
        public void ResetBodyColors() => SetBodyColors(_main, _accent);

        /// <summary>Forma da cabeça agora (uma de HeadShape).</summary>
        public string Head => _headShape;
        /// <summary>Tamanho do personagem agora, em vezes o normal.</summary>
        public float CharacterScale => _lean != null ? _lean.localScale.x : 1f;
        /// <summary>Cor do macacão do personagem (a que ResetBodyColors devolve).</summary>
        public Color CharacterMain => _main;
        /// <summary>Cor do visor agora.</summary>
        public Color VisorColor => _visor != null ? _visor.sharedMaterial.color : DefaultVisor;
        /// <summary>Verdadeiro com o macacão inteiro vestido (barriga, quadril e mangas na cor do corpo).</summary>
        public bool FullSuit => _overalls.Count > 0;
        /// <summary>Peças pintadas com a cor do macacão (os testes contam e conferem a cor).</summary>
        public IReadOnlyList<Renderer> SuitParts => _suitParts;

        /// <summary>Pivô do ombro (0 esquerdo, 1 direito) ou do quadril (2 esquerdo, 3 direito).</summary>
        public Transform LimbRoot(int index) => _limbs[index];
        /// <summary>Cotovelo (0, 1) ou joelho (2, 3).</summary>
        public Transform LimbMid(int index) => _mids[index];
        /// <summary>Pulso (0, 1) ou tornozelo (2, 3).</summary>
        public Transform LimbEnd(int index) => _ends[index];
        /// <summary>Pescoço (a cabeça gira daqui).</summary>
        public Transform Neck => _headPivot;
        /// <summary>Cintura (o tronco torce e dobra daqui).</summary>
        public Transform Waist => _waist;
        /// <summary>Quadril.</summary>
        public Transform Hips => _hips;
        /// <summary>Antena (balança com mola).</summary>
        public Transform Antenna => _antenna;
        /// <summary>Mochila (balança com mola).</summary>
        public Transform Backpack => _pack;
        /// <summary>Ponto do meio da sola da bota do lado side (0 esquerda, 1 direita), no mundo.</summary>
        public Vector3 SoleWorld(int side) => _ends[2 + side].TransformPoint(SoleLocal);
        private static readonly Vector3 SoleLocal = new Vector3(0f, -AnkleM, 0.045f);

        /// <summary>Vira o personagem: cores, visor, cabeça e tamanho. Null volta ao astronauta clássico.</summary>
        public void SetCharacter(CharacterDef character)
        {
            _main = character?.Main ?? Suit;
            _accent = character?.Accent ?? AccentOrange;
            ResetBodyColors();
            if (_visor != null) _visor.sharedMaterial = Art.Paint(character?.Visor ?? DefaultVisor);
            SetHead(character?.Head ?? HeadShape.Round);
            SetOveralls(character != null && character.FullSuit);
            // No Lean, não na raiz: a raiz estica e amassa a cada quadro (Update).
            if (_lean != null) _lean.localScale = Vector3.one * (character != null && character.Scale > 0f ? character.Scale : 1f);
        }

        // Troca a peça da cabeça; o capacete redondo de sempre é a bola.
        private void SetHead(string shape)
        {
            if (!HeadShape.Exists(shape)) shape = HeadShape.Round;
            if (shape == _headShape) return;
            _headShape = shape;
            if (_head != null) { _head.SetActive(false); Destroy(_head); }
            _head = HeadPiece(shape);
            _head.name = "Head";
        }

        // Capacete: redondo é uma caixa bem arredondada (cabeça de TV de brinquedo), quadrado tem quina, alto é um ovo.
        private GameObject HeadPiece(string shape)
        {
            var at = HeadAt - NeckAt;
            if (shape == HeadShape.Square) return Shapes.Box(_headPivot, at, HeadSize * 0.9f, 0.07f, HeadWhite, true);
            if (shape == HeadShape.Tall) return Shapes.Egg(_headPivot, at + Vector3.up * 0.04f, new Vector3(0.44f, 0.58f, 0.44f), -0.15f, HeadWhite, true);
            return Shapes.Box(_headPivot, at, new Vector3(0.5f, 0.44f, 0.44f), 0.19f, HeadWhite, true);
        }

        // O boneco clássico mostra pouco tronco (o capacete cobre o alto); o macacão inteiro deixa a cor do
        // personagem visível de longe: barriga mais larga, quadril e mangas e calças mais grossas.
        private void SetOveralls(bool on)
        {
            if (on == FullSuit || _upper == null) return;
            if (!on)
            {
                foreach (var r in _overalls)
                {
                    _suitParts.Remove(r);
                    r.gameObject.SetActive(false);
                    Destroy(r.gameObject);
                }
                _overalls.Clear();
                return;
            }
            Overall(Shapes.Box(_upper, BellyAt, BellySize, BellyRound, _main, true));
            Overall(Shapes.Egg(_hips, HipsAt - new Vector3(0f, HipY, 0f), HipsSize, 0.2f, _main, true));
            for (var i = 0; i < _limbs.Length; i++)
            {
                var arm = i < 2;
                var length = arm ? UpperArmM - 0.01f : ThighLengthM;
                var r = (arm ? ArmRadiusM : ThighRadiusM) * SleeveThicken;
                Overall(Shapes.Limb(_limbs[i], Vector3.zero, length, r, r * 0.95f, _main));
            }
        }

        private void Overall(GameObject part)
        {
            part.name = "Overall";
            var r = part.GetComponent<Renderer>();
            SuitPaint(r, _main);   // cor exata, como as outras peças do macacão
            _overalls.Add(r);
            _suitParts.Add(r);
        }

        private static void Paint(List<Renderer> parts, Color color)
        {
            foreach (var r in parts)
            {
                if (r == null) continue;
                if (r.name == "Overall") SuitPaint(r, color);
                else r.sharedMaterial = Art.Paint(color);
            }
        }

        // Macacão inteiro: as peças se sobrepõem e cada uma desenhava o seu contorno por cima da vizinha (faixas escuras na barriga).
        // Aqui a cor escreve o estêncil 1 e o contorno, numa segunda passada (fila depois de tudo), só entra fora do macacão:
        // sobra o contorno da silhueta e as peças leem como uma só. Os outros personagens não passam por aqui.
        private static readonly Dictionary<Color, Material[]> SuitMaterials = new Dictionary<Color, Material[]>();
        private const int SuitLineQueue = 2002;

        private static void SuitPaint(Renderer r, Color color)
        {
            if (ToyLook.Off) { r.sharedMaterial = Art.Paint(color); return; }
            if (!SuitMaterials.TryGetValue(color, out var pair) || pair[0] == null || pair[1] == null)
            {
                var source = Art.Paint(color);
                var body = new Material(source) { name = "ToyTraje" };
                body.SetFloat("_SRef", 1f);
                body.SetFloat("_SPass", 2f);                 // Replace
                body.SetShaderPassEnabled("Always", false);  // sem contorno na passada de cor
                var line = new Material(source) { name = "ToyTrajeContorno" };
                line.SetFloat("_SRef", 1f);
                line.SetFloat("_SComp", 6f);                 // NotEqual: só fora do macacão
                line.SetShaderPassEnabled("Always", true);
                line.SetShaderPassEnabled("ForwardBase", false);
                line.SetShaderPassEnabled("ForwardAdd", false);
                line.SetShaderPassEnabled("ShadowCaster", false);
                line.renderQueue = SuitLineQueue;
                pair = new[] { body, line };
                SuitMaterials[color] = pair;
            }
            r.sharedMaterials = pair;
        }

        /// <summary>Cria o boneco como filho de body: 1,2 m de altura, pés em y = 0, olhando para +Z.</summary>
        public static PlayerAvatar Create(Transform body)
        {
            var root = new GameObject("Avatar");
            root.transform.SetParent(body, false);
            var avatar = root.AddComponent<PlayerAvatar>();
            avatar.Build();
            return avatar;
        }

        private void Build()
        {
            // Pose gira o corpo inteiro em volta da barriga (mergulho, cambalhota, dança); Lean volta os pés ao chão.
            _pose = Anchor("Pose", transform, new Vector3(0f, PoseCenterY, 0f));
            _lean = Anchor("Lean", _pose, new Vector3(0f, -PoseCenterY, 0f));
            // Cintura antes do quadril: o primeiro desenho do boneco é o tronco (o guarda-roupa e os testes pintam por ele).
            _waist = Anchor("Waist", _lean, new Vector3(0f, WaistY, 0f));
            _upper = Anchor("Upper", _waist, new Vector3(0f, -WaistY, 0f));
            _hips = Anchor("Hips", _lean, new Vector3(0f, HipY, 0f));

            // Tronco de cantos redondos, mochila numa dobradiça própria (balança) e botão no peito.
            _suitParts.Add(Shapes.Box(_upper, new Vector3(0f, 0.55f, 0f), new Vector3(0.46f, 0.34f, 0.36f), 0.13f, Suit, true).GetComponent<Renderer>());
            _pack = Anchor("Backpack", _upper, PackHingeAt);
            _accentParts.Add(Shapes.Box(_pack, new Vector3(0f, 0.56f, -0.23f) - PackHingeAt, new Vector3(0.32f, 0.34f, 0.14f), 0.06f, AccentOrange, true).GetComponent<Renderer>());
            _accentParts.Add(Shapes.Ball(_upper, new Vector3(0f, 0.58f, 0.18f), new Vector3(0.1f, 0.1f, 0.03f), AccentOrange, true).GetComponent<Renderer>());
            Shapes.Limb(_upper, new Vector3(0f, 0.75f, 0f), 0.05f, 0.08f, 0.09f, Light);
            // Cabeça num pescoço próprio; a antena tem o seu pivô para balançar com mola.
            _headPivot = Anchor("Neck", _upper, NeckAt);
            _head = HeadPiece(HeadShape.Round);
            _head.name = "Head";
            // Rosto numa tela: olhos de luz que piscam e olham antes da cabeça, bochechas e uma boca que muda com o jeito.
            _visor = Shapes.Box(_headPivot, new Vector3(0f, 0.93f, 0.19f) - NeckAt, new Vector3(0.38f, 0.27f, 0.08f), 0.08f, DefaultVisor).GetComponent<Renderer>();
            for (var s = -1; s <= 1; s += 2)
            {
                Shapes.Ball(_headPivot, new Vector3(s * 0.265f, 0.92f, 0f) - NeckAt, new Vector3(0.06f, 0.15f, 0.15f), Light, true);
                Shapes.Ball(_headPivot, new Vector3(s * 0.12f, 0.88f, 0.232f) - NeckAt, new Vector3(0.05f, 0.025f, 0.01f), CheekPink);
            }
            _smile = Shapes.Egg(_headPivot, new Vector3(0f, 0.872f, 0.232f) - NeckAt, new Vector3(0.1f, 0.018f, 0.01f), 0f, FaceGlow);
            _grin = Shapes.Egg(_headPivot, new Vector3(0f, 0.868f, 0.232f) - NeckAt, new Vector3(0.13f, 0.05f, 0.01f), 0.3f, FaceGlow);
            _mouthO = Shapes.Ball(_headPivot, new Vector3(0f, 0.868f, 0.232f) - NeckAt, new Vector3(0.045f, 0.05f, 0.01f), FaceGlow);
            _grin.SetActive(false);
            _mouthO.SetActive(false);
            Boca.Criar(_headPivot, new Vector3(0f, 0.868f, 0.236f) - NeckAt, 0.11f, FaceGlow, _smile, _grin, _mouthO);
            _antenna = Anchor("Antenna", _headPivot, AntennaAt - NeckAt);
            Shapes.Limb(_antenna, new Vector3(0f, 0.1f, 0f), 0.1f, 0.014f, 0.014f, Light);
            Shapes.Ball(_antenna, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.075f, new Color(1f, 0.35f, 0.4f), true);

            _eyes = new[]
            {
                Shapes.Egg(_headPivot, new Vector3(-0.075f, 0.95f, 0.232f) - NeckAt, EyeSize, 0f, FaceGlow).transform,
                Shapes.Egg(_headPivot, new Vector3(0.075f, 0.95f, 0.232f) - NeckAt, EyeSize, 0f, FaceGlow).transform,
            };
            _eyeRest = new[] { _eyes[0].localPosition, _eyes[1].localPosition };

            // Braços: ombro, braço na cor do macacão, cotovelo, antebraço e luva claros (como a canela e a bota).
            Arm(0, new Vector3(-ShoulderAt.x, ShoulderAt.y, 0f));
            Arm(1, ShoulderAt);
            // Pernas: coxa na cor do macacão, joelho, canela e bota; a sola termina em y = 0.
            Leg(2, new Vector3(-HipX, 0f, 0f));
            Leg(3, new Vector3(HipX, 0f, 0f));
            for (var i = 0; i < _limbs.Length; i++) _suitParts.Add(_limbs[i].GetChild(0).GetComponent<Renderer>());

            HeadAnchor = Anchor("HeadAnchor", _headPivot, HeadAt - NeckAt);
            BackAnchor = Anchor("BackAnchor", _upper, new Vector3(0f, 0.55f, -0.24f));
            FeetAnchor = Anchor("FeetAnchor", _lean, Vector3.zero);
            BuildTrail();
            ResetBodyColors();   // cor exata pedida (as formas macias clareiam um pouco a cor de criação)
            ResetMotion();
        }

        private void Arm(int i, Vector3 shoulder)
        {
            var name = i == 0 ? "ArmL" : "ArmR";
            var pivot = Anchor(name, _upper, shoulder);
            Shapes.Limb(pivot, Vector3.zero, UpperArmM - 0.01f, ArmRadiusM * 1.1f, ArmRadiusM, Suit);
            var elbow = Anchor("Elbow", pivot, new Vector3(0f, -UpperArmM, 0f));
            Shapes.Ball(elbow, Vector3.zero, Vector3.one * 0.088f, Light, true);
            Shapes.Limb(elbow, Vector3.zero, ForearmM - 0.02f, 0.044f, 0.04f, Light);
            var wrist = Anchor("Hand", elbow, new Vector3(0f, -ForearmM, 0f));
            _mittens[i] = Shapes.Ball(wrist, new Vector3(0f, -HandM, 0.005f), MittenOpen, Light, true).transform;
            _thumbs[i] = Shapes.Ball(wrist, new Vector3(0f, -0.035f, 0.045f), Vector3.one * 0.045f, Light, true).transform;
            var finger = Shapes.Limb(wrist, new Vector3(0f, -0.08f, 0.015f), 0.055f, 0.019f, 0.017f, Light);
            _fingers[i] = finger.GetComponent<Renderer>();
            _fingers[i].enabled = false;   // só aparece apontando
            _limbs[i] = pivot; _mids[i] = elbow; _ends[i] = wrist;
        }

        private void Leg(int i, Vector3 hip)
        {
            var pivot = Anchor(i == 2 ? "LegL" : "LegR", _hips, hip);
            Shapes.Limb(pivot, Vector3.zero, ThighLengthM, ThighRadiusM * 1.05f, ThighRadiusM, Suit);
            var knee = Anchor("Knee", pivot, new Vector3(0f, -ThighM, 0f));
            Shapes.Ball(knee, Vector3.zero, Vector3.one * 0.1f, Light, true);
            Shapes.Limb(knee, Vector3.zero, 0.06f, 0.056f, 0.052f, Light);
            var foot = Anchor("Foot", knee, new Vector3(0f, -ShinM, 0f));
            Shapes.Box(foot, new Vector3(0f, -0.045f, 0.045f), new Vector3(0.16f, 0.09f, 0.25f), 0.045f, Light, true);
            _limbs[i] = pivot; _mids[i] = knee; _ends[i] = foot;
        }

        // Rastro claro atrás do corpo nos movimentos especiais: a criança vê que "saiu".
        private void BuildTrail()
        {
            // Sem placa de vídeo (testes em lote com -nographics) o Unity quebra ao desenhar rastro: fica sem.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var go = new GameObject("MoveTrail");
            go.transform.SetParent(_pose, false);
            _trail = go.AddComponent<TrailRenderer>();
            if (_trailMaterial == null) _trailMaterial = new Material(Shader.Find("Sprites/Default"));
            _trail.sharedMaterial = _trailMaterial;
            _trail.time = TrailSeconds;
            _trail.minVertexDistance = 0.05f;
            _trail.widthCurve = AnimationCurve.Linear(0f, TrailWidthM, 1f, 0f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.4f, 0.9f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = gradient;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.emitting = false;
        }

        private static Transform Anchor(string name, Transform parent, Vector3 position)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            return anchor;
        }

        private readonly System.Collections.Generic.List<Renderer> _blinkHidden = new System.Collections.Generic.List<Renderer>();

        /// <summary>O boneco está sumido neste quadro da piscada (depois de levar um golpe).</summary>
        public bool BlinkHidden => _blinkHidden.Count > 0;

        /// <summary>
        /// Esconde ou devolve o desenho do boneco e de tudo o que ele veste ou segura, sem desligar objetos (a piscada de quem está
        /// protegido). Chamado de novo escondido, pega o que foi vestido no meio da piscada. Só mexe no que estava visível.
        /// </summary>
        public void SetBlinkHidden(bool hidden)
        {
            if (hidden)
            {
                // As ferramentas (botas de mola, skate, jato...) penduram no corpo, ao lado do boneco: vale o corpo todo.
                var body = transform.parent != null ? transform.parent : transform;
                foreach (var r in body.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || r is TrailRenderer || r is ParticleSystemRenderer) continue;
                    r.enabled = false;
                    _blinkHidden.Add(r);
                }
                return;
            }
            foreach (var r in _blinkHidden) if (r != null) r.enabled = true;
            _blinkHidden.Clear();
        }

        /// <summary>Mostra ou esconde o boneco inteiro (no óculos a câmera fica dentro da cabeça: some tudo).</summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            gameObject.SetActive(visible);
        }
    }
}
