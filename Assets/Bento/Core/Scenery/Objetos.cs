using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Objetos com volume de uma fase (cartão 98), na raiz dela: árvores, moitas e pedras ganham malha mais redonda e
    /// cor com volume, o cenário ganha tom próprio por lugar, o chão ganha miudezas e a parede o desenho do bioma.
    /// No nível Off (ou com BENTO_OBJETOS=0) devolve tudo ao que era. Colisores não mudam nunca.
    /// </summary>
    public sealed class Objetos : MonoBehaviour
    {
        /// <summary>Variável de ambiente: 0 deixa os objetos de antes mesmo com o gráfico novo (fotos de comparação).</summary>
        public const string EnvName = "BENTO_OBJETOS";
        /// <summary>Nível mínimo do gráfico para a malha redonda, o vento e as miudezas; abaixo dele, só a cor.</summary>
        public const Grafico.Level FullFrom = Grafico.Level.Medio;
        /// <summary>Teto de triângulos a mais das malhas redondas, em fração dos triângulos da fase.</summary>
        public const float MeshShare = 0.105f;
        /// <summary>Teto de triângulos das miudezas do chão, em fração dos triângulos da fase.</summary>
        public const float DetailShare = 0.03f;
        /// <summary>Tetos absolutos (iPad): malhas redondas e miudezas.</summary>
        public const int MeshMaxTriangles = 60000, DetailMaxTriangles = 12000;
        /// <summary>Parte do teto das malhas que vai para as copas mais redondas (duas voltas), as mais perto do caminho.</summary>
        public const float FineShare = 0.6f;

        private static readonly int FlagId = Shader.PropertyToID("_VrFxObjetos");
        private static readonly int KindId = Shader.PropertyToID("_Kind");
        private static readonly int MapId = Shader.PropertyToID("_ObMap");
        private static readonly int MapStId = Shader.PropertyToID("_ObMapST");
        private static readonly int MapAmountId = Shader.PropertyToID("_ObMapAmount");
        private const float PathOnGrass = 1f, PathElsewhere = 0.4f;   // força da trilha batida: na grama e nos outros chãos
        private const float ShadeAmount = 1f;                         // força da sombra macia embaixo das árvores
        private const float ShadeReach = 1.25f;                       // raio da sombra, em raios da copa
        /// <summary>Nome do filho com o desenho novo de um enfeite de primitivos.</summary>
        public const string PropName = "ObjetosProp";
        private const int WallHeight = 9;   // degraus: parede de cenário, ninguém anda em cima
        // Enfeites de cenário que não são coisa do chão: ficam como estão.
        private static readonly string[] Skip = { "Cloud", "Rainbow" };
        // Nomes de modelo que são coisa viva ou pedra: só estes ficam mais redondos (casa e cerca continuam de quina).
        private static readonly string[] Organic =
        {
            "tree", "plant", "bush", "rock", "stone", "mushroom", "cactus", "stump", "log", "grass", "flower", "lily", "crop", "palm",
        };

        // Configuração do aparelho (como Grafico.Tier), não estado de partida.
        private static bool _off;
        // Qual fase manda no global do shader agora (a anterior só é destruída no fim do quadro).
        private static Objetos _current;
        /// <summary>Verdadeiro deixa os objetos de antes em qualquer nível do gráfico.</summary>
        public static bool Off { get => _off; set => _off = value; }

        private struct Piece
        {
            public MeshRenderer Renderer;
            public MeshFilter Filter;
            public Mesh PlainMesh, MarkedMesh;   // a malha de antes e a cópia marcada como cenário (só a cor)
            public Mesh OldMesh, NewMesh;        // de antes e a redonda, só nas peças que arredondam
            public int Leaves;
            public float Far;
            public int Crown;       // 0 = só arredonda, 1 = copa de bolas, 2 = pinheiro de cones
            public bool HideAtFull; // parte de primitivo que a malha nova do enfeite substitui
            public bool OnlyAtFull; // a malha nova do enfeite
        }

        private GameContext _game;
        private LevelDef _def;
        private Transform _scenery;
        private readonly List<Piece> _pieces = new List<Piece>();
        private MeshRenderer _detail;
        private Mesh _detailMesh;
        private Texture2D _map;
        private Vector4 _mapAmount;
        private readonly List<Vector3> _shades = new List<Vector3>();
        private bool _built, _started;
        private int _state;

        /// <summary>O que está desenhado agora: 0 = objetos de antes, 1 = só a cor nova, 2 = cor, malha, vento e miudezas.</summary>
        public int State => _state;
        /// <summary>Peças de cenário com material de cenário (0 antes de montar).</summary>
        public int Pieces => _pieces.Count;
        /// <summary>Peças de cenário com malha redonda (0 antes de montar).</summary>
        public int Volumes { get; private set; }
        /// <summary>Triângulos de desenho da fase quando os objetos novos foram montados.</summary>
        public int BaseTriangles { get; private set; }
        /// <summary>Triângulos a mais das malhas redondas.</summary>
        public int MeshTriangles { get; private set; }
        /// <summary>Triângulos das miudezas do chão.</summary>
        public int DetailTriangles { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            _off = System.Environment.GetEnvironmentVariable(EnvName) == "0";
            Shader.SetGlobalFloat(FlagId, 0f);
            Shader.SetGlobalVector(MapAmountId, Vector4.zero);
        }

        /// <summary>Liga os objetos novos na fase recém-montada. O componente mora na raiz da fase e some com ela.</summary>
        public static Objetos Apply(GameContext game, LevelDef def, Transform root)
        {
            if (root == null || def == null) return null;
            var objetos = root.gameObject.AddComponent<Objetos>();
            objetos._game = game;
            objetos._def = def;
            foreach (Transform child in root)
                if (child.name == "Scenery") objetos._scenery = child;
            _current = objetos;
            objetos.Tick();
            return objetos;
        }

        /// <summary>
        /// Dá o desenho dos níveis a árvores, moitas e pedras montadas fora de uma fase (o palco do título): copa de bolas,
        /// pinheiro de cones, pedra redonda e a cor de cenário. Sem teto de triângulos: quem chama escolhe o que passa aqui.
        /// </summary>
        public static void Soften(Transform root, string theme, bool round)
        {
            ObjetosEstilo.Theme(theme);
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh;
                var materials = renderer.sharedMaterials;
                int paints = 0, leaves = 0;
                for (var i = 0; i < materials.Length && i < 31; i++)
                {
                    if (!ObjetosEstilo.Paints(materials[i])) continue;
                    paints |= 1 << i;
                    if (Mathf.Abs(materials[i].GetFloat(KindId) - (float)ToyLook.Kind.Leaf) < 0.5f) leaves |= 1 << i;
                }
                var made = ObjetosEstilo.Scenery(mesh, paints);
                if (round && mesh.name.StartsWith("smooth_") && InOrganic(renderer.transform, root, mesh.name, out var crownName))
                {
                    var crown = leaves == 0 ? 0 : Has(crownName, "palm") || !(Has(crownName, "tree") || Has(crownName, "bush")) ? 0
                        : Has(crownName, "pine") || Has(crownName, "cone") ? 2 : 1;
                    var variant = Variant(renderer.transform.position);
                    var volume = crown > 0 ? ObjetosCopa.Tree(mesh, leaves, crown == 2, true, variant) : ObjetosMesh.Volume(mesh, leaves, true);
                    if (volume != mesh) made = volume;
                }
                filter.sharedMesh = made;
            }
        }

        private static bool InOrganic(Transform piece, Transform root, string meshName, out string name)
        {
            name = meshName;
            var organic = Named(meshName);
            for (var t = piece; t != null && t != root.parent; t = t.parent)
            {
                if (Named(t.name)) organic = true;
                if (Has(t.name, "tree") || Has(t.name, "bush")) { name = t.name; break; }
            }
            return organic;
        }

        /// <summary>Liga (state 1 = só cor, 2 = cor e malha, 0 = de antes) o desenho novo no shader, como a fase faz; o título usa fora de uma fase.</summary>
        public static void SetFlag(Grafico.Level level) =>
            Shader.SetGlobalFloat(FlagId, _off || level <= Grafico.Level.Off ? 0 : level >= FullFrom ? 2 : 1);

        private void Update() => Tick();

        /// <summary>Põe em uso o que o nível do gráfico pede agora. Sem mudança, não faz nada (nem aloca).</summary>
        public void Tick()
        {
            if (_current != this) return;
            var level = Grafico.Effective(_game);
            var state = _off || level <= Grafico.Level.Off ? 0 : level >= FullFrom ? 2 : 1;
            if (_started && state == _state) return;
            _started = true;
            if (state > 0 && !_built) Build();
            _state = state;
            for (var i = 0; i < _pieces.Count; i++)
            {
                var piece = _pieces[i];
                if (piece.Renderer == null) continue;
                if (piece.HideAtFull || piece.OnlyAtFull) piece.Renderer.enabled = piece.OnlyAtFull == (state == 2);
                if (piece.OnlyAtFull) continue;
                if (piece.Filter == null) continue;
                piece.Filter.sharedMesh = state == 0 ? piece.PlainMesh : state == 2 && piece.NewMesh != null ? piece.NewMesh : piece.MarkedMesh;
            }
            if (_detail != null) _detail.enabled = state == 2;
            Shader.SetGlobalFloat(FlagId, state);
            if (state == 2 && _map != null)
            {
                Shader.SetGlobalTexture(MapId, _map);
                Shader.SetGlobalVector(MapStId, ObjetosChao.Mapping(_def, transform.position));
                Shader.SetGlobalVector(MapAmountId, _mapAmount);
            }
            else Shader.SetGlobalVector(MapAmountId, Vector4.zero);
        }

        private void Build()
        {
            _built = true;
            ObjetosEstilo.Theme(_def.theme);
            BaseTriangles = 0;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.enabled) BaseTriangles += Count(filter.sharedMesh);
            }
            if (_scenery != null) Grab();
            _map = ObjetosChao.Build(_def, _shades);
            Color.RGBToHSV(LevelTheme.For(_def.theme).Top, out var hue, out var saturation, out _);
            _mapAmount = new Vector4(hue > 0.18f && hue < 0.45f && saturation > 0.3f ? PathOnGrass : PathElsewhere, ShadeAmount, 0f, 0f);

            var room = Mathf.Min(DetailMaxTriangles, Mathf.RoundToInt(BaseTriangles * DetailShare));
            _detailMesh = ObjetosDetail.Build(_def, room);
            if (_detailMesh == null) return;
            DetailTriangles = Count(_detailMesh);
            var go = new GameObject("ObjetosDetail", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = _detailMesh;
            _detail = go.GetComponent<MeshRenderer>();
            _detail.sharedMaterial = Art.Ground(_def.theme);
            _detail.shadowCastingMode = ShadowCastingMode.Off;
            _detail.enabled = false;
        }

        // Guarda cada peça do cenário com o material e a malha de antes e os novos.
        private void Grab()
        {
            var replaced = Remake();
            foreach (var renderer in _scenery.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Skipped(renderer.transform) || UnderProp(renderer.transform)) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var materials = renderer.sharedMaterials;
                int paints = 0, leaves = 0;
                for (var i = 0; i < materials.Length && i < 31; i++)
                {
                    if (!ObjetosEstilo.Paints(materials[i])) continue;
                    paints |= 1 << i;
                    if (Mathf.Abs(materials[i].GetFloat(KindId) - (float)ToyLook.Kind.Leaf) < 0.5f) leaves |= 1 << i;
                }
                var marked = ObjetosEstilo.Scenery(filter.sharedMesh, paints);
                var hidden = replaced.Contains(renderer);
                if (marked == filter.sharedMesh && !hidden) continue;
                var piece = new Piece { Renderer = renderer, Filter = filter, PlainMesh = filter.sharedMesh, MarkedMesh = marked, HideAtFull = hidden };
                if (!hidden && filter != null && filter.sharedMesh != null && IsOrganic(renderer.transform, filter.sharedMesh))
                {
                    var crown = leaves == 0 ? 0 : CrownOf(renderer.transform, filter.sharedMesh);
                    var probe = crown > 0 ? ObjetosCopa.Tree(filter.sharedMesh, leaves, crown == 2, false, 0) : ObjetosMesh.Volume(filter.sharedMesh, leaves);
                    if (probe != filter.sharedMesh)
                    {
                        piece.OldMesh = filter.sharedMesh;
                        piece.Leaves = leaves;
                        piece.Crown = crown;
                        piece.Far = FarFromPath(renderer.transform.position);
                        if (crown > 0) Shade(renderer.transform, filter.sharedMesh.bounds);
                    }
                }
                _pieces.Add(piece);
            }
            // O teto reparte de perto do caminho para longe: primeiro as copas mais redondas, depois o resto.
            var order = new List<int>();
            for (var i = 0; i < _pieces.Count; i++)
                if (_pieces[i].OldMesh != null) order.Add(i);
            order.Sort((x, y) => _pieces[x].Far != _pieces[y].Far ? _pieces[x].Far.CompareTo(_pieces[y].Far) : x.CompareTo(y));
            var room = Mathf.Min(MeshMaxTriangles, Mathf.RoundToInt(BaseTriangles * MeshShare));
            for (var pass = 0; pass < 2; pass++)
                foreach (var i in order)
                {
                    var piece = _pieces[i];
                    if (piece.NewMesh != null) continue;
                    var volume = piece.Crown > 0
                        ? ObjetosCopa.Tree(piece.OldMesh, piece.Leaves, piece.Crown == 2, pass == 0, Variant(piece.Renderer.transform.position))
                        : ObjetosMesh.Volume(piece.OldMesh, piece.Leaves, pass == 0);
                    var extra = Count(volume) - Count(piece.OldMesh);
                    if (MeshTriangles + extra > (pass == 0 ? room * FineShare : room)) continue;
                    MeshTriangles += extra;
                    Volumes++;
                    piece.NewMesh = volume;
                    _pieces[i] = piece;
                }
        }

        // Enfeites de primitivos (pinheiro de neve, árvore torta, cogumelo, árvore queimada): uma malha nova por enfeite,
        // num filho só, e as partes de antes escondidas no nível cheio. Devolve as partes que a malha nova substitui.
        private HashSet<MeshRenderer> Remake()
        {
            var replaced = new HashSet<MeshRenderer>();
            var roots = new List<Transform>();
            foreach (var t in _scenery.GetComponentsInChildren<Transform>(true))
                if (ObjetosCopa.PropParts(t.name) > 0 && !Skipped(t)) roots.Add(t);
            foreach (var root in roots)
            {
                var parts = new List<MeshRenderer>();
                foreach (Transform child in root)
                {
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (renderer != null && renderer.enabled && renderer.sharedMaterial != null) parts.Add(renderer);
                }
                var materials = PropMaterials(root.name, parts);
                if (materials == null) continue;
                var mesh = ObjetosCopa.Prop(root.name, Variant(root.position));
                var go = new GameObject(PropName, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var made = go.GetComponent<MeshRenderer>();
                made.sharedMaterials = materials;
                made.enabled = false;
                var old = 0;
                for (var i = 0; i < parts.Count; i++)
                {
                    if (!Replaced(root.name, i)) continue;
                    replaced.Add(parts[i]);
                    old += Count(parts[i].GetComponent<MeshFilter>().sharedMesh);
                }
                MeshTriangles += Count(mesh) - old;
                Volumes++;
                if (root.name != "burnt") Shade(root, mesh.bounds);
                _pieces.Add(new Piece { Renderer = made, OnlyAtFull = true });
            }
            Redraw(replaced);
            return replaced;
        }

        // Terceira volta: enfeites do DecorProps (cerca, placa, casinha, barraca...) ganham o desenho macio do DecorSoft
        // num filho; as partes de antes ficam (o colisor é delas) e só somem do desenho no nível cheio.
        private void Redraw(HashSet<MeshRenderer> replaced)
        {
            var roots = new List<Transform>();
            foreach (var t in _scenery.GetComponentsInChildren<Transform>(true))
                if (DecorSoft.Has(t.name) && !Skipped(t) && !UnderProp(t)) roots.Add(t);
            var parts = new List<MeshRenderer>();
            foreach (var root in roots)
            {
                parts.Clear();
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.enabled && ObjetosEstilo.Paints(renderer.sharedMaterial) && renderer.GetComponent<MeshFilter>() != null) parts.Add(renderer);
                var into = new GameObject(PropName).transform;
                into.SetParent(root, false);
                if (!DecorSoft.Build(root.name, into, parts, Variant(root.position)))
                {
                    Destroy(into.gameObject);
                    continue;
                }
                var old = 0;
                foreach (var part in parts)
                {
                    replaced.Add(part);
                    old += Count(part.GetComponent<MeshFilter>().sharedMesh);
                }
                var made = 0;
                foreach (var renderer in into.GetComponentsInChildren<MeshRenderer>())
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    // Marca de cenário (tom por peça e degradê), guardando a marca de vida que a malha já tem.
                    if (ObjetosEstilo.Paints(renderer.sharedMaterial)) filter.sharedMesh = ObjetosEstilo.Scenery(filter.sharedMesh, 1);
                    made += Count(filter.sharedMesh);
                    renderer.enabled = false;
                    _pieces.Add(new Piece { Renderer = renderer, OnlyAtFull = true });
                }
                MeshTriangles += made - old;
                Volumes++;
            }
        }

        // Peça do desenho novo de um enfeite (filho de um objeto chamado PropName, em qualquer fundura).
        private bool UnderProp(Transform piece)
        {
            for (var t = piece; t != null && t != _scenery; t = t.parent)
                if (t.name == PropName) return true;
            return false;
        }

        // Quais partes de antes a malha nova cobre (pela ordem em que SceneryBuilder as cria); cipó, bolinha e galho queimado ficam.
        private static bool Replaced(string name, int part) => name == "twisted" ? part < 4 : name == "bigshroom" ? part < 2 : name == "burnt" ? part < 1 : true;

        // Materiais da malha nova, pelas cores das partes de antes: sem contorno, folha como folha.
        private static Material[] PropMaterials(string name, List<MeshRenderer> parts)
        {
            // O material da parte de antes serve como está (nenhum material novo); só a folha precisa ser folha
            // para balançar: um material por cor de folha, o mesmo para todos os enfeites iguais.
            Material Of(int part) => parts[part].sharedMaterial;
            Material Leaf(int part) => ToyLook.Paint(parts[part].sharedMaterial.color, ToyLook.Finish.Matte, ToyLook.Kind.Leaf, false);
            switch (name)
            {
                case "snowpine":
                    return parts.Count < 3 ? null : new[] { Of(0), Leaf(1), Of(2) };
                case "twisted":
                    return parts.Count < 4 ? null : new[] { Of(0), Leaf(2) };
                case "bigshroom":
                    return parts.Count < 2 ? null : new[] { Of(0), Of(1) };
                case "burnt":
                    return parts.Count < 1 ? null : new[] { Of(0) };
                default:
                    return null;
            }
        }

        // Guarda a sombra macia de uma árvore: um círculo no chão, do tamanho da copa, relativo à raiz da fase.
        private void Shade(Transform piece, Bounds box)
        {
            var scale = piece.lossyScale;
            var radius = 0.5f * Mathf.Max(box.size.x * Mathf.Abs(scale.x), box.size.z * Mathf.Abs(scale.z)) * ShadeReach;
            var at = piece.position - transform.position;
            _shades.Add(new Vector3(at.x, radius, at.z));
        }

        // Qual variação da árvore esta peça usa: sai do lugar dela, igual em toda execução.
        private static int Variant(Vector3 at) => Mathf.Abs(Mathf.FloorToInt(at.x * 3.1f) * 73 + Mathf.FloorToInt(at.z * 2.7f) * 151) % 4;

        // Copa de bolas (1) ou pinheiro de cones (2) para árvore e moita; 0 para o resto (cacto, palmeira, pedra).
        private int CrownOf(Transform piece, Mesh mesh)
        {
            var name = mesh.name;
            for (var t = piece; t != null && t != _scenery; t = t.parent)
                if (Has(t.name, "tree") || Has(t.name, "bush")) { name = t.name; break; }
            if (!Has(name, "tree") && !Has(name, "bush")) return 0;
            if (Has(name, "palm")) return 0;
            return Has(name, "pine") || Has(name, "cone") ? 2 : 1;
        }

        private static bool Has(string name, string word) => name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0;

        // Distância (m, no chão) até a célula de andar mais perto: quem está junto do caminho é visto de perto.
        private float FarFromPath(Vector3 at)
        {
            var best = float.MaxValue;
            for (var r = 0; r < _def.Rows; r++)
                for (var c = 0; c < _def.height[r].Length; c++)
                {
                    var height = _def.HeightAt(r, c);
                    if (height < 0 || height == WallHeight || _def.IsWater(r, c)) continue;
                    var center = _def.CellCenter(r, c);
                    float dx = center.x - at.x, dz = center.z - at.z;
                    best = Mathf.Min(best, dx * dx + dz * dz);
                }
            return Mathf.Sqrt(best);
        }

        private bool Skipped(Transform piece)
        {
            for (var t = piece; t != null && t != _scenery; t = t.parent)
                foreach (var name in Skip)
                    if (t.name == name) return true;
            return false;
        }

        // Modelo de coisa viva ou pedra (pelo nome dele ou de quem o segura); primitivo e casa ficam como estão.
        private bool IsOrganic(Transform piece, Mesh mesh)
        {
            if (!mesh.name.StartsWith("smooth_")) return false;
            if (Named(mesh.name)) return true;
            for (var t = piece; t != null && t != _scenery; t = t.parent)
                if (Named(t.name)) return true;
            return false;
        }

        private static bool Named(string name)
        {
            foreach (var word in Organic)
                if (name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static int Count(Mesh mesh)
        {
            if (mesh == null) return 0;
            var n = 0L;
            for (var s = 0; s < mesh.subMeshCount; s++) n += mesh.GetIndexCount(s) / 3;
            return (int)n;
        }

        private void OnDestroy()
        {
            if (_detailMesh != null) Destroy(_detailMesh);
            if (_map != null) Destroy(_map);
            if (_current != this) return;
            _current = null;
            Shader.SetGlobalFloat(FlagId, 0f);
            Shader.SetGlobalVector(MapAmountId, Vector4.zero);
        }
    }
}
