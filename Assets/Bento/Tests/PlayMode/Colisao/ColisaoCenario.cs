using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Mechanics;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Catálogo e regras da varredura do cenário (cartão 83): todo tipo de enfeite, pedra, árvore e modelo de "prop"
    /// que algum tema ou fase usa, no tamanho em que aparece; e, num lugar só, o que é de atravessar por desenho.
    /// </summary>
    public static class ColisaoCenario
    {
        /// <summary>Um tipo de cenário e o tamanho (maior dimensão, m) em que ele aparece.</summary>
        public struct Kind { public string Name; public float Size; public override string ToString() => $"{Name}@{Size:0.0}"; }

        /// <summary>Historinhas das fases conferidas.</summary>
        public static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        /// <summary>
        /// Exceções da regra 3 (o que a criança atravessa), todas aqui:
        /// 1. tipos de atravessar inteiros: ScenerySolid.WalkThroughDecor e WalkThroughModels (flor, mato, moita, bicho
        ///    voando, pipa, nuvenzinha, balão, junco, taboa, pano de bandeira);
        /// 2. objeto inteiro mais baixo que ScenerySolid.WalkOverM (pedrinha, cogumelo miúdo);
        /// 3. parte que mexe sozinha (dentro de um SceneryMotion ou de "Live": cata-vento, bandeirinha, antena girando);
        /// 4. parte mais fina que ScenerySolid.ClothM (pano, pintura, porta desenhada);
        /// 5. copa de árvore do Kenney (só o tronco segura: a copa é redonda, alta e não lê como chão);
        /// 6. varetas finas (o ColisaoProbe já deixa de fora), fumaça, fogo e partículas (não são malha).
        /// </summary>
        public static bool KindExempt(string name, Transform root) =>
            ScenerySolid.IsWalkThrough(name) || ScenerySolid.IsTree(name) || Height(root) < ScenerySolid.WalkOverM;

        /// <summary>Parte isenta pela regra 3 (itens 3 e 4 acima).</summary>
        public static bool PartExempt(Renderer r, Transform root)
        {
            for (var t = r.transform; t != null && t != root; t = t.parent)
                if (t.name == "Live" || t.GetComponent<SceneryMotion>() != null) return true;
            var f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) return true;
            var s = Vector3.Scale(f.sharedMesh.bounds.size, r.transform.lossyScale);
            return Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) < ScenerySolid.ClothM;
        }

        /// <summary>Altura do desenho acima da base de root, em m.</summary>
        public static float Height(Transform root)
        {
            var top = root.position.y;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return top - root.position.y;
        }

        /// <summary>Todos os tipos de cenário que algum tema ou fase usa, sem repetir nome (o maior tamanho fica).</summary>
        public static List<Kind> All()
        {
            var sizes = new Dictionary<string, float>();
            void Add(IEnumerable<string> names, float size)
            {
                foreach (var n in names)
                    if (!string.IsNullOrEmpty(n) && (!sizes.TryGetValue(n, out var old) || size > old)) sizes[n] = size;
            }
            foreach (var theme in ThemeRegistry.All)
            {
                var s = theme.Scenery;
                if (s == null) continue;
                Add(s.Trees, s.TreeSize); Add(s.Rocks, s.RockSize); Add(s.Small, s.SmallSize);
                Add(s.OnWater, s.SmallSize * 1.6f); Add(s.Under, s.UnderSize);
                var d = DecorProps.For(theme.Id);
                Add(d.Small, DecorProps.SmallSize); Add(d.Mid, DecorProps.MidSize); Add(d.Landmarks, DecorProps.LandmarkSize);
            }
            foreach (var (model, size) in PropModels()) Add(new[] { model }, size);
            return sizes.OrderBy(kv => kv.Key).Select(kv => new Kind { Name = kv.Key, Size = kv.Value }).ToList();
        }

        /// <summary>Modelos de "prop" das fases das historinhas, com o tamanho pedido (o maior).</summary>
        public static IEnumerable<(string model, float size)> PropModels()
        {
            foreach (var story in Stories)
                foreach (var id in LevelLoader.Levels(story))
                {
                    var def = LevelLoader.Load(story, id);
                    foreach (var l in def.legend) if (l.type == "prop") yield return Model(l.args);
                    foreach (var e in def.entities) if (e.type == "prop") yield return Model(e.args);
                }
        }

        private static (string, float) Model(string args)
        {
            var p = new Params(args);
            return (p.GetString("model", "tree_oak"), p.GetFloat("size", 3f));
        }

        /// <summary>Objetos de cenário de um nível montado: filhos do Scenery e os "prop", com o nome do tipo.</summary>
        public static List<(string kind, Transform root)> Objects(LevelInstance level)
        {
            var list = new List<(string, Transform)>();
            var scenery = level.Root.Find("Scenery");
            if (scenery != null)
                foreach (Transform child in scenery)
                {
                    if (child.name == "Cloud" || child.name == "Rainbow" || child.name == "WallRocks") continue;
                    list.Add((KindName(child), child));
                }
            foreach (var go in level.Spawned)
            {
                if (go == null || go.GetComponent<Prop>() == null || go.transform.childCount == 0) continue;
                list.Add((go.transform.GetChild(0).name, go.transform));
            }
            return list;
        }

        // Enfeite "@" vira objeto sem o "@"; modelo do Kenney fica com o nome do arquivo.
        private static string KindName(Transform t)
        {
            var at = "@" + t.name;
            return SceneryBuilder.Exists(at) ? at : t.name;
        }

        /// <summary>Defeitos de um objeto: superfície desenhada sem colisor perto (com as isenções daqui).</summary>
        public static List<ColisaoProbe.Hole> Holes(string kind, Transform root)
        {
            if (KindExempt(kind, root)) return new List<ColisaoProbe.Hole>();
            return ColisaoProbe.Uncovered(root, r => PartExempt(r, root));
        }

        /// <summary>Colisores (não gatilho) sob root.</summary>
        public static int Colliders(Transform root) => root.GetComponentsInChildren<Collider>().Count(c => !c.isTrigger);
    }
}
