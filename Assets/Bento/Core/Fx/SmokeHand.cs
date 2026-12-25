using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Mão gigante de fumaça (Rei Magma, cena do montanha-5): palma e cinco dedos feitos de nuvens escuras soltas ao
    /// longo de ossos animados, com brasa acesa por dentro. Estica até um alvo (Reach), fecha (Grab), abre (Open) e
    /// se desfaz (Dissolve). Nasce em at, que é o pulso (de onde sai o braço de fumaça).
    /// </summary>
    public sealed class SmokeHand : MonoBehaviour
    {
        private const int Fingers = 5;
        private const int Joints = 3;                    // segmentos por dedo
        private const float SmokePerSecond = 320f;       // nuvens por segundo na mão inteira (qualidade 3)
        private const float GlowPerSecond = 55f;         // brilhos de brasa por segundo
        private const float SmokeLifeS = 0.4f;           // s de vida de cada nuvem (curta: o dedo fica nítido)
        private const float CurlRad = 1.25f;             // rad que cada junta dobra com a mão fechada
        private const float GrabSeconds = 0.45f;         // s para fechar
        private const float OpenSeconds = 0.6f;          // s para abrir
        private const float ArmShare = 0.12f;
        private const float MinSizeM = 0.05f;            // abaixo disto (cena encolheu a mão) não solta nada            // fração das nuvens que vão para o braço
        private static readonly float[] FingerLength = { 0.55f, 0.82f, 0.92f, 0.84f, 0.64f }; // × tamanho (polegar primeiro)
        private static readonly float[] JointShare = { 0.45f, 0.33f, 0.22f };
        private static readonly Color Smoke = new Color(0.17f, 0.13f, 0.14f, 0.9f);
        private static readonly Color SmokeEdge = new Color(0.32f, 0.24f, 0.22f, 0.8f);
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
            if (dir.sqrMagnitude > 0.0001f) _faceWant = dir.normalized;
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
                if (_dissolve >= _dissolveS + SmokeLifeS * 1.6f)
                {
                    Gone = true;
                    if (DestroyWhenGone) Destroy(gameObject);
                    return;
                }
            }
            if (_size < MinSizeM) return; // encolhida pela cena: nada a soltar
            var q = Mathf.Max(0.5f, Fx.RateScale);
            _smokeDebt += SmokePerSecond * q * fade * dt;
            _glowDebt += GlowPerSecond * q * fade * dt;
            EmitSmoke(1f - fade);
            EmitGlow();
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
            var t = Time.time;
            for (var f = 0; f < Fingers; f++)
            {
                var thumb = f == 0;
                // Base: polegar do lado e mais embaixo; os outros quatro em leque na borda de cima da palma.
                var side = thumb ? 1.15f : 0.75f - (f - 1) * 0.5f;
                var start = palm + right * side * s * 0.2f + up * (thumb ? -palmH * 0.15f : palmH * 0.45f);
                // Dedos em leque (aberta) e juntos (fechada); o polegar sai de lado.
                var spread = thumb ? 1.1f : (f - 2.5f) * -0.26f * (1f - _curl * 0.75f);
                var dir = (Quaternion.AngleAxis(spread * Mathf.Rad2Deg, face) * up).normalized;
                var bend = Vector3.Cross(face, dir).normalized; // eixo da dobra (perto de "direita")
                var len = FingerLength[f] * s * 0.72f;
                // Mexe um pouco sozinho: fumaça viva, não estátua.
                var wiggle = 0.08f * Mathf.Sin(t * 2.3f + f * 1.7f);
                var a = 0f;
                var p = start;
                for (var j = 0; j < Joints; j++)
                {
                    a += (_curl * CurlRad * (thumb ? 0.7f : 1f)) + wiggle;
                    var d = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, bend) * dir;
                    var q = p + d * len * JointShare[j];
                    var thick = s * (thumb ? 0.095f : 0.085f) * (1f - j * 0.12f);
                    Set(2 + f * Joints + j, p, q, thick, len * JointShare[j]);
                    p = q;
                }
            }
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
                var at = Vector3.Lerp(_a[i], _b[i], Random.value) + Random.insideUnitSphere * _r[i] * 0.25f;
                // Desfazendo: as nuvens saem para fora e para cima, cada vez mais rápido.
                var away = (at - Palm).normalized * (0.08f + scatter * 3f) * _size * 0.3f + Vector3.up * scatter * _size * 0.4f;
                p.position = at;
                p.velocity = Random.insideUnitSphere * _size * 0.04f + away + Vector3.up * _size * 0.03f;
                // Nuvem só um pouco maior que o osso: o contorno do dedo fica nítido contra o céu.
                p.startSize = _r[i] * Random.Range(1.35f, 1.7f);
                p.startLifetime = SmokeLifeS * Random.Range(0.8f, 1.2f) * (1f + scatter);
                p.startColor = Color.Lerp(Smoke, SmokeEdge, Random.value * 0.6f);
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
