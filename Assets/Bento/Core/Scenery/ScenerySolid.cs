using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Colisores do cenário (cartão 83): o que parece sólido segura a criança e o que parece chão dá para subir.
    /// Cada parte desenhada ganha um colisor simples do tamanho dela (caixa, esfera, cápsula; cone vira malha convexa);
    /// mato, flor, bicho voando, pano, fumaça e o que mexe sozinho continuam de passar através.
    /// </summary>
    public static class ScenerySolid
    {
        /// <summary>m: objeto mais baixo que isto é pedrinha ou moita rasteira: a criança passa por cima.</summary>
        public const float WalkOverM = 0.35f;
        /// <summary>m acima da base: parte mais baixa que isto fica rente ao chão (o corpo sobe sem pular).</summary>
        public const float LowM = 0.2f;
        /// <summary>m: parte menor que isto em todas as direções é detalhe (olho, fruta, botão).</summary>
        public const float SmallPartM = 0.25f;
        /// <summary>m: parte mais fina que isto é pano, papel ou pintura (bandeira, porta pintada).</summary>
        public const float ClothM = 0.05f;
        /// <summary>m: fina assim em duas direções é vareta (o mesmo corte da varredura de colisão).</summary>
        public const float StickM = 0.25f;
        /// <summary>m: vareta em pé, plantada no chão e mais alta que isto, é poste: ganha cápsula.</summary>
        public const float PostMinM = 1f;
        /// <summary>m: raio mínimo da cápsula de um poste.</summary>
        public const float PostRadiusM = 0.1f;
        /// <summary>m: lado mínimo de uma caixa (mais fina que isto a arrancada atravessa).</summary>
        public const float MinThickM = 0.12f;
        /// <summary>Fração da altura do modelo de árvore que o tronco ocupa (a copa fica de passar).</summary>
        public const float TrunkShare = 0.75f;
        /// <summary>Telhado da casinha de enfeite, em unidades do enfeite: base, largura de beiral a beiral, altura e comprimento.</summary>
        public const float HutRoofBaseM = 0.48f, HutRoofAcrossM = 0.78f, HutRoofRiseM = 0.44f, HutRoofAlongM = 0.94f;
        /// <summary>Raio do tronco, em m, entre estes dois.</summary>
        public const float TrunkMinM = 0.12f, TrunkMaxM = 0.6f;

        /// <summary>
        /// Desligado = colisores como antes do cartão 83 (só para medir antes e depois num teste). Não é estado de
        /// jogo: o jogo nunca muda isto.
        /// </summary>
        public static bool Off;

        /// <summary>Enfeites "@" que a criança atravessa por desenho: flor, mato, bicho voando, pipa, nuvenzinha, balão.</summary>
        public static readonly string[] WalkThroughDecor =
        {
            "@flowers", "@butterfly", "@mushring", "@dunegrass", "@cattail", "@lilyflower", "@kite", "@cloudtuft",
            "@glowshroom", "@reeds", "@lilypad", "@balloon", "@drybush", "@snowdrift", "@star",
        };

        /// <summary>Pedaços de nome de modelo do Kenney que são folhagem ou pano: a criança atravessa.</summary>
        public static readonly string[] WalkThroughModels = { "grass", "flower", "plant_", "lily", "reed", "banner" };

        /// <summary>Modelos côncavos grandes (cratera): malha de verdade, não convexa, senão o buraco vira tampa.</summary>
        public static readonly string[] ConcaveModels = { "crater" };

        /// <summary>Verdadeiro se o enfeite ou modelo é de atravessar por desenho.</summary>
        public static bool IsWalkThrough(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            if (name.StartsWith("@")) return System.Array.IndexOf(WalkThroughDecor, name) >= 0;
            foreach (var part in WalkThroughModels) if (name.Contains(part)) return true;
            return false;
        }

        /// <summary>Verdadeiro se o modelo do Kenney é árvore: só o tronco segura.</summary>
        public static bool IsTree(string name) => !string.IsNullOrEmpty(name) && !name.StartsWith("@") && (name.StartsWith("tree_") || name.Contains("palm"));

        /// <summary>Põe os colisores num enfeite "@" já montado (root com a escala do tamanho). Devolve quantos.</summary>
        public static int Decor(string name, Transform root)
        {
            if (Off || IsWalkThrough(name) || Height(root) < WalkOverM) return 0;
            switch (name)
            {
                case "@stall":
                    // Balcão até o toldo num bloco (o vão em cima do balcão não cabe a criança) e o toldo por cima.
                    Box(root, new Vector3(0f, 0.56f, 0f), new Vector3(0.9f, 1.12f, 0.4f));
                    Box(root, new Vector3(0f, 1.08f, 0f), new Vector3(0.92f, 0.08f, 0.6f));
                    return 2;
                case "@fence":
                    // Cerca é uma tábua só de colisão: os paus e as travessas são varetas.
                    Box(root, new Vector3(0f, 0.31f, 0f), new Vector3(1f, 0.62f, 0.1f));
                    return 1;
                case "@crystal_hot":
                case "@crystal_ice":
                    // Cristais são cones finos juntos: uma cápsula no meio do grupo.
                    Capsule(root, new Vector3(0f, 0.45f, 0f), 0.2f, 0.9f);
                    return 1;
                case "@candycane":
                    Capsule(root, new Vector3(0f, 0.45f, 0f), 0.06f, 0.95f);
                    return 1;
                case "@hut":
                    // Telhado de duas águas escorrega: uma tábua na cumeeira deixa a criança ficar em cima.
                    Box(root, new Vector3(0f, 0.81f, 0f), new Vector3(0.86f, 0.16f, 0.26f));
                    // Cartão 98: o telhado de telhas do desenho novo tem beiral e empena; a mesma forma segura em
                    // qualquer nível do gráfico (o telhado de antes cabe dentro dela).
                    var roof = new GameObject("Solid");
                    roof.transform.SetParent(root, false);
                    roof.transform.localPosition = new Vector3(0f, HutRoofBaseM, 0f);
                    roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    var prism = roof.AddComponent<MeshCollider>();
                    prism.sharedMesh = RoundMesh.Roof(HutRoofAcrossM, HutRoofRiseM, HutRoofAlongM, 0.02f);
                    prism.convex = true;
                    // Chaminé: na casinha pequena a de antes é vareta (sem colisor), mas a nova tem chapéu e se vê.
                    Box(root, new Vector3(0.22f, 0.86f, 0.1f), new Vector3(0.15f, 0.35f, 0.15f));
                    return 3 + Parts(root);
                case "@bigshroom":
                    // Pé do cogumelo: no tamanho pequeno é vareta e ficava sem colisor, mas o pé novo é gordo e se vê.
                    Capsule(root, new Vector3(0f, 0.33f, 0f), 0.075f, 0.66f);
                    return 1 + Parts(root);
                case "@twisted":
                    // Tronco torto: as duas partes inclinadas são varetas sem colisor; uma cápsula em pé no meio delas.
                    Capsule(root, new Vector3(0.045f, 0.4f, 0f), 0.07f, 0.8f);
                    return 1 + Parts(root);
            }
            return Parts(root);
        }

        /// <summary>Põe os colisores num modelo do Kenney já posto (Art.Model). Devolve quantos.</summary>
        public static int Model(string name, GameObject model)
        {
            if (Off || model == null || IsWalkThrough(name)) return 0;
            var box = WorldBounds(model.transform);
            if (box.size.y < WalkOverM) return 0;
            if (IsTree(name)) return Trunk(model.transform, box) ? 1 : 0;
            var convex = System.Array.Find(ConcaveModels, c => name.Contains(c)) == null;
            var count = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var mc = filter.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = filter.sharedMesh;
                mc.convex = convex;
                count++;
            }
            return count;
        }

        // Altura do desenho acima da base de root, em metros.
        private static float Height(Transform root)
        {
            var any = false;
            var top = root.position.y;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                top = any ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y;
                any = true;
            }
            return top - root.position.y;
        }

        private static Bounds WorldBounds(Transform root)
        {
            var any = false;
            var box = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            return box;
        }

        // Parte dentro de algo que mexe sozinho (balança, gira, voa) ou de enfeite vivo: não segura ninguém.
        private static bool Animated(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == "Live" || t.GetComponent<SceneryMotion>() != null) return true;
            return false;
        }

        private enum Shape { Box, Sphere, Cylinder, Capsule, Cone }

        private static Shape ShapeOf(Mesh mesh)
        {
            var n = mesh.name.ToLowerInvariant();
            if (n.Contains("sphere")) return Shape.Sphere;
            if (n.Contains("cylinder")) return Shape.Cylinder;
            if (n.Contains("capsule")) return Shape.Capsule;
            if (n.Contains("cone")) return Shape.Cone;
            return Shape.Box;
        }

        // Um colisor por parte desenhada, do tamanho da forma que a parte é (não da caixa da malha: a malha
        // arredondada de peça fina engana).
        private static int Parts(Transform root)
        {
            var baseY = root.position.y;
            var count = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || Animated(r.transform, root)) continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                if (r.bounds.max.y - baseY < LowM) continue;
                var shape = ShapeOf(filter.sharedMesh);
                var unit = shape == Shape.Cylinder || shape == Shape.Capsule ? new Vector3(1f, 2f, 1f) : Vector3.one;
                var center = shape == Shape.Cone ? new Vector3(0f, 0.5f, 0f) : Vector3.zero;
                if (shape == Shape.Box) { unit = filter.sharedMesh.bounds.size; center = filter.sharedMesh.bounds.center; unit = Snap(unit); }
                var s = r.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                var world = Vector3.Scale(unit, s);
                var min = Mathf.Min(world.x, world.y, world.z);
                var max = Mathf.Max(world.x, world.y, world.z);
                if (max < SmallPartM || min < ClothM) continue;
                var thin = (world.x < StickM ? 1 : 0) + (world.y < StickM ? 1 : 0) + (world.z < StickM ? 1 : 0);
                if (thin >= 2)
                {
                    if (Post(r, baseY, unit, center, world)) count++;
                    continue;
                }
                var go = r.gameObject;
                switch (shape)
                {
                    case Shape.Sphere when max / min <= 1.3f:
                        go.AddComponent<SphereCollider>().radius = 0.5f;
                        break;
                    case Shape.Capsule:
                        var cap = go.AddComponent<CapsuleCollider>();
                        cap.radius = 0.5f; cap.height = 2f; cap.direction = 1;
                        break;
                    case Shape.Cone:
                        var mc = go.AddComponent<MeshCollider>();
                        mc.sharedMesh = filter.sharedMesh;
                        mc.convex = true;
                        break;
                    default:
                        // Caixa, cilindro e esfera achatada: caixa do tamanho da forma (contém o desenho, topo reto).
                        var bc = go.AddComponent<BoxCollider>();
                        bc.center = center;
                        bc.size = Thick(unit, s);
                        break;
                }
                count++;
            }
            return count;
        }

        // Malha de caixa vem com 1 de lado: arredonda para não herdar a folga do chanfro.
        private static Vector3 Snap(Vector3 v) => new Vector3(Mathf.Round(v.x * 100f) / 100f, Mathf.Round(v.y * 100f) / 100f, Mathf.Round(v.z * 100f) / 100f);

        // Lado local com no mínimo MinThickM no mundo.
        private static Vector3 Thick(Vector3 unit, Vector3 scale)
        {
            float T(float u, float k) => k < 1e-5f ? u : Mathf.Max(u, MinThickM / k);
            return new Vector3(T(unit.x, scale.x), T(unit.y, scale.y), T(unit.z, scale.z));
        }

        // Vareta em pé plantada no chão e alta (poste de lampião, placa, cata-vento): cápsula fina e reta.
        private static bool Post(MeshRenderer r, float baseY, Vector3 unit, Vector3 center, Vector3 world)
        {
            var b = r.bounds;
            if (b.size.y < PostMinM || b.min.y - baseY > 0.15f) return false;
            if (b.size.x > StickM * 1.5f || b.size.z > StickM * 1.5f) return false; // inclinada: não é poste
            var t = r.transform;
            var go = new GameObject("Solid");
            go.transform.SetParent(t.parent, false);
            go.transform.position = new Vector3(b.center.x, b.center.y, b.center.z);
            go.transform.rotation = Quaternion.identity;
            var parent = go.transform.parent != null ? go.transform.parent.lossyScale : Vector3.one;
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, Mathf.Abs(parent.x)), 1f / Mathf.Max(1e-4f, Mathf.Abs(parent.y)), 1f / Mathf.Max(1e-4f, Mathf.Abs(parent.z)));
            var cap = go.AddComponent<CapsuleCollider>();
            cap.direction = 1;
            cap.radius = Mathf.Max(PostRadiusM, Mathf.Min(b.size.x, b.size.z) * 0.5f);
            cap.height = Mathf.Max(b.size.y, cap.radius * 2f);
            return true;
        }

        private static void Box(Transform root, Vector3 center, Vector3 size)
        {
            var bc = root.gameObject.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = Thick(size, root.lossyScale);
        }

        private static void Capsule(Transform root, Vector3 center, float radius, float height)
        {
            var cap = root.gameObject.AddComponent<CapsuleCollider>();
            cap.center = center; cap.radius = radius; cap.height = height; cap.direction = 1;
        }

        // Tronco de árvore: cápsula em pé onde estão os vértices de baixo do modelo (a palmeira torta também).
        private static bool Trunk(Transform model, Bounds box)
        {
            var low = box.min.y + box.size.y * 0.25f;
            var sum = Vector2.zero;
            var points = new List<Vector2>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var m = filter.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (w.y > low) continue;
                    var p = new Vector2(w.x, w.z);
                    points.Add(p);
                    sum += p;
                }
            }
            var mid = points.Count > 0 ? sum / points.Count : new Vector2(box.center.x, box.center.z);
            var spread = 0f;
            foreach (var p in points) spread += (p - mid).magnitude;
            var radius = Mathf.Clamp(points.Count > 0 ? spread / points.Count * 1.2f : box.size.x * 0.15f, TrunkMinM, TrunkMaxM);
            var go = new GameObject("Solid");
            go.transform.SetParent(model, false);
            go.transform.position = new Vector3(mid.x, box.min.y, mid.y);
            go.transform.rotation = Quaternion.identity;
            var s = model.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));
            var cap = go.AddComponent<CapsuleCollider>();
            cap.direction = 1;
            cap.radius = radius;
            cap.height = Mathf.Max(box.size.y * TrunkShare, radius * 2f);
            cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            return true;
        }
    }
}
