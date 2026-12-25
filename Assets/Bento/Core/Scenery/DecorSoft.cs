using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Desenho novo dos enfeites de primitivos do DecorProps (cartão 98, terceira volta): cerca, placa, bandeirola,
    /// casinha, barraca, lampião, pote, estátua e cogumelos com formas macias e vida. O enfeite de antes continua
    /// montado (é dele o colisor) e só fica escondido no nível cheio; aqui se monta o desenho novo num filho, com
    /// os materiais das partes de antes (nenhum material novo) e nas mesmas medidas, para caber no colisor.
    /// </summary>
    public static class DecorSoft
    {
        /// <summary>Nomes das raízes (sem o arroba) que têm desenho novo.</summary>
        public static readonly string[] Names =
            { "fence", "signpost", "pennant", "hut", "stall", "lamp", "pot", "statue", "mushring", "glowshroom" };

        private const int LowSides = 8;              // lados das peças de torno finas (poste, pé de cogumelo)
        private const int BallSides = 12;            // lados das bolas (fruta, cabeça): menos que isto e o contorno vira polígono
        private const int PotSides = 14;
        private const float ShingleLiftM = 0.03f;    // quanto a ponta de baixo de cada telha levanta
        private const float ShingleDark = 0.84f;     // tom das fileiras de telha alternadas
        private const float SignBoardH = 0.15f;      // altura da placa pendurada, na unidade do enfeite (x 2,1 no mundo)
        private const float SignBoardDrop = 0.085f;  // do braço até o meio da placa: a ponta de baixo fica a 0,62 (1,3 m no mundo)
        private const float AwningDropM = 0.05f;     // quanto o toldo da barraca cai de trás para a frente (quase reto)
        private const float ClothWaveM = 0.045f;     // onda de bandeirola e toldo, na ponta solta
        private const float SignSwingDeg = 7f;       // balanço da placa pendurada
        private const float LanternSwingDeg = 5f;
        private const float ShroomSwayM = 0.02f;     // quanto o cogumelo balança no topo

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// <summary>Verdadeiro se a raiz com este nome tem desenho novo.</summary>
        public static bool Has(string rootName) => System.Array.IndexOf(Names, rootName) >= 0;

        /// <summary>
        /// Monta o desenho novo em into (filho da raiz do enfeite, mesma escala). old são as partes desenhadas de
        /// antes, na ordem em que o DecorProps as cria: delas saem os materiais e, nos cogumelos, os lugares.
        /// Falso (e nada montado) se as partes de antes não são as esperadas.
        /// </summary>
        public static bool Build(string name, Transform into, IReadOnlyList<MeshRenderer> old, int variant)
        {
            Material M(int i) => old[i].sharedMaterial;
            var odd = (variant & 1) == 1;
            switch (name)
            {
                case "fence":
                {
                    if (old.Count < 5) return false;
                    // Mourões roliços de alturas diferentes e duas travessas um pouco tortas, como cerca feita à mão.
                    for (var i = 0; i < 3; i++)
                    {
                        var tall = 0.62f + ((i + variant) % 3) * 0.03f;
                        Put(Post(0.05f, tall), into, new Vector3(-0.45f + i * 0.45f, 0f, 0f), M(0));
                    }
                    Put(RoundMesh.SoftBox(new Vector3(1f, 0.08f, 0.05f), 0.02f, 1), into, new Vector3(0f, 0.22f, 0f), M(3), Quaternion.Euler(0f, 0f, odd ? 1.5f : -1.5f));
                    Put(RoundMesh.SoftBox(new Vector3(1f, 0.08f, 0.05f), 0.02f, 1), into, new Vector3(0f, 0.45f, 0f), M(3), Quaternion.Euler(0f, 0f, odd ? -2f : 2f));
                    Art.Merge(into, "decor-fence-" + (variant % 6));
                    return true;
                }
                case "signpost":
                {
                    if (old.Count < 3) return false;
                    // Poste com braço e a placa pendurada balançando (sem letras: uma flor pintada).
                    Put(Post(0.045f, 0.86f), into, Vector3.zero, M(0));
                    Put(RoundMesh.SoftBox(new Vector3(0.5f, 0.05f, 0.05f), 0.02f, 1), into, new Vector3(0.16f, 0.8f, 0f), M(0));
                    var hang = DecorProps.Pivot(into, new Vector3(0.16f, 0.78f, 0f));
                    // Placa baixa e curta: com o enfeite no tamanho médio a ponta de baixo fica acima da cabeça do robô (1,2 m).
                    Put(RoundMesh.SoftBox(new Vector3(0.44f, SignBoardH, 0.05f), 0.03f, 2), hang, new Vector3(0f, -SignBoardDrop, 0f), M(1));
                    Put(Ball(), hang, new Vector3(0f, -SignBoardDrop, -0.03f), M(2), null, new Vector3(0.1f, 0.1f, 0.03f));
                    DecorProps.Move(hang, SceneryMotion.Kind.Sway, SignSwingDeg, 0.45f, Vector3.right);
                    return true;
                }
                case "pennant":
                {
                    if (old.Count < 2) return false;
                    Put(Post(0.028f, 1.02f), into, Vector3.zero, M(0));
                    // Pano preso no mastro e solto para o lado de z, como a bandeirola de antes.
                    var cloth = Put(RoundMesh.Cloth(0.46f, 0.2f, 6, 2), into, new Vector3(0f, 0.86f, 0.02f), M(1), Quaternion.Euler(0f, -90f, 0f));
                    Vida.Mark(cloth.gameObject, Vida.Kind.Cloth, ClothWaveM);
                    return true;
                }
                case "hut":
                {
                    if (old.Count < 4) return false;
                    Put(RoundMesh.SoftBox(new Vector3(0.8f, 0.5f, 0.6f), 0.05f), into, new Vector3(0f, 0.25f, 0f), M(0));
                    // Telhado de telhas com beiral, cumeeira ao longo de x e no mesmo alto do telhado de antes.
                    Put(Shingles(ScenerySolid.HutRoofAcrossM, ScenerySolid.HutRoofRiseM, ScenerySolid.HutRoofAlongM, 4), into, new Vector3(0f, ScenerySolid.HutRoofBaseM, 0f), M(1), Quaternion.Euler(0f, 90f, 0f));
                    Put(RoundMesh.SoftBox(new Vector3(0.11f, 0.32f, 0.11f), 0.02f, 1), into, new Vector3(0.22f, 0.85f, 0.1f), M(2));
                    Put(RoundMesh.SoftBox(new Vector3(0.15f, 0.04f, 0.15f), 0.015f, 1), into, new Vector3(0.22f, 1.01f, 0.1f), M(2));
                    Put(RoundMesh.SoftBox(new Vector3(0.17f, 0.32f, 0.04f), 0.07f, 2), into, new Vector3(0f, 0.16f, -0.3f), M(3));
                    Art.Merge(into, "decor-hut");
                    return true;
                }
                case "stall":
                {
                    if (old.Count < 10) return false;
                    Put(RoundMesh.SoftBox(new Vector3(0.9f, 0.5f, 0.4f), 0.05f), into, new Vector3(0f, 0.25f, 0f), M(0));
                    foreach (var x in new[] { -0.42f, 0.42f }) Put(Post(0.03f, 1.12f), into, new Vector3(x, 0f, 0.15f), M(1));
                    for (var i = 0; i < 3; i++) Put(Ball(), into, new Vector3(-0.25f + i * 0.25f, 0.56f, 0f), M(7 + i), null, Vector3.one * 0.15f);
                    // Varas do toldo: a de trás no alto dos paus, a da frente só um pouco mais baixa. O toldo fica quase
                    // reto, em cima da tábua que segura a criança (ScenerySolid): quem sobe nele pisa onde vê o pano.
                    Put(RoundMesh.SoftBox(new Vector3(0.96f, 0.035f, 0.035f), 0.015f, 1), into, new Vector3(0f, 1.11f, 0.3f), M(1));
                    Put(RoundMesh.SoftBox(new Vector3(0.96f, 0.035f, 0.035f), 0.015f, 1), into, new Vector3(0f, 1.11f - AwningDropM, -0.33f), M(1));
                    Art.Merge(into, null);
                    // Toldo listrado de pano: preso atrás, cai para a frente e ondula.
                    var down = new Vector3(0f, -AwningDropM, -0.63f).normalized;
                    var turn = Quaternion.LookRotation(Vector3.Cross(down, Vector3.right), Vector3.right);
                    for (var i = 0; i < 4; i++)
                    {
                        var strip = Put(RoundMesh.Cloth(0.66f, 0.23f, 4, 1), into, new Vector3(-0.345f + i * 0.23f, 1.13f, 0.3f), M(3 + i), turn);
                        Vida.Mark(strip.gameObject, Vida.Kind.Cloth, ClothWaveM * 0.5f);
                    }
                    return true;
                }
                case "lamp":
                {
                    if (old.Count < 2) return false;
                    // Poste com pé largo, braço curto e a lanterna pendurada balançando.
                    Put(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0f), new Vector2(0.08f, 0.04f), new Vector2(0.035f, 0.12f),
                        new Vector2(0.028f, 1f), new Vector2(0.045f, 1.04f), new Vector2(0f, 1.08f) }, LowSides), into, Vector3.zero, M(0));
                    // Braço curto e lanterna estreita: o desenho novo cabe no lampião de antes (bola em cima do poste).
                    Put(RoundMesh.SoftBox(new Vector3(0.14f, 0.035f, 0.035f), 0.015f, 1), into, new Vector3(0.05f, 1f, 0f), M(0));
                    var hang = DecorProps.Pivot(into, new Vector3(0.1f, 0.99f, 0f));
                    Put(RoundMesh.Lathe(new[] { new Vector2(0f, -0.21f), new Vector2(0.038f, -0.2f), new Vector2(0.065f, -0.12f), new Vector2(0.046f, -0.05f), new Vector2(0f, -0.04f) }, LowSides), hang, Vector3.zero, M(1));
                    Put(RoundMesh.Lathe(new[] { new Vector2(0f, -0.06f), new Vector2(0.061f, -0.06f), new Vector2(0.061f, -0.06f), new Vector2(0.02f, -0.01f), new Vector2(0f, 0f) }, LowSides), hang, Vector3.zero, M(0));
                    // Balança para a frente e para trás (em volta do braço), para não bater no poste.
                    DecorProps.Move(hang, SceneryMotion.Kind.Sway, LanternSwingDeg, 0.4f, Vector3.right);
                    return true;
                }
                case "pot":
                {
                    if (old.Count < 3) return false;
                    // Pote de torno: barriga, pescoço e boca virada; a faixa clara é um anel na barriga.
                    Put(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.28f, 0.14f), new Vector2(0.3f, 0.3f),
                        new Vector2(0.24f, 0.46f), new Vector2(0.14f, 0.56f), new Vector2(0.13f, 0.6f) }, PotSides), into, Vector3.zero, M(0));
                    Put(RoundMesh.Lathe(new[] { new Vector2(0.13f, 0.6f), new Vector2(0.17f, 0.63f), new Vector2(0.17f, 0.66f), new Vector2(0.12f, 0.66f), new Vector2(0.1f, 0.58f), new Vector2(0f, 0.58f) }, PotSides), into, Vector3.zero, M(1));
                    Put(RoundMesh.Lathe(new[] { new Vector2(0.29f, 0.24f), new Vector2(0.305f, 0.25f), new Vector2(0.307f, 0.3f), new Vector2(0.302f, 0.35f), new Vector2(0.285f, 0.36f) }, PotSides), into, Vector3.zero, M(2));
                    Art.Merge(into, "decor-pot");
                    return true;
                }
                case "statue":
                {
                    if (old.Count < 5) return false;
                    // Bichinho de pedra: pedestal de quinas gastas, corpo de ovo, cabeça e orelhas redondas.
                    Put(RoundMesh.SoftBox(new Vector3(0.5f, 0.24f, 0.5f), 0.05f), into, new Vector3(0f, 0.12f, 0f), M(0));
                    Put(RoundMesh.Dome(0.21f, 0.46f), into, new Vector3(0f, 0.24f, 0f), M(1));
                    Put(Ball(), into, new Vector3(0f, 0.78f, 0f), M(1), null, Vector3.one * 0.3f);
                    foreach (var x in new[] { -0.1f, 0.1f }) Put(Ball(), into, new Vector3(x, 0.94f, 0f), M(1), null, new Vector3(0.1f, 0.13f, 0.08f));
                    foreach (var x in new[] { -0.12f, 0.12f }) Put(Ball(), into, new Vector3(x, 0.3f, -0.17f), M(1), null, new Vector3(0.1f, 0.08f, 0.12f));
                    Art.Merge(into, "decor-statue");
                    return true;
                }
                case "mushring":
                case "glowshroom":
                {
                    if (old.Count < 2 || old.Count % 2 != 0) return false;
                    // Cada cogumelo no lugar e no tamanho do de antes (são sorteados): pé que afina e chapéu de cúpula.
                    // Sem juntar: as duas malhas são as mesmas em todos, e o balanço vem da marca.
                    for (var i = 0; i < old.Count; i += 2)
                    {
                        Transform stem = old[i].transform, cap = old[i + 1].transform;
                        var foot = stem.localPosition - Vector3.up * stem.localScale.y;
                        var made = Put(Stem(), into, foot, M(i), null, new Vector3(stem.localScale.x * 1.3f, stem.localScale.y * 2f, stem.localScale.z * 1.3f));
                        Vida.Mark(made.gameObject, Vida.Kind.Sway, ShroomSwayM);
                        made = Put(Cap(), into, cap.localPosition - Vector3.up * (cap.localScale.y * 0.35f), M(i + 1), null,
                            new Vector3(cap.localScale.x * 1.15f, cap.localScale.y * 1.5f, cap.localScale.z * 1.15f));
                        Vida.Mark(made.gameObject, Vida.Kind.Wobble, ShroomSwayM * 0.4f, 0.35f);
                    }
                    return true;
                }
            }
            return false;
        }

        private static Transform Put(Mesh mesh, Transform parent, Vector3 at, Material material, Quaternion? turn = null, Vector3? scale = null)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            if (turn.HasValue) go.transform.localRotation = turn.Value;
            if (scale.HasValue) go.transform.localScale = scale.Value;
            return go.transform;
        }

        // Poste roliço de poucos lados com a cabeça redonda, pé em y = 0.
        private static Mesh Post(float radius, float height) =>
            RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, 0f), new Vector2(radius, height - radius),
                new Vector2(radius * 0.7f, height - radius * 0.3f), new Vector2(0f, height) }, LowSides);

        // Bola de diâmetro 1 e poucos lados, centrada (fruta, cabeça de estátua): a escala dá o tamanho.
        private static Mesh Ball() =>
            RoundMesh.Lathe(new[] { new Vector2(0f, -0.5f), new Vector2(0.25f, -0.433f), new Vector2(0.433f, -0.25f), new Vector2(0.5f, 0f),
                new Vector2(0.433f, 0.25f), new Vector2(0.25f, 0.433f), new Vector2(0f, 0.5f) }, BallSides);

        // Pé de cogumelo de altura 1 e diâmetro 1 na base, afinando para cima.
        private static Mesh Stem() =>
            RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.42f, 0.3f), new Vector2(0.32f, 1f), new Vector2(0f, 1f) }, 6);

        // Chapéu de cogumelo de diâmetro 1: cúpula com a aba virada para baixo, base em y = 0.
        private static Mesh Cap() =>
            RoundMesh.Lathe(new[] { new Vector2(0f, 0.1f), new Vector2(0.4f, 0.02f), new Vector2(0.5f, 0.08f), new Vector2(0.44f, 0.4f), new Vector2(0.25f, 0.62f), new Vector2(0f, 0.7f) }, BallSides);

        /// <summary>
        /// Telhado de duas águas de telhas em fileiras (cada fileira levanta na ponta de baixo e alterna o tom, pela
        /// cor do vértice), com a cumeeira ao longo de z e a base em y = 0. Em cache pelo tamanho.
        /// </summary>
        /// <remarks>closed = false deixa de fora as empenas e o fundo (telhado que vai por cima de uma laje que já fecha).</remarks>
        public static Mesh Shingles(float widthM, float riseM, float depthM, int rows, bool closed = true)
        {
            var key = $"shingles {widthM:0.00} {riseM:0.00} {depthM:0.00} {rows} {closed}";
            if (Meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            float w = widthM * 0.5f, d = depthM * 0.5f;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float shade)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                var first = verts.Count;
                foreach (var p in new[] { a, b, c, e })
                {
                    verts.Add(p); norms.Add(n);
                    var tone = (byte)Mathf.RoundToInt(255f * shade);
                    colors.Add(new Color32(tone, tone, tone, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(p.y / (riseM + ShingleLiftM)))));
                }
                tris.Add(first); tris.Add(first + 1); tris.Add(first + 2);
                tris.Add(first); tris.Add(first + 2); tris.Add(first + 3);
            }
            for (var side = -1; side <= 1; side += 2)
            {
                var outward = new Vector2(side * riseM, w).normalized;   // normal da água deste lado
                Vector2 At(float t, float lift) => new Vector2(side * w * (1f - t), riseM * t) + outward * lift;
                for (var i = 0; i < rows; i++)
                {
                    Vector2 low = At(i / (float)rows, ShingleLiftM), high = At((i + 1f) / rows, 0f);
                    var shade = i % 2 == 0 ? 1f : ShingleDark;
                    // A telha (de baixo para cima) e o degrau que ela faz sobre a fileira de baixo.
                    Vector3 a = new Vector3(low.x, low.y, -d), b = new Vector3(low.x, low.y, d), c = new Vector3(high.x, high.y, d), e = new Vector3(high.x, high.y, -d);
                    if (side > 0) Quad(a, e, c, b, shade); else Quad(a, b, c, e, shade);
                    var under = At(i / (float)rows, 0f);
                    Vector3 f = new Vector3(under.x, under.y, -d), g = new Vector3(under.x, under.y, d);
                    if (side > 0) Quad(f, a, b, g, shade * ShingleDark); else Quad(f, g, b, a, shade * ShingleDark);
                }
            }
            // Empenas e fundo.
            Vector3 right = new Vector3(w, 0f, 0f), left = new Vector3(-w, 0f, 0f), top = new Vector3(0f, riseM, 0f);
            if (closed)
            {
                Quad(right + Vector3.forward * d, top + Vector3.forward * d, left + Vector3.forward * d, left + Vector3.forward * d, ShingleDark);
                Quad(right - Vector3.forward * d, left - Vector3.forward * d, top - Vector3.forward * d, top - Vector3.forward * d, ShingleDark);
                Quad(right - Vector3.forward * d, right + Vector3.forward * d, left + Vector3.forward * d, left - Vector3.forward * d, ShingleDark);
            }
            mesh = new Mesh { name = "softShingles", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }
    }
}
