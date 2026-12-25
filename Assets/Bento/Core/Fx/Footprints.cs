using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Pegadas e riscos de derrapada que somem (cartão 110): anel de até 64 quadrados numa malha só, com um material só
    /// (o do kit de efeitos, sem luz) e nenhuma alocação por quadro. A marca mais velha cede lugar à nova; o desbotar é no alfa do vértice.
    /// </summary>
    public sealed class Footprints
    {
        /// <summary>Quadrados que a malha comporta (o teto no gráfico completo).</summary>
        public const int Capacity = 64;
        private const float LiftM = 0.035f;       // m acima do chão (o material não escreve profundidade: só evita brigar com o terreno)
        private const float HoldShare = 0.3f;     // fração da vida em que a marca fica inteira antes de desbotar
        private static readonly int[] CapByQuality = { 0, 20, 40, Capacity };

        private readonly Mesh _mesh;
        private readonly GameObject _go;
        private readonly Vector3[] _pos = new Vector3[Capacity * 4];
        private readonly Color32[] _col = new Color32[Capacity * 4];
        private readonly Vector4[] _uv = new Vector4[Capacity * 4];
        private readonly float[] _born = new float[Capacity];
        private readonly float[] _life = new float[Capacity];     // 0 = quadrado livre
        private readonly float[] _alpha = new float[Capacity];
        private readonly Color32[] _tint = new Color32[Capacity];
        private int _next;
        private bool _dirty;

        /// <summary>Quantos quadrados cabem agora, pela qualidade dos efeitos (0 a 3): 0, 20, 40 e 64.</summary>
        public static int CapFor(int quality) => CapByQuality[Mathf.Clamp(quality, 0, 3)];

        /// <summary>Marcas vivas agora.</summary>
        public int Alive { get; private set; }
        /// <summary>Quantas marcas já foram postas desde o começo (os testes contam).</summary>
        public int Placed { get; private set; }
        /// <summary>A malha única (para medir).</summary>
        public Mesh Mesh => _mesh;

        /// <summary>Cria o objeto das marcas sob parent (na origem do mundo: os vértices já estão em coordenadas do mundo).</summary>
        public Footprints(Transform parent)
        {
            _go = new GameObject("Footprints", typeof(MeshFilter), typeof(MeshRenderer));
            if (parent != null) _go.transform.SetParent(parent, false);
            _go.transform.position = Vector3.zero;
            _mesh = new Mesh { name = "Footprints" };
            _mesh.MarkDynamic();
            _mesh.indexFormat = IndexFormat.UInt16;
            _mesh.SetVertices(_pos);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_col);
            var tris = new int[Capacity * 6];
            for (var i = 0; i < Capacity; i++)
            {
                var v = i * 4;
                tris[i * 6] = v; tris[i * 6 + 1] = v + 1; tris[i * 6 + 2] = v + 2;
                tris[i * 6 + 3] = v; tris[i * 6 + 4] = v + 2; tris[i * 6 + 5] = v + 3;
            }
            _mesh.SetTriangles(tris, 0);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            _go.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var r = _go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Fx.Material(false, false);   // sem luz: a marca é uma sombra de cor firme, não clareia no sol
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>
        /// Põe uma marca no chão em point (normal do chão em normal), virada para yaw (graus), com width x length (m).
        /// skid usa os dois riscos em vez da bota. Devolve falso se a qualidade não deixa marcar.
        /// </summary>
        public bool Add(Vector3 point, Vector3 normal, float yaw, float width, float length, Color color, float alpha, float seconds, bool skid, float now)
        {
            var cap = CapFor(Fx.Quality);
            if (cap <= 0 || alpha <= 0.01f || seconds <= 0.1f) return false;
            if (_next >= cap) _next = 0;
            var i = _next++;
            normal = normal.sqrMagnitude < 0.5f ? Vector3.up : normal.normalized;
            var fwd = Vector3.ProjectOnPlane(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, normal);
            fwd = fwd.sqrMagnitude < 0.0001f ? Vector3.forward : fwd.normalized;
            var right = Vector3.Cross(normal, fwd).normalized;
            var c = point + normal * LiftM;
            var hw = right * (width * 0.5f); var hl = fwd * (length * 0.5f);
            var v = i * 4;
            _pos[v] = c - hw - hl; _pos[v + 1] = c - hw + hl; _pos[v + 2] = c + hw + hl; _pos[v + 3] = c + hw - hl;
            var tile = skid ? FxTextures.Skid : FxTextures.Foot;
            const float inset = 0.004f;
            var u0 = tile % FxTextures.Tiles / (float)FxTextures.Tiles + inset;
            var v0 = (FxTextures.Tiles - 1 - tile / FxTextures.Tiles) / (float)FxTextures.Tiles + inset;
            var span = 1f / FxTextures.Tiles - inset * 2f;
            _uv[v] = new Vector4(u0, v0, 0f, 0f); _uv[v + 1] = new Vector4(u0, v0 + span, 0f, 0f);
            _uv[v + 2] = new Vector4(u0 + span, v0 + span, 0f, 0f); _uv[v + 3] = new Vector4(u0 + span, v0, 0f, 0f);
            _tint[i] = color;
            _alpha[i] = Mathf.Clamp01(alpha);
            _born[i] = now;
            _life[i] = seconds;
            Placed++;
            Paint(i, 1f);
            _dirty = true;
            Recount();
            return true;
        }

        /// <summary>Faz as marcas desbotarem; chamar uma vez por quadro. Só reenvia a malha se algo mudou.</summary>
        public void Tick(float now)
        {
            var cap = CapFor(Fx.Quality);
            var any = false;
            for (var i = 0; i < Capacity; i++)
            {
                if (_life[i] <= 0f) continue;
                var t = (now - _born[i]) / _life[i];
                if (t >= 1f || i >= cap) { Kill(i); continue; }
                any = true;
                // Inteira por um tempo e depois desbota até sumir (curva suave).
                var fade = t < HoldShare ? 1f : 1f - Mathf.Pow((t - HoldShare) / (1f - HoldShare), 1.5f);
                Paint(i, fade);
            }
            if (any || _dirty) Upload();
            Recount();
        }

        /// <summary>Apaga todas as marcas (outra fase).</summary>
        public void Clear()
        {
            for (var i = 0; i < Capacity; i++) if (_life[i] > 0f) Kill(i);
            _next = 0;
            Upload();
            Recount();
        }

        /// <summary>Some com o objeto (a raiz dos efeitos morre junto, a malha não).</summary>
        public void Destroy()
        {
            if (_go != null) Object.Destroy(_go);
            if (_mesh != null) Object.Destroy(_mesh);
        }

        private void Paint(int i, float fade)
        {
            var t = _tint[i];
            var a = (byte)Mathf.RoundToInt(255f * _alpha[i] * Mathf.Clamp01(fade));
            var c = new Color32(t.r, t.g, t.b, a);
            var v = i * 4;
            _col[v] = c; _col[v + 1] = c; _col[v + 2] = c; _col[v + 3] = c;
            _dirty = true;
        }

        private void Kill(int i)
        {
            _life[i] = 0f;
            var v = i * 4;
            for (var k = 0; k < 4; k++) { _pos[v + k] = Vector3.zero; _col[v + k] = default; }
            _dirty = true;
        }

        private void Upload()
        {
            _mesh.SetVertices(_pos);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_col);
            _dirty = false;
        }

        private void Recount()
        {
            var n = 0;
            for (var i = 0; i < Capacity; i++) if (_life[i] > 0f) n++;
            Alive = n;
        }
    }
}
