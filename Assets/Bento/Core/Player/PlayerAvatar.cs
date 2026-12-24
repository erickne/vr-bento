using UnityEngine;

namespace Bento.Core
{
    /// <summary>O boneco de criança astronauta (feito só de formas) e seus esticões de pulo e pouso.</summary>
    public sealed class PlayerAvatar : MonoBehaviour
    {
        private const float JumpStretchY = 1.15f;
        private const float JumpStretchXz = 0.93f;
        /// <summary>Quanto o esticão do pulo dura se o pouso não chegar antes, em segundos.</summary>
        private const float JumpStretchSeconds = 0.45f;
        private const float LandSquashY = 0.8f;
        private const float LandSquashXz = 1.1f;
        private const float LandSquashSeconds = 0.12f;
        /// <summary>Rapidez com que a forma volta ao normal, por segundo.</summary>
        private const float ReturnRate = 12f;

        // --- movimento (medido pela posição no mundo) ---
        /// <summary>Fase do passo andada por metro, em radianos.</summary>
        private const float PhasePerMeter = 2.2f;
        private const float WalkSpeed = 3f;             // m/s
        private const float RunSpeed = 6f;              // m/s
        private const float WalkSwingDegrees = 35f;
        private const float RunSwingDegrees = 55f;
        private const float MaxLeanDegrees = 10f;
        private const float PoseRate = 14f;             // por segundo, suavização das poses
        private const float AirSpeedThreshold = 0.5f;   // m/s vertical para contar como "no ar"
        private const float AirSeconds = 0.08f;
        private const float TeleportSpeed = 40f;        // m/s: acima disso foi teleporte, não movimento
        private const float AirArmsUpDegrees = 140f;
        private const float AirLegsBendDegrees = 15f;
        private const float AirArmsOutDegrees = 80f;
        private const float AirLegsOutDegrees = 20f;
        private const float BreathAmplitude = 0.01f;    // m
        private const float BreathHz = 0.4f;
        private const float BlinkSeconds = 0.1f;
        private const float BlinkMinInterval = 3f;
        private const float BlinkMaxInterval = 5f;
        private const float BlinkScaleY = 0.1f;
        private const int BlinkSeed = 18;

        private static readonly Color Suit = new Color(0.25f, 0.5f, 0.95f);
        private static readonly Color AccentOrange = new Color(1f, 0.6f, 0.15f);
        private static readonly Color Light = new Color(0.85f, 0.85f, 0.9f);
        /// <summary>Cor do visor do capacete de sempre.</summary>
        public static readonly Color DefaultVisor = new Color(0.1f, 0.12f, 0.2f);
        private static readonly Color HeadWhite = new Color(0.93f, 0.93f, 0.97f);
        private static readonly Vector3 HeadAt = new Vector3(0f, 0.92f, 0f);
        private static readonly Vector3 HeadSize = new Vector3(0.48f, 0.48f, 0.48f);
        // Macacão inteiro (personagens de historinha): barriga, quadril e quanto as mangas engrossam.
        private static readonly Vector3 BellyAt = new Vector3(0f, 0.5f, 0.01f);
        private static readonly Vector3 BellySize = new Vector3(0.52f, 0.25f, 0.46f);
        private static readonly Vector3 HipsAt = new Vector3(0f, 0.36f, 0f);
        private static readonly Vector3 HipsSize = new Vector3(0.42f, 0.22f, 0.36f);
        private const float SleeveThicken = 1.35f;

        // Cores e forma do personagem atual (o macacão clássico até alguém pedir outro).
        private Color _main = Suit, _accent = AccentOrange;
        private GameObject _head;
        private Renderer _visor;
        private string _headShape = HeadShape.Round;
        // Peças do macacão inteiro (barriga, quadril e mangas grossas): só os personagens de historinha usam.
        private readonly System.Collections.Generic.List<Renderer> _overalls = new System.Collections.Generic.List<Renderer>();

        private float _stretchLeft;
        private float _squashLeft;
        private bool _visible = true;

        private Transform _lean;
        private Transform _upper;
        private Transform[] _eyes;
        private Vector3 _eyeScale;
        // índices: 0 braço E, 1 braço D, 2 perna E, 3 perna D
        private readonly Transform[] _limbs = new Transform[4];
        private readonly Vector2[] _limbAngles = new Vector2[4]; // x = balanço, y = abertura lateral
        private Vector3 _lastPosition;
        private bool _hasLast;
        private float _speed;
        private float _phase;
        private float _airTimer;
        private bool _autoAir;
        private bool _manualAir;
        private float _breathTime;
        private System.Random _random;
        private float _nextBlink;
        private float _blinkLeft;

        /// <summary>Encaixe no centro da cabeça (chapéus).</summary>
        public Transform HeadAnchor { get; private set; }
        /// <summary>Encaixe nas costas (capas, mochilas).</summary>
        public Transform BackAnchor { get; private set; }
        /// <summary>Encaixe nos pés, no chão (botas e rastros).</summary>
        public Transform FeetAnchor { get; private set; }

        private readonly System.Collections.Generic.List<Renderer> _suitParts = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Renderer> _accentParts = new System.Collections.Generic.List<Renderer>();

        /// <summary>Troca o azul e o laranja do macacão.</summary>
        public void SetBodyColors(Color main, Color accent)
        {
            Paint(_suitParts, main);
            Paint(_accentParts, accent);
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
            var type = shape == HeadShape.Square ? PrimitiveType.Cube : shape == HeadShape.Tall ? PrimitiveType.Capsule : PrimitiveType.Sphere;
            var size = shape == HeadShape.Square ? HeadSize * 0.86f : shape == HeadShape.Tall ? new Vector3(0.44f, 0.3f, 0.44f) : HeadSize;
            _head = Art.Part(type, _upper, HeadAt, size, HeadWhite);
            _head.name = "Head";
        }

        /// <summary>Verdadeiro com o macacão inteiro vestido (barriga, quadril e mangas na cor do corpo).</summary>
        public bool FullSuit => _overalls.Count > 0;
        /// <summary>Peças pintadas com a cor do macacão (os testes contam e conferem a cor).</summary>
        public System.Collections.Generic.IReadOnlyList<Renderer> SuitParts => _suitParts;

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
            Overall(Art.Part(PrimitiveType.Capsule, _upper, BellyAt, BellySize, _main));
            Overall(Art.Part(PrimitiveType.Sphere, _lean, HipsAt, HipsSize, _main));
            for (var i = 0; i < _limbs.Length; i++)
            {
                var piece = _limbs[i].GetChild(0);
                var size = piece.localScale;
                Overall(Art.Part(PrimitiveType.Cylinder, _limbs[i], piece.localPosition,
                    new Vector3(size.x * SleeveThicken, size.y, size.z * SleeveThicken), _main));
            }
        }

        private void Overall(GameObject part)
        {
            part.name = "Overall";
            var r = part.GetComponent<Renderer>();
            _overalls.Add(r);
            _suitParts.Add(r);
        }

        private static void Paint(System.Collections.Generic.List<Renderer> parts, Color color)
        {
            foreach (var r in parts) if (r != null) r.sharedMaterial = Art.Paint(color);
        }

        /// <summary>Amplitude atual do balanço de pernas e braços, em graus.</summary>
        public float SwingDegrees;
        /// <summary>Verdadeiro no ar: velocidade vertical alta ou entre OnJump e OnLand.</summary>
        public bool Airborne => _manualAir || _autoAir;
        /// <summary>Inclinação atual do tronco para a frente, em graus.</summary>
        public float LeanDegrees;
        /// <summary>Quantas piscadas já aconteceram.</summary>
        public int Blinks;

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
            _lean = new GameObject("Lean").transform;
            _lean.SetParent(transform, false);
            _upper = new GameObject("Upper").transform;
            _upper.SetParent(_lean, false);

            _suitParts.Add(Art.Part(PrimitiveType.Capsule, _upper, new Vector3(0f, 0.55f, 0f), new Vector3(0.44f, 0.27f, 0.4f), Suit).GetComponent<Renderer>());
            _accentParts.Add(Art.Part(PrimitiveType.Cube, _upper, new Vector3(0f, 0.55f, -0.24f), new Vector3(0.3f, 0.4f, 0.16f), AccentOrange).GetComponent<Renderer>());
            _head = Art.Part(PrimitiveType.Sphere, _upper, HeadAt, HeadSize, HeadWhite);
            _visor = Art.Part(PrimitiveType.Sphere, _upper, new Vector3(0f, 0.94f, 0.17f), new Vector3(0.34f, 0.24f, 0.16f), DefaultVisor).GetComponent<Renderer>();
            Art.Part(PrimitiveType.Cylinder, _upper, new Vector3(0f, 1.16f, 0f), new Vector3(0.02f, 0.03f, 0.02f), Light);
            Art.Part(PrimitiveType.Sphere, _upper, new Vector3(0f, 1.18f, 0f), new Vector3(0.05f, 0.05f, 0.05f), new Color(1f, 0.4f, 0.4f));

            _eyeScale = new Vector3(0.07f, 0.09f, 0.03f);
            var eyeColor = new Color(0.85f, 0.95f, 1f);
            _eyes = new[]
            {
                Art.Part(PrimitiveType.Sphere, _upper, new Vector3(-0.07f, 0.95f, 0.235f), _eyeScale, eyeColor).transform,
                Art.Part(PrimitiveType.Sphere, _upper, new Vector3(0.07f, 0.95f, 0.235f), _eyeScale, eyeColor).transform,
            };

            // Braços nos ombros (filhos de Upper, sobem e descem com a respiração).
            _limbs[0] = Limb(_upper, "ArmL", new Vector3(-0.27f, 0.72f, 0f), 0.14f, 0.09f, Suit, true);
            _limbs[1] = Limb(_upper, "ArmR", new Vector3(0.27f, 0.72f, 0f), 0.14f, 0.09f, Suit, true);
            // Pernas nos quadris: pés (botas) terminam em y = 0.
            _limbs[2] = Limb(_lean, "LegL", new Vector3(-0.1f, 0.36f, 0f), 0.13f, 0.12f, Suit, false);
            _limbs[3] = Limb(_lean, "LegR", new Vector3(0.1f, 0.36f, 0f), 0.13f, 0.12f, Suit, false);
            foreach (var limb in _limbs) _suitParts.Add(limb.GetChild(0).GetComponent<Renderer>());

            HeadAnchor = Anchor("HeadAnchor", _upper, new Vector3(0f, 0.92f, 0f));
            BackAnchor = Anchor("BackAnchor", _upper, new Vector3(0f, 0.55f, -0.24f));
            FeetAnchor = Anchor("FeetAnchor", _lean, Vector3.zero);
        }

        private static Transform Anchor(string name, Transform parent, Vector3 position)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            return anchor;
        }

        /// <summary>Pivô vazio com a peça pendurada; arm = mão redonda, senão bota achatada.</summary>
        private static Transform Limb(Transform parent, string name, Vector3 pivotPosition, float halfLength, float thickness, Color color, bool arm)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotPosition;
            Art.Part(PrimitiveType.Cylinder, pivot, new Vector3(0f, -halfLength, 0f), new Vector3(thickness, halfLength, thickness), color);
            if (arm)
                Art.Part(PrimitiveType.Sphere, pivot, new Vector3(0f, -halfLength * 2f - 0.02f, 0f), new Vector3(0.11f, 0.11f, 0.11f), Light);
            else
                Art.Part(PrimitiveType.Sphere, pivot, new Vector3(0f, -halfLength * 2f - 0.05f, 0.04f), new Vector3(0.15f, 0.1f, 0.24f), Light);
            return pivot;
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            gameObject.SetActive(visible);
        }

        /// <summary>Estica na subida do pulo.</summary>
        public void OnJump()
        {
            _stretchLeft = JumpStretchSeconds;
            _squashLeft = 0f;
            _manualAir = true;
        }

        /// <summary>Achata um instante ao pousar.</summary>
        public void OnLand()
        {
            _stretchLeft = 0f;
            _squashLeft = LandSquashSeconds;
            _manualAir = false;
            _autoAir = false;
            _airTimer = 0f;
        }

        private void OnEnable()
        {
            // Depois de ficar escondido a posição mudou sem a gente ver: não conta como velocidade.
            _hasLast = false;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _stretchLeft = Mathf.Max(0f, _stretchLeft - dt);
            _squashLeft = Mathf.Max(0f, _squashLeft - dt);

            var target = Vector3.one;
            if (_squashLeft > 0f) target = new Vector3(LandSquashXz, LandSquashY, LandSquashXz);
            else if (_stretchLeft > 0f) target = new Vector3(JumpStretchXz, JumpStretchY, JumpStretchXz);
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(ReturnRate * dt));

            if (dt <= 0f || _limbs[0] == null) return;
            var rate = Mathf.Clamp01(PoseRate * dt);
            Measure(dt);
            Animate(dt, rate);
            Blink(dt);
        }

        /// <summary>Descobre velocidades horizontal e vertical pela diferença de posição no mundo.</summary>
        private void Measure(float dt)
        {
            var position = transform.position;
            var horizontal = 0f;
            var vertical = 0f;
            if (_hasLast)
            {
                var delta = position - _lastPosition;
                vertical = delta.y / dt;
                delta.y = 0f;
                horizontal = delta.magnitude / dt;
                if (horizontal > TeleportSpeed || Mathf.Abs(vertical) > TeleportSpeed)
                {
                    horizontal = 0f; // teleporte ou respawn
                    vertical = 0f;
                }
            }
            _lastPosition = position;
            _hasLast = true;
            _speed = horizontal;

            if (Mathf.Abs(vertical) > AirSpeedThreshold)
            {
                _airTimer += dt;
                if (_airTimer > AirSeconds) _autoAir = true;
            }
            else
            {
                _airTimer = 0f;
                _autoAir = false;
            }
            _vertical = vertical;
        }

        private float _vertical;

        private void Animate(float dt, float rate)
        {
            var airborne = Airborne;
            var swingTarget = 0f;
            var leanTarget = 0f;
            if (!airborne)
            {
                swingTarget = _speed <= WalkSpeed
                    ? WalkSwingDegrees * _speed / WalkSpeed
                    : Mathf.Lerp(WalkSwingDegrees, RunSwingDegrees, Mathf.Clamp01((_speed - WalkSpeed) / (RunSpeed - WalkSpeed)));
                leanTarget = MaxLeanDegrees * Mathf.Clamp01(_speed / RunSpeed);
                _phase += _speed * PhasePerMeter * dt;
            }
            SwingDegrees = Mathf.Lerp(SwingDegrees, swingTarget, rate);
            LeanDegrees = Mathf.Lerp(LeanDegrees, leanTarget, rate);

            var swing = SwingDegrees * Mathf.Sin(_phase);
            // Alvos [balanço X, abertura Z] de cada membro; esquerda e direita em oposição.
            Vector2 armL, armR, legL, legR;
            if (airborne && _vertical > 0f)
            {
                // Subindo: braços para cima, pernas juntas e levemente dobradas.
                armL = armR = new Vector2(-AirArmsUpDegrees, 0f);
                legL = legR = new Vector2(-AirLegsBendDegrees, 0f);
            }
            else if (airborne)
            {
                // Caindo: braços abertos para os lados, pernas abertas.
                armL = new Vector2(0f, -AirArmsOutDegrees);
                armR = new Vector2(0f, AirArmsOutDegrees);
                legL = new Vector2(0f, -AirLegsOutDegrees);
                legR = new Vector2(0f, AirLegsOutDegrees);
            }
            else
            {
                legL = new Vector2(swing, 0f);
                legR = new Vector2(-swing, 0f);
                armL = new Vector2(-swing, 0f);
                armR = new Vector2(swing, 0f);
            }
            ApplyLimb(0, armL, rate);
            ApplyLimb(1, armR, rate);
            ApplyLimb(2, legL, rate);
            ApplyLimb(3, legR, rate);

            _lean.localRotation = Quaternion.Euler(LeanDegrees, 0f, 0f);

            // Respiração só quando parado; andando o balanço já mexe o corpo.
            _breathTime += dt;
            var still = Mathf.Clamp01(1f - _speed / WalkSpeed);
            var bob = BreathAmplitude * Mathf.Sin(_breathTime * BreathHz * Mathf.PI * 2f) * still;
            _upper.localPosition = new Vector3(0f, bob, 0f);
        }

        private void ApplyLimb(int index, Vector2 target, float rate)
        {
            var a = _limbAngles[index];
            a.x = Mathf.LerpAngle(a.x, target.x, rate);
            a.y = Mathf.LerpAngle(a.y, target.y, rate);
            _limbAngles[index] = a;
            _limbs[index].localRotation = Quaternion.Euler(a.x, 0f, a.y);
        }

        private void Blink(float dt)
        {
            if (_random == null)
            {
                _random = new System.Random(BlinkSeed);
                _nextBlink = NextBlinkInterval();
            }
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
            foreach (var eye in _eyes)
                eye.localScale = new Vector3(_eyeScale.x, _eyeScale.y * scaleY, _eyeScale.z);
        }
    }
}
