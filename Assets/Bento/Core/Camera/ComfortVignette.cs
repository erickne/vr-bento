using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Vinheta de conforto do óculos: um anel escuro colado na frente dos olhos que fecha as bordas da visão
    /// enquanto a criança anda ou gira, e some parada. Malha simples, sem pós-processamento.
    /// </summary>
    public sealed class ComfortVignette : MonoBehaviour
    {
        private const float FullSpeed = 4f;          // m/s: a partir disso a vinheta fica no máximo
        private const float FullTurn = 90f;          // graus/s do corpo: idem para giro
        private const float SmoothSeconds = 0.2f;    // s para abrir ou fechar
        private const float OpenDegrees = 65f;       // borda interna aberta: fora do campo de visão
        private const float ClosedDegrees = 32f;     // borda interna no máximo (graus a partir do centro)
        private const float FeatherRatio = 1.5f;     // a borda vai de transparente a escura entre 1 e 1,5 do raio
        private const float OuterRatio = 40f;        // o anel cobre até bem fora da visão
        private const float DarkAlpha = 0.92f;
        private const float NearFactor = 1.2f;       // distância do anel em múltiplos do plano próximo
        private const float HiddenBelow = 0.01f;     // abaixo disso nem desenha
        private const float TeleportSpeed = 30f;     // m/s: mais que isso é teleporte, não andar
        private const float TurnHoldSeconds = 0.3f;  // s: o giro em degraus dura um quadro; a vinheta segura um pouco
        private const int Segments = 48;
        private const int OverlayQueue = 4002;      // depois da seta do guia e do painel do óculos

        private static Mesh _mesh;
        private static Material _material;

        private GameContext _game;
        private Transform _body;      // pivô do corpo: o giro da cabeça pelo sensor não conta
        private MeshRenderer _renderer;
        private float _distance;
        private float _lastYaw;
        private float _velocity;
        private float _turnHold;

        /// <summary>0 = aberta (nada escuro), 1 = fechada ao máximo.</summary>
        public float Closure { get; private set; }
        /// <summary>Verdadeiro quando o anel está sendo desenhado.</summary>
        public bool Drawn => _renderer != null && _renderer.enabled;
        /// <summary>Ângulo, a partir do centro da visão, onde começa o escuro.</summary>
        public float InnerDegrees => Mathf.Lerp(OpenDegrees, ClosedDegrees, Closure);

        /// <summary>Cria a vinheta como filha da câmera; body é o pivô que gira com o corpo.</summary>
        public static ComfortVignette Create(GameContext game, Camera camera, Transform body)
        {
            var go = new GameObject("ComfortVignette");
            go.transform.SetParent(camera.transform, false);
            var v = go.AddComponent<ComfortVignette>();
            v._game = game;
            v._body = body;
            v._distance = camera.nearClipPlane * NearFactor;
            go.transform.localPosition = new Vector3(0f, 0f, v._distance);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh();
            v._renderer = go.AddComponent<MeshRenderer>();
            v._renderer.sharedMaterial = RingMaterial();
            v._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v._renderer.receiveShadows = false;
            v._lastYaw = body != null ? body.eulerAngles.y : 0f;
            v.Apply();
            return v;
        }

        /// <summary>Quanto fechar (0 a 1) para esta velocidade horizontal (m/s) e este giro (graus/s).</summary>
        public static float TargetClosure(float horizontalSpeed, float turnDegreesPerSecond) =>
            Mathf.Clamp01(Mathf.Max(horizontalSpeed / FullSpeed, Mathf.Abs(turnDegreesPerSecond) / FullTurn));

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f) return;
            var speed = 0f;
            var player = _game?.Player;
            if (player != null)
            {
                var v = player.Velocity;
                speed = new Vector2(v.x, v.z).magnitude;
                if (speed > TeleportSpeed) speed = 0f;
            }
            var turn = 0f;
            if (_body != null)
            {
                var yaw = _body.eulerAngles.y;
                turn = Mathf.DeltaAngle(_lastYaw, yaw) / dt;
                _lastYaw = yaw;
            }
            // Um degrau de giro acontece num quadro só: segura o pedido de fechar por um instante.
            _turnHold = Mathf.Abs(turn) >= FullTurn ? TurnHoldSeconds : Mathf.Max(0f, _turnHold - dt);
            if (_turnHold > 0f) turn = Mathf.Max(Mathf.Abs(turn), FullTurn);
            Closure = Mathf.Clamp01(Mathf.SmoothDamp(Closure, TargetClosure(speed, turn), ref _velocity, SmoothSeconds));
            Apply();
        }

        private void Apply()
        {
            _renderer.enabled = Closure > HiddenBelow;
            var radius = _distance * Mathf.Tan(InnerDegrees * Mathf.Deg2Rad);
            transform.localScale = new Vector3(radius, radius, 1f);
        }

        // Anel de raio interno 1: transparente no raio 1, escuro de FeatherRatio até OuterRatio.
        private static Mesh RingMesh()
        {
            if (_mesh != null) return _mesh;
            var radii = new[] { 1f, FeatherRatio, OuterRatio };
            var alphas = new[] { 0f, DarkAlpha, DarkAlpha };
            var verts = new Vector3[Segments * 3];
            var colors = new Color[verts.Length];
            for (var i = 0; i < Segments; i++)
            {
                var a = i * Mathf.PI * 2f / Segments;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (var r = 0; r < 3; r++)
                {
                    verts[r * Segments + i] = dir * radii[r];
                    colors[r * Segments + i] = new Color(0f, 0f, 0f, alphas[r]);
                }
            }
            var tris = new int[Segments * 2 * 6];
            var t = 0;
            for (var r = 0; r < 2; r++)
            {
                for (var i = 0; i < Segments; i++)
                {
                    var j = (i + 1) % Segments;
                    int a0 = r * Segments + i, a1 = r * Segments + j, b0 = (r + 1) * Segments + i, b1 = (r + 1) * Segments + j;
                    tris[t++] = a0; tris[t++] = b0; tris[t++] = a1;
                    tris[t++] = a1; tris[t++] = b0; tris[t++] = b1;
                }
            }
            _mesh = new Mesh { name = "ComfortRing", vertices = verts, colors = colors, triangles = tris };
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * OuterRatio * 2f);
            return _mesh;
        }

        private static Material RingMaterial()
        {
            if (_material != null) return _material;
            // Sprites/Default está sempre no build, pinta pelo vértice e não tem culling (vale para os dois lados).
            var shader = Shader.Find("Sprites/Default");
            _material = shader != null ? new Material(shader) : new Material(Art.Paint(Color.black));
            _material.name = "ComfortVignette";
            _material.renderQueue = OverlayQueue;
            return _material;
        }
    }
}
