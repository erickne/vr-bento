using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Mão gigante de fumaça (Rei Magma, cena do montanha-5): palma e cinco dedos de malha escura e macia (a silhueta
    /// lê como mão), borda e nós dos dedos em brasa, e fumaça só em volta, como rastro, mais um pulso de fumaça que
    /// some. Estica até um alvo (Reach), fecha (Grab), abre (Open) e se desfaz (Dissolve). Nasce em at, o pulso.
    /// </summary>
    public sealed class SmokeHand : MonoBehaviour
    {
        private const int Fingers = 5;
        private const int Joints = 3;                    // segmentos por dedo
        private const float SmokePerSecond = 150f;       // nuvens por segundo em volta da mão (qualidade 3)
        private const float GlowPerSecond = 30f;         // faíscas de brasa por segundo
        private const float SmokeLifeS = 0.9f;           // s de vida de cada nuvem (longa: fica um rastro quando a mão anda)
        private const float AuraSize = 2.3f;             // × grossura do osso: a nuvem passa da borda da malha
        private const float KnuckleRing = 1.12f;         // × grossura: o anel de brasa sai um pouco da pele do dedo
        private const float KnuckleWidth = 0.32f;        // × grossura: largura do anel ao longo do dedo
        private const float CurlRad = 1.25f;             // rad que cada junta dobra com a mão fechada
        private const float GrabSeconds = 0.45f;         // s para fechar
        private const float OpenSeconds = 0.6f;          // s para abrir
        private const float ArmShare = 0.5f;             // peso do braço no sorteio das nuvens: o pulso é só fumaça
        private const float MinSizeM = 0.05f;            // abaixo disto (cena encolheu a mão) não solta nem desenha nada
        private static readonly float[] FingerLength = { 0.55f, 0.82f, 0.92f, 0.84f, 0.64f }; // × tamanho (polegar primeiro)
        private static readonly float[] JointShare = { 0.45f, 0.33f, 0.22f };
        private static readonly Color Smoke = new Color(0.2f, 0.15f, 0.16f, 0.6f);
        private static readonly Color SmokeEdge = new Color(0.36f, 0.27f, 0.24f, 0.4f);
        private static readonly Color Ember = new Color(1f, 0.38f, 0.08f, 0.55f);
        private static readonly Color EmberHot = new Color(1f, 0.72f, 0.25f, 0.6f);

        // Ossos: 0 = braço (pulso → palma), 1 = palma, depois 3 por dedo. a, b = pontas; r = grossura (m).
        private const int Bones = 2 + Fingers * Joints;
        private readonly Vector3[] _a = new Vector3[Bones];
        private readonly Vector3[] _b = new Vector3[Bones];
        private readonly float[] _r = new float[Bones];
        private readonly float[] _weight = new float[Bones];

        private ParticleSystem _smoke;
        private ParticleSystem _glow;
        private float _size, _baseSize;
        private bool _reaching;                           // falso: a palma segue o objeto (a cena move e escala ele)
        private Vector3 _faceWant;                        // para onde a palma quer olhar sem Reach (mundo)
        private Vector3 _faceNow;
        private bool _faceSet;                            // falso: a palma olha para a frente do objeto (segue a rotação dele)
        private Vector3 _fingersWant = Vector3.up;        // para onde os dedos apontam (mundo)
        private Vector3 _fingersNow = Vector3.up;
        private Vector3 _wrist;
        private Vector3 _from, _to;                       // palma: onde estava e para onde vai
        private Vector3 _faceFrom, _faceTo;               // para onde a palma olha
        private Transform _target;
        private float _reachT = 1f, _reachS = 1f;
        private float _curl, _curlTo, _curlSpeed = 1f;
        private float _dissolve = -1f, _dissolveS = 1f;
        private float _smokeDebt, _glowDebt;
        private float _fade;                              // 0 = inteira, 1 = desfeita
        private readonly Matrix4x4[] _skin = new Matrix4x4[Bones];          // peça de malha de cada osso (o 0, braço, não tem)
        private readonly Matrix4x4[] _knuckle = new Matrix4x4[Fingers * (Joints - 1)];
        private MaterialPropertyBlock _block;
        private Transform _body;                          // pai das peças, desfeito da escala da cena: as peças ficam em metros do mundo
        private readonly Transform[] _skinPart = new Transform[Bones];
        private readonly Transform[] _knucklePart = new Transform[Fingers * (Joints - 1)];
        private readonly Renderer[] _parts = new Renderer[Bones - 1 + Fingers * (Joints - 1)];

        // Malhas e materiais divididos por todas as mãos (cache, não estado de jogo).
        private static Mesh _capsule, _sphere;
        private static Material _skinMat, _emberMat;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        /// <summary>0 = mão aberta, 1 = fechada.</summary>
        public float Curl => _curl;
        /// <summary>0 a 1: quanto do caminho até o alvo a mão já andou.</summary>
        public float Reached => Mathf.Clamp01(_reachT / _reachS);
        /// <summary>Verdadeiro depois de Dissolve, quando a última nuvem sumiu (o objeto some no fim do quadro).</summary>
        public bool Gone { get; private set; }
        /// <summary>Falso para a mão de cena: depois de desfeita ela só para (quem criou é dono do objeto).</summary>
        public bool DestroyWhenGone = true;
        /// <summary>Onde está o meio da palma agora (mundo).</summary>
        public Vector3 Palm { get; private set; }

        /// <summary>Cria a mão em at (pulso, local de parent), com size metros da base da palma à ponta do dedo do meio.</summary>
        public static SmokeHand Create(Transform parent, Vector3 at, float size = 4f)
        {
            var go = new GameObject("SmokeHand");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var hand = go.AddComponent<SmokeHand>();
            hand.Build(Mathf.Max(0.5f, size));
            return hand;
        }

        private void Build(float size)
        {
            _size = _baseSize = size;
            _wrist = transform.position;
            _faceWant = _faceNow = transform.forward;
            // Parada: palma levantada acima do pulso, olhando para a frente do objeto.
            _from = _to = _wrist + Vector3.up * size * 0.9f;
            _faceFrom = _faceTo = transform.forward;
            Palm = _from;
            _smoke = System("HandSmoke", 320, Fx.Look.Puff, true, false, 0f, 1f);
            _glow = System("HandEmbers", 120, Fx.Look.Dot, false, true, 1f, 1.6f);
            // Brasa por cima da fumaça: parece luz vindo de dentro.
            _glow.GetComponent<ParticleSystemRenderer>().sortingFudge = -50f;
            _block = new MaterialPropertyBlock();
            Materials();
            _body = new GameObject("HandBody").transform;
            _body.SetParent(transform, false);
            var n = 0;
            for (var i = 1; i < Bones; i++) _skinPart[i] = Part(i == 1 ? "Palm" : "Bone" + i, i == 1 ? _sphere : _capsule, _skinMat, ref n);
            for (var k = 0; k < _knucklePart.Length; k++) _knucklePart[k] = Part("Knuckle" + k, _sphere, _emberMat, ref n);
        }

        private Transform Part(string name, Mesh mesh, Material material, ref int n)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_body, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _parts[n++] = r;
            return go.transform;
        }

        private static void Materials()
        {
            if (_skinMat != null) return;
            _capsule = Steal(PrimitiveType.Capsule);
            _sphere = Steal(PrimitiveType.Sphere);
            var shader = Resources.Load<Shader>("Shaders/SmokeLimb");
            _skinMat = new Material(shader) { name = "MaoDeFumaca", hideFlags = HideFlags.DontSave };
            _emberMat = new Material(shader) { name = "MaoDeFumacaBrasa", hideFlags = HideFlags.DontSave };
            _emberMat.SetFloat("_Ember", 1f);
            _emberMat.SetFloat("_Mask", 15f); // brasa escreve alfa: o brilho de tela acende ela
            _emberMat.renderQueue = _skinMat.renderQueue + 1;
        }

        // Pega a malha pronta do Unity e joga fora o objeto (com colisor) que veio junto.
        private static Mesh Steal(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return mesh;
        }

        private ParticleSystem System(string name, int max, Fx.Look look, bool lit, bool glow, float additive, float boost)
        {
            var ps = Fx.NewSystem(name, transform, Vector3.zero, max);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fx.Fade(1f, 0.12f, 0.5f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.4f, 1f), new Keyframe(1f, 1.25f)));
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            Fx.Style(ps, look, lit, glow, Fx.NoGround, additive, boost);
            ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 2f; // mão gigante na tela inteira
            ps.Play();
            return ps;
        }

        /// <summary>Estica a mão até target em seconds (segue o alvo se ele andar). A palma fica de frente para ele.</summary>
        public void Reach(Transform target, float seconds)
        {
            _target = target;
            if (target != null) Reach(target.position, seconds);
        }

        /// <summary>Estica a mão até um ponto do mundo em seconds.</summary>
        public void Reach(Vector3 point, float seconds)
        {
            _from = Palm;
            _faceFrom = _faceNow;
            _reaching = true;
            _reachT = 0f;
            _reachS = Mathf.Max(0.05f, seconds);
            Aim(point);
        }

        // A palma para um pouco antes do alvo: os dedos fechados é que abraçam ele.
        private void Aim(Vector3 point)
        {
            var dir = point - _wrist;
            var face = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            _faceTo = face;
            _to = point - face * _size * 0.35f;
        }

        /// <summary>Sem Reach: vira a palma devagar para dir (mundo), por exemplo a direção em que a cena empurra a mão.</summary>
        public void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude > 0.0001f) { _faceWant = dir.normalized; _faceSet = true; }
        }

        /// <summary>Sem Reach: dedos apontando para fingers e palma virada para palm (mundo). Mão que avança por cima: Point(direção, para baixo).</summary>
        public void Point(Vector3 fingers, Vector3 palm)
        {
            if (fingers.sqrMagnitude > 0.0001f) _fingersWant = fingers.normalized;
            Face(palm);
        }

        /// <summary>Fecha a mão (agarra).</summary>
        public void Grab() { _curlTo = 1f; _curlSpeed = 1f / GrabSeconds; }

        /// <summary>Abre a mão.</summary>
        public void Open() { _curlTo = 0f; _curlSpeed = 1f / OpenSeconds; }

        /// <summary>Desfaz a mão em seconds: para de soltar fumaça, as nuvens se espalham e a brasa apaga. Depois some.</summary>
        public void Dissolve(float seconds = 1.5f)
        {
            if (_dissolve >= 0f) return;
            _dissolve = 0f;
            _dissolveS = Mathf.Max(0.1f, seconds);
        }

        private void Update()
        {
            if (Gone) return;
            if (Fx.Hold(_smoke) | Fx.Hold(_glow)) return;
            var dt = Time.deltaTime;
            _wrist = transform.position;
            _size = _baseSize * Mathf.Abs(transform.lossyScale.x);
            Vector3 face;
            if (_reaching)
            {
                if (_target != null && _reachT < _reachS) Aim(_target.position);
                _reachT = Mathf.Min(_reachS, _reachT + dt);
                var k = Mathf.SmoothStep(0f, 1f, Reached);
                Palm = Vector3.Lerp(_from, _to, k);
                face = Vector3.Slerp(_faceFrom, _faceTo, k);
            }
            else
            {
                // Mão de cena: a palma fica acima do pulso do objeto e vira para onde pedirem.
                if (!_faceSet) _faceWant = transform.forward;
                Palm = transform.TransformPoint(Vector3.up * _baseSize * 0.9f);
                face = Vector3.Slerp(_faceNow, _faceWant, Mathf.Clamp01(dt * 3f));
                _fingersNow = Vector3.Slerp(_fingersNow, _fingersWant, Mathf.Clamp01(dt * 3f));
            }
            _faceNow = face;
            _curl = Mathf.MoveTowards(_curl, _curlTo, _curlSpeed * dt);
            Pose(Palm, face.sqrMagnitude > 0.001f ? face.normalized : Vector3.forward);

            var fade = 1f;
            if (_dissolve >= 0f)
            {
                _dissolve += dt;
                fade = 1f - Mathf.Clamp01(_dissolve / _dissolveS);
                _fade = 1f - fade;
                if (_dissolve >= _dissolveS + SmokeLifeS * 1.6f)
                {
                    Gone = true;
                    _body.gameObject.SetActive(false);
                    if (DestroyWhenGone) Destroy(gameObject);
                    return;
                }
            }
            Dress();
            if (_size < MinSizeM) return; // encolhida pela cena: nada a soltar
            var q = Mathf.Max(0.5f, Fx.RateScale);
            _smokeDebt += SmokePerSecond * q * fade * dt;
            _glowDebt += GlowPerSecond * q * fade * dt;
            EmitSmoke(1f - fade);
            EmitGlow();
        }

        // Põe as peças onde os ossos estão. Sem Update na pausa, elas ficam paradas (não somem).
        private void Dress()
        {
            var show = _size >= MinSizeM && _fade < 1f;
            if (_body.gameObject.activeSelf != show) _body.gameObject.SetActive(show);
            if (!show) return;
            // Desfaz a escala que a cena põe no objeto: as matrizes já estão em metros do mundo.
            var lossy = transform.lossyScale;
            _body.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _body.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
            _body.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            for (var i = 1; i < Bones; i++) Place(_skinPart[i], _skin[i]);
            for (var k = 0; k < _knuckle.Length; k++) Place(_knucklePart[k], _knuckle[k]);
            _block.SetFloat(FadeId, _fade);
            foreach (var r in _parts) r.SetPropertyBlock(_block);
        }

        private static void Place(Transform t, Matrix4x4 m)
        {
            t.SetPositionAndRotation(m.GetPosition(), m.rotation);
            t.localScale = m.lossyScale;
        }

        // Monta os ossos: palma de frente para face, dedos para "cima" da mão, dobrando para dentro com Curl.
        private void Pose(Vector3 palm, Vector3 face)
        {
            var up = Vector3.ProjectOnPlane(_reaching ? Vector3.up : _fingersNow, face);
            if (up.sqrMagnitude < 0.01f) up = Vector3.ProjectOnPlane(transform.up, face);
            up.Normalize();
            var right = Vector3.Cross(up, face).normalized;
            var s = _size;
            var palmH = s * 0.4f;
            Set(0, _wrist, palm - up * palmH * 0.5f, s * 0.16f, ArmShare * s);
            Set(1, palm - up * palmH * 0.3f, palm + up * palmH * 0.3f, s * 0.2f, 0.28f * s);
            // Palma: ovo achatado de frente para face, um pouco mais larga em cima (onde nascem os dedos).
            var thin = 1f - _fade * 0.6f;
            _skin[1] = Matrix4x4.TRS(palm + up * s * 0.02f, Quaternion.LookRotation(face, up),
                new Vector3(s * 0.52f * thin, s * 0.5f * thin, s * 0.15f * thin));
            var t = Time.time;
            for (var f = 0; f < Fingers; f++)
            {
                var thumb = f == 0;
                // Base: polegar do lado e mais embaixo; os outros quatro em leque na borda de cima da palma.
                var side = thumb ? 1.1f : 0.825f - (f - 1) * 0.55f;
                var start = palm + right * side * s * 0.2f + up * (thumb ? -s * 0.06f : s * 0.19f);
                // Dedos em leque (aberta) e juntos (fechada); o polegar sai de lado, para fora e para cima.
                // Ângulo negativo em volta de face gira para +right (lado do indicador e do polegar).
                var spread = thumb ? -0.95f * (1f - _curl * 0.5f) : (f - 2.5f) * 0.34f * (1f - _curl * 0.8f);
                var dir = (Quaternion.AngleAxis(spread * Mathf.Rad2Deg, face) * up).normalized;
                var bend = Vector3.Cross(face, dir).normalized; // eixo da dobra (perto de "direita")
                var len = FingerLength[f] * s * 0.62f;
                // Mexe um pouco sozinho: fumaça viva, não estátua.
                var wiggle = 0.08f * Mathf.Sin(t * 2.3f + f * 1.7f);
                var a = 0f;
                var p = start;
                for (var j = 0; j < Joints; j++)
                {
                    a += (_curl * CurlRad * (thumb ? 0.7f : 1f)) + wiggle;
                    var d = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, bend) * dir;
                    var q = p + d * len * JointShare[j];
                    var thick = s * (thumb ? 0.078f : 0.066f) * (1f - j * 0.1f);
                    Set(2 + f * Joints + j, p, q, thick, len * JointShare[j]);
                    _skin[2 + f * Joints + j] = Segment(p, q, thick * thin);
                    // Nó do dedo: anel de brasa onde um gomo encontra o outro.
                    if (j > 0) _knuckle[f * (Joints - 1) + j - 1] = Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, d),
                        new Vector3(2f * thick * KnuckleRing * thin, 2f * thick * KnuckleWidth * thin, 2f * thick * KnuckleRing * thin));
                    p = q;
                }
            }
        }

        // Cápsula do Unity (altura 2, raio 0,5) esticada de a até b, com as pontas redondas passando r de cada lado.
        private static Matrix4x4 Segment(Vector3 a, Vector3 b, float r)
        {
            var axis = b - a;
            var len = axis.magnitude;
            var rot = len > 0.0001f ? Quaternion.FromToRotation(Vector3.up, axis / len) : Quaternion.identity;
            return Matrix4x4.TRS((a + b) * 0.5f, rot, new Vector3(2f * r, (len + 2f * r) * 0.5f, 2f * r));
        }

        private void Set(int i, Vector3 a, Vector3 b, float r, float weight)
        {
            _a[i] = a; _b[i] = b; _r[i] = r; _weight[i] = weight;
        }

        private int PickBone()
        {
            var total = 0f;
            for (var i = 0; i < Bones; i++) total += _weight[i];
            var x = Random.value * total;
            for (var i = 0; i < Bones; i++)
            {
                x -= _weight[i];
                if (x <= 0f) return i;
            }
            return Bones - 1;
        }

        private void EmitSmoke(float scatter)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            while (_smokeDebt >= 1f)
            {
                _smokeDebt -= 1f;
                var i = PickBone();
                var along = Random.value;
                var at = Vector3.Lerp(_a[i], _b[i], along) + Random.insideUnitSphere * _r[i] * 0.6f;
                // Desfazendo: as nuvens saem para fora e para cima, cada vez mais rápido.
                var away = (at - Palm).normalized * (0.08f + scatter * 3f) * _size * 0.3f + Vector3.up * scatter * _size * 0.4f;
                p.position = at;
                p.velocity = Random.insideUnitSphere * _size * 0.04f + away + Vector3.up * _size * 0.03f;
                // Nuvem só um pouco maior que o osso: o contorno do dedo fica nítido contra o céu.
                p.startSize = _r[i] * AuraSize * Random.Range(0.8f, 1.2f) * (i == 0 ? 1.4f : 1f);
                p.startLifetime = SmokeLifeS * Random.Range(0.8f, 1.2f) * (1f + scatter);
                var c = Color.Lerp(Smoke, SmokeEdge, Random.value * 0.6f);
                // Pulso: a fumaça vai sumindo para longe da mão (o braço não termina num corte).
                if (i == 0) c.a *= along;
                p.startColor = c;
                p.rotation = Random.Range(0f, 360f);
                _smoke.Emit(p, 1);
            }
        }

        private void EmitGlow()
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            while (_glowDebt >= 1f)
            {
                _glowDebt -= 1f;
                var i = PickBone();
                if (i == 0 && Random.value < 0.6f) i = 1; // pouca brasa no braço: o brilho fica na mão
                var at = Vector3.Lerp(_a[i], _b[i], Random.value) + Random.insideUnitSphere * _r[i] * 0.2f;
                p.position = at;
                p.velocity = Vector3.up * _size * 0.05f;
                // Veio de brasa por dentro (grande, fraco) e faísca (pequena, forte).
                var spark = Random.value < 0.35f;
                p.startSize = spark ? _r[i] * 0.35f : _r[i] * 1.3f;
                p.startLifetime = spark ? 0.7f : 0.3f;
                p.startColor = spark ? EmberHot : Ember;
                p.rotation = 0f;
                _glow.Emit(p, 1);
            }
        }
    }
}
