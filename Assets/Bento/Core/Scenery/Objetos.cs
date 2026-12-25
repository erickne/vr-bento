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
            public Material[] OldMaterials, NewMaterials;
            public Mesh OldMesh, NewMesh;
            public int Leaves;
            public float Far;
        }

        private GameContext _game;
        private LevelDef _def;
        private Transform _scenery;
        private readonly List<Piece> _pieces = new List<Piece>();
        private MeshRenderer _detail;
        private Mesh _detailMesh;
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
                piece.Renderer.sharedMaterials = state > 0 ? piece.NewMaterials : piece.OldMaterials;
                if (piece.NewMesh != null && piece.Filter != null) piece.Filter.sharedMesh = state == 2 ? piece.NewMesh : piece.OldMesh;
            }
            if (_detail != null) _detail.enabled = state == 2;
            Shader.SetGlobalFloat(FlagId, state);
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
            foreach (var renderer in _scenery.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Skipped(renderer.transform)) continue;
                var olds = renderer.sharedMaterials;
                var news = new Material[olds.Length];
                var changed = false;
                var leaves = 0;
                for (var i = 0; i < olds.Length; i++)
                {
                    news[i] = ObjetosEstilo.Scenery(olds[i]);
                    changed |= news[i] != olds[i];
                    if (i < 31 && news[i] != olds[i] && Mathf.Abs(olds[i].GetFloat(KindId) - (float)ToyLook.Kind.Leaf) < 0.5f) leaves |= 1 << i;
                }
                if (!changed) continue;
                var piece = new Piece { Renderer = renderer, OldMaterials = olds, NewMaterials = news };
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null && IsOrganic(renderer.transform, filter.sharedMesh)
                    && ObjetosMesh.Volume(filter.sharedMesh, leaves) != filter.sharedMesh)
                {
                    piece.Filter = filter;
                    piece.OldMesh = filter.sharedMesh;
                    piece.Leaves = leaves;
                    piece.Far = FarFromPath(renderer.transform.position);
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
                    if (piece.NewMesh != null || (pass == 0 && piece.Leaves == 0)) continue;
                    var volume = ObjetosMesh.Volume(piece.OldMesh, piece.Leaves, pass == 0);
                    var extra = Count(volume) - Count(piece.OldMesh);
                    if (MeshTriangles + extra > (pass == 0 ? room * FineShare : room)) continue;
                    MeshTriangles += extra;
                    Volumes++;
                    piece.NewMesh = volume;
                    _pieces[i] = piece;
                }
        }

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
            if (_current != this) return;
            _current = null;
            Shader.SetGlobalFloat(FlagId, 0f);
        }
    }
}
